using System;
using Avalonia;
using Avalonia.Controls;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     Gives its child a part of its own width: <see cref="Fraction" /> of it, from 0 to 1. The size map uses
    ///     it for the length of a bar, so that the bars follow the width of the window.
    /// </summary>
    public class FractionPanel : Decorator
    {
        public static readonly StyledProperty<double> FractionProperty =
            AvaloniaProperty.Register<FractionPanel, double>(nameof(Fraction));

        /// <summary>The smallest width of the child, so that the bar of a small application is still a visible shape.</summary>
        public static readonly StyledProperty<double> MinimumChildWidthProperty =
            AvaloniaProperty.Register<FractionPanel, double>(nameof(MinimumChildWidth));

        static FractionPanel()
        {
            AffectsArrange<FractionPanel>(FractionProperty, MinimumChildWidthProperty);
        }

        public double Fraction
        {
            get => GetValue(FractionProperty);
            set => SetValue(FractionProperty, value);
        }

        public double MinimumChildWidth
        {
            get => GetValue(MinimumChildWidthProperty);
            set => SetValue(MinimumChildWidthProperty, value);
        }

        /// <summary>The width of the child for a width of the panel.</summary>
        public static double ChildWidth(double panelWidth, double fraction, double minimum)
        {
            if (double.IsNaN(panelWidth) || double.IsInfinity(panelWidth) || panelWidth <= 0) return 0;
            if (double.IsNaN(fraction)) fraction = 0;

            var width = panelWidth * Math.Clamp(fraction, 0, 1);
            return Math.Min(panelWidth, Math.Max(width, Math.Max(0, minimum)));
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var child = Child;
            if (child == null) return default;

            child.Measure(availableSize);
            // The panel takes the width that its parent gives it. Only the height comes from the child.
            return new Size(0, child.DesiredSize.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Child?.Arrange(new Rect(0, 0, ChildWidth(finalSize.Width, Fraction, MinimumChildWidth), finalSize.Height));
            return finalSize;
        }
    }
}
