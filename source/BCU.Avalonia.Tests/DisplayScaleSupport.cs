using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The display scale of a headless window. The headless platform has no display, so its window reports the
    ///     render scaling 1. The window class keeps the value in a field and tells the top level through the
    ///     ScalingChanged callback, which is what a platform does when the user moves the window to a display with
    ///     another scale. This helper does the same. The layout then runs with the real scale (layout rounding to
    ///     device pixels, the size of the frame in device pixels), not with a transform of the content.
    /// </summary>
    internal static class DisplayScale
    {
        /// <summary>Sets the scale of the window. It throws when the headless window class has changed, so a run never passes with scale 1 by mistake.</summary>
        public static void Apply(Window window, double scale)
        {
            var impl = window.PlatformImpl ?? throw new InvalidOperationException("The window has no platform window.");
            var type = impl.GetType();
            var field = type.GetField("<RenderScaling>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("The headless window has no render scaling field: " + type.FullName);
            field.SetValue(impl, scale);
            var callback = (Action<double>?)type.GetProperty("ScalingChanged", BindingFlags.Instance | BindingFlags.Public)?.GetValue(impl)
                ?? throw new InvalidOperationException("The headless window has no ScalingChanged callback.");
            callback(scale);
            if (Math.Abs(window.RenderScaling - scale) > 0.0001)
                throw new InvalidOperationException("The window has the scale " + window.RenderScaling + " and not " + scale);
        }
    }

    /// <summary>The pixels of a captured frame, with the colors in sRGB 8 bit and the access by a point in device independent pixels.</summary>
    internal sealed class FramePixels
    {
        private readonly byte[] _data;
        private readonly int _stride;
        private readonly bool _bgra;

        public int Width { get; }

        public int Height { get; }

        public double Scale { get; }

        public FramePixels(WriteableBitmap bitmap, double scale)
        {
            Scale = scale;
            using var locked = bitmap.Lock();
            Width = locked.Size.Width;
            Height = locked.Size.Height;
            _stride = locked.RowBytes;
            _bgra = locked.Format == PixelFormat.Bgra8888;
            if (!_bgra && locked.Format != PixelFormat.Rgba8888) throw new InvalidOperationException("Unexpected pixel format " + locked.Format);
            _data = new byte[_stride * Height];
            Marshal.Copy(locked.Address, _data, 0, _data.Length);
        }

        public Color At(int x, int y)
        {
            x = Math.Clamp(x, 0, Width - 1);
            y = Math.Clamp(y, 0, Height - 1);
            var i = y * _stride + x * 4;
            return _bgra ? Color.FromArgb(_data[i + 3], _data[i + 2], _data[i + 1], _data[i]) : Color.FromArgb(_data[i + 3], _data[i], _data[i + 1], _data[i + 2]);
        }

        /// <summary>The pixel under a point of the window in device independent pixels.</summary>
        public Color AtDip(double x, double y)
        {
            return At((int)Math.Floor(x * Scale), (int)Math.Floor(y * Scale));
        }

        /// <summary>The most frequent color in a rectangle of the window (device independent pixels): the surface under the content of the rectangle.</summary>
        public Color Surface(Rect rect)
        {
            var counts = new Dictionary<uint, int>();
            var x0 = (int)Math.Floor(rect.Left * Scale);
            var x1 = (int)Math.Ceiling(rect.Right * Scale);
            var y0 = (int)Math.Floor(rect.Top * Scale);
            var y1 = (int)Math.Ceiling(rect.Bottom * Scale);
            for (var y = Math.Max(0, y0); y < Math.Min(Height, y1); y++)
                for (var x = Math.Max(0, x0); x < Math.Min(Width, x1); x++)
                {
                    var c = At(x, y).ToUInt32();
                    counts[c] = counts.TryGetValue(c, out var n) ? n + 1 : 1;
                }

            if (counts.Count == 0) return Colors.Transparent;
            return Color.FromUInt32(counts.OrderByDescending(x => x.Value).First().Key);
        }
    }

    /// <summary>The contrast ratio of WCAG 2.2 (success criterion 1.4.3 and 1.4.11) from colors.</summary>
    internal static class ContrastMath
    {
        private static double Channel(byte value)
        {
            var c = value / 255d;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        public static double Luminance(Color color)
        {
            return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
        }

        /// <summary>The ratio of two opaque colors.</summary>
        public static double Ratio(Color first, Color second)
        {
            var a = Luminance(first);
            var b = Luminance(second);
            return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
        }

        /// <summary>The opaque color that a translucent color gives over an opaque background. The opacity of the brush counts.</summary>
        public static Color Over(Color foreground, double opacity, Color background)
        {
            var alpha = foreground.A / 255d * opacity;
            byte Mix(byte f, byte b) => (byte)Math.Round(f * alpha + b * (1 - alpha));
            return Color.FromRgb(Mix(foreground.R, background.R), Mix(foreground.G, background.G), Mix(foreground.B, background.B));
        }

        public static string Hex(Color color) => "#" + color.R.ToString("X2", CultureInfo.InvariantCulture) + color.G.ToString("X2", CultureInfo.InvariantCulture) + color.B.ToString("X2", CultureInfo.InvariantCulture);
    }
}
