using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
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

        /// <summary>
        ///     The loader of the window. It reads the icon files with the system. A test or the designer sets another
        ///     one. The default is null on a system that is not Windows, and the rows then show their letter tiles.
        /// </summary>
        public static IApplicationIconLoader? Loader { get; set; } =
            OperatingSystem.IsWindows() ? new ShellIconLoader() : null;

        /// <summary>
        ///     The icon file and the index of the icon from the text of the uninstall data: <c>C:\App\app.exe,0</c>, the
        ///     same in quotes, or only a path. Null when the text names no file on a drive with a letter. A network path
        ///     and a device path are refused: reading such a path makes Windows sign in to the computer that the value names.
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
            if (text.Length < 3 || !char.IsAsciiLetter(text[0]) || text[1] != ':' || (text[2] != '\\' && text[2] != '/')) return null;
            if (text.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return null;
            return (text, index);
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
        ///     no icon, when no loader is set, or when the file has no icon. The call reads a file, so it does not run on the UI thread.
        /// </summary>
        public static Bitmap? Get(string? iconPath, int pixelSize)
        {
            var loader = Loader;
            var location = Parse(iconPath);
            if (loader == null || location == null) return null;

            var key = (location.Value.File.ToUpperInvariant(), location.Value.Index, pixelSize);
            lock (Gate)
            {
                if (Cache.TryGetValue(key, out var cached)) return cached;
            }

            Bitmap? bitmap;
            try
            {
                bitmap = loader.Load(location.Value.File, location.Value.Index, pixelSize);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
                                           or InvalidOperationException or NotSupportedException or System.ComponentModel.Win32Exception)
            {
                System.Diagnostics.Trace.WriteLine("Icon not loaded for " + location.Value.File + ": " + ex.Message);
                bitmap = null;
            }

            lock (Gate)
            {
                if (Cache.Count >= MaximumCache) Cache.Clear();
                Cache[key] = bitmap;
            }
            return bitmap;
        }

        /// <summary>Forgets the loaded bitmaps. A test calls it when it changes the loader.</summary>
        public static void ClearCache()
        {
            lock (Gate) Cache.Clear();
        }
    }
}
