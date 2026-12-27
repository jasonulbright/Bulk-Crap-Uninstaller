# Build recipe: the theme files

This page gives each file of the theme and tells you how to add the theme to an Avalonia 11.3 application.
Each block that starts with a `file:` comment is a complete file. Copy it without changes.

## 1. Folder layout

```text
<App>/
  App.axaml
  App.axaml.cs
  Themes/
    Fluent2/
      Palette.axaml              colors: one theme dictionary for light and one for dark
      Metrics.axaml              sizes, radius, type, spacing, shadow: the same in each theme
      Fluent2.axaml              the list of the control style files, in their order
      Motion.axaml               transitions; added only when Windows shows animations
      Fluent2HighContrast.cs     the high contrast theme dictionary, made from the Windows colors
      Fluent2Motion.cs           adds Motion.axaml
      Fluent2Backdrop.cs         Mica with a solid fallback
      Controls/
        Base.axaml               window, focus outline, type ramp
        Button.axaml  ToggleButton.axaml  ToggleSwitch.axaml  CheckBox.axaml  RadioButton.axaml
        TextBox.axaml  ComboBox.axaml  Slider.axaml  ListBox.axaml  Menu.axaml  ToolTip.axaml
        ProgressBar.axaml  ScrollBar.axaml  Expander.axaml  Surfaces.axaml
```

The files in `Controls/` are in the control cards ([controls/](controls/index.md)). The other files are on this page.

Where each kind of value goes:

| Value | File | Reason |
|---|---|---|
| A color | `Palette.axaml`, in the `Light` and in the `Dark` dictionary, and in the map of `Fluent2HighContrast.cs` | A color has one value per theme. |
| A size, a radius, a font, a duration | `Metrics.axaml` | These do not change with the theme. |
| A setter of a control | `Controls/<Control>.axaml` | One file per control. The setter uses a key, not a value. |
| A transition | `Motion.axaml` | So that one switch turns all motion off. |

Do not put a color in `Metrics.axaml` or in a control file. Do not put a theme dictionary in a control file.

## 2. Packages

```xml
<!-- snippet: csproj -->
<ItemGroup>
  <PackageReference Include="Avalonia" Version="11.3.24" />
  <PackageReference Include="Avalonia.Desktop" Version="11.3.24" />
  <PackageReference Include="Avalonia.Themes.Fluent" Version="11.3.24" />
</ItemGroup>
```

The theme needs no other package. `.axaml` files under the project folder are Avalonia resources by default (`EnableDefaultAvaloniaItems`).

## 3. App.axaml

The sequence is important:
1. `Application.Resources` holds `Palette.axaml` and `Metrics.axaml`. Resources of the application come before the resources of `FluentTheme`, so `ControlCornerRadius` and the other keys of the Fluent theme get the values of this skill.
2. `Application.Styles` holds `FluentTheme` first and `Fluent2.axaml` second. A later style wins.

The assembly name of the application is in three places. Set each one:
1. `Fluent2.axaml`: each `avares://App/` (16 lines). This is the only change that you make to a file of the theme.
2. `App.axaml`: the two `ResourceInclude` lines and the `StyleInclude` line.
3. `App.axaml.cs`: the second argument of `Fluent2Motion.Apply`. The example takes it from the assembly, so that it cannot be wrong.

A wrong name in place 1 or 2 stops the application at start with a resource-not-found error. A wrong name in place 3 gives no error: the application has no motion.

```xml
<!-- snippet: App.axaml -->
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="App.App"
             RequestedThemeVariant="Default">
  <Application.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <ResourceInclude Source="avares://App/Themes/Fluent2/Palette.axaml" />
        <ResourceInclude Source="avares://App/Themes/Fluent2/Metrics.axaml" />
      </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
  </Application.Resources>
  <Application.Styles>
    <FluentTheme />
    <StyleInclude Source="avares://App/Themes/Fluent2/Fluent2.axaml" />
  </Application.Styles>
</Application>
```

Do not set `FluentTheme.Palettes` (`ColorPaletteResources`). The styles of this skill do not read the palette of the Fluent theme. A control that has no card still reads it; see [controls/other-controls.md](controls/other-controls.md).

```csharp
// snippet: App.axaml.cs
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Fluent2;

namespace App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // Follows the contrast setting of Windows. The second argument gives the variant for the time when contrast is off:
        // ThemeVariant.Default follows the light or dark setting of Windows.
        Fluent2HighContrast.Follow(this, () => ThemeVariant.Default);
        Fluent2Motion.Apply(this, typeof(App).Assembly.GetName().Name!);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }

    // Keep the Main method and the AppBuilder code that the application has.
}
```

In the constructor of each window that has Mica, after `InitializeComponent()`:

```csharp
// snippet: window constructor
Fluent2Backdrop.Apply(this);
```

## 4. Palette.axaml

One `ResourceDictionary` with two theme dictionaries. Each has the same keys. The key of a brush is the token name plus `Brush`.
The values are the Windows 11 values of WinUI 3 (`Common_themeresources_any.xaml`), with these changes: the accent tokens follow the system accent, as Windows 11 does, and the keys in the table below are added. The `SystemAccentColor*` resources come from the Avalonia `FluentTheme`, which reads the accent color of Windows.

