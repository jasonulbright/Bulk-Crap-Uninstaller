# RadioButton

Sources: [Fluent 2: Radio group](https://fluent2.microsoft.design/components/web/react/core/radiogroup/usage), [Windows: Radio buttons](https://learn.microsoft.com/windows/apps/develop/ui/controls/radio-button).

## When to use

Use radio buttons for one choice from two to five options that the user must see together. For more options use a combo box.

## Anatomy

Circle: 20 with an outline of 1. Checked: an accent circle with a white dot. Template parts: `OuterEllipse` (not checked), `CheckOuterEllipse` (checked), `CheckGlyph` (dot), `PART_ContentPresenter`, `RootBorder`.

## Sizes

| Property | Value |
|---|---|
| Circle | 20 |
| Outline | 1 |
| Dot | 12 at rest, 14 on pointer over, 10 when pressed |
| Height of the control | 32 |
| Space between circle and label | 8 |
| Space between options | 0: the controls are 32 high |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| State | Circle fill | Circle outline | Dot |
|---|---|---|---|
| not checked, rest | `ControlAltFillColorSecondary` | `ControlStrongStrokeColorDefault` | none |
| not checked, pointer over | `ControlAltFillColorTertiary` | `ControlStrongStrokeColorDefault` | none |
| not checked, pressed | `ControlAltFillColorQuarternary` | `ControlStrongStrokeColorDisabled` | none |
| not checked, disabled | `ControlAltFillColorDisabled` | `ControlStrongStrokeColorDisabled` | none |
| checked, rest | `AccentFillColorDefault` | `AccentFillColorDefault` | `TextOnAccentFillColorPrimary`, 12 |
| checked, pointer over | `AccentFillColorSecondary` | `AccentFillColorSecondary` | `TextOnAccentFillColorPrimary`, 14 |
| checked, pressed | `AccentFillColorTertiary` | `AccentFillColorTertiary` | `TextOnAccentFillColorPrimary`, 10 |
| checked, disabled | `AccentFillColorDisabled` | `ControlFillColorTransparent` | `TextOnAccentFillColorDisabled`, 12 |

## Focus

The default focus outline around the circle and the label.

## Motion

Dot size: 167 ms.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus to the group and away from it. |
| Arrow keys | Move the focus and the selection to the next or the previous option of the group. |
| Space | Selects the option that has the focus. |

## UI Automation

Control type RadioButton. Patterns: Toggle, SelectionItem. The name is the text of the label. Give the group a name: put the options in a container that has `AutomationProperties.Name`, and show the same text as a label above the group.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.RadioButton` |
| ControlTheme | `{x:Type RadioButton}` in `Controls/RadioButton.xaml` |
| Template parts | `RootBorder`, `OuterEllipse`, `CheckOuterEllipse`, `CheckGlyph`, `PART_ContentPresenter` |
| Pseudo-classes | `:checked`, `:unchecked`, `:pointerover`, `:pressed`, `:disabled` |
| Properties | `GroupName`, `IsChecked` |
| Keys of the Fluent theme that the styles replace | `RadioButtonOuterEllipse*`, `RadioButtonCheckGlyph*`, `RadioButtonForeground*` |

## Difference from the Avalonia default

Avalonia default: circle outline `#99000000`, dot 8, accent `#0078D7`, the dot does not change size.

## Use in a view

```xml
<!-- snippet -->
<StackPanel AutomationProperties.Name="Uninstall mode">
  <TextBlock Classes="bodyStrong" Text="Uninstall mode" />
  <RadioButton GroupName="Mode" Content="Standard" IsChecked="True" />
  <RadioButton GroupName="Mode" Content="Quiet" />
</StackPanel>
```

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/RadioButton.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="RadioButton">
    <Setter Property="MinHeight" Value="{DynamicResource ControlHeight}" />
    <Setter Property="Padding" Value="8,0,0,0" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
    <Setter Property="Background" Value="Transparent" />
    <Setter Property="BorderBrush" Value="Transparent" />
  </Style>
  <Style Selector="RadioButton:unchecked /template/ ContentPresenter#PART_ContentPresenter, RadioButton:checked /template/ ContentPresenter#PART_ContentPresenter, RadioButton:pointerover /template/ ContentPresenter#PART_ContentPresenter, RadioButton:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>

  <!-- Not checked: circle 20, outline 1 -->
  <Style Selector="RadioButton:unchecked /template/ Ellipse#OuterEllipse">
    <Setter Property="Fill" Value="{DynamicResource ControlAltFillColorSecondaryBrush}" />
    <Setter Property="Stroke" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
    <Setter Property="StrokeThickness" Value="1" />
  </Style>
  <Style Selector="RadioButton:pointerover /template/ Ellipse#OuterEllipse">
    <Setter Property="Fill" Value="{DynamicResource ControlAltFillColorTertiaryBrush}" />
    <Setter Property="Stroke" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="RadioButton:pressed /template/ Ellipse#OuterEllipse">
    <Setter Property="Fill" Value="{DynamicResource ControlAltFillColorQuarternaryBrush}" />
    <Setter Property="Stroke" Value="{DynamicResource ControlStrongStrokeColorDisabledBrush}" />
  </Style>

  <!-- Checked: accent circle, white dot 12 (pointer over 14, pressed 10) -->
  <Style Selector="RadioButton:checked /template/ Ellipse#CheckOuterEllipse">
    <Setter Property="Fill" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="Stroke" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="StrokeThickness" Value="1" />
  </Style>
  <Style Selector="RadioButton:checked /template/ Ellipse#CheckGlyph">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
    <Setter Property="Stroke" Value="Transparent" />
    <Setter Property="Width" Value="12" />
    <Setter Property="Height" Value="12" />
  </Style>
  <Style Selector="RadioButton:pointerover /template/ Ellipse#CheckOuterEllipse">
    <Setter Property="Fill" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
    <Setter Property="Stroke" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="RadioButton:pointerover /template/ Ellipse#CheckGlyph">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
    <Setter Property="Stroke" Value="Transparent" />
    <Setter Property="Width" Value="14" />
    <Setter Property="Height" Value="14" />
  </Style>
  <Style Selector="RadioButton:pressed /template/ Ellipse#CheckOuterEllipse">
    <Setter Property="Fill" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
    <Setter Property="Stroke" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
  </Style>
  <Style Selector="RadioButton:pressed /template/ Ellipse#CheckGlyph">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
    <Setter Property="Stroke" Value="Transparent" />
    <Setter Property="Width" Value="10" />
    <Setter Property="Height" Value="10" />
  </Style>

  <!-- Disabled -->
  <Style Selector="RadioButton:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <Style Selector="RadioButton:disabled /template/ Ellipse#OuterEllipse">
    <Setter Property="Fill" Value="{DynamicResource ControlAltFillColorDisabledBrush}" />
    <Setter Property="Stroke" Value="{DynamicResource ControlStrongStrokeColorDisabledBrush}" />
  </Style>
  <Style Selector="RadioButton:disabled /template/ Ellipse#CheckOuterEllipse">
    <Setter Property="Fill" Value="{DynamicResource AccentFillColorDisabledBrush}" />
    <Setter Property="Stroke" Value="{DynamicResource ControlFillColorTransparentBrush}" />
  </Style>
  <Style Selector="RadioButton:disabled /template/ Ellipse#CheckGlyph">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorDisabledBrush}" />
    <Setter Property="Stroke" Value="Transparent" />
    <Setter Property="Width" Value="12" />
    <Setter Property="Height" Value="12" />
  </Style>
</Styles>
```
