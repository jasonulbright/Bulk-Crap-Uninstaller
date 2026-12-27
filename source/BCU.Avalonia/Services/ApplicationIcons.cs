using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Gets the bitmap of an application icon in the pixel size that a row needs. The caller asks for the size in
    ///     device independent pixels times the display scale, so the bitmap is drawn one pixel to one pixel and is
    ///     never stretched.
    /// </summary>
    public interface IApplicationIconLoader
    {
        /// <summary>
        ///     The icon of the file as a bitmap of about <paramref name="pixelSize" /> x <paramref name="pixelSize" />
        ///     pixels, or null when the file has no icon. It never throws for a missing or damaged file.
        /// </summary>
        /// <param name="file">A full path on a drive with a letter.</param>
        /// <param name="index">The index of the icon in the file. A negative number is the id of a resource.</param>
        Bitmap? Load(string file, int index, int pixelSize);
    }

    /// <summary>
    ///     The icon of the application of a row: the loader, the check of the path in the uninstall data, and a small cache
    ///     of the bitmaps that were loaded.
    /// </summary>
    public static class ApplicationIcons
    {
        private const int MaximumCache = 512;
        private const int MaximumPixelSize = 256;

        private static readonly object Gate = new();
        private static readonly Dictionary<(string File, int Index, int Pixels), Bitmap?> Cache = new();
        private static readonly Dictionary<(string File, int Index, int Pixels), Pending> InFlight = new();
        private static readonly Dictionary<Bitmap, int> InUse = new();
        private static readonly HashSet<Bitmap> Dropped = new();
        private static readonly SemaphoreSlim Reads = new(4);

        /// <summary>
        ///     The loader of the window. It reads the icon files with the system. A test or the designer sets another
        ///     one. The default is null on a system that is not Windows, and the rows then show their letter tiles.
        /// </summary>
        public static IApplicationIconLoader? Loader { get; set; } =
            OperatingSystem.IsWindows() ? new ShellIconLoader() : null;

        /// <summary>
        ///     The icon file and the index of the icon from the text of the uninstall data: <c>C:\App\app.exe,0</c>, the
        ///     same in quotes, a path with environment variables (<c>%SystemRoot%\system32\x.dll,3</c>), or only a path.
        ///     Null when the text names no file on a drive with a letter. A network path and a device path are refused:
        ///     reading such a path makes Windows sign in to the computer that the value names.
        /// </summary>
        public static (string File, int Index)? Parse(string? iconPath)
        {
            if (string.IsNullOrWhiteSpace(iconPath)) return null;

            var text = iconPath.Trim();
            if (text.Length > 1024 || text.Any(char.IsControl)) return null;

            var index = 0;
            var comma = text.LastIndexOf(',');
            if (comma > 1 && int.TryParse(text.AsSpan(comma + 1).Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
            {
                index = parsed;
                text = text.Substring(0, comma).Trim();
            }

            text = text.Trim('"').Trim();
            // The variables are expanded before the check of the drive: %SystemRoot% is a path with a drive letter
            if (text.Contains('%'))
            {
                text = Environment.ExpandEnvironmentVariables(text).Trim();
                if (text.Length > 1024 || text.Any(char.IsControl)) return null;
            }

            if (text.Length < 3 || !char.IsAsciiLetter(text[0]) || text[1] != ':' || (text[2] != '\\' && text[2] != '/')) return null;
            if (text.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return null;
            return (text, index);
        }

        /// <summary>
        ///     The icon text for an entry: the value of the registry (it has the index of the icon) when its file is there, and the
        ///     path that the engine found when it is not. The engine cuts the index from its own value of the icon.
        /// </summary>
        public static string Choose(string? registryValue, string? enginePath, Func<string, bool>? fileExists = null)
        {
            fileExists ??= File.Exists;
            var location = Parse(registryValue);
            if (location != null && fileExists(location.Value.File)) return registryValue!.Trim();
            return enginePath ?? string.Empty;
        }

        /// <summary>
        ///     Tells if a file is on a fixed local drive. The icons of a mapped network drive, a removable drive or an optical
        ///     drive are not read: such a read can wait for a computer that does not answer. A test sets another check.
        /// </summary>
        public static Func<string, bool> DriveCheck { get; set; } = IsFixedDrive;

        private static bool IsFixedDrive(string file)
        {
            try
            {
                var root = Path.GetPathRoot(file);
                return !string.IsNullOrEmpty(root) && new DriveInfo(root).DriveType == DriveType.Fixed;
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>The pixel size for an icon of a size in device independent pixels at a display scale. Never below 1.</summary>
        public static int PixelSize(double size, double scale)
        {
            if (double.IsNaN(size) || double.IsInfinity(size) || size <= 0) return 1;
            if (double.IsNaN(scale) || double.IsInfinity(scale) || scale <= 0) scale = 1;
            return Math.Clamp((int)Math.Round(size * scale, MidpointRounding.AwayFromZero), 1, MaximumPixelSize);
        }

        /// <summary>
        ///     The bitmap for the icon text in the pixel size, from the cache when it was loaded before. Null when the text names
        ///     no icon, when no loader is set, when the file is not on a fixed drive, or when the file has no icon. The call reads
        ///     a file, so it does not run on the UI thread. A bitmap that this method returns is not held: use
        ///     <see cref="GetAsync" /> for a bitmap that a control shows.
        /// </summary>
        public static Bitmap? Get(string? iconPath, int pixelSize)
        {
            var loader = Loader;
            var location = Parse(iconPath);
            if (loader == null || location == null || !DriveCheck(location.Value.File)) return null;

            var key = (location.Value.File.ToUpperInvariant(), location.Value.Index, pixelSize);
            lock (Gate)
            {
                if (Cache.TryGetValue(key, out var cached)) return cached;
            }

            var bitmap = Load(loader, location.Value, pixelSize, out var failed);
            // A failure is not remembered: the next request reads the file again
            if (!failed) Store(key, bitmap);
            return bitmap;
        }

        private static Bitmap? Load(IApplicationIconLoader loader, (string File, int Index) location, int pixelSize, out bool failed)
        {
            failed = false;
            try
            {
                return loader.Load(location.File, location.Index, pixelSize);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine("Icon not loaded for " + location.File + ": " + ex.Message);
                failed = true;
                return null;
            }
        }

        private static void Store((string, int, int) key, Bitmap? bitmap)
        {
            lock (Gate)
            {
                if (Cache.Count >= MaximumCache) DropAll();
                Cache[key] = bitmap;
            }
        }

        /// <summary>Removes each bitmap from the cache. A bitmap that a control still shows is disposed when the control lets it go.</summary>
        private static void DropAll()
        {
            foreach (var bitmap in Cache.Values)
            {
                if (bitmap == null) continue;
                if (InUse.ContainsKey(bitmap)) Dropped.Add(bitmap);
                else bitmap.Dispose();
            }
            Cache.Clear();
        }

        /// <summary>Forgets the loaded bitmaps. A test calls it when it changes the loader.</summary>
        public static void ClearCache()
        {
            lock (Gate) DropAll();
        }

        /// <summary>
        ///     Gets the bitmap like <see cref="Get" />, but with at most four reads at one time, one read for the same icon that
        ///     two rows ask for at the same time, and no read for a request that was cancelled before it started (the row scrolled
        ///     away). The bitmap is held for the caller: call <see cref="Release" /> when the control stops to show it.
        /// </summary>
        public static async Task<Bitmap?> GetAsync(string? iconPath, int pixelSize, CancellationToken cancellation)
        {
            var loader = Loader;
            var location = Parse(iconPath);
            if (loader == null || location == null || !DriveCheck(location.Value.File)) return null;

            var key = (location.Value.File.ToUpperInvariant(), location.Value.Index, pixelSize);
            Pending pending;
            lock (Gate)
            {
                if (Cache.TryGetValue(key, out var cached)) return Hold(cached);
                if (!InFlight.TryGetValue(key, out pending!))
                {
                    pending = new Pending();
                    InFlight[key] = pending;
                    pending.Task = Task.Run(() => ReadAsync(key, pending, loader, location.Value, pixelSize));
                }
                pending.Waiters++;
            }

            using var registration = cancellation.Register(() =>
            {
                lock (Gate) pending.Waiters--;
            });
            Bitmap? bitmap;
            try
            {
                bitmap = await pending.Task.ConfigureAwait(false);
            }
            catch (Exception)
            {
                return null;
            }

            if (cancellation.IsCancellationRequested) return null;
            lock (Gate) return Hold(bitmap);
        }

        private sealed class Pending
        {
            public Task<Bitmap?> Task = null!;
            public int Waiters;
        }

        private static async Task<Bitmap?> ReadAsync((string, int, int) key, Pending pending, IApplicationIconLoader loader,
            (string File, int Index) location, int pixelSize)
        {
            await Reads.WaitAsync().ConfigureAwait(false);
            try
            {
                bool skip;
                lock (Gate) skip = pending.Waiters <= 0;
                // Every row that asked for the icon has gone: do not read the file
                if (skip) return null;

                var bitmap = Load(loader, location, pixelSize, out var failed);
                if (!failed) lock (Gate) { Store(key, bitmap); }
                return bitmap;
            }
            finally
            {
                Reads.Release();
                lock (Gate) InFlight.Remove(key);
            }
        }

        private static Bitmap? Hold(Bitmap? bitmap)
        {
            if (bitmap != null) InUse[bitmap] = InUse.GetValueOrDefault(bitmap) + 1;
            return bitmap;
        }

        /// <summary>Lets go of a bitmap that <see cref="GetAsync" /> returned. A bitmap that the cache dropped meanwhile is disposed now.</summary>
        public static void Release(Bitmap? bitmap)
        {
            if (bitmap == null) return;
            lock (Gate)
            {
                if (!InUse.TryGetValue(bitmap, out var count)) return;
                if (count > 1)
                {
                    InUse[bitmap] = count - 1;
                    return;
                }

                InUse.Remove(bitmap);
                if (Dropped.Remove(bitmap)) bitmap.Dispose();
            }
        }
    }
}