| Added key | Light and dark | High contrast | Why it exists |
|---|---|---|---|
| `ControlTextFillColorPrimary` | `TextFillColorPrimary` | `ButtonText` | Text on a control at rest |
| `ControlTextFillColorActive` | `TextFillColorPrimary` | `HighlightText` | Text on a control that has the pointer over it or is selected. The fill is `Highlight` in a contrast theme. |
| `ControlTextFillColorPressed` | `TextFillColorSecondary` | `HighlightText` | Text on a pressed control |
| `ControlGlyphFillColorDefault`, `ControlGlyphFillColorActive` | `TextFillColorSecondary` | `ButtonText`, `HighlightText` | A chevron and a knob |
| `ControlFillColorInputHover` | `ControlFillColorSecondary` | `ButtonFace` | A text input with the pointer over it keeps its text color, so its fill must not be `Highlight` |
| `ControlTrackFillColorDefault` | `ControlAltFillColorQuarternary` | `ButtonText` | The track of a progress bar |
| `FlyoutSolidBackgroundFillColor` | `#F9F9F9`, `#2C2C2C` | `Window` | The solid fill that replaces acrylic |

The outline brushes `ControlElevationBorderBrush`, `AccentControlElevationBorderBrush`, `TextControlElevationBorderBrush` and `TextControlElevationBorderFocusedBrush` are gradients. In light, the last 3 px (text input: 2 px) of the height have the stronger color, so the bottom edge is stronger. In dark, the standard button has the lighter edge at the top, as WinUI 3 has. The brush has absolute points (and a flip for the bottom edge), so the strong part is at the edge for each control height.

