# CheckBox

Sources: [Fluent 2: Checkbox](https://fluent2.microsoft.design/components/web/react/core/checkbox/usage), [Windows: Check boxes](https://learn.microsoft.com/windows/apps/develop/ui/controls/checkbox).

## When to use

Use a check box for an option that the user sets and then applies, and to select rows in a list. Use the indeterminate state only for a parent whose children are part on and part off.

## Anatomy

Box: 20 x 20 with an outline of 1. The mark shows when the box is checked. The label is on the right of the box, 8 away. Template parts: `NormalRectangle` (box), `CheckGlyph` (mark), `PART_ContentPresenter` (label), `PART_Border`, `RootGrid`.

## Sizes

| Property | Value |
|---|---|
| Box | 20 x 20, radius 4 (`SmallCornerRadius`) |
| Outline | 1 |
| Height of the control | 36 |
| Space between box and label | 8 |
| Text | 14 |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| State | Box fill | Box outline | Mark | Label |
|---|---|---|---|---|
| not checked, rest | `ControlAltFillColorSecondary` | `ControlStrongStrokeColorDefault` | none | `TextFillColorPrimary` |
| not checked, pointer over | `ControlAltFillColorTertiary` | `ControlStrongStrokeColorDefault` | none | `TextFillColorPrimary` |
| not checked, pressed | `ControlAltFillColorQuarternary` | `ControlStrongStrokeColorDisabled` | none | `TextFillColorPrimary` |
| not checked, disabled | `ControlAltFillColorDisabled` | `ControlStrongStrokeColorDisabled` | none | `TextFillColorDisabled` |
| checked or indeterminate, rest | `AccentFillColorDefault` | `AccentFillColorDefault` | `TextOnAccentFillColorPrimary` | `TextFillColorPrimary` |
| checked or indeterminate, pointer over | `AccentFillColorSecondary` | `AccentFillColorSecondary` | `TextOnAccentFillColorPrimary` | `TextFillColorPrimary` |
| checked or indeterminate, pressed | `AccentFillColorTertiary` | `AccentFillColorTertiary` | `TextOnAccentFillColorPrimary` | `TextFillColorPrimary` |
| checked or indeterminate, disabled | `AccentFillColorDisabled` | `ControlFillColorTransparent` | `TextOnAccentFillColorDisabled` | `TextFillColorDisabled` |

A checked or indeterminate box in a list row or a `Border.row` that has the selection or the pointer has the outline `AccentStrokeColorOnSelection`. In light and dark this is the accent color, the same as the fill. In a contrast theme the row and the box both have the `Highlight` color, and the outline is `HighlightText`, so the box stays a box (open-points.md, O-31). The style is in [surfaces.md](surfaces.md).

## Focus

The default focus outline around the box and the label.

## Motion

Box fill: 83 ms.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus. |
| Space | Changes the state. |

## UI Automation

Control type CheckBox. Pattern: Toggle (on, off, indeterminate). The name is the text of the label. A check box with no label (class `inline`) gets `AutomationProperties.Name`, for example "Select 7-Zip".

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.CheckBox` |
| ControlTheme | `{x:Type CheckBox}` in `Controls/CheckBox.xaml` |
| Template parts | `RootGrid`, `PART_Border`, `NormalRectangle`, `CheckGlyph`, `PART_ContentPresenter` |
| Pseudo-classes | `:checked`, `:unchecked`, `:indeterminate`, `:pointerover`, `:pressed`, `:disabled` |
| Classes of this skill | `inline` |
| Keys of the Fluent theme that the styles replace | `CheckBoxCheckBackgroundFill*`, `CheckBoxCheckBackgroundStroke*`, `CheckBoxCheckGlyphForeground*`, `CheckBoxForeground*`. Metrics.axaml sets `CheckBoxMinHeight` to 36. |

## Difference from the Avalonia default

Avalonia default: box outline `#99000000`, transparent fill, radius 3, pressed fill `#99000000`, accent `#0078D7`.

## Use in a view

```xml
<!-- snippet -->
<StackPanel>
  <CheckBox Content="Show updates" />
  <CheckBox Content="Show system components" IsChecked="True" />
  <CheckBox Classes="inline" AutomationProperties.Name="Select 7-Zip" />
</StackPanel>
```

The box has radius 4, not 6. A box of 20 with radius 6 looks like a circle and is then hard to tell from a radio button.

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/CheckBox.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="CheckBox">
    <Setter Property="MinHeight" Value="{DynamicResource ControlHeight}" />
    <Setter Property="Padding" Value="8,0,0,0" />
    <Setter Property="CornerRadius" Value="{DynamicResource SmallCornerRadius}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
    <Setter Property="Background" Value="Transparent" />
    <Setter Property="BorderBrush" Value="Transparent" />
  </Style>
  <!-- The text. The Fluent theme sets it per state, so each state has a setter here. -->
  <Style Selector="CheckBox:unchecked /template/ ContentPresenter#PART_ContentPresenter, CheckBox:checked /template/ ContentPresenter#PART_ContentPresenter, CheckBox:indeterminate /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="CheckBox:pointerover /template/ ContentPresenter#PART_ContentPresenter, CheckBox:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>

  <!-- Not checked: box 20 x 20, outline 1 -->
  <Style Selector="CheckBox:unchecked /template/ Border#NormalRectangle">
    <Setter Property="Background" Value="{DynamicResource ControlAltFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
    <Setter Property="BorderThickness" Value="1" />
  </Style>
  <Style Selector="CheckBox:pointerover /template/ Border#NormalRectangle">
    <Setter Property="Background" Value="{DynamicResource ControlAltFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="CheckBox:pressed /template/ Border#NormalRectangle">
    <Setter Property="Background" Value="{DynamicResource ControlAltFillColorQuarternaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDisabledBrush}" />
  </Style>

  <!-- Checked and indeterminate: accent box, white mark -->
  <Style Selector="CheckBox:checked /template/ Border#NormalRectangle, CheckBox:indeterminate /template/ Border#NormalRectangle">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorDefaultBrush}" />
  </Style>
  <Style Selector="CheckBox:checked /template/ Path#CheckGlyph, CheckBox:indeterminate /template/ Path#CheckGlyph">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="CheckBox:checked:pointerover /template/ Border#NormalRectangle, CheckBox:indeterminate:pointerover /template/ Border#NormalRectangle">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="CheckBox:checked:pressed /template/ Border#NormalRectangle, CheckBox:indeterminate:pressed /template/ Border#NormalRectangle">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
  </Style>
  <Style Selector="CheckBox:checked:pointerover /template/ Path#CheckGlyph, CheckBox:checked:pressed /template/ Path#CheckGlyph, CheckBox:indeterminate:pointerover /template/ Path#CheckGlyph, CheckBox:indeterminate:pressed /template/ Path#CheckGlyph">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
  </Style>

  <!-- Disabled -->
  <Style Selector="CheckBox:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <Style Selector="CheckBox:disabled /template/ Border#NormalRectangle">
    <Setter Property="Background" Value="{DynamicResource ControlAltFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDisabledBrush}" />
  </Style>
  <Style Selector="CheckBox:checked:disabled /template/ Border#NormalRectangle, CheckBox:indeterminate:disabled /template/ Border#NormalRectangle">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlFillColorTransparentBrush}" />
  </Style>
  <Style Selector="CheckBox:checked:disabled /template/ Path#CheckGlyph, CheckBox:indeterminate:disabled /template/ Path#CheckGlyph">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorDisabledBrush}" />
  </Style>

  <!-- A check box in a row or a cell has no visible label. Give it an automation name. -->
  <Style Selector="CheckBox.inline">
    <Setter Property="MinWidth" Value="{DynamicResource TargetMin}" />
    <Setter Property="Padding" Value="0" />
  </Style>
</Styles>
```
