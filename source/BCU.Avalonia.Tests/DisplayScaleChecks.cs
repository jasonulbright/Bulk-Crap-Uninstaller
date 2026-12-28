using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Views;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>One measured number of a check, with the limit that it has to meet.</summary>
    internal sealed record ScaleMeasure(string Where, string Check, double Value, double Limit, string Element);

    /// <summary>The failures and the measured numbers of the display scale checks.</summary>
    internal sealed class ScaleReport
    {
        public List<string> Failures { get; } = new();

        public List<ScaleMeasure> Measures { get; } = new();

        public int Windows { get; set; }

        /// <summary>Records a number. A number below its limit is a failure.</summary>
        public void Measure(string where, string check, double value, double limit, string element)
        {
            Measures.Add(new ScaleMeasure(where, check, value, limit, element));
            if (value < limit - 0.0001)
                Failures.Add(where + " | " + check + " | " + element + " | " + value.ToString("0.##", CultureInfo.InvariantCulture) + " < " + limit.ToString("0.##", CultureInfo.InvariantCulture));
        }

        public void Fail(string where, string check, string detail)
        {
            Failures.Add(where + " | " + check + " | " + detail);
        }
    }

    /// <summary>
    ///     The checks of the display scale matrix. Each check reads the open window: the layout, the tree of the
    ///     controls and, where a frame is given, the pixels.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        // ---- Names of a control in a message ----

        private static string Label(Control control)
        {
            var text = control switch
            {
                TextBlock t => "'" + Short(t.Text) + "'",
                ContentControl c when c.Content is string s => "'" + Short(s) + "'",
                _ => ""
            };
            var automation = Avalonia.Automation.AutomationProperties.GetName(control);
            if (text.Length == 0 && !string.IsNullOrEmpty(automation)) text = "'" + Short(automation) + "'";
            var name = string.IsNullOrEmpty(control.Name) ? "" : "#" + control.Name;
            var owner = control.GetVisualAncestors().OfType<Control>().FirstOrDefault(x => !string.IsNullOrEmpty(x.Name) && x.Name != control.Name);
            return control.GetType().Name + name + (text.Length > 0 ? " " + text : "") + (owner != null ? " in " + owner.Name : "");
        }

        private static string Short(string? text)
        {
            text ??= "";
            return text.Length > 28 ? text.Substring(0, 28) + "..." : text;
        }

        private static string Num(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

        // ---- 1. Pointer targets of 24 x 24 ----

        /// <summary>A control that a pointer can start: a part of another control (an arrow of a scroll bar) belongs to the theme.</summary>
        private static bool IsPointerTarget(Control c)
        {
            if (!c.IsEffectivelyVisible || !c.IsHitTestVisible || c.Bounds.Width <= 0 || c.Bounds.Height <= 0) return false;
            // The header row of a group is not a control
            if (c is ListBoxItem item && item.Classes.Contains("header")) return false;
            // The header of an expander is a toggle button of its template: it is the target of the expander
            if (c.TemplatedParent is Expander) return c is ToggleButton;
            if (c.TemplatedParent != null) return false;
            return c is Button or ToggleButton or ToggleSwitch or ComboBox or TextBox or Slider or ListBoxItem or Expander or MenuItem;
        }

        /// <summary>No control that a pointer can use is below 24 x 24 (WCAG 2.5.8). Records the smallest width and height.</summary>
        internal static void CheckTargets(Window window, string where, ScaleReport report)
        {
            var targets = window.GetVisualDescendants().OfType<Control>().Where(IsPointerTarget).ToList();
            // An expander is a control with a header and a body: its header is the target, and the template gives it
            targets.RemoveAll(x => x is Expander);
            report.Measure(where, "targets counted", targets.Count, 1, "controls");
            Control? smallestWidth = null, smallestHeight = null;
            foreach (var target in targets)
            {
                if (smallestWidth == null || target.Bounds.Width < smallestWidth.Bounds.Width) smallestWidth = target;
                if (smallestHeight == null || target.Bounds.Height < smallestHeight.Bounds.Height) smallestHeight = target;
            }

            if (smallestWidth != null) report.Measure(where, "target width", smallestWidth.Bounds.Width, 24, Label(smallestWidth));
            if (smallestHeight != null) report.Measure(where, "target height", smallestHeight.Bounds.Height, 24, Label(smallestHeight));
        }

        // ---- 2. No clipped content ----

        /// <summary>True when the control is fully inside what its ancestors show. A row of a scroll viewer that is scrolled out of view is not drawn, so its pixels say nothing.</summary>
        private static bool IsShown(Window window, Control control)
        {
            return Overflow(window, control, RectIn(window, control), out _) <= 0.5 && IsInsideScrollViewport(window, control) && !IsCoveredByPopup(window, control);
        }

        /// <summary>An open list or menu is drawn over the part of the window behind it: the pixels there are the pixels of the popup.</summary>
        private static bool IsCoveredByPopup(Window window, Control control)
        {
            var rect = RectIn(window, control);
            var hit = window.GetVisualAt(rect.Center);
            if (hit == null) return false;
            var hitHost = hit.FindAncestorOfType<OverlayPopupHost>(true);
            return hitHost != null && !ReferenceEquals(hitHost, control.FindAncestorOfType<OverlayPopupHost>(true));
        }

        /// <summary>A control in a scroll viewer is shown only when it is inside the viewport on the axis that scrolls too.</summary>
        private static bool IsInsideScrollViewport(Window window, Control control)
        {
            var rect = RectIn(window, control);
            foreach (var presenter in control.GetVisualAncestors().OfType<ScrollContentPresenter>())
            {
                var viewport = RectIn(window, presenter);
                if (rect.Left < viewport.Left - 0.5 || rect.Right > viewport.Right + 0.5 || rect.Top < viewport.Top - 0.5 || rect.Bottom > viewport.Bottom + 0.5) return false;
            }

            return true;
        }

        /// <summary>
        ///     How far a control leaves the area that its ancestors show. The ancestors are read from the nearest to the
        ///     window. An ancestor that clips cuts both axes. A scroll viewer cuts the axis that it does not scroll, and
        ///     everything outside it on the axis that it scrolls is scrolled out of view, not cut: after a scroll viewer
        ///     that axis is no longer checked. The window cuts the axes that no scroll viewer scrolls.
        /// </summary>
        private static double Overflow(Window window, Control control, Rect rect, out string detail)
        {
            var worst = 0d;
            var info = "";
            var freeX = false;
            var freeY = false;

            void Take(Rect area, string name)
            {
                var overflow = Math.Max(freeX ? 0 : Math.Max(area.Left - rect.Left, rect.Right - area.Right), freeY ? 0 : Math.Max(area.Top - rect.Top, rect.Bottom - area.Bottom));
                if (overflow > worst)
                {
                    worst = overflow;
                    info = " by " + name + " " + Num(area.Left) + ".." + Num(area.Right) + " x " + Num(area.Top) + ".." + Num(area.Bottom);
                }
            }

            foreach (var ancestor in control.GetVisualAncestors().OfType<Control>())
            {
                if (ancestor is ScrollContentPresenter presenter)
                {
                    var viewer = presenter.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault();
                    var scrollsVertically = viewer == null || viewer.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled;
                    var scrollsHorizontally = viewer != null && viewer.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled;
                    freeX |= scrollsHorizontally;
                    freeY |= scrollsVertically;
                    Take(RectIn(window, presenter), "the viewport " + presenter.Name);
                }
                else if (ancestor.ClipToBounds && ancestor is not ScrollViewer)
                {
                    Take(RectIn(window, ancestor), ancestor.GetType().Name + "#" + ancestor.Name);
                }
            }

            Take(new Rect(0, 0, window.Bounds.Width, window.Bounds.Height), "the window");
            detail = info;
            return worst;
        }

        /// <summary>
        ///     No control of the views leaves the area that its ancestors show (it would be cut), and no text needs more
        ///     height than its element has. A control that scrolls is cut in the direction of its scroll only.
        /// </summary>
        internal static void CheckClipped(Window window, string where, ScaleReport report, bool realFont)
        {
            var count = 0;
            foreach (var control in window.GetVisualDescendants().OfType<Control>())
            {
                if (!control.IsEffectivelyVisible || control.Bounds.Width <= 0 || control.Bounds.Height <= 0 || control.TemplatedParent != null) continue;
                // The adorner layer holds the focus outline, which is outside its control by design
                if (control.GetVisualAncestors().Any(x => x is AdornerLayer)) continue;
                // The headless font gives all letters one width: the width of a text is only true with the real font
                if (!realFont && control is TextBlock) continue;
                count++;
                var rect = RectIn(window, control);
                var worst = Overflow(window, control, rect, out var detail);
                if (worst > 0.5)
                    report.Fail(where, "clipped content", Label(control) + " is cut by " + Num(worst) + " (" + Num(rect.Left) + ".." + Num(rect.Right) + " x " + Num(rect.Top) + ".." + Num(rect.Bottom) + ")" + detail);
            }

            report.Measure(where, "controls checked for clipping", count, 1, "controls");

            // A text that wraps keeps the height that it needs, and a text on one line is not higher than its element
            foreach (var text in window.GetVisualDescendants().OfType<TextBlock>().Where(x => realFont && x.IsEffectivelyVisible && !string.IsNullOrWhiteSpace(x.Text) && x.Bounds.Width > 0 && x.TextWrapping != TextWrapping.NoWrap))
            {
                // The measure adds the margin to the size, so the width and the height of the margin are taken in and out
                var margin = text.Margin;
                text.Measure(new Size(text.Bounds.Width + margin.Left + margin.Right + 1, double.PositiveInfinity));
                var needed = text.DesiredSize.Height - margin.Top - margin.Bottom;
                if (needed > text.Bounds.Height + 0.5)
                    report.Fail(where, "clipped text", Label(text) + " needs " + Num(needed) + " high and has " + Num(text.Bounds.Height));
            }

            window.UpdateLayout();
        }

        // ---- 3. No cut text (the check of the languages, with the dialogs added) ----

        internal static void CheckCutText(Window window, string where, ScaleReport report)
        {
            foreach (var failure in CutTexts(window, where)) report.Fail(where, "cut text", failure);
        }

        // ---- 4. The focus outline of the first tab stop of each region ----

        /// <summary>The focus outline of a control: the adorner that the adorner layer holds for it, or null.</summary>
        private static Visual? FocusAdornerOf(Control control)
        {
            var layer = AdornerLayer.GetAdornerLayer(control);
            // The adorned element is the control, or a part of its template (the area of a switch)
            return layer?.Children.FirstOrDefault(x => AdornerLayer.GetAdornedElement(x) is { } adorned && (ReferenceEquals(adorned, control) || control.IsVisualAncestorOf(adorned)));
        }

        /// <summary>
        ///     The rectangle of the focus outline in the window: the adorner has its place relative to the element that it
        ///     adorns (a margin of -3 around the track of a switch). Without an adorner it is the rectangle of the control.
        /// </summary>
        private static Rect FocusRingRect(Window window, Control control, Visual? adorner)
        {
            if (adorner is Control ring && AdornerLayer.GetAdornedElement(ring) is Control adorned)
            {
                var origin = RectIn(window, adorned);
                return new Rect(origin.X + ring.Bounds.X, origin.Y + ring.Bounds.Y, ring.Bounds.Width, ring.Bounds.Height);
            }

            return RectIn(window, control);
        }

        /// <summary>The first control of a region that the Tab key reaches.</summary>
        private static Control? FirstTabStop(Control region)
        {
            return region.GetVisualDescendants().OfType<Control>().FirstOrDefault(x =>
                x.Focusable && x.IsTabStop && x.IsEffectivelyEnabled && x.IsEffectivelyVisible && x.Bounds.Width > 0 && x.Bounds.Height > 0
                && !(x is ListBoxItem item && item.Classes.Contains("header")) && x.TemplatedParent == null);
        }

        /// <summary>The regions of a window that has no dialog open, with the name of the control that holds each one.</summary>
        private static readonly string[] MainRegions = { "TitleBar", "CommandBarRegion", "FilterPane", "ViewBar", "ProgramList", "DetailsPane" };

        // Lowest counts of measured items and highest counts of skipped items per screen, from the last full run of the matrix
        // (4 themes, 4 scales, 3 densities, 2 sizes). A text or a part that stops being measured makes the run fail.
        // The screen is the last word of the case name. The main window has 6 focus rings, a dialog 1, and the settings screen 5
        // (one region is under the open list of the theme box). The Easy mode window has 3 rings (title bar, command bar, list).
        private static readonly Dictionary<string, (int Texts, int Parts, int MaxPartsSkipped, int Rings)> Counts = new()
        {
            // The header of the optional column Last used (estimated) is hidden by default: it adds 2 parts that are not shown to each window.
            // The text size box adds 2 more to the settings, and one group more to the pane, so that the pane scrolled to its end shows fewer items at 1040 x 560.
            ["main"] = (81, 25, 10, 6),
            ["settings"] = (67, 20, 13, 5),
            ["confirm"] = (20, 8, 63, 1),
            ["progress"] = (15, 5, 57, 1),
            ["results"] = (16, 5, 57, 1),
            ["leftovers"] = (15, 9, 74, 1),
            ["about"] = (12, 0, 57, 1),
            ["easy"] = (60, 9, 61, 3),
            ["easy-confirm"] = (13, 4, 18, 1),
            ["easy-leftovers"] = (13, 6, 18, 1)
        };

        private const int MaxTextsSkipped = 0;

        private static (int Texts, int Parts, int MaxPartsSkipped, int Rings) CountsOf(string where)
        {
            var screen = where.Substring(where.LastIndexOf(' ') + 1);
            return Counts.TryGetValue(screen, out var counts) ? counts : (0, 0, int.MaxValue, 1);
        }

        private static readonly string[] DialogRegions = { "FlowDialog", "ToolDialog", "DialogHost" };

        /// <summary>The first tab stop of each region: the control and the name of the region.</summary>
        private static List<(string Region, Control Control)> FirstTabStops(Window window, bool dialogOpen)
        {
            var found = new List<(string, Control)>();
            foreach (var name in dialogOpen ? DialogRegions : window is MainWindow ? MainRegions : HunterRegions)
            {
                var region = window.FindControl<Control>(name);
                if (region == null || !region.IsEffectivelyVisible) continue;
                var stop = FirstTabStop(region);
                if (stop != null) found.Add((name, stop));
            }

            return found;
        }

        /// <summary>
        ///     The focus outline shows for the keyboard and not for the pointer: after a focus with the Tab key the
        ///     control has the pseudo class focus-visible and an adorner, after a focus with the pointer it has neither.
        ///     Without a frame this is all that is checked. With a frame the outline is measured in the pixels: the
        ///     frame before and the frame after the focus differ by a line of 3:1 or more at each side of the control.
        /// </summary>
        internal static void CheckFocusSemantics(Window window, string where, ScaleReport report, bool dialogOpen, Func<FramePixels?>? capture)
        {
            var stops = FirstTabStops(window, dialogOpen);
            report.Measure(where, "regions with a first tab stop", stops.Count, 1, "regions");
            window.FocusManager?.ClearFocus();
            Settle(1);
            var baseline = capture?.Invoke();
            var ringsMeasured = 0;
            foreach (var (region, control) in stops)
            {
                var name = region + " > " + Label(control);
                control.Focus(NavigationMethod.Pointer);
                Settle(1);
                if (!control.IsFocused) report.Fail(where, "focus", name + " did not take the focus");
                if (control.Classes.Contains(":focus-visible")) report.Fail(where, "focus-visible", name + " shows the keyboard focus after a pointer focus");
                if (FocusAdornerOf(control) != null) report.Fail(where, "focus-visible", name + " has a focus outline after a pointer focus");

                window.FocusManager?.ClearFocus();
                control.Focus(NavigationMethod.Tab);
                Settle(1);
                if (!control.Classes.Contains(":focus-visible")) report.Fail(where, "focus-visible", name + " does not show the keyboard focus after the Tab key");
                var adorner = FocusAdornerOf(control);
                var isTextBox = control is TextBox or ComboBox;
                if (adorner == null && !isTextBox) report.Fail(where, "focus-visible", name + " has no focus outline after the Tab key");

                if (capture != null && baseline != null && !IsCoveredByPopup(window, control))
                {
                    var focused = capture();
                    if (focused != null && MeasureFocusOutline(window, control, where, report, name, FocusRingRect(window, control, adorner), baseline, focused, isTextBox)) ringsMeasured++;
                }

                window.FocusManager?.ClearFocus();
                Settle(1);
            }

            // Each region of the window has a ring that is measured. A ring with no side that can be measured is a failure,
            // and so is a window where fewer rings were measured than the count of its screen.
            if (capture != null && baseline != null) report.Measure(where, "focus rings measured", ringsMeasured, CountsOf(where).Rings, "rings");
        }

        /// <summary>
        ///     The contrast of the focus outline at each side of a control: the largest ratio between the pixel before and the
        ///     pixel after the focus along a line across the edge, from 4 inside to 4 outside. A text box shows the
        ///     bottom edge only, so its best side counts. Any other control shows a closed outline: its worst side counts.
        /// </summary>
        private static bool MeasureFocusOutline(Window window, Control control, string where, ScaleReport report, string name, Rect rect, FramePixels before, FramePixels after, bool isTextBox)
        {
            var sides = new List<double>();
            var scale = before.Scale;
            // An overlay scroll bar is drawn over the right edge of a list: the ring there has the thumb behind it. Those
            // points are left out and the measure is recorded under its own name. Only a bar of a scroll viewer that holds the
            // control counts: a bar of another scroll viewer, for example one of the main window behind an open dialog, is
            // not drawn over the ring, and leaving its points out removed the bottom edge of the search box of the startup manager.
            var bars = window.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ScrollBar>()
                .Where(x => x.IsEffectivelyVisible && x.Bounds.Width > 0 && x.Opacity > 0.01
                    && x.FindAncestorOfType<ScrollViewer>() is { } owner && owner.IsVisualAncestorOf(control))
                .Select(x => RectIn(window, x)).ToList();
            for (var side = 0; side < 4; side++)
            {
                var best = 1d;
                var sampled = 0;
                var covered = 0;
                for (var step = -4d; step <= 4d; step += 1d / scale)
                {
                    // Points along the middle half of the side, so that the corner radius does not matter
                    for (var along = 0.25; along <= 0.75; along += 0.25)
                    {
                        var (x, y) = side switch
                        {
                            0 => (rect.Left + rect.Width * along, rect.Top + step),
                            1 => (rect.Left + rect.Width * along, rect.Bottom + step),
                            2 => (rect.Left + step, rect.Top + rect.Height * along),
                            _ => (rect.Right + step, rect.Top + rect.Height * along)
                        };
                        if (bars.Any(bar => bar.Contains(new Point(x, y))))
                        {
                            covered++;
                            continue;
                        }

                        sampled++;
                        var a = before.AtDip(x, y);
                        var b = after.AtDip(x, y);
                        best = Math.Max(best, ContrastMath.Ratio(Opaque(a), Opaque(b)));
                    }
                }

                // A side that the scroll bar covers in part is left out: the ring there is on the thumb or the track
                if (sampled > 0 && covered == 0) sides.Add(best);
            }

            report.Measure(where, "focus ring sides measured", sides.Count, 1, name);
            if (sides.Count == 0) return false;
            var value = isTextBox ? sides.Max() : sides.Min();
            report.Measure(where, "focus outline contrast", value, 3, name + (isTextBox ? " (best side)" : " (worst side)") + (value < 3 ? " [sides top/bottom/left/right " + string.Join("/", sides.Select(x => x.ToString("0.0"))) + ", rect " + rect + "]" : ""));
            return true;
        }

        private static Color Opaque(Color color) => ContrastMath.Over(color, 1, Colors.White);

        // ---- 5. Contrast ----

        /// <summary>The opacity of a control: its own and that of each ancestor.</summary>
        private static double EffectiveOpacity(Visual visual)
        {
            var opacity = 1d;
            for (Visual? v = visual; v != null; v = v.GetVisualParent()) opacity *= v.Opacity;
            return opacity;
        }

        private static bool IsLargeText(TextBlock text)
        {
            return text.FontSize >= 24 || (text.FontSize >= 18.66 && text.FontWeight >= FontWeight.Bold);
        }

        /// <summary>
        ///     The contrast of each text on the pixels behind it. The text color is the resolved brush, taken over the
        ///     surface that the frame shows behind the text. A disabled text is exempt (WCAG 1.4.3) and is counted.
        ///     A glyph of an icon is a graphic: 3:1.
        /// </summary>
        internal static void CheckTextContrast(Window window, string where, ScaleReport report, FramePixels frame)
        {
            var low = new Dictionary<string, (double Value, double Limit, string Element)>();
            var counted = 0;
            var exempt = 0;
            var skipped = 0;
            foreach (var text in window.GetVisualDescendants().OfType<TextBlock>())
            {
                if (!text.IsEffectivelyVisible || string.IsNullOrWhiteSpace(text.Text) || text.Bounds.Width <= 0 || text.Bounds.Height <= 0) continue;
                if (text.GetVisualAncestors().Any(x => x is AdornerLayer)) continue;
                if (EffectiveOpacity(text) < 0.01 || !IsShown(window, text)) continue;
                if (!text.IsEffectivelyEnabled)
                {
                    exempt++;
                    continue;
                }

                if (text.Foreground is not ISolidColorBrush brush)
                {
                    skipped++;
                    continue;
                }

                var rect = RectIn(window, text).Intersect(new Rect(0, 0, window.Bounds.Width, window.Bounds.Height));
                if (rect.Width <= 0 || rect.Height <= 0) continue;
                var surface = Opaque(frame.Surface(rect));
                var color = ContrastMath.Over(brush.Color, brush.Opacity * EffectiveOpacity(text), surface);
                var ratio = ContrastMath.Ratio(color, surface);
                var isIcon = text.Classes.Contains("icon");
                var limit = isIcon || IsLargeText(text) ? 3d : 4.5d;
                var kind = isIcon ? "icon" : "text";
                counted++;
                if (!low.TryGetValue(kind, out var known) || ratio < known.Value)
                    low[kind] = (ratio, limit, Label(text) + " " + ContrastMath.Hex(color) + " on " + ContrastMath.Hex(surface));
                if (ratio < limit - 0.0001)
                    report.Fail(where, "text contrast", Label(text) + " " + ContrastMath.Hex(color) + " on " + ContrastMath.Hex(surface) + " is " + Num(ratio) + ", needs " + Num(limit));
            }

            foreach (var pair in low) report.Measure(where, pair.Key == "icon" ? "icon contrast (lowest)" : "text contrast (lowest)", pair.Value.Value, pair.Value.Limit, pair.Value.Element);
            // The lowest counts of the last full run (672 windows). A text that stops being measured makes the run fail.
            report.Measure(where, "texts measured", counted, CountsOf(where).Texts, "texts");
            report.Measure(where, "texts skipped, not a solid brush (fewer is better)", -skipped, -MaxTextsSkipped, "texts");
            report.Measure(where, "disabled texts exempt", exempt, 0, "texts");
        }

        /// <summary>The surface just outside a rectangle: the color that most of 12 points at 3 around its edge have.</summary>
        private static Color OuterSurface(FramePixels frame, Rect rect)
        {
            var colors = new List<uint>();
            foreach (var along in new[] { 0.25, 0.5, 0.75 })
            {
                colors.Add(Opaque(frame.AtDip(rect.Left + rect.Width * along, rect.Top - 3)).ToUInt32());
                colors.Add(Opaque(frame.AtDip(rect.Left + rect.Width * along, rect.Bottom + 3)).ToUInt32());
                colors.Add(Opaque(frame.AtDip(rect.Left - 3, rect.Top + rect.Height * along)).ToUInt32());
                colors.Add(Opaque(frame.AtDip(rect.Right + 3, rect.Top + rect.Height * along)).ToUInt32());
            }

            return Color.FromUInt32(colors.GroupBy(x => x).OrderByDescending(x => x.Count()).First().Key);
        }

        /// <summary>The ratio of the line along a side: the largest ratio of a pixel across the edge against the surface outside.</summary>
        private static double EdgeContrast(FramePixels frame, Rect rect, Color outside, bool bestSide)
        {
            var scale = frame.Scale;
            var sides = new List<double>();
            for (var side = 0; side < 4; side++)
            {
                var best = 1d;
                for (var step = -1d; step <= 2d; step += 1d / scale)
                    for (var along = 0.35; along <= 0.65; along += 0.15)
                    {
                        var (x, y) = side switch
                        {
                            0 => (rect.Left + rect.Width * along, rect.Top + step),
                            1 => (rect.Left + rect.Width * along, rect.Bottom - step),
                            2 => (rect.Left + step, rect.Top + rect.Height * along),
                            _ => (rect.Right - step, rect.Top + rect.Height * along)
                        };
                        best = Math.Max(best, ContrastMath.Ratio(Opaque(frame.AtDip(x, y)), outside));
                    }

                sides.Add(best);
            }

            return bestSide ? sides.Max() : sides.Min();
        }

        /// <summary>The ratio of the middle of a filled shape against the surface outside it.</summary>
        private static double FillContrast(FramePixels frame, Rect rect, Color outside)
        {
            return ContrastMath.Ratio(Opaque(frame.AtDip(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2)), outside);
        }

        /// <summary>The brush that draws the outline or the fill of a part of a control.</summary>
        private static (IBrush? Brush, double Opacity) BrushOf(Control part, bool fill)
        {
            IBrush? brush = part switch
            {
                Border b => fill ? b.Background : b.BorderBrush,
                Ellipse e => fill ? e.Fill : e.Stroke,
                ContentPresenter p => fill ? p.Background : p.BorderBrush,
                _ => null
            };
            return (brush, EffectiveOpacity(part));
        }

        /// <summary>
        ///     The outline of each input and the fill of each pill: the part that shows what the control is has 3:1
        ///     (WCAG 1.4.11) against the surface around it. The surface is read from the pixels of the frame. The color
        ///     of the part is the resolved brush over that surface, because a line of one pixel on a round shape is
        ///     blurred by the drawing. A gradient (the stock outline of a combo box) is read from the pixels.
        ///     A kind that is "recorded" is measured and kept in the numbers, and is not a failure: see DESIGN.md, section 9.
        /// </summary>
        internal static void CheckComponentContrast(Window window, string where, ScaleReport report, FramePixels frame)
        {
            var lowest = new Dictionary<string, (double Value, string Element, bool Required)>();
            var partsMeasured = 0;
            var partsSkipped = 0;

            void Take(string kind, Control part, Control owner, bool fill, bool bestSide = false, bool required = true, bool either = false)
            {
                if (part.Bounds.Width <= 2 || part.Bounds.Height <= 2 || !part.IsEffectivelyVisible || !owner.IsEffectivelyEnabled || EffectiveOpacity(part) < 0.01 || !IsShown(window, part))
                {
                    partsSkipped++;
                    return;
                }

                partsMeasured++;
                var rect = RectIn(window, part);
                var outside = OuterSurface(frame, rect);
                var (brush, opacity) = BrushOf(part, fill);
                double Of(IBrush? drawn, bool asFill) => drawn is ISolidColorBrush solid
                    ? ContrastMath.Ratio(ContrastMath.Over(solid.Color, solid.Opacity * opacity, outside), outside)
                    : asFill ? FillContrast(frame, rect, outside) : EdgeContrast(frame, rect, outside, bestSide);
                var ratio = Of(brush, fill);
                // A checked box is a box by its fill or by its outline: the better of the two counts (in a contrast theme the fill
                // of the box is the fill of its row, and the outline has the text color)
                if (either) ratio = Math.Max(ratio, Of(BrushOf(part, !fill).Brush, !fill));
                if (!lowest.TryGetValue(kind, out var known) || ratio < known.Value) lowest[kind] = (ratio, Label(owner) + " on " + ContrastMath.Hex(outside), required);
            }

            // The pills of rows that the viewport cuts. They are measured only when no other pill of the window is measured.
            var cutPills = new List<Border>();
            foreach (var control in window.GetVisualDescendants().OfType<Control>())
            {
                if (!control.IsEffectivelyVisible || control.Bounds.Width <= 0) continue;
                if (control.GetVisualAncestors().Any(x => x is AdornerLayer)) continue;
                switch (control)
                {
                    case ToggleSwitch toggle when toggle.TemplatedParent == null:
                    {
                        var on = toggle.IsChecked == true;
                        var part = toggle.GetVisualDescendants().OfType<Border>().FirstOrDefault(x => x.Name == (on ? "SwitchKnobBounds" : "OuterBorder"));
                        if (part != null) Take(on ? "switch track, on" : "switch outline, off", part, toggle, on);
                        break;
                    }
                    case CheckBox box when box.TemplatedParent == null:
                    {
                        var part = box.GetVisualDescendants().OfType<Border>().FirstOrDefault(x => x.Name == "NormalRectangle");
                        if (part != null) Take(box.IsChecked == false ? "check box outline" : "check box fill or outline", part, box, box.IsChecked != false, either: box.IsChecked != false);
                        break;
                    }
                    case RadioButton radio when radio.TemplatedParent == null:
                    {
                        var part = radio.GetVisualDescendants().OfType<Ellipse>().FirstOrDefault(x => x.Name == (radio.IsChecked == true ? "CheckOuterEllipse" : "OuterEllipse"));
                        if (part != null) Take(radio.IsChecked == true ? "radio fill" : "radio outline", part, radio, radio.IsChecked == true);
                        break;
                    }
                    case ToggleButton chip when chip.TemplatedParent == null && chip.Classes.Contains("chip"):
                    {
                        var part = chip.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault(x => x.Name == "PART_ContentPresenter");
                        if (part != null) Take(chip.IsChecked == true ? "chip fill, on" : "chip outline, off", part, chip, chip.IsChecked == true);
                        break;
                    }
                    case TextBox box when box.TemplatedParent == null:
                    {
                        var part = box.GetVisualDescendants().OfType<Border>().FirstOrDefault(x => x.Name == "PART_BorderElement");
                        if (part != null) Take("text box outline (best side)", part, box, false, bestSide: true);
                        break;
                    }
                    case ComboBox combo when combo.TemplatedParent == null:
                    {
                        var part = combo.GetVisualDescendants().OfType<Border>().FirstOrDefault(x => x.Name == "Background" || x.Name == "PART_BorderElement");
                        if (part != null) Take("combo box outline (best side)", part, combo, false, bestSide: true, required: false);
                        break;
                    }
                    case Border badge when badge.Classes.Contains("badge") && badge.TemplatedParent == null:
                        Take("badge outline", badge, badge, false, bestSide: true, required: false);
                        break;
                    case Border pill when pill.Classes.Contains("selectionIndicator") && pill.IsVisible:
                        // The pill of a row that the viewport cuts has the dialog on one more side where the viewport ends.
                        // The surface around it then is not the row, so its pixels say nothing about the row. Such a pill waits:
                        // it is measured below when it is the only pill of the window, so a window never loses all its pills.
                        if (pill.GetVisualAncestors().OfType<Border>().FirstOrDefault(x => x.Classes.Contains("row")) is { } row && !IsInsideScrollViewport(window, row))
                        {
                            cutPills.Add(pill);
                            break;
                        }
                        Take("selection pill", pill, pill, true);
                        break;
                }
            }
            if (!lowest.ContainsKey("selection pill"))
                foreach (var pill in cutPills) Take("selection pill", pill, pill, true);

            report.Measure(where, "parts measured", partsMeasured, CountsOf(where).Parts, "parts");
            report.Measure(where, "parts skipped, not shown or disabled (fewer is better)", -partsSkipped, -CountsOf(where).MaxPartsSkipped, "parts");
            foreach (var pair in lowest) report.Measure(where, "outline or pill contrast: " + pair.Key, pair.Value.Value, pair.Value.Required ? 3 : 0, pair.Value.Element);
        }
    }
}