```xml
<!-- file: Themes/Fluent2/Palette.axaml -->
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <ResourceDictionary.ThemeDictionaries>
    <ResourceDictionary x:Key="Light">
      <SolidColorBrush x:Key="TextFillColorPrimaryBrush" Color="#E4000000" />
      <SolidColorBrush x:Key="TextFillColorSecondaryBrush" Color="#9E000000" />
      <SolidColorBrush x:Key="TextFillColorTertiaryBrush" Color="#72000000" />
      <SolidColorBrush x:Key="TextFillColorDisabledBrush" Color="#5C000000" />
      <SolidColorBrush x:Key="ControlTextFillColorPrimaryBrush" Color="#E4000000" />
      <SolidColorBrush x:Key="ControlTextFillColorActiveBrush" Color="#E4000000" />
      <SolidColorBrush x:Key="ControlTextFillColorPressedBrush" Color="#9E000000" />
      <SolidColorBrush x:Key="ControlGlyphFillColorDefaultBrush" Color="#9E000000" />
      <SolidColorBrush x:Key="ControlGlyphFillColorActiveBrush" Color="#9E000000" />
      <SolidColorBrush x:Key="AccentTextFillColorPrimaryBrush" Color="{DynamicResource SystemAccentColorDark2}" />
      <SolidColorBrush x:Key="TextOnAccentFillColorPrimaryBrush" Color="#FFFFFF" />
      <SolidColorBrush x:Key="TextOnAccentFillColorSecondaryBrush" Color="#B3FFFFFF" />
      <SolidColorBrush x:Key="TextOnAccentFillColorDisabledBrush" Color="#FFFFFF" />
      <SolidColorBrush x:Key="ControlFillColorDefaultBrush" Color="#B3FFFFFF" />
      <SolidColorBrush x:Key="ControlFillColorSecondaryBrush" Color="#80F9F9F9" />
      <SolidColorBrush x:Key="ControlFillColorTertiaryBrush" Color="#4DF9F9F9" />
      <SolidColorBrush x:Key="ControlFillColorDisabledBrush" Color="#4DF9F9F9" />
      <SolidColorBrush x:Key="ControlFillColorInputActiveBrush" Color="#FFFFFF" />
      <SolidColorBrush x:Key="ControlFillColorTransparentBrush" Color="#00FFFFFF" />
      <SolidColorBrush x:Key="ControlAltFillColorSecondaryBrush" Color="#06000000" />
      <SolidColorBrush x:Key="ControlAltFillColorTertiaryBrush" Color="#0F000000" />
      <SolidColorBrush x:Key="ControlAltFillColorQuarternaryBrush" Color="#18000000" />
      <SolidColorBrush x:Key="ControlAltFillColorDisabledBrush" Color="#00FFFFFF" />
      <SolidColorBrush x:Key="ControlStrongFillColorDefaultBrush" Color="#72000000" />
      <SolidColorBrush x:Key="ControlStrongFillColorDisabledBrush" Color="#51000000" />
      <SolidColorBrush x:Key="ControlSolidFillColorDefaultBrush" Color="#FFFFFF" />
      <SolidColorBrush x:Key="SubtleFillColorTransparentBrush" Color="#00FFFFFF" />
      <SolidColorBrush x:Key="SubtleFillColorSecondaryBrush" Color="#09000000" />
      <SolidColorBrush x:Key="SubtleFillColorTertiaryBrush" Color="#06000000" />
      <SolidColorBrush x:Key="SubtleFillColorDisabledBrush" Color="#00FFFFFF" />
      <SolidColorBrush x:Key="AccentFillColorDefaultBrush" Color="{DynamicResource SystemAccentColorDark1}" />
      <SolidColorBrush x:Key="AccentFillColorSecondaryBrush" Color="{DynamicResource SystemAccentColorDark1}" Opacity="0.9" />
      <SolidColorBrush x:Key="AccentFillColorTertiaryBrush" Color="{DynamicResource SystemAccentColorDark1}" Opacity="0.8" />
      <SolidColorBrush x:Key="AccentFillColorDisabledBrush" Color="#37000000" />
      <SolidColorBrush x:Key="AccentStrokeColorOnSelectionBrush" Color="{DynamicResource SystemAccentColorDark1}" />
      <SolidColorBrush x:Key="ControlStrokeColorDefaultBrush" Color="#0F000000" />
      <SolidColorBrush x:Key="ControlStrokeColorSecondaryBrush" Color="#29000000" />
      <SolidColorBrush x:Key="ControlStrongStrokeColorDefaultBrush" Color="#72000000" />
      <SolidColorBrush x:Key="ControlStrongStrokeColorOnHighlightBrush" Color="#72000000" />
      <SolidColorBrush x:Key="ControlStrongStrokeColorDisabledBrush" Color="#37000000" />
      <SolidColorBrush x:Key="CardStrokeColorDefaultBrush" Color="#0F000000" />
      <SolidColorBrush x:Key="DividerStrokeColorDefaultBrush" Color="#0F000000" />
      <SolidColorBrush x:Key="SurfaceStrokeColorFlyoutBrush" Color="#0F000000" />
      <SolidColorBrush x:Key="FocusStrokeColorOuterBrush" Color="#E4000000" />
      <SolidColorBrush x:Key="FocusStrokeColorInnerBrush" Color="#B3FFFFFF" />
      <SolidColorBrush x:Key="SolidBackgroundFillColorBaseBrush" Color="#F3F3F3" />
      <SolidColorBrush x:Key="SolidBackgroundFillColorSecondaryBrush" Color="#EEEEEE" />
      <SolidColorBrush x:Key="SolidBackgroundFillColorTertiaryBrush" Color="#F9F9F9" />
      <SolidColorBrush x:Key="SolidBackgroundFillColorQuarternaryBrush" Color="#FFFFFF" />
      <SolidColorBrush x:Key="LayerFillColorDefaultBrush" Color="#80FFFFFF" />
      <SolidColorBrush x:Key="LayerFillColorAltBrush" Color="#FFFFFF" />
      <SolidColorBrush x:Key="CardBackgroundFillColorDefaultBrush" Color="#B3FFFFFF" />
      <SolidColorBrush x:Key="CardBackgroundFillColorSecondaryBrush" Color="#80F6F6F6" />
      <SolidColorBrush x:Key="FlyoutSolidBackgroundFillColorBrush" Color="#F9F9F9" />
      <SolidColorBrush x:Key="SmokeFillColorDefaultBrush" Color="#4D000000" />
      <SolidColorBrush x:Key="SystemFillColorAttentionBrush" Color="{DynamicResource SystemAccentColor}" />
      <SolidColorBrush x:Key="SystemFillColorSuccessBrush" Color="#0F7B0F" />
      <SolidColorBrush x:Key="SystemFillColorCautionBrush" Color="#9D5D00" />
      <SolidColorBrush x:Key="SystemFillColorCriticalBrush" Color="#C42B1C" />
      <SolidColorBrush x:Key="SystemFillColorNeutralBrush" Color="#72000000" />
      <SolidColorBrush x:Key="SystemFillColorAttentionBackgroundBrush" Color="#80F6F6F6" />
      <SolidColorBrush x:Key="SystemFillColorSuccessBackgroundBrush" Color="#DFF6DD" />
      <SolidColorBrush x:Key="SystemFillColorCautionBackgroundBrush" Color="#FFF4CE" />
      <SolidColorBrush x:Key="SystemFillColorCriticalBackgroundBrush" Color="#FDE7E9" />
      <SolidColorBrush x:Key="SystemFillColorNeutralBackgroundBrush" Color="#06000000" />
      <SolidColorBrush x:Key="ControlTrackFillColorDefaultBrush" Color="#18000000" />
      <SolidColorBrush x:Key="ControlFillColorInputHoverBrush" Color="#80F9F9F9" />
      <!-- A 1 px control outline with a stronger bottom edge: the last 3 px (text control: 2 px) of the height. -->
      <LinearGradientBrush x:Key="ControlElevationBorderBrush" StartPoint="0,0" EndPoint="0,3" TransformOrigin="50%,50%">
        <LinearGradientBrush.Transform><ScaleTransform ScaleY="-1" /></LinearGradientBrush.Transform>
        <GradientStop Offset="0.33" Color="#29000000" />
        <GradientStop Offset="1" Color="#0F000000" />
      </LinearGradientBrush>
      <LinearGradientBrush x:Key="AccentControlElevationBorderBrush" StartPoint="0,0" EndPoint="0,3" TransformOrigin="50%,50%">
        <LinearGradientBrush.Transform><ScaleTransform ScaleY="-1" /></LinearGradientBrush.Transform>
        <GradientStop Offset="0.33" Color="#66000000" />
        <GradientStop Offset="1" Color="#14FFFFFF" />
      </LinearGradientBrush>
      <LinearGradientBrush x:Key="TextControlElevationBorderBrush" StartPoint="0,0" EndPoint="0,2" TransformOrigin="50%,50%">
        <LinearGradientBrush.Transform><ScaleTransform ScaleY="-1" /></LinearGradientBrush.Transform>
        <GradientStop Offset="0.5" Color="#72000000" />
        <GradientStop Offset="1" Color="#0F000000" />
      </LinearGradientBrush>
      <LinearGradientBrush x:Key="TextControlElevationBorderFocusedBrush" StartPoint="0,0" EndPoint="0,2" TransformOrigin="50%,50%">
        <LinearGradientBrush.Transform><ScaleTransform ScaleY="-1" /></LinearGradientBrush.Transform>
        <GradientStop Offset="1" Color="{DynamicResource SystemAccentColorDark1}" />
        <GradientStop Offset="1" Color="#0F000000" />
      </LinearGradientBrush>
    </ResourceDictionary>
    <ResourceDictionary x:Key="Dark">
      <SolidColorBrush x:Key="TextFillColorPrimaryBrush" Color="#FFFFFFFF" />
      <SolidColorBrush x:Key="TextFillColorSecondaryBrush" Color="#C5FFFFFF" />
      <SolidColorBrush x:Key="TextFillColorTertiaryBrush" Color="#87FFFFFF" />
      <SolidColorBrush x:Key="TextFillColorDisabledBrush" Color="#5DFFFFFF" />
      <SolidColorBrush x:Key="ControlTextFillColorPrimaryBrush" Color="#FFFFFFFF" />
      <SolidColorBrush x:Key="ControlTextFillColorActiveBrush" Color="#FFFFFFFF" />
      <SolidColorBrush x:Key="ControlTextFillColorPressedBrush" Color="#C5FFFFFF" />
      <SolidColorBrush x:Key="ControlGlyphFillColorDefaultBrush" Color="#C5FFFFFF" />
      <SolidColorBrush x:Key="ControlGlyphFillColorActiveBrush" Color="#C5FFFFFF" />
      <SolidColorBrush x:Key="AccentTextFillColorPrimaryBrush" Color="{DynamicResource SystemAccentColorLight3}" />
      <SolidColorBrush x:Key="TextOnAccentFillColorPrimaryBrush" Color="#000000" />
      <SolidColorBrush x:Key="TextOnAccentFillColorSecondaryBrush" Color="#80000000" />
      <SolidColorBrush x:Key="TextOnAccentFillColorDisabledBrush" Color="#87FFFFFF" />
      <SolidColorBrush x:Key="ControlFillColorDefaultBrush" Color="#0FFFFFFF" />
      <SolidColorBrush x:Key="ControlFillColorSecondaryBrush" Color="#15FFFFFF" />
      <SolidColorBrush x:Key="ControlFillColorTertiaryBrush" Color="#08FFFFFF" />
      <SolidColorBrush x:Key="ControlFillColorDisabledBrush" Color="#0BFFFFFF" />
      <SolidColorBrush x:Key="ControlFillColorInputActiveBrush" Color="#B31E1E1E" />
      <SolidColorBrush x:Key="ControlFillColorTransparentBrush" Color="#00FFFFFF" />
      <SolidColorBrush x:Key="ControlAltFillColorSecondaryBrush" Color="#19000000" />
      <SolidColorBrush x:Key="ControlAltFillColorTertiaryBrush" Color="#0BFFFFFF" />
      <SolidColorBrush x:Key="ControlAltFillColorQuarternaryBrush" Color="#12FFFFFF" />
      <SolidColorBrush x:Key="ControlAltFillColorDisabledBrush" Color="#00FFFFFF" />
      <SolidColorBrush x:Key="ControlStrongFillColorDefaultBrush" Color="#8BFFFFFF" />
      <SolidColorBrush x:Key="ControlStrongFillColorDisabledBrush" Color="#3FFFFFFF" />
      <SolidColorBrush x:Key="ControlSolidFillColorDefaultBrush" Color="#454545" />
      <SolidColorBrush x:Key="SubtleFillColorTransparentBrush" Color="#00FFFFFF" />
      <SolidColorBrush x:Key="SubtleFillColorSecondaryBrush" Color="#0FFFFFFF" />
      <SolidColorBrush x:Key="SubtleFillColorTertiaryBrush" Color="#0AFFFFFF" />
      <SolidColorBrush x:Key="SubtleFillColorDisabledBrush" Color="#00FFFFFF" />
      <SolidColorBrush x:Key="AccentFillColorDefaultBrush" Color="{DynamicResource SystemAccentColorLight2}" />
      <SolidColorBrush x:Key="AccentFillColorSecondaryBrush" Color="{DynamicResource SystemAccentColorLight2}" Opacity="0.9" />
      <SolidColorBrush x:Key="AccentFillColorTertiaryBrush" Color="{DynamicResource SystemAccentColorLight2}" Opacity="0.8" />
      <SolidColorBrush x:Key="AccentFillColorDisabledBrush" Color="#28FFFFFF" />
      <SolidColorBrush x:Key="AccentStrokeColorOnSelectionBrush" Color="{DynamicResource SystemAccentColorLight2}" />
      <SolidColorBrush x:Key="ControlStrokeColorDefaultBrush" Color="#12FFFFFF" />
      <SolidColorBrush x:Key="ControlStrokeColorSecondaryBrush" Color="#18FFFFFF" />
      <SolidColorBrush x:Key="ControlStrongStrokeColorDefaultBrush" Color="#8BFFFFFF" />
      <SolidColorBrush x:Key="ControlStrongStrokeColorOnHighlightBrush" Color="#8BFFFFFF" />
      <SolidColorBrush x:Key="ControlStrongStrokeColorDisabledBrush" Color="#28FFFFFF" />
      <SolidColorBrush x:Key="CardStrokeColorDefaultBrush" Color="#19000000" />
      <SolidColorBrush x:Key="DividerStrokeColorDefaultBrush" Color="#15FFFFFF" />
      <SolidColorBrush x:Key="SurfaceStrokeColorFlyoutBrush" Color="#33000000" />
      <SolidColorBrush x:Key="FocusStrokeColorOuterBrush" Color="#FFFFFF" />
      <SolidColorBrush x:Key="FocusStrokeColorInnerBrush" Color="#B3000000" />
      <SolidColorBrush x:Key="SolidBackgroundFillColorBaseBrush" Color="#202020" />
      <SolidColorBrush x:Key="SolidBackgroundFillColorSecondaryBrush" Color="#1C1C1C" />
      <SolidColorBrush x:Key="SolidBackgroundFillColorTertiaryBrush" Color="#282828" />
      <SolidColorBrush x:Key="SolidBackgroundFillColorQuarternaryBrush" Color="#2C2C2C" />
      <SolidColorBrush x:Key="LayerFillColorDefaultBrush" Color="#4C3A3A3A" />
      <SolidColorBrush x:Key="LayerFillColorAltBrush" Color="#0DFFFFFF" />
      <SolidColorBrush x:Key="CardBackgroundFillColorDefaultBrush" Color="#0DFFFFFF" />
      <SolidColorBrush x:Key="CardBackgroundFillColorSecondaryBrush" Color="#08FFFFFF" />
      <SolidColorBrush x:Key="FlyoutSolidBackgroundFillColorBrush" Color="#2C2C2C" />
      <SolidColorBrush x:Key="SmokeFillColorDefaultBrush" Color="#4D000000" />
      <SolidColorBrush x:Key="SystemFillColorAttentionBrush" Color="{DynamicResource SystemAccentColorLight2}" />
      <SolidColorBrush x:Key="SystemFillColorSuccessBrush" Color="#6CCB5F" />
      <SolidColorBrush x:Key="SystemFillColorCautionBrush" Color="#FCE100" />
      <SolidColorBrush x:Key="SystemFillColorCriticalBrush" Color="#FF99A4" />
      <SolidColorBrush x:Key="SystemFillColorNeutralBrush" Color="#8BFFFFFF" />
      <SolidColorBrush x:Key="SystemFillColorAttentionBackgroundBrush" Color="#08FFFFFF" />
      <SolidColorBrush x:Key="SystemFillColorSuccessBackgroundBrush" Color="#393D1B" />
      <SolidColorBrush x:Key="SystemFillColorCautionBackgroundBrush" Color="#433519" />
      <SolidColorBrush x:Key="SystemFillColorCriticalBackgroundBrush" Color="#442726" />
      <SolidColorBrush x:Key="SystemFillColorNeutralBackgroundBrush" Color="#08FFFFFF" />
      <SolidColorBrush x:Key="ControlTrackFillColorDefaultBrush" Color="#1FFFFFFF" />
      <SolidColorBrush x:Key="ControlFillColorInputHoverBrush" Color="#15FFFFFF" />
      <!-- A 1 px control outline with a stronger bottom edge: the last 3 px (text control: 2 px) of the height. -->
      <LinearGradientBrush x:Key="ControlElevationBorderBrush" StartPoint="0,0" EndPoint="0,3">
        <GradientStop Offset="0.33" Color="#18FFFFFF" />
        <GradientStop Offset="1" Color="#12FFFFFF" />
      </LinearGradientBrush>
      <LinearGradientBrush x:Key="AccentControlElevationBorderBrush" StartPoint="0,0" EndPoint="0,3" TransformOrigin="50%,50%">
        <LinearGradientBrush.Transform><ScaleTransform ScaleY="-1" /></LinearGradientBrush.Transform>
        <GradientStop Offset="0.33" Color="#23000000" />
        <GradientStop Offset="1" Color="#14FFFFFF" />
      </LinearGradientBrush>
      <LinearGradientBrush x:Key="TextControlElevationBorderBrush" StartPoint="0,0" EndPoint="0,2" TransformOrigin="50%,50%">
        <LinearGradientBrush.Transform><ScaleTransform ScaleY="-1" /></LinearGradientBrush.Transform>
        <GradientStop Offset="0.5" Color="#8BFFFFFF" />
        <GradientStop Offset="1" Color="#12FFFFFF" />
      </LinearGradientBrush>
      <LinearGradientBrush x:Key="TextControlElevationBorderFocusedBrush" StartPoint="0,0" EndPoint="0,2" TransformOrigin="50%,50%">
        <LinearGradientBrush.Transform><ScaleTransform ScaleY="-1" /></LinearGradientBrush.Transform>
        <GradientStop Offset="1" Color="{DynamicResource SystemAccentColorLight2}" />
        <GradientStop Offset="1" Color="#12FFFFFF" />
      </LinearGradientBrush>
    </ResourceDictionary>
  </ResourceDictionary.ThemeDictionaries>
</ResourceDictionary>
```

