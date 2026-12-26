# TextBox (Fluent 2: Input, SearchBox)

Sources: [Fluent 2: Input](https://fluent2.microsoft.design/components/web/react/core/input/usage), [Fluent 2: SearchBox](https://fluent2.microsoft.design/components/web/react/core/searchbox/usage), [Windows: Text box](https://learn.microsoft.com/windows/apps/develop/ui/controls/text-box).

## When to use

Use a text box for one line of text. A text box has a visible label above it or on its left. A search box has the placeholder "Search" and a search icon, and it does not need a visible label.

## Anatomy

A fill with an outline of 1 on all sides. The bottom edge of the outline is stronger. With the focus, the bottom edge is an accent line of 2 px; the other three sides stay.
Template parts: `PART_BorderElement` (fill and outline), `PART_Watermark` (placeholder), `PART_FloatingWatermark`, `PART_TextPresenter`, `PART_ScrollViewer`.

## Sizes

| Property | Value |
|---|---|
| Height | 32 |
| Padding | 10,0,6,0 (`TextControlPadding`) |
| Corner radius | 4 |
| Outline | 1; bottom edge 2 with the focus |
| Text | 14 |
| Placeholder | 14, TextFillColorSecondary, opacity 1 |
| Minimum width | the width of the longest usual value; 120 or more |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| State | Fill | Outline | Text |
|---|---|---|---|
| rest | `ControlFillColorDefault` | `TextControlElevationBorder` | `TextFillColorPrimary` |
| pointer over | `ControlFillColorInputHover` | `TextControlElevationBorder` | `TextFillColorPrimary` |
| focus | `ControlFillColorInputActive` | `TextControlElevationBorderFocused`, bottom 2 | `TextFillColorPrimary` |
| disabled | `ControlFillColorDisabled` | `ControlStrokeColorDefault` | `TextFillColorDisabled` |
| error | the fill of the state | `SystemFillColorCritical` | `TextFillColorPrimary` |
| selected text | `AccentFillColorDefault` |  | `TextOnAccentFillColorPrimary` |

## Focus

The accent line on the bottom edge and the caret show the focus. A text box has no focus outline (`:focus-visible` adorner) in the Fluent theme.

## Motion

None.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus. |
| Ctrl+A, Ctrl+C, Ctrl+X, Ctrl+V, Ctrl+Z | Edit commands. |
| Esc in a search box | Clears the text. The view model does this; the control does not. |
| Ctrl+F or Ctrl+E | Moves the focus to the search box of the window (`HotKey` or a key binding of the window). |

## UI Automation

Control type Edit. Pattern: Value. Set `AutomationProperties.Name` or `AutomationProperties.LabeledBy`: the placeholder is not a name. For an error, the message is text below the box; the color of the outline alone is not sufficient.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.TextBox` |
| ControlTheme | `{x:Type TextBox}` in `Controls/TextBox.xaml` |
| Template parts | `PART_BorderElement`, `PART_Watermark`, `PART_FloatingWatermark`, `PART_TextPresenter`, `PART_ScrollViewer`, `PART_InnerDockPanel` |
| Pseudo-classes | `:pointerover`, `:focus`, `:disabled`, `:error`, `:empty` |
| Classes of the Fluent theme | `clearButton` (a clear button while the box has the focus and text), `revealPasswordButton` |
| Properties | `Watermark`, `InnerLeftContent`, `InnerRightContent`, `SelectionBrush`, `CaretBrush` |
| Keys of the Fluent theme that the styles replace | `TextControlBackground*`, `TextControlBorderBrush*`, `TextControlForeground*`, `TextControlPlaceholderForeground*`. Metrics.axaml sets `TextControlPlaceholderOpacity` to 1. |

## Difference from the Avalonia default

Avalonia default: outline `#99000000` on all sides, an accent outline of 2 px on all four sides with the focus, radius 3, placeholder opacity 0.5, disabled fill `#33000000`.

## Use in a view

```xml
<!-- snippet -->
<StackPanel Spacing="8" Width="240">
  <TextBox Classes="clearButton" Watermark="Search" AutomationProperties.Name="Search applications">
    <TextBox.InnerLeftContent>
      <TextBlock Classes="icon secondary" Text="&#xE721;" Margin="10,0,0,0" VerticalAlignment="Center" />
    </TextBox.InnerLeftContent>
  </TextBox>
  <TextBlock x:Name="PathLabel" Text="Install location" />
  <TextBox AutomationProperties.LabeledBy="{Binding #PathLabel}" />
</StackPanel>
```

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/TextBox.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="TextBox">
    <Setter Property="MinHeight" Value="{DynamicResource ControlHeight}" />
    <Setter Property="Padding" Value="{DynamicResource TextControlPadding}" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="Background" Value="{DynamicResource ControlFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource TextControlElevationBorderBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
    <Setter Property="CaretBrush" Value="{DynamicResource TextFillColorPrimaryBrush}" />
    <Setter Property="SelectionBrush" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="SelectionForegroundBrush" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="TextBox /template/ TextBlock#PART_Watermark, TextBox /template/ TextBlock#PART_FloatingWatermark">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorSecondaryBrush}" />
  </Style>

  <Style Selector="TextBox:pointerover">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="TextBox:pointerover /template/ Border#PART_BorderElement">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorInputHoverBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource TextControlElevationBorderBrush}" />
  </Style>
  <Style Selector="TextBox:pointerover /template/ TextBlock#PART_Watermark">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorSecondaryBrush}" />
  </Style>

  <!-- Focus: the fill of an active input and an accent line of 2 px on the bottom edge. The outline stays closed. -->
  <Style Selector="TextBox:focus">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="TextBox:focus /template/ Border#PART_BorderElement">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorInputActiveBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource TextControlElevationBorderFocusedBrush}" />
    <Setter Property="BorderThickness" Value="1,1,1,2" />
  </Style>
  <Style Selector="TextBox:focus /template/ TextBlock#PART_Watermark">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorSecondaryBrush}" />
  </Style>

  <Style Selector="TextBox:disabled">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <Style Selector="TextBox:disabled /template/ Border#PART_BorderElement">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="TextBox:disabled /template/ TextBlock#PART_Watermark, TextBox:disabled /template/ TextBlock#PART_FloatingWatermark">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>

  <Style Selector="TextBox:error /template/ Border#PART_BorderElement">
    <Setter Property="BorderBrush" Value="{DynamicResource SystemFillColorCriticalBrush}" />
  </Style>
</Styles>
```
