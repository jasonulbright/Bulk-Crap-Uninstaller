# ProgressBar and spinner

Sources: [Fluent 2: ProgressBar](https://fluent2.microsoft.design/components/web/react/core/progressbar/usage), [Fluent 2: Spinner](https://fluent2.microsoft.design/components/web/react/core/spinner/usage), [Windows: Progress controls](https://learn.microsoft.com/windows/apps/develop/ui/controls/progress-controls).

## When to use

Use a determinate progress bar when the application knows how much work is done. Use `IsIndeterminate="True"` when it does not.
Put a text next to the bar that says what the application does, for example "Uninstalling 3 of 12". The text gives the state; the bar supports it.
Avalonia 11.3 has no spinner (ProgressRing) control. For a short wait in a small area, use an indeterminate progress bar of the width of that area (see open-points.md, O-09).

## Anatomy

Track: a line of 4 with round ends. Indicator: the accent part. Template parts: `ProgressBarRoot`, `PART_Indicator`, `IndeterminateProgressBarIndicator`, `IndeterminateProgressBarIndicator2`.

## Sizes

| Property | Value |
|---|---|
| Height | 4 |
| Corner radius | 2 |
| Minimum width | 200 (the value of the Fluent theme) |
| Space between bar and text | 8 |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Class | Track | Indicator |
|---|---|---|
| (none) | `ControlTrackFillColorDefault` | `AccentFillColorDefault` |
| paused | `ControlTrackFillColorDefault` | `SystemFillColorCaution` |
| error | `ControlTrackFillColorDefault` | `SystemFillColorCritical` |

## Focus

Not applicable: a progress bar does not take the focus.

## Motion

The indeterminate motion is the motion of the Fluent theme.

## Keyboard

| Key | Action |
|---|---|

## UI Automation

Control type ProgressBar. Pattern: RangeValue. Set `AutomationProperties.Name`, for example "Uninstall progress". For a change of the status text, set `AutomationProperties.LiveSetting="Polite"` on the text.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.ProgressBar` |
| ControlTheme | `{x:Type ProgressBar}` in `Controls/ProgressBar.xaml` |
| Template parts | see Anatomy |
| Pseudo-classes | `:horizontal`, `:vertical`, `:indeterminate` |
| Classes of this skill | `paused`, `error` |
| Properties | `Value`, `Minimum`, `Maximum`, `IsIndeterminate`, `ShowProgressText` |

## Difference from the Avalonia default

Avalonia default: height 4, radius 3, track `#33000000`, accent `#0078D7`. Windows 11 has a track of 1 and an indicator of 3; this skill uses one height of 4 for both (see open-points.md, O-10).

## Use in a view

```xml
<!-- snippet -->
<StackPanel Spacing="8" Width="240">
  <TextBlock Text="Uninstalling 3 of 12" AutomationProperties.LiveSetting="Polite" />
  <ProgressBar Minimum="0" Maximum="12" Value="3" AutomationProperties.Name="Uninstall progress" />
  <ProgressBar IsIndeterminate="True" AutomationProperties.Name="Loading" />
</StackPanel>
```

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/ProgressBar.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="ProgressBar">
    <Setter Property="Foreground" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="Background" Value="{DynamicResource ControlTrackFillColorDefaultBrush}" />
    <Setter Property="BorderThickness" Value="0" />
    <Setter Property="CornerRadius" Value="2" />
  </Style>
  <Style Selector="ProgressBar:horizontal">
    <Setter Property="MinHeight" Value="4" />
    <Setter Property="Height" Value="4" />
  </Style>
  <Style Selector="ProgressBar:vertical">
    <Setter Property="MinWidth" Value="4" />
    <Setter Property="Width" Value="4" />
  </Style>
  <Style Selector="ProgressBar /template/ Border#PART_Indicator">
    <Setter Property="CornerRadius" Value="2" />
  </Style>
  <!-- The state has a text next to the bar. The color only supports the text. -->
  <Style Selector="ProgressBar.paused">
    <Setter Property="Foreground" Value="{DynamicResource SystemFillColorCautionBrush}" />
  </Style>
  <Style Selector="ProgressBar.error">
    <Setter Property="Foreground" Value="{DynamicResource SystemFillColorCriticalBrush}" />
  </Style>
</Styles>
```
