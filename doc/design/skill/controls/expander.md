# Expander (Fluent 2: Accordion)

Sources: [Fluent 2: Accordion](https://fluent2.microsoft.design/components/web/react/core/accordion/usage), [Windows: Expander](https://learn.microsoft.com/windows/apps/develop/ui/controls/expander).

## When to use

Use an expander for a group of settings that most users do not need. The header says what is in the group. Do not put an expander in an expander.

## Anatomy

Header: a card with an outline on all sides, the title on the left and a chevron on the right. Content: a second card below the header, with an outline on its left, right and bottom sides, so that header and content together are one closed rectangle. Template parts: `ExpanderHeader` (a `ToggleButton`), `ExpanderContent`; in the header: `ToggleButtonBackground`, `PART_ContentPresenter`, `ExpandCollapseChevronBorder`, `ExpandCollapseChevron`.

## Sizes

| Property | Value |
|---|---|
| Header height | 48 |
| Header padding | 16,0,0,0 (the value of the Fluent theme; Expander.axaml sets it again, because the `ToggleButton` style sets 12,0) |
| Header text | Starts at the left, 16 from the outline; vertical centre |
| Content padding | 16 |
| Corner radius | 6; open: header 6,6,0,0 and content 0,0,6,6 |
| Outline | 1 |
| Chevron area | 32 |
| Indent of controls in the content | 0; align them with the header text |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Part | State | Fill | Outline | Text |
|---|---|---|---|---|
| header | rest | `CardBackgroundFillColorDefault` | `CardStrokeColorDefault` | `TextFillColorPrimary` |
| header | pointer over | `ControlFillColorSecondary` | `CardStrokeColorDefault` | `ControlTextFillColorActive` |
| header | pressed | `ControlFillColorTertiary` | `CardStrokeColorDefault` | `ControlTextFillColorPressed` |
| header | disabled | `ControlFillColorDisabled` | `CardStrokeColorDefault` | `TextFillColorDisabled` |
| content |  | `CardBackgroundFillColorSecondary` | `CardStrokeColorDefault` |  |

## Focus

The default focus outline around the header.

## Motion

The chevron turns (the motion of the Fluent theme). The content opens with no motion.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus to the header. |
| Space, Enter | Opens and closes the content. |

## UI Automation

Control type Group (Avalonia: Expander). Pattern: ExpandCollapse. The name is the header text.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.Expander` |
| ControlTheme | `{x:Type Expander}` in `Controls/Expander.xaml`; header themes `FluentExpanderToggleButtonUpTheme`, `...DownTheme`, `...LeftTheme`, `...RightTheme` |
| Pseudo-classes | `:expanded`, `:up`, `:down`, `:left`, `:right`; header: `:pointerover`, `:pressed`, `:disabled`, `:checked` |
| Keys of the Fluent theme that the styles replace | `ExpanderHeaderBackground*`, `ExpanderHeaderBorderBrush*`, `ExpanderHeaderForeground*`, `ExpanderContentBackground`, `ExpanderContentBorderBrush`, `ExpanderChevronForeground*` |

## Difference from the Avalonia default

Avalonia default: header fill `#CCFFFFFF`, radius 3, chevron in a box that fills on pointer over.

## Use in a view

```xml
<!-- snippet -->
<Expander Header="Advanced filters" Width="320">
  <StackPanel>
    <CheckBox Content="Show updates" />
    <CheckBox Content="Show protected items" />
  </StackPanel>
</Expander>
```

The header is a `ToggleButton`, so the styles of `ToggleButton` apply to it. Expander.axaml is after ToggleButton.axaml in Fluent2.axaml and sets back three things that the `ToggleButton` style changes: the accent fill of the checked state, the centred content (`HorizontalContentAlignment="Stretch"`, `VerticalContentAlignment="Center"`) and the padding (16,0,0,0). Without the alignment setters the header text is in the centre of the header. Keep this order.

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/Expander.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="Expander">
    <Setter Property="MinHeight" Value="48" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="Background" Value="{DynamicResource CardBackgroundFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource CardStrokeColorDefaultBrush}" />
    <Setter Property="Padding" Value="16" />
    <Setter Property="HorizontalAlignment" Value="Stretch" />
    <Setter Property="HorizontalContentAlignment" Value="Stretch" />
  </Style>
  <!-- The header is a card with an outline on all sides. -->
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader">
    <Setter Property="Background" Value="{DynamicResource CardBackgroundFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource CardStrokeColorDefaultBrush}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="MinHeight" Value="48" />
    <!-- The ToggleButton style centres its content and sets the button padding. The header text starts at the left. -->
    <Setter Property="HorizontalContentAlignment" Value="Stretch" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="Padding" Value="16,0,0,0" />
  </Style>
  <!-- The header is a ToggleButton. These setters remove the fill that the ToggleButton styles give to its content. -->
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:pointerover /template/ ContentPresenter#PART_ContentPresenter, Expander /template/ ToggleButton#ExpanderHeader:pressed /template/ ContentPresenter#PART_ContentPresenter, Expander /template/ ToggleButton#ExpanderHeader:disabled /template/ ContentPresenter#PART_ContentPresenter, Expander /template/ ToggleButton#ExpanderHeader:checked /template/ ContentPresenter#PART_ContentPresenter, Expander /template/ ToggleButton#ExpanderHeader:checked:pointerover /template/ ContentPresenter#PART_ContentPresenter, Expander /template/ ToggleButton#ExpanderHeader:checked:pressed /template/ ContentPresenter#PART_ContentPresenter, Expander /template/ ToggleButton#ExpanderHeader:checked:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="Transparent" />
    <Setter Property="BorderBrush" Value="Transparent" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:checked /template/ ContentPresenter#PART_ContentPresenter, Expander /template/ ToggleButton#ExpanderHeader:checked:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:pointerover /template/ Border#ToggleButtonBackground">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource CardStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:pressed /template/ Border#ToggleButtonBackground">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource CardStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPressedBrush}" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:disabled /template/ Border#ToggleButtonBackground">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource CardStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <!-- The chevron -->
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:not(:disabled) /template/ Path#ExpandCollapseChevron">
    <Setter Property="Stroke" Value="{DynamicResource ControlTextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:pointerover /template/ Path#ExpandCollapseChevron">
    <Setter Property="Stroke" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:disabled /template/ Path#ExpandCollapseChevron">
    <Setter Property="Stroke" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <Style Selector="Expander /template/ ToggleButton#ExpanderHeader:not(:disabled) /template/ Border#ExpandCollapseChevronBorder">
    <Setter Property="Background" Value="Transparent" />
    <Setter Property="BorderBrush" Value="Transparent" />
  </Style>
</Styles>
```
