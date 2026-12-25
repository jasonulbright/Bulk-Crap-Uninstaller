using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>Converts a color text such as #RRGGBB to a brush.</summary>
    public sealed class HexBrushConverter : IValueConverter
    {
        public static HexBrushConverter Instance { get; } = new HexBrushConverter();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is string text && Color.TryParse(text, out var color) ? new SolidColorBrush(color) : null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
