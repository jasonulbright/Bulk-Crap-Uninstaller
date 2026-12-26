using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>Converts the number of a letter tile to its brush in the token file.</summary>
    public sealed class TileBrushConverter : IValueConverter
    {
        /// <summary>Number of tile brushes in the token file: BcuTile0Brush to BcuTile7Brush.</summary>
        public const int TileCount = 8;

        public static TileBrushConverter Instance { get; } = new TileBrushConverter();

        public static string ResourceKey(int index)
        {
            // A number outside the range still gives a tile of the token file
            var wrapped = ((index % TileCount) + TileCount) % TileCount;
            return "BcuTile" + wrapped.ToString(CultureInfo.InvariantCulture) + "Brush";
        }

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not int index || Application.Current == null) return null;

            return Application.Current.TryGetResource(ResourceKey(index), Application.Current.ActualThemeVariant, out var brush)
                ? brush as IBrush
                : null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
