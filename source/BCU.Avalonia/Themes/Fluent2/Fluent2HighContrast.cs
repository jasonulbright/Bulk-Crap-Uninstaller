// file: Themes/Fluent2/Fluent2HighContrast.cs
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;

namespace Fluent2;

/// <summary>The eight colors of a Windows contrast theme.</summary>
public sealed record SystemPalette(
    Color Window, Color WindowText, Color ButtonFace, Color ButtonText,
    Color Highlight, Color HighlightText, Color Hotlight, Color GrayText);

/// <summary>
///     The high contrast variant of the theme. The Fluent theme of Avalonia has a light and a dark variant only,
///     so this class adds a third variant and fills it with the colors of the Windows contrast theme.
/// </summary>
public static class Fluent2HighContrast
{
    /// <summary>The key of the variant of a dark contrast theme.</summary>
    public const string DarkKey = "HighContrastDark";

    /// <summary>The key of the variant of a light contrast theme.</summary>
    public const string LightKey = "HighContrastLight";

    /// <summary>
    ///     The variant of the contrast theme. It takes each value that it does not set from dark or from light.
    ///     A dark and a light contrast theme have different keys: a variant object with the key of the variant that
    ///     is on would keep its base variant, and a change from a dark to a light contrast theme would not reach the controls.
    /// </summary>
    public static ThemeVariant Variant { get; private set; } = new(DarkKey, ThemeVariant.Dark);

    /// <summary>True when the variant is the variant of a contrast theme, dark or light.</summary>
    public static bool IsContrastVariant(ThemeVariant? variant)
    {
        return variant != null && (Equals(variant.Key, DarkKey) || Equals(variant.Key, LightKey));
    }

    // The brushes of Palette.axaml, by the system color that each takes.
    private static readonly Dictionary<string, string[]> Map = new()
    {
            ["ButtonFace"] = new[] { "ControlFillColorDefault", "ControlFillColorDisabled", "ControlFillColorInputActive", "ControlAltFillColorSecondary", "ControlAltFillColorDisabled", "ControlSolidFillColorDefault", "ControlFillColorInputHover" },
            ["ButtonText"] = new[] { "ControlTextFillColorPrimary", "ControlGlyphFillColorDefault", "ControlStrongFillColorDefault", "ControlStrokeColorDefault", "ControlStrokeColorSecondary", "ControlStrongStrokeColorDefault", "ControlTrackFillColorDefault" },
            ["GrayText"] = new[] { "TextFillColorDisabled", "ControlStrongFillColorDisabled", "AccentFillColorDisabled", "ControlStrongStrokeColorDisabled" },
            ["Highlight"] = new[] { "ControlFillColorSecondary", "ControlFillColorTertiary", "ControlAltFillColorTertiary", "ControlAltFillColorQuarternary", "SubtleFillColorSecondary", "SubtleFillColorTertiary", "AccentFillColorDefault", "AccentFillColorSecondary", "AccentFillColorTertiary" },
            ["HighlightText"] = new[] { "ControlTextFillColorActive", "ControlTextFillColorPressed", "ControlStrongStrokeColorOnHighlight", "ControlGlyphFillColorActive", "TextOnAccentFillColorPrimary", "TextOnAccentFillColorSecondary", "AccentStrokeColorOnSelection" },
            ["Hotlight"] = new[] { "AccentTextFillColorPrimary" },
            ["Transparent"] = new[] { "ControlFillColorTransparent", "SubtleFillColorTransparent", "SubtleFillColorDisabled" },
            ["Window"] = new[] { "TextOnAccentFillColorDisabled", "FocusStrokeColorInner", "SolidBackgroundFillColorBase", "SolidBackgroundFillColorSecondary", "SolidBackgroundFillColorTertiary", "SolidBackgroundFillColorQuarternary", "LayerFillColorDefault", "LayerFillColorAlt", "CardBackgroundFillColorDefault", "CardBackgroundFillColorSecondary", "FlyoutSolidBackgroundFillColor", "SmokeFillColorDefault", "SystemFillColorAttentionBackground", "SystemFillColorSuccessBackground", "SystemFillColorCautionBackground", "SystemFillColorCriticalBackground", "SystemFillColorNeutralBackground" },
            ["WindowText"] = new[] { "TextFillColorPrimary", "TextFillColorSecondary", "TextFillColorTertiary", "CardStrokeColorDefault", "DividerStrokeColorDefault", "SurfaceStrokeColorFlyout", "FocusStrokeColorOuter", "SystemFillColorAttention", "SystemFillColorSuccess", "SystemFillColorCaution", "SystemFillColorCritical", "SystemFillColorNeutral" },
    };