## 5. Metrics.axaml

```xml
<!-- file: Themes/Fluent2/Metrics.axaml -->
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!--
    Sizes, radius and type. The values are the same in each theme.
    Baseline: stock Fluent 2 / Windows 11. ControlHeight 32 and ControlCornerRadius 4 (SKILL.md, section 4).
    Thickness resources for Margin and Padding are below the size values.
  -->

  <!-- Type. Segoe UI Variable has one family name for each optical size. -->
  <FontFamily x:Key="FontFamilySmall">Segoe UI Variable Small, Segoe UI Variable Text, Segoe UI</FontFamily>
  <FontFamily x:Key="FontFamilyText">Segoe UI Variable Text, Segoe UI</FontFamily>
  <FontFamily x:Key="FontFamilyDisplay">Segoe UI Variable Display, Segoe UI</FontFamily>
  <FontFamily x:Key="FontFamilyIcon">Segoe Fluent Icons, Segoe MDL2 Assets</FontFamily>
  <!-- The key that the Fluent theme reads for the text of each control. -->
  <FontFamily x:Key="ContentControlThemeFontFamily">Segoe UI Variable Text, Segoe UI</FontFamily>
  <x:Double x:Key="FontSizeCaption">12</x:Double>
  <x:Double x:Key="FontSizeBody">14</x:Double>
  <x:Double x:Key="FontSizeBodyLarge">18</x:Double>
  <x:Double x:Key="FontSizeSubtitle">20</x:Double>
  <x:Double x:Key="FontSizeTitle">28</x:Double>
  <x:Double x:Key="LineHeightCaption">16</x:Double>
  <x:Double x:Key="LineHeightBody">20</x:Double>
  <x:Double x:Key="LineHeightBodyLarge">24</x:Double>
  <x:Double x:Key="LineHeightSubtitle">28</x:Double>
  <x:Double x:Key="LineHeightTitle">36</x:Double>
  <x:Double x:Key="ControlContentThemeFontSize">14</x:Double>

  <!-- Spacing ramp: multiples of 4. -->
  <x:Double x:Key="SpaceXS">4</x:Double>
  <x:Double x:Key="SpaceSM">8</x:Double>
  <x:Double x:Key="SpaceMD">12</x:Double>
  <x:Double x:Key="SpaceLG">16</x:Double>
  <x:Double x:Key="SpaceXL">24</x:Double>

  <!-- Thickness resources for Margin and Padding. A view uses these, never a number. -->
  <Thickness x:Key="PadXS">4</Thickness>
  <Thickness x:Key="PadSM">8</Thickness>
  <Thickness x:Key="PadMD">12</Thickness>
  <Thickness x:Key="PadLG">16</Thickness>
  <Thickness x:Key="PadXL">24</Thickness>
  <Thickness x:Key="PadHorizontalXS">4,0</Thickness>
  <Thickness x:Key="PadHorizontalMD">12,0</Thickness>
  <Thickness x:Key="PadBottomXS">0,0,0,4</Thickness>
  <Thickness x:Key="PadRightMD">0,0,12,0</Thickness>
  <Thickness x:Key="PadTopXS">0,4,0,0</Thickness>
  <Thickness x:Key="MarginTopSM">0,8,0,0</Thickness>
  <Thickness x:Key="MarginTopMD">0,12,0,0</Thickness>
  <Thickness x:Key="MarginTopXL">0,24,0,0</Thickness>
  <Thickness x:Key="PadTopLGSM">0,12,0,4</Thickness>
  <Thickness x:Key="MarginRegionLeft">0,8,8,0</Thickness>
  <Thickness x:Key="MarginScrollEdge">0,0,-12,0</Thickness>

  <!-- Radius. The Fluent theme reads ControlCornerRadius and OverlayCornerRadius. -->
  <CornerRadius x:Key="ControlCornerRadius">4</CornerRadius>
  <CornerRadius x:Key="OverlayCornerRadius">8</CornerRadius>
  <CornerRadius x:Key="SmallCornerRadius">4</CornerRadius>
  <CornerRadius x:Key="ToolTipCornerRadius">4</CornerRadius>
  <CornerRadius x:Key="BadgeCornerRadius">10</CornerRadius>
  <CornerRadius x:Key="ChipCornerRadius">16</CornerRadius>

  <!-- Keys that the Fluent theme reads in its templates. -->
  <x:Double x:Key="CheckBoxMinHeight">32</x:Double>
  <x:Double x:Key="TextControlPlaceholderOpacity">1</x:Double>
  <x:Double x:Key="SliderTrackThemeHeight">4</x:Double>
  <!-- Sizes. -->
  <x:Double x:Key="ControlHeight">32</x:Double>
  <x:Double x:Key="RowHeight">40</x:Double>
  <x:Double x:Key="MenuItemHeight">32</x:Double>
  <x:Double x:Key="TargetMin">24</x:Double>
  <x:Double x:Key="IconSize">16</x:Double>
  <x:Double x:Key="BadgeHeight">20</x:Double>
  <x:Double x:Key="CommandBarHeight">48</x:Double>
  <x:Double x:Key="StatusBarHeight">32</x:Double>
  <x:Double x:Key="PaneWidth">256</x:Double>
  <x:Double x:Key="DialogMinWidth">320</x:Double>
  <x:Double x:Key="DialogMaxWidth">548</x:Double>
  <Thickness x:Key="ControlPadding">12,0</Thickness>
  <Thickness x:Key="TextControlPadding">10,0,6,0</Thickness>
  <Thickness x:Key="StrokeThin">1</Thickness>
  <Thickness x:Key="StrokeFocus">2</Thickness>
  <Thickness x:Key="RowGap">0</Thickness>

  <!-- Focus outline: an outer line of 2 px and an inner line of 1 px. Both are outside the control: the margin is -3. -->
  <Thickness x:Key="SystemControlFocusVisualMargin">-3</Thickness>
  <Thickness x:Key="SystemControlFocusVisualPrimaryThickness">2</Thickness>
  <Thickness x:Key="SystemControlFocusVisualSecondaryThickness">1</Thickness>

  <!-- Shadow of a dialog (Fluent 2 shadow64) and of a flyout (shadow16). -->
  <BoxShadows x:Key="ShadowDialog">0 0 8 0 #1F000000, 0 32 64 0 #24000000</BoxShadows>
  <BoxShadows x:Key="ShadowFlyout">0 0 2 0 #1F000000, 0 8 16 0 #24000000</BoxShadows>
</ResourceDictionary>
```

