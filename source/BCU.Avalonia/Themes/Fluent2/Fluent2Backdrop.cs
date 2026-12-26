// file: Themes/Fluent2/Fluent2Backdrop.cs
using Avalonia.Controls;

namespace Fluent2;

/// <summary>Gives a window the Mica material when Windows supplies it, and the solid background when it does not.</summary>
public static class Fluent2Backdrop
{
    /// <summary>
    ///     Asks for Mica and sets the class <c>mica</c> on the window while Windows supplies it.
    ///     The style <c>Window.mica</c> makes the window background transparent. Without the class the window has the solid background.
    /// </summary>
    public static void Apply(Window window)
    {
        window.TransparencyLevelHint = new[] { WindowTransparencyLevel.Mica, WindowTransparencyLevel.None };

        void Update() => window.Classes.Set(
            "mica",
            window.ActualTransparencyLevel == WindowTransparencyLevel.Mica
            && !Fluent2HighContrast.IsContrastVariant(window.ActualThemeVariant));

        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == TopLevel.ActualTransparencyLevelProperty) Update();
        };
        window.ActualThemeVariantChanged += (_, _) => Update();
        Update();
    }
}
