using System;
using Avalonia;
using Avalonia.Controls;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     Stacks two children: a lead at the top and the rest below it. The lead takes the height that it needs,
    ///     but it leaves <see cref="MinimumRest" /> to the rest. A lead that scrolls then stays inside the panel in
    ///     a small window. The rest takes the height that is left.
    /// </summary>
    public sealed class LeadPanel : Panel
    {
        public static readonly StyledProperty<double> MinimumRestProperty =
            AvaloniaProperty.Register<LeadPanel, double>(nameof(MinimumRest));

        public static readonly StyledProperty<double> SpacingProperty =
            AvaloniaProperty.Register<LeadPanel, double>(nameof(Spacing));

        static LeadPanel()
        {
            AffectsMeasure<LeadPanel>(MinimumRestProperty, SpacingProperty);
        }

        /// <summary>The height that the lead leaves to the rest.</summary>
        public double MinimumRest
        {
            get => GetValue(MinimumRestProperty);
            set => SetValue(MinimumRestProperty, value);
        }

        /// <summary>The gap between the lead and the rest. A lead with no height has no gap.</summary>
        public double Spacing
        {
            get => GetValue(SpacingProperty);
            set => SetValue(SpacingProperty, value);
        }

        /// <summary>The largest height of the lead in a panel of the given height.</summary>
        public static double LeadLimit(double availableHeight, double minimumRest, double spacing)
        {
            if (double.IsInfinity(availableHeight)) return double.PositiveInfinity;

            return Math.Max(0, availableHeight - Math.Max(0, minimumRest) - Math.Max(0, spacing));
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (Children.Count == 0) return default;

            var lead = Children[0];
            lead.Measure(new Size(availableSize.Width, LeadLimit(availableSize.Height, MinimumRest, Spacing)));
            var used = lead.DesiredSize.Height + GapAfter(lead.DesiredSize.Height);
            var width = lead.DesiredSize.Width;

            for (var i = 1; i < Children.Count; i++)
            {
                var restHeight = double.IsInfinity(availableSize.Height)
                    ? double.PositiveInfinity
                    : Math.Max(0, availableSize.Height - used);
                Children[i].Measure(new Size(availableSize.Width, restHeight));
                width = Math.Max(width, Children[i].DesiredSize.Width);
            }

            var restDesired = Children.Count > 1 ? Children[1].DesiredSize.Height : 0;
            var height = double.IsInfinity(availableSize.Height) ? used + restDesired : availableSize.Height;
            return new Size(width, height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (Children.Count == 0) return finalSize;

            var lead = Children[0];
            var leadHeight = Math.Min(lead.DesiredSize.Height, LeadLimit(finalSize.Height, MinimumRest, Spacing));
            lead.Arrange(new Rect(0, 0, finalSize.Width, leadHeight));

            var top = leadHeight + GapAfter(leadHeight);
            for (var i = 1; i < Children.Count; i++)
                Children[i].Arrange(new Rect(0, top, finalSize.Width, Math.Max(0, finalSize.Height - top)));
            return finalSize;
        }

        private double GapAfter(double leadHeight)
        {
            return leadHeight > 0 && Children.Count > 1 ? Math.Max(0, Spacing) : 0;
        }
    }
}