These keys of the Fluent theme are in this file. They change the Fluent theme for each control, also for a control that has no card: `ControlCornerRadius`, `OverlayCornerRadius`, `ContentControlThemeFontFamily`, `ControlContentThemeFontSize`, and the focus keys `SystemControlFocusVisual*`. Three more change one template each: `CheckBoxMinHeight`, `TextControlPlaceholderOpacity`, `SliderTrackThemeHeight`. `ScrollBarSize` is in `Controls/ScrollBar.axaml`.

## 6. Fluent2.axaml

```xml
<!-- file: Themes/Fluent2/Fluent2.axaml -->
<!--
  The list of the control styles, in the order in which they apply.
  A later file overrides an earlier file. Keep the order: basic controls first, then controls that contain them.
  Change the assembly name in each Source to the assembly name of the application.
-->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/Base.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/Button.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/ToggleButton.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/ToggleSwitch.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/CheckBox.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/RadioButton.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/TextBox.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/ComboBox.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/Slider.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/ListBox.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/Menu.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/ToolTip.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/ProgressBar.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/ScrollBar.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/Expander.axaml" />
  <StyleInclude Source="avares://App/Themes/Fluent2/Controls/Surfaces.axaml" />
</Styles>
```

The order has a function. `Expander.axaml` is after `ToggleButton.axaml` because the header of an expander is a `ToggleButton`. `Surfaces.axaml` is last. Add a new control file after the files of the controls that its template contains.

