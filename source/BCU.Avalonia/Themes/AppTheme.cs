using Avalonia;
using Avalonia.Styling;
using Fluent2;

namespace BCU.AvaloniaUI.Themes
{
    /// <summary>
    ///     The theme of the application: light, dark or the theme of the system, and the contrast theme of Windows.
    ///     A contrast theme comes before the choice of the user while Windows has one on.
    /// </summary>
    public static class AppTheme
    {
        private static ThemeVariant _chosen = ThemeVariant.Default;

        /// <summary>Follows the contrast setting of Windows. Call it one time, after the XAML of the application is loaded.</summary>
        public static void Start(Application app)
        {
            Fluent2HighContrast.Follow(app, () => _chosen);
        }

        /// <summary>True while the application shows the contrast theme.</summary>
        public static bool IsContrast(Application app)
        {
            return Equals(app.RequestedThemeVariant?.Key, Fluent2HighContrast.Variant.Key);
        }

        /// <summary>
        ///     Sets the theme that the user chose. While a contrast theme is on, the choice is kept and applies when
        ///     the contrast theme goes off.
        /// </summary>
        public static void Choose(Application app, ThemeVariant variant)
        {
            _chosen = variant;
            if (!IsContrast(app)) app.RequestedThemeVariant = variant;
        }
    }
}
