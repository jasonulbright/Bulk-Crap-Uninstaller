using System;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     The scroll bars of the window for a screen reader (O3). A scroll bar has the name of its region and its
    ///     direction, for example "Programs vertical scroll bar". The buttons of a scroll bar (line up, line down,
    ///     page up, page down) are parts for the pointer. A screen reader user scrolls with the keys, so the buttons
    ///     are left out of the accessible tree.
    /// </summary>
    public sealed class ScrollBarAutomation
    {
        private static bool _registered;

        /// <summary>
        ///     The name of the region that a scroll viewer scrolls, for the names of its scroll bars. Without it the
        ///     name of the nearest region above the scroll viewer is used. It names no element of the tree itself.
        /// </summary>
        public static readonly AttachedProperty<string?> RegionNameProperty =
            AvaloniaProperty.RegisterAttached<ScrollBarAutomation, Control, string?>("RegionName");

        public static string? GetRegionName(Control control) => control.GetValue(RegionNameProperty);

        public static void SetRegionName(Control control, string? value) => control.SetValue(RegionNameProperty, value);

        private ScrollBarAutomation()
        {
        }

        /// <summary>Registers the handler for each scroll bar of the application. Calling it again does nothing.</summary>
        public static void Register()
        {
            if (_registered) return;

            _registered = true;
            Control.LoadedEvent.AddClassHandler<ScrollBar>((bar, _) => Apply(bar));
        }

        /// <summary>The name of a scroll bar: the region that it scrolls, then its direction.</summary>
        internal static string NameOf(ScrollBar bar)
        {
            var region = RegionName(bar);
            var format = bar.Orientation == Orientation.Vertical ? Strings.ScrollBar_Vertical : Strings.ScrollBar_Horizontal;
            return string.Format(CultureInfo.CurrentCulture, format, region);
        }

        private static string RegionName(ScrollBar bar)
        {
            // The scroll viewer, or the list box that owns it, has a name, or the nearest region above it has one
            Visual? current = bar;
            while (current != null)
            {
                if (current is Control control && !ReferenceEquals(control, bar) && control is not ScrollBar)
                {
                    var name = GetRegionName(control);
                    if (string.IsNullOrWhiteSpace(name)) name = AutomationProperties.GetName(control);
                    if (!string.IsNullOrWhiteSpace(name)) return name;
                }
                current = current.GetVisualParent();
            }
            return string.Empty;
        }

        /// <summary>Names the scroll bars again, for example when the title of a dialog changed.</summary>
        public static void Refresh(Visual root)
        {
            foreach (var bar in root.GetVisualDescendants().OfType<ScrollBar>()) Apply(bar);
        }

        private static void Apply(ScrollBar bar)
        {
            var name = NameOf(bar);
            AutomationProperties.SetName(bar, string.IsNullOrWhiteSpace(name) ? null : name);
            foreach (var button in bar.GetVisualDescendants().OfType<RepeatButton>())
                AutomationProperties.SetAccessibilityView(button, AccessibilityView.Raw);
        }
    }
}