## 7. High contrast

`FluentTheme` accepts the variants light and dark only. `Fluent2HighContrast` makes a third variant, `HighContrastDark` or `HighContrastLight`, by the brightness of the `Window` color. The two keys differ on purpose: a variant object with the key of the variant that is on keeps its old base variant, and a change from a dark to a light contrast theme while the application runs would not reach the controls. The variant takes each resource that it does not define from dark or from light, by the same brightness. Then:
- `ReadSystemPalette` reads the eight colors of the contrast theme with `GetSysColor`.
- `Apply` makes one brush per token and puts the dictionary in `Application.Resources.ThemeDictionaries`.
- `Activate` calls `Apply` and sets `RequestedThemeVariant`. A palette of the same darkness as the one that is on goes through the other base variant first, so the controls read the new brushes.
- `Follow` reads `PlatformSettings.GetColorValues().ContrastPreference`, sets `RequestedThemeVariant`, and does this again on `ColorValuesChanged` (the user changes the theme while the application runs).

The map in the file must have each key of `Palette.axaml`. When you add a token to the palette, add it to the map in the same change. A token that is not in the map keeps its dark or light value in a contrast theme, and that is a defect.

```csharp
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
    public const string DarkKey = "HighContrastDark";
    public const string LightKey = "HighContrastLight";

    /// <summary>The variant of the contrast theme. It takes each value that it does not set from dark or from light.</summary>
    public static ThemeVariant Variant { get; private set; } = new(DarkKey, ThemeVariant.Dark);

    public static bool IsContrastVariant(ThemeVariant? variant) =>
        variant != null && (Equals(variant.Key, DarkKey) || Equals(variant.Key, LightKey));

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
```