    /// <summary>Reads the colors of the contrast theme from Windows.</summary>
    public static SystemPalette ReadSystemPalette()
    {
        static Color Get(int index)
        {
            var bgr = GetSysColor(index);
            return Color.FromRgb((byte)(bgr & 0xFF), (byte)((bgr >> 8) & 0xFF), (byte)((bgr >> 16) & 0xFF));
        }

        // COLOR_WINDOW 5, COLOR_WINDOWTEXT 8, COLOR_BTNFACE 15, COLOR_BTNTEXT 18,
        // COLOR_HIGHLIGHT 13, COLOR_HIGHLIGHTTEXT 14, COLOR_HOTLIGHT 26, COLOR_GRAYTEXT 17
        return new SystemPalette(Get(5), Get(8), Get(15), Get(18), Get(13), Get(14), Get(26), Get(17));
    }

    /// <summary>Makes the brushes of the contrast theme and gives them to the application as a theme dictionary.</summary>
    public static void Apply(Application app, SystemPalette palette)
    {
        var colors = new Dictionary<string, Color>
        {
            ["Window"] = palette.Window, ["WindowText"] = palette.WindowText,
            ["ButtonFace"] = palette.ButtonFace, ["ButtonText"] = palette.ButtonText,
            ["Highlight"] = palette.Highlight, ["HighlightText"] = palette.HighlightText,
            ["Hotlight"] = palette.Hotlight, ["GrayText"] = palette.GrayText,
            ["Transparent"] = Colors.Transparent,
        };

        var dictionary = new ResourceDictionary();
        foreach (var (systemColor, keys) in Map)
            foreach (var key in keys)
                dictionary[key + "Brush"] = new SolidColorBrush(colors[systemColor]).ToImmutable();

        // An outline of a control has one color on all sides in a contrast theme.
        dictionary["ControlElevationBorderBrush"] = new SolidColorBrush(palette.ButtonText).ToImmutable();
        dictionary["AccentControlElevationBorderBrush"] = new SolidColorBrush(palette.Highlight).ToImmutable();
        dictionary["TextControlElevationBorderBrush"] = new SolidColorBrush(palette.ButtonText).ToImmutable();
        dictionary["TextControlElevationBorderFocusedBrush"] = new SolidColorBrush(palette.Highlight).ToImmutable();

        // A light contrast theme takes the other values from the light variant, a dark one from the dark variant.
        var isDark = Luminance(palette.Window) < 0.5;
        var variant = new ThemeVariant(isDark ? DarkKey : LightKey, isDark ? ThemeVariant.Dark : ThemeVariant.Light);
        app.Resources.ThemeDictionaries.Remove(Variant);
        Variant = variant;
        app.Resources.ThemeDictionaries[variant] = dictionary;
    }

    /// <summary>
    ///     Makes the brushes of the palette and sets the contrast variant, also while a contrast theme is on already.
    ///     A palette of the same darkness reuses the variant, so the variant goes through the other base variant
    ///     first and the controls read the new brushes.
    /// </summary>
    public static void Activate(Application app, SystemPalette palette)
    {
        var before = app.RequestedThemeVariant;
        Apply(app, palette);
        if (before != null && Equals(before.Key, Variant.Key))
            app.RequestedThemeVariant = Equals(Variant.InheritVariant, ThemeVariant.Dark) ? ThemeVariant.Light : ThemeVariant.Dark;
        app.RequestedThemeVariant = Variant;
    }

    /// <summary>
    ///     Follows the contrast setting of Windows: sets the contrast variant while a contrast theme is on,
    ///     and gives the variant back to <paramref name="normalVariant"/> when it goes off.
    /// </summary>
    public static void Follow(Application app, Func<ThemeVariant> normalVariant)
    {
        var settings = app.PlatformSettings;
        if (settings is null) return;

        void Update(PlatformColorValues values)
        {
            if (values.ContrastPreference == ColorContrastPreference.High)
            {
                Activate(app, ReadSystemPalette());
            }
            else
            {
                app.RequestedThemeVariant = normalVariant();
            }
        }

        settings.ColorValuesChanged += (_, values) => Update(values);
        Update(settings.GetColorValues());
    }

    private static double Luminance(Color c)
    {
        static double Channel(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    [DllImport("user32.dll")]
    private static extern uint GetSysColor(int index);
}
