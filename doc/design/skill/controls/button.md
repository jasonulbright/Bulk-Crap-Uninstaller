# Button

Sources: [Fluent 2: Button](https://fluent2.microsoft.design/components/web/react/core/button/usage), [Windows: Buttons](https://learn.microsoft.com/windows/apps/develop/ui/controls/buttons).

## When to use

Use a button to start an action. A window or a dialog has at most one accent button: the action that the user does most.
Use the subtle variant in a command bar and in a row. Use the icon variant for a button that shows only an icon.

## Anatomy

A `Button` has one template part, `PART_ContentPresenter`. This part draws the fill, the outline and the content.
The outline of a standard button is a gradient: in light the bottom edge is stronger than the other three sides, and in dark the top edge is lighter. The outline is closed on all sides.

## Sizes

| Property | Value |
|---|---|
| Height | 32 (`ControlHeight`) |
| Padding | 12,0 (`ControlPadding`) |
| Corner radius | 4 (`ControlCornerRadius`) |
| Outline | 1 (`StrokeThin`) |
| Text | 14 (`FontSizeBody`), Segoe UI Variable Text |
| Icon | 16 (`IconSize`) |
| Space between buttons | 8 (`SpaceSM`); in a command bar 4 (`SpaceXS`) |
| Icon variant | 32 x 32, padding 0 |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Class | State | Fill | Outline | Text |
|---|---|---|---|---|
| (none) | rest | `ControlFillColorDefault` | `ControlElevationBorder` | `ControlTextFillColorPrimary` |
| (none) | pointer over | `ControlFillColorSecondary` | `ControlElevationBorder` | `ControlTextFillColorActive` |
| (none) | pressed | `ControlFillColorTertiary` | `ControlStrokeColorDefault` | `ControlTextFillColorPressed` |
| (none) | disabled | `ControlFillColorDisabled` | `ControlStrokeColorDefault` | `TextFillColorDisabled` |
| accent | rest | `AccentFillColorDefault` | `AccentControlElevationBorder` | `TextOnAccentFillColorPrimary` |
| accent | pointer over | `AccentFillColorSecondary` | `AccentControlElevationBorder` | `TextOnAccentFillColorPrimary` |
| accent | pressed | `AccentFillColorTertiary` | `ControlFillColorTransparent` | `TextOnAccentFillColorSecondary` |
| accent | disabled | `AccentFillColorDisabled` | `ControlFillColorTransparent` | `TextOnAccentFillColorDisabled` |
| subtle | rest | `SubtleFillColorTransparent` | none | `ControlTextFillColorPrimary` |
| subtle | pointer over | `SubtleFillColorSecondary` | none | `ControlTextFillColorActive` |
| subtle | pressed | `SubtleFillColorTertiary` | none | `ControlTextFillColorPressed` |
| subtle | disabled | `SubtleFillColorTransparent` | none | `TextFillColorDisabled` |

## Focus

The default focus outline (see [base](base.md)).

## Motion

Fill: 83 ms. No scale on press. The Fluent theme of Avalonia makes a pressed button smaller (scale 0.98); the style sets `RenderTransform` to `none`.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus to and from the button. |
| Space, Enter | Starts the action. |
| Enter in a dialog | Starts the button that has `IsDefault="True"`. |
| Esc in a dialog | Starts the button that has `IsCancel="True"`. |
| Alt + access key | Starts the action. Put `_` before the access key letter in the content. |

## UI Automation

Control type Button. Pattern: Invoke. The name is the text of the content. A button that shows only an icon has no text: set `AutomationProperties.Name` and `ToolTip.Tip` to the same text.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.Button` |
| ControlTheme | `{x:Type Button}` in `Controls/Button.xaml` of Avalonia.Themes.Fluent |
| Template parts | `PART_ContentPresenter` (ContentPresenter) |
| Pseudo-classes | `:pointerover`, `:pressed`, `:disabled`, `:focus-visible` |
| Classes of this skill | `accent`, `subtle`, `icon` |
| Keys of the Fluent theme that the styles replace | `ButtonBackground*`, `ButtonForeground*`, `ButtonBorderBrush*`, `ButtonPadding`. The Fluent theme also has an `accent` class (`AccentButtonBackground*`). |

## Difference from the Avalonia default

Avalonia default (measured, light): height 32, radius 3, padding 8,5,8,6, grey fill `#33000000`, no outline, pressed fill `#66000000` with scale 0.98, disabled fill `#33000000`.

## Use in a view

```xml
<!-- snippet -->
<StackPanel Orientation="Horizontal" Spacing="8">
  <Button Classes="accent" Content="_Uninstall" IsDefault="True" />
  <Button Content="_Cancel" IsCancel="True" />
  <Button Classes="subtle" AutomationProperties.Name="Refresh" ToolTip.Tip="Refresh (F5)" HotKey="F5">
    <StackPanel Orientation="Horizontal" Spacing="8">
      <TextBlock Classes="icon" Text="&#xE72C;" AutomationProperties.AccessibilityView="Raw" />
      <AccessText Text="_Refresh" VerticalAlignment="Center" />
    </StackPanel>
  </Button>
  <Button Classes="subtle icon" AutomationProperties.Name="More options" ToolTip.Tip="More options">
    <TextBlock Classes="icon" Text="&#xE712;" />
  </Button>
</StackPanel>
```

Icon and text: the content is a horizontal `StackPanel` with a space of 8, a `TextBlock.icon` and the text. The button then has no text content, so set `AutomationProperties.Name`. For an access key, the text is an `AccessText` with `_` before the letter; with no access key it is a `TextBlock`.
A toolbar button is `Button.subtle` in a `Border.bar` (see [surfaces](surfaces.md)). Do not give each toolbar button an outline: the bar has no outline of its own.
Do not set `Background`, `BorderBrush` or `Foreground` on a button in a view. A local value stops each state style.

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/Button.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- Standard button -->
  <Style Selector="Button">
    <Setter Property="MinHeight" Value="{DynamicResource ControlHeight}" />
    <Setter Property="Padding" Value="{DynamicResource ControlPadding}" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="HorizontalContentAlignment" Value="Center" />
    <Setter Property="Background" Value="{DynamicResource ControlFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlElevationBorderBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPrimaryBrush}" />
  </Style>
  <!-- Windows 11 has no scale on press. Motion.axaml adds the fill transition. -->
  <Style Selector="Button:pressed">
    <Setter Property="RenderTransform" Value="none" />
  </Style>
  <Style Selector="Button:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlElevationBorderBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="Button:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrokeColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPressedBrush}" />
  </Style>
  <Style Selector="Button:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrokeColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>

  <!-- Accent button: the one primary action of a view -->
  <Style Selector="Button.accent /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentControlElevationBorderBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="Button.accent:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentControlElevationBorderBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="Button.accent:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextOnAccentFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="Button.accent:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextOnAccentFillColorDisabledBrush}" />
  </Style>

  <!-- Subtle button: a command in a command bar or a toolbar. It has no fill and no outline at rest. -->
  <Style Selector="Button.subtle">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
  </Style>
  <Style Selector="Button.subtle:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
  </Style>
  <Style Selector="Button.subtle:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
  </Style>
  <Style Selector="Button.subtle:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
  </Style>

  <!-- A button with only an icon is a square. It needs AutomationProperties.Name and ToolTip.Tip. -->
  <Style Selector="Button.icon">
    <Setter Property="Width" Value="{DynamicResource ControlHeight}" />
    <Setter Property="Padding" Value="0" />
  </Style>
</Styles>
```