A window that sets its own `RequestedThemeVariant` does not follow the application. Do not set it on a window.

## 8. Motion

```xml
<!-- file: Themes/Fluent2/Motion.axaml -->
<!--
  State changes with motion. Fluent2Motion.Apply adds this file only when Windows shows animations.
  Durations: 83 ms for a change of fill, 167 ms for a change of size or position, 250 ms for a dialog that opens.
  Curve: 0,0,0,1 (fast start, slow stop).
-->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="Button /template/ ContentPresenter#PART_ContentPresenter, ToggleButton /template/ ContentPresenter#PART_ContentPresenter, ListBoxItem /template/ ContentPresenter#PART_ContentPresenter, ComboBoxItem /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Transitions">
      <Transitions>
        <BrushTransition Property="Background" Duration="0:0:0.083" />
      </Transitions>
    </Setter>
  </Style>
  <Style Selector="ToggleSwitch">
    <Setter Property="KnobTransitions">
      <Transitions>
        <DoubleTransition Property="Canvas.Left" Duration="0:0:0.167" Easing="0,0,0,1" />
      </Transitions>
    </Setter>
  </Style>
  <Style Selector="ToggleSwitch /template/ Ellipse#SwitchKnobOn, ToggleSwitch /template/ Ellipse#SwitchKnobOff, RadioButton /template/ Ellipse#CheckGlyph">
    <Setter Property="Transitions">
      <Transitions>
        <DoubleTransition Property="Width" Duration="0:0:0.167" Easing="0,0,0,1" />
        <DoubleTransition Property="Height" Duration="0:0:0.167" Easing="0,0,0,1" />
      </Transitions>
    </Setter>
  </Style>
  <Style Selector="ToggleSwitch /template/ Border#OuterBorder, ToggleSwitch /template/ Border#SwitchKnobBounds, CheckBox /template/ Border#NormalRectangle">
    <Setter Property="Transitions">
      <Transitions>
        <BrushTransition Property="Background" Duration="0:0:0.083" />
      </Transitions>
    </Setter>
  </Style>
  <!--
    A dialog that opens: opacity from 0 to 1 in 250 ms.
    The selector matches again each time IsVisible of the dialog changes to True, so the animation runs at each opening.
  -->
  <Style Selector="Border.dialog[IsVisible=True]">
    <Style.Animations>
      <Animation Duration="0:0:0.25" Easing="0,0,0,1">
        <KeyFrame Cue="0%">
          <Setter Property="Opacity" Value="0" />
        </KeyFrame>
        <KeyFrame Cue="100%">
          <Setter Property="Opacity" Value="1" />
        </KeyFrame>
      </Animation>
    </Style.Animations>
  </Style>
</Styles>
```

