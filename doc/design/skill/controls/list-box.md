# ListBox and rows (Fluent 2: List)

Sources: [Fluent 2: List](https://fluent2.microsoft.design/components/web/react/core/list/usage), [Windows: List view and grid view](https://learn.microsoft.com/windows/apps/develop/ui/controls/listview-and-gridview), [Windows: Item templates for list view](https://learn.microsoft.com/windows/apps/develop/ui/controls/item-templates-listview).

## When to use

Use a list box for a list of items that the user selects: the main list of a list and detail layout, a navigation pane, a list of options.
For a table, give each row a `Grid` with fixed column widths and put a header row with the same widths above the list (see SKILL.md, "List and detail").

## Anatomy

A row is a closed round rectangle. A row has no fill and no outline at rest. Pointer over: a fill. Selected: a fill and an accent outline of 1 on all four sides. Rows have a space of 4 between them.
`ListBoxItem` has one template part, `PART_ContentPresenter`.

## Sizes

| Property | Value |
|---|---|
| Row height | 40 (`RowHeight`) |
| Row radius | 6 |
| Row padding | 12,0 |
| Space between rows | 4 (margin 0,2 on each row, `RowGap`) |
| Outline of a selected row | 1 |
| List padding | 4,2 |
| Text | 14; secondary text 12 |
| Icon | 16; app icon 20 or 24 |
| Group header | 24 high, one letter, 12 semibold, no count |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| State | Fill | Outline | Text |
|---|---|---|---|
| rest | `SubtleFillColorTransparent` | none | `TextFillColorPrimary` |
| pointer over | `SubtleFillColorSecondary` | none | `ControlTextFillColorActive` |
| pressed | `SubtleFillColorTertiary` | none | `ControlTextFillColorActive` |
| selected | `SubtleFillColorSecondary` | `AccentFillColorDefault` | `ControlTextFillColorActive` |
| selected, pointer over | `SubtleFillColorTertiary` | `AccentFillColorDefault` | `ControlTextFillColorActive` |
| disabled | `SubtleFillColorTransparent` | none | `TextFillColorDisabled` |

## Focus

The default focus outline around the row that has the keyboard focus.

## Motion

Fill: 83 ms.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus to the list and away from it. The list is one tab stop. |
| Up, Down | Moves the focus and the selection. |
| Home, End, Page Up, Page Down | Moves by a page or to an end. |
| Space | Selects the row that has the focus. With `SelectionMode="Multiple,Toggle"`: changes the selection of the row. |
| Ctrl+A | Selects all rows (`SelectionMode="Multiple"`). |
| Shift+Up, Shift+Down | Extends the selection. |
| Enter | Opens the row. The view does this with a key binding. |
| Shift+F10, Menu key | Opens the context menu of the row. |

## UI Automation

Control type List; pattern Selection, Scroll. A row has the control type ListItem and the pattern SelectionItem. The name of a row is the text of its content when the content is a string. When the content is a data template, set `AutomationProperties.Name` on the `ListBoxItem` with a style: `<Setter Property="AutomationProperties.Name" Value="{Binding Name}" />`. Set `AutomationProperties.Name` on the list.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.ListBox`, `Avalonia.Controls.ListBoxItem` |
| ControlTheme | `{x:Type ListBox}` in `Controls/ListBox.xaml`, `{x:Type ListBoxItem}` in `Controls/ListBoxItem.xaml` |
| Template parts | `ListBox`: `border`, `PART_ScrollViewer`, `PART_ItemsPresenter`. `ListBoxItem`: `PART_ContentPresenter`. |
| Pseudo-classes | item: `:selected`, `:pointerover`, `:pressed`, `:disabled`, `:focus-visible` |
| Properties | `SelectionMode`, `ItemsPanel` (a `VirtualizingStackPanel` is the default) |
| Keys of the Fluent theme that the styles replace | `SystemControlHighlightListAccentLowBrush`, `SystemControlHighlightListAccentMediumBrush`, `SystemControlHighlightListAccentHighBrush`, `SystemControlHighlightListLowBrush`, `SystemControlHighlightListMediumBrush` |

## Difference from the Avalonia default

Avalonia default: row padding 12,9,12,12 (height from the text), square corners, no space between rows; selected row is an accent fill at 40% (60% on pointer over, 70% pressed); focus outline is a black rectangle.

## Use in a view

```xml
<!-- snippet -->
<ListBox Width="320" SelectedIndex="0" AutomationProperties.Name="Applications">
  <ListBoxItem AutomationProperties.Name="7-Zip, verified">
    <Grid ColumnDefinitions="*,Auto" ColumnSpacing="12">
      <TextBlock Text="7-Zip 24.08" VerticalAlignment="Center" TextTrimming="CharacterEllipsis" />
      <Border Grid.Column="1" Classes="badge success"><TextBlock Text="Verified" /></Border>
    </Grid>
  </ListBoxItem>
  <ListBoxItem AutomationProperties.Name="Notepad++, not signed">
    <Grid ColumnDefinitions="*,Auto" ColumnSpacing="12">
      <TextBlock Text="Notepad++ 8.6" VerticalAlignment="Center" TextTrimming="CharacterEllipsis" />
      <Border Grid.Column="1" Classes="badge caution"><TextBlock Text="Not signed" /></Border>
    </Grid>
  </ListBoxItem>
</ListBox>
```

Give a row `HorizontalContentAlignment="Stretch"` when its content has columns. Keep the default `VirtualizingStackPanel` for a long list.
Windows 11 shows an accent bar on the left edge of a selected row. The owner rule replaces it with the outline (see open-points.md, O-01).
Windows 11 puts no space between rows (the space is inside the row). This skill puts 4 between rows so that each row is a separate rectangle.

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/ListBox.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="ListBox">
    <Setter Property="Background" Value="Transparent" />
    <Setter Property="BorderThickness" Value="0" />
    <Setter Property="Padding" Value="4,2" />
  </Style>

  <!-- A row is a closed round rectangle: fill on pointer over, fill and accent outline on all sides when selected. -->
  <Style Selector="ListBoxItem">
    <Setter Property="MinHeight" Value="{DynamicResource RowHeight}" />
    <Setter Property="Padding" Value="12,0" />
    <Setter Property="Margin" Value="{DynamicResource RowGap}" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="ListBoxItem:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTertiaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:selected /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:selected:not(:focus) /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:selected:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:selected:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
</Styles>
```
