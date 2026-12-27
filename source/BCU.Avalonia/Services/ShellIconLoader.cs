using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Reads an icon of a file with the system function that takes the size: the icon of the size that is nearest to
    ///     the request is taken from the file and scaled to it. The file is only read: no program starts.
    /// </summary>
    [SupportedOSPlatform("windows")]
    public sealed class ShellIconLoader : IApplicationIconLoader
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern uint PrivateExtractIconsW(string file, int index, int width, int height,
            IntPtr[] icons, uint[]? ids, uint count, uint flags);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern bool DestroyIcon(IntPtr icon);

        public AvaloniaBitmap? Load(string file, int index, int pixelSize)
        {
            var png = ExtractPng(file, index, pixelSize);
            if (png == null) return null;

            using var stream = new MemoryStream(png);
            return new AvaloniaBitmap(stream);
        }

        /// <summary>
        ///     The icon as the bytes of a PNG picture with a channel for transparency, or null when the file has no icon. The
        ///     picture has the requested size in pixels. The file is only read.
        /// </summary>
        public static byte[]? ExtractPng(string file, int index, int pixelSize)
        {
            if (pixelSize <= 0 || !File.Exists(file)) return null;

            var handles = new IntPtr[1];
            var count = PrivateExtractIconsW(file, index, pixelSize, pixelSize, handles, null, 1, 0);
            if (count == 0 || count == uint.MaxValue || handles[0] == IntPtr.Zero) return null;

            try
            {
                using var icon = Icon.FromHandle(handles[0]);
                using var drawn = icon.ToBitmap();
                using var stream = new MemoryStream();
                drawn.Save(stream, ImageFormat.Png);
                return stream.ToArray();
            }
            finally
            {
                DestroyIcon(handles[0]);
            }
        }
    }
}
