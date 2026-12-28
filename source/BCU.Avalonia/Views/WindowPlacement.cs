using System;
using System.Collections.Generic;
using Avalonia;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>One screen: the area that a window can use (without the task bar) in device pixels, and its display scale.</summary>
    public readonly record struct ScreenArea(PixelRect WorkingArea, double Scaling);

    /// <summary>
    ///     What the window does at start: the size in device independent pixels (null for the size of the design),
    ///     the place in device pixels (null to centre the window on a screen), and the window state.
    /// </summary>
    public readonly record struct WindowPlacementResult(Size? Size, PixelPoint? Position, bool IsMaximized);

    /// <summary>
    ///     Decides how the window opens from the saved size and place and from the screens that exist now. A saved
    ///     place that is off every screen (a screen was removed), and a saved size that is larger than the working
    ///     area, fall back to the default size, centred. The size is never below the minimum size of the window.
    /// </summary>
    public static class WindowPlacement
    {
        /// <summary>The part of the window, in device pixels, that has to be on a screen: enough to see and to drag the title bar.</summary>
        internal const int VisibleWidth = 96;

        internal const int VisibleHeight = 48;

        public static WindowPlacementResult Resolve(AppSettings settings, IReadOnlyList<ScreenArea>? screens, Size minimum, Size defaultSize)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            var clean = settings.Sanitized();
            Size? size = null;
            if (clean.WindowWidth is { } width && clean.WindowHeight is { } height)
                size = new Size(Math.Max(width, minimum.Width), Math.Max(height, minimum.Height));

            // Without a list of screens (a headless run) there is nothing to check against
            if (screens == null || screens.Count == 0)
                return new WindowPlacementResult(size, null, clean.IsMaximized);

            PixelPoint? position = null;
            if (clean.WindowLeft is { } left && clean.WindowTop is { } top)
                position = new PixelPoint((int)Math.Round(left), (int)Math.Round(top));

            // Without a saved place the window opens centred on the primary screen (the first one)
            var target = position is { } corner ? ScreenOf(screens, corner) : screens[0];
            var scale = target.Scaling > 0 ? target.Scaling : 1;
            var limit = new Size(target.WorkingArea.Width / scale, target.WorkingArea.Height / scale);

            // A size that does not fit the screen of the window, or a place on no screen, is not used. The window
            // then opens at the default size (kept inside the screen) and centred.
            var effective = size ?? defaultSize;
            var tooLarge = effective.Width > limit.Width + 0.5 || effective.Height > limit.Height + 0.5;
            if (!tooLarge && position is { } at && IsVisible(screens, at, effective))
                return new WindowPlacementResult(size, position, clean.IsMaximized);
            if (!tooLarge && position == null)
                return new WindowPlacementResult(size, null, clean.IsMaximized);

            var fallback = new Size(
                Math.Max(Math.Min(defaultSize.Width, limit.Width), Math.Min(minimum.Width, limit.Width)),
                Math.Max(Math.Min(defaultSize.Height, limit.Height), Math.Min(minimum.Height, limit.Height)));
            return new WindowPlacementResult(fallback, null, clean.IsMaximized);
        }

        /// <summary>
        ///     The place of a small window (the Hunter) that opens at a saved place. The place is used only when the
        ///     title bar of the window is on a screen. Without a list of screens (a headless run) the saved place is
        ///     used as it is. A place that is off every screen gives null: the caller opens the window at its default place.
        /// </summary>
        public static PixelPoint? ResolvePosition(double? left, double? top, Size size, IReadOnlyList<ScreenArea>? screens)
        {
            var place = new AppSettings { WindowLeft = left, WindowTop = top }.Sanitized();
            if (place.WindowLeft is not { } x || place.WindowTop is not { } y) return null;

            var position = new PixelPoint((int)Math.Round(x), (int)Math.Round(y));
            if (screens == null || screens.Count == 0) return position;
            return IsVisible(screens, position, size) ? position : null;
        }

        /// <summary>
        ///     True when the point is the origin of a maximized window: just outside the top left corner of a working
        ///     area (the frame of a maximized window is a few pixels outside it).
        /// </summary>
        internal static bool LooksLikeMaximizedOrigin(IReadOnlyList<ScreenArea>? screens, PixelPoint point)
        {
            if (screens == null) return false;
            foreach (var screen in screens)
            {
                var area = screen.WorkingArea;
                var outside = point.X < area.X || point.Y < area.Y;
                if (outside && point.X >= area.X - MaximizedFrame && point.X <= area.X && point.Y >= area.Y - MaximizedFrame && point.Y <= area.Y)
                    return true;
            }

            return false;
        }

        /// <summary>True when the size (device independent pixels) fills the working area of the screen of the place: the size of a maximized window.</summary>
        internal static bool LooksLikeMaximizedSize(IReadOnlyList<ScreenArea>? screens, PixelPoint? place, Size size)
        {
            if (screens == null || screens.Count == 0) return false;
            var screen = place is { } at ? ScreenOf(screens, new PixelPoint(Math.Max(at.X, -MaximizedFrame), Math.Max(at.Y, -MaximizedFrame))) : screens[0];
            var scale = screen.Scaling > 0 ? screen.Scaling : 1;
            return size.Width * scale >= screen.WorkingArea.Width - MaximizedFrame * 2 && size.Height * scale >= screen.WorkingArea.Height - MaximizedFrame * 2;
        }

        /// <summary>How far the frame of a maximized window reaches outside the working area, in pixels.</summary>
        internal const int MaximizedFrame = 32;

        /// <summary>The screen that holds the point, or the nearest one.</summary>
        internal static ScreenArea ScreenOf(IReadOnlyList<ScreenArea> screens, PixelPoint point)
        {
            var best = screens[0];
            var bestDistance = double.MaxValue;
            foreach (var screen in screens)
            {
                var area = screen.WorkingArea;
                var dx = Math.Max(Math.Max(area.X - point.X, 0), point.X - (area.Right - 1));
                var dy = Math.Max(Math.Max(area.Y - point.Y, 0), point.Y - (area.Bottom - 1));
                var distance = (double)dx * dx + (double)dy * dy;
                if (distance < bestDistance)
                {
                    best = screen;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>True when the top edge of the window shows enough of the title bar on a screen.</summary>
        internal static bool IsVisible(IReadOnlyList<ScreenArea> screens, PixelPoint position, Size size)
        {
            var scale = ScreenOf(screens, position).Scaling;
            if (scale <= 0) scale = 1;
            var window = new PixelRect(position.X, position.Y, (int)Math.Round(size.Width * scale), (int)Math.Round(size.Height * scale));
            foreach (var screen in screens)
            {
                var shown = window.Intersect(screen.WorkingArea);
                // The top edge is on the screen, so that the title bar can be dragged
                if (shown.Width >= VisibleWidth && shown.Height >= VisibleHeight
                    && position.Y >= screen.WorkingArea.Y && position.Y <= screen.WorkingArea.Bottom - VisibleHeight)
                    return true;
            }

            return false;
        }
    }
}