```csharp
// file: Themes/Fluent2/Fluent2Motion.cs
using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Markup.Xaml.Styling;

namespace Fluent2;

/// <summary>Adds the motion styles when Windows shows animations (Settings, Accessibility, Visual effects, Animation effects).</summary>
public static class Fluent2Motion
{
    /// <summary>True when Windows shows animations in windows. True on a system that is not Windows.</summary>
    public static bool IsEnabled()
    {
        if (!OperatingSystem.IsWindows()) return true;
        const uint SPI_GETCLIENTAREAANIMATION = 0x1042;
        return !SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, out var enabled, 0) || enabled;
    }

    /// <summary>Adds Motion.axaml to the styles of the application when animations are on.</summary>
    /// <param name="app">The application.</param>
    /// <param name="assemblyName">The name of the assembly that holds Themes/Fluent2/Motion.axaml.</param>
    public static void Apply(Application app, string assemblyName)
    {
        if (!IsEnabled()) return;
        var baseUri = new Uri($"avares://{assemblyName}/");
        app.Styles.Add(new StyleInclude(baseUri) { Source = new Uri($"avares://{assemblyName}/Themes/Fluent2/Motion.axaml") });
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param, [MarshalAs(UnmanagedType.Bool)] out bool value, uint winIni);
}
```

`Fluent2Motion.Apply` reads the Windows setting one time, at the start. The transitions that are in the Fluent theme itself (the fade of a tooltip, the turn of an expander chevron, the scroll bar) stay on; see open-points.md, O-08.

## 9. Mica

```csharp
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
```

`Fluent2Backdrop.Apply` asks Windows for Mica. Windows 11 gives it; Windows 10 does not. The class `mica` is on the window only while Mica is there and no contrast theme is on. `Window.mica` (in `Controls/Base.axaml`) makes the background transparent; without the class the window has `SolidBackgroundFillColorBase`.
On Mica, bars use `LayerFillColorDefault`, and panes and cards use `CardBackgroundFillColorDefault`. Both let some of the material through.

## 10. How to add a control to the theme

1. Open the ControlTheme of the control: `src/Avalonia.Themes.Fluent/Controls/<Control>.xaml` in the Avalonia repository, at the tag of the package version.
2. List the template parts (`Name="..."`) and, for each part, the properties that the template sets with a value and the properties that it sets with `TemplateBinding`.
3. List each nested style of the ControlTheme (`^:pointerover`, `^:pressed`, ...) that sets a brush or a size.
4. Write `Controls/<Control>.axaml`:
   - A style `Selector="<Control>"` with the setters for the properties that the template binds (`Background`, `BorderBrush`, `CornerRadius`, `Padding`, `MinHeight`, `FontSize`, `Foreground`).
   - One style for each nested style of step 3, with the same selector and the token of this skill.
   - For a property that the template sets with a value: a selector with a state (SKILL.md, section 7).
   - Each state gets each property again, also when the value is the same as at rest. A state style of the Fluent theme that you do not replace still applies.
5. Use only keys of `Palette.axaml` and `Metrics.axaml`. If a token is missing, add it to the palette, to the high contrast map and to [token-map.md](token-map.md).
6. Add the file to `Fluent2.axaml`.
7. Render the state sheet ([review-checklist.md](review-checklist.md)) in light, dark and high contrast and read the values back.
8. Write the card in `controls/`.
