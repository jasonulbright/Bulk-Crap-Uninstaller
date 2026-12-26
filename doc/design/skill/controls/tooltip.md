# ToolTip

Sources: [Fluent 2: Tooltip](https://fluent2.microsoft.design/components/web/react/core/tooltip/usage), [Windows: Tooltips](https://learn.microsoft.com/windows/apps/develop/ui/controls/tooltips).

## When to use

Use a tooltip to give the name of a button that shows only an icon, and to give the full text of a label that ends with an ellipsis.
Do not put information in a tooltip that the user must have: Avalonia shows a tooltip only for the pointer, so a keyboard user and a touch user do not see it.

## Anatomy

A small flyout surface with an outline on all sides. Template part: `PART_LayoutRoot`.

## Sizes

| Property | Value |
|---|---|
| Corner radius | 4 (`ToolTipCornerRadius`) |
| Padding | 9,6,9,8 |
| Text | 12 (`FontSizeCaption`) |
| Maximum width | 320; the text goes to the next line |
| Outline | 1 |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Part | Fill | Outline | Text |
|---|---|---|---|
| tooltip | `FlyoutSolidBackgroundFillColor` | `SurfaceStrokeColorFlyout` | `TextFillColorPrimary` |

## Focus

Not applicable.

## Motion

The Fluent theme fades the tooltip in 150 ms. The skill keeps this.

## Keyboard

| Key | Action |
|---|---|
| (none) | Avalonia 11.3 shows a tooltip only for the pointer. Keyboard focus does not show it (see open-points.md, O-12). |

## UI Automation

A tooltip is not a name. A screen reader reads `AutomationProperties.Name` and can read `AutomationProperties.HelpText`. For a button that shows only an icon, set `AutomationProperties.Name` and `ToolTip.Tip` to the same text.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.ToolTip`; attached properties `ToolTip.Tip`, `ToolTip.Placement`, `ToolTip.ShowDelay` |
| ControlTheme | `{x:Type ToolTip}` in `Controls/ToolTip.xaml` |
| Template parts | `PART_LayoutRoot` |
| Pseudo-classes | `:open` |
| Keys of the Fluent theme that the styles replace | `ToolTipBackground`, `ToolTipBorderBrush`, `ToolTipForeground`, `ToolTipBorderThemePadding`, `ToolTipContentMaxWidth` |

## Difference from the Avalonia default

Avalonia default: radius 5 (`OverlayCornerRadius`), padding 8,5,8,7, fill `#F2F2F2`, outline black at 14%.

## Use in a view

```xml
<!-- snippet -->
<Button Classes="subtle icon" AutomationProperties.Name="Refresh" ToolTip.Tip="Refresh (F5)">
  <TextBlock Classes="icon" Text="&#xE72C;" />
</Button>
```

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/ToolTip.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="ToolTip">
    <Setter Property="Background" Value="{DynamicResource FlyoutSolidBackgroundFillColorBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SurfaceStrokeColorFlyoutBrush}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
    <Setter Property="CornerRadius" Value="{DynamicResource ToolTipCornerRadius}" />
    <Setter Property="Padding" Value="9,6,9,8" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeCaption}" />
    <Setter Property="MaxWidth" Value="320" />
  </Style>
</Styles>
```
