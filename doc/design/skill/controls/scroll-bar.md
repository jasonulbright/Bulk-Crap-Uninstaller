# ScrollBar and ScrollViewer

Sources: [Windows: Scroll viewer controls](https://learn.microsoft.com/windows/apps/develop/ui/controls/scroll-controls).

## When to use

A list and a pane that can be longer than their area are in a `ScrollViewer` (a `ListBox` has one). Do not set `AllowAutoHide="False"`: the thin bar that becomes wide on pointer over is the Windows 11 behavior.

## Anatomy

A thin thumb at rest. With the pointer over the bar: a wide thumb, a track and two arrow buttons. Template parts: `Root`, `TrackRect`, `thumb`, line buttons, page buttons.

## Sizes

| Property | Value |
|---|---|
| Width of the bar | 12 (`ScrollBarSize`) |
| Thumb | thin at rest, wide with the pointer over the bar. The Fluent theme sets both with a scale transform; the skill keeps them. |
| Space for the bar | The bar is on top of the content. Give a list a right padding of 12 or more when the content at the right edge must stay clear. |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Part | State | Fill |
|---|---|---|
| thumb | all but disabled | `ControlStrongFillColorDefault` |
| thumb | disabled | `ControlStrongFillColorDisabled` |
| track | pointer over the bar | `FlyoutSolidBackgroundFillColor`; outline `SurfaceStrokeColorFlyout` |

## Focus

Not applicable: the scroll bar does not take the focus. The content scrolls with the keys.

## Motion

The motion of the Fluent theme (100 ms).

## Keyboard

| Key | Action |
|---|---|
| Up, Down, Page Up, Page Down, Home, End | Scroll the content that has the focus. |
| Mouse wheel | Scrolls. |

## UI Automation

`ScrollViewer`: control type Pane, pattern Scroll. `ScrollBar`: control type ScrollBar.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.Primitives.ScrollBar`, `Avalonia.Controls.ScrollViewer` |
| ControlTheme | `{x:Type ScrollBar}` in `Controls/ScrollBar.xaml`; thumb theme `FluentScrollBarThumb` |
| Pseudo-classes | `:vertical`, `:horizontal`, `:disabled`; property selector `[IsExpanded=true]` |
| Keys of the Fluent theme that the styles replace | `ScrollBarSize` (16 to 12), `ScrollBarPanningThumbBackground`, `ScrollBarThumbFillPointerOver`, `ScrollBarThumbFillPressed`, `ScrollBarTrackFill` |

## Difference from the Avalonia default

Avalonia default: bar width 16, thumb `#7A7A7A`, track `#E6E6E6` at 90%.

## Use in a view

```xml
<!-- snippet -->
<ScrollViewer Height="120" Width="240">
  <StackPanel>
    <TextBlock Text="Line 1" Height="40" />
    <TextBlock Text="Line 2" Height="40" />
    <TextBlock Text="Line 3" Height="40" />
    <TextBlock Text="Line 4" Height="40" />
  </StackPanel>
</ScrollViewer>
```

A scroll viewer in a card (a filter pane, a details pane): the bar is on top of the right edge of the content, so it covers a switch at the right edge of a setting row. Let the scroll viewer go 12 into the padding of the card, and keep 12 free in its content. The bar is then in the padding of the card, and the content keeps its distance of 16 to the edge of the card.

```xml
<!-- snippet -->
<Border Classes="card" Width="256">
  <ScrollViewer Margin="{DynamicResource MarginScrollEdge}">
    <StackPanel Margin="{DynamicResource PadRightMD}">
      <TextBlock Text="Content" />
    </StackPanel>
  </ScrollViewer>
</Border>
```

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/ScrollBar.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Styles.Resources>
    <!-- The Fluent theme reads this key for the thickness of a scroll bar. -->
    <x:Double x:Key="ScrollBarSize">12</x:Double>
  </Styles.Resources>
  <Style Selector="ScrollBar:vertical /template/ Thumb, ScrollBar:horizontal /template/ Thumb">
    <Setter Property="Background" Value="{DynamicResource ControlStrongFillColorDefaultBrush}" />
  </Style>
  <Style Selector="ScrollBar /template/ Thumb:pointerover /template/ Border">
    <Setter Property="Background" Value="{DynamicResource ControlStrongFillColorDefaultBrush}" />
  </Style>
  <Style Selector="ScrollBar /template/ Thumb:pressed /template/ Border">
    <Setter Property="Background" Value="{DynamicResource ControlStrongFillColorDefaultBrush}" />
  </Style>
  <Style Selector="ScrollBar:disabled /template/ Thumb /template/ Border">
    <Setter Property="Background" Value="{DynamicResource ControlStrongFillColorDisabledBrush}" />
  </Style>
  <!-- The track shows when the pointer is over the bar. -->
  <Style Selector="ScrollBar[IsExpanded=true] /template/ Rectangle#TrackRect">
    <Setter Property="Fill" Value="{DynamicResource FlyoutSolidBackgroundFillColorBrush}" />
    <Setter Property="Stroke" Value="{DynamicResource SurfaceStrokeColorFlyoutBrush}" />
  </Style>
</Styles>
```
