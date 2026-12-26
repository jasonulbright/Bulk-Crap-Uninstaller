# ToggleButton and chip

Sources: [Fluent 2: Button (toggle)](https://fluent2.microsoft.design/components/web/react/core/button/usage), [Fluent 2: Tag](https://fluent2.microsoft.design/components/web/react/core/tag/usage), [Windows: Toggle button](https://learn.microsoft.com/windows/apps/develop/ui/controls/buttons).

## When to use

Use a toggle button for a command that stays on, for example a view mode.
Use the chip variant for a filter that the user sets on and off. A chip is a `ToggleButton`, not a `Button`, so that a screen reader says the state.

## Anatomy

A `ToggleButton` has one template part, `PART_ContentPresenter`. A chip is a pill: the radius is half of the height.
The style centres the content of each `ToggleButton` (`HorizontalContentAlignment="Center"`). The header of an `Expander` is also a `ToggleButton`; Expander.axaml sets its alignment back to `Stretch` (see [expander](expander.md)). Do the same for each other control whose template contains a `ToggleButton`.

## Sizes

| Property | Value |
|---|---|
| Height | 32 |
| Padding | 12,0 |
| Corner radius | 4; chip 16 (`ChipCornerRadius`) |
| Outline | 1 |
| Text | 14 |
| Space between chips | 8 |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Class | State | Fill | Outline | Text |
|---|---|---|---|---|
| (none) | not checked | the same as a standard button |  |  |
| (none) | checked | `AccentFillColorDefault` | `AccentControlElevationBorder` | `TextOnAccentFillColorPrimary` |
| (none) | checked, pointer over | `AccentFillColorSecondary` | `AccentControlElevationBorder` | `TextOnAccentFillColorPrimary` |
| (none) | checked, pressed | `AccentFillColorTertiary` | `ControlFillColorTransparent` | `TextOnAccentFillColorSecondary` |
| (none) | checked, disabled | `AccentFillColorDisabled` | `ControlFillColorTransparent` | `TextOnAccentFillColorDisabled` |
| chip | rest | `SubtleFillColorTransparent` | `ControlStrongStrokeColorDefault` | `ControlTextFillColorPrimary` |
| chip | pointer over | `SubtleFillColorSecondary` | `ControlStrongStrokeColorDefault` | `ControlTextFillColorActive` |
| chip | pressed | `SubtleFillColorTertiary` | `ControlStrongStrokeColorDefault` | `ControlTextFillColorPressed` |
| chip | checked | `SubtleFillColorSecondary` | `AccentFillColorDefault` | `ControlTextFillColorActive` |
| chip | checked, pointer over | `SubtleFillColorTertiary` | `AccentFillColorDefault` | `ControlTextFillColorActive` |
| chip | disabled | `SubtleFillColorTransparent` | `ControlStrongStrokeColorDisabled` | `TextFillColorDisabled` |

## Focus

The default focus outline (radii 7 and 5). The chip has its own focus outline with the radii of a pill: 19 (outer) and 17 (inner), the chip radius 16 plus 3 and plus 1.

## Motion

Fill: 83 ms.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus. |
| Space, Enter | Changes the state. |

## UI Automation

Control type Button. Pattern: Toggle (on, off). The name is the text of the content.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.Primitives.ToggleButton` |
| ControlTheme | `{x:Type ToggleButton}` in `Controls/ToggleButton.xaml` |
| Template parts | `PART_ContentPresenter` |
| Pseudo-classes | `:checked`, `:unchecked`, `:indeterminate`, `:pointerover`, `:pressed`, `:disabled` |
| Classes of this skill | `chip` |
| Keys of the Fluent theme that the styles replace | `ToggleButtonBackground*`, `ToggleButtonForeground*`, `ToggleButtonBorderBrush*` |

## Difference from the Avalonia default

Avalonia default: the same grey fill as the button; checked is a flat accent fill. No chip.

## Use in a view

```xml
<!-- snippet -->
<StackPanel Orientation="Horizontal" Spacing="8">
  <ToggleButton Content="Advanced view" />
  <ToggleButton Classes="chip" Content="Microsoft" IsChecked="True" />
  <ToggleButton Classes="chip" Content="Store apps" />
</StackPanel>
```

The checked chip has two signs that do not use color: the outline changes and the screen reader says "on". When a filter must be clear without color, add a check mark icon before the text of the checked chip.

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/ToggleButton.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="ToggleButton">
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
  <Style Selector="ToggleButton:pressed">
    <Setter Property="RenderTransform" Value="none" />
  </Style>
  <Style Selector="ToggleButton:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlElevationBorderBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ToggleButton:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrokeColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPressedBrush}" />
  </Style>
  <Style Selector="ToggleButton:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrokeColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <!-- Checked: accent fill -->
  <Style Selector="ToggleButton:checked /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentControlElevationBorderBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="ToggleButton:checked:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentControlElevationBorderBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="ToggleButton:checked:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextOnAccentFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="ToggleButton:checked:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextOnAccentFillColorDisabledBrush}" />
  </Style>

  <!--
    Chip: a filter that is on or off. A pill with an outline that has a contrast of 3:1 or more.
    On: a fill and an accent outline. The text names the filter; a dot or a color only supports it.
  -->
  <Style Selector="ToggleButton.chip">
    <Setter Property="CornerRadius" Value="{DynamicResource ChipCornerRadius}" />
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
    <Setter Property="FocusAdorner">
      <FocusAdornerTemplate>
        <Border AdornerLayer.IsClipEnabled="False" Margin="-3" BorderThickness="2" CornerRadius="19"
                BorderBrush="{DynamicResource FocusStrokeColorOuterBrush}">
          <Border BorderThickness="1" CornerRadius="17"
                  BorderBrush="{DynamicResource FocusStrokeColorInnerBrush}" />
        </Border>
      </FocusAdornerTemplate>
    </Setter>
  </Style>
  <Style Selector="ToggleButton.chip:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ToggleButton.chip:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPressedBrush}" />
  </Style>
  <Style Selector="ToggleButton.chip:checked /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ToggleButton.chip:checked:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ToggleButton.chip:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDisabledBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
</Styles>
```
