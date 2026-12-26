# ListBox and rows (Fluent 2: List)

Sources: [Fluent 2: List](https://fluent2.microsoft.design/components/web/react/core/list/usage), [Windows: List view and grid view](https://learn.microsoft.com/windows/apps/develop/ui/controls/listview-and-gridview), [Windows: Item templates for list view](https://learn.microsoft.com/windows/apps/develop/ui/controls/item-templates-listview).

## When to use

Use a list box for a list of items that the user selects: the main list of a list and detail layout, a navigation pane, a list of options.
For a table, give each row a `Grid` with fixed column widths and put a header row with the same widths above the list (see SKILL.md, "List and detail").

## Anatomy

A row is a round rectangle of radius 4. A row has no fill at rest. Pointer over: a fill. Selected: a fill and the accent selection indicator on the left edge. Rows have no space between them.
`ListBoxItem` has one template part in the Fluent theme, `PART_ContentPresenter`. The style replaces the template and adds `SelectionPill`, a `Border` that is visible when the row is selected.

## Sizes

| Property | Value |
|---|---|
| Row height | 40 (`RowHeight`) |
| Row radius | 4 |
| Row padding | 12,0 |
| Space between rows | 0 (`RowGap` is 0; the space is inside the row) |
| Selection pill | 3 x 16, radius 1.5, left edge, centered vertically (`AccentFillColorDefault`) |
| List padding | 4,2 |
| Text | 14; secondary text 12 |
| Icon | 16; app icon 20 or 24 |
| Group header | 24 high, one letter, 12, regular weight, no count |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| State | Fill | Outline | Text |
|---|---|---|---|
| rest | `SubtleFillColorTransparent` | none | `TextFillColorPrimary`; secondary text `TextFillColorSecondary` |
| pointer over | `SubtleFillColorSecondary` | none | `ControlTextFillColorActive` |
| pressed | `SubtleFillColorTertiary` | none | `ControlTextFillColorActive` |
| selected | `SubtleFillColorSecondary` | pill `AccentFillColorDefault` | `ControlTextFillColorActive`; secondary text (also on pointer over and pressed) `ControlGlyphFillColorActive` |
| selected, pointer over | `SubtleFillColorTertiary` | pill `AccentFillColorDefault` | `ControlTextFillColorActive` |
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
| Template parts | `ListBox`: `border`, `PART_ScrollViewer`, `PART_ItemsPresenter`. `ListBoxItem`: `PART_ContentPresenter`; the style template adds `SelectionPill`. |
| Pseudo-classes | item: `:selected`, `:pointerover`, `:pressed`, `:disabled`, `:focus-visible` |
| Properties | `SelectionMode`, `ItemsPanel` (a `VirtualizingStackPanel` is the default) |
| Keys of the Fluent theme that the styles replace | `SystemControlHighlightListAccentLowBrush`, `SystemControlHighlightListAccentMediumBrush`, `SystemControlHighlightListAccentHighBrush`, `SystemControlHighlightListLowBrush`, `SystemControlHighlightListMediumBrush` |

## Difference from the Avalonia default

Avalonia default: row padding 12,9,12,12 (height from the text), square corners, no space between rows; selected row is an accent fill at 40% (60% on pointer over, 70% pressed); focus outline is a black rectangle.

## Use in a view

```xml
<!-- snippet -->
<ListBox Width="360" SelectedIndex="1" AutomationProperties.Name="Applications">
  <ListBoxItem Classes="header"><TextBlock Classes="groupHeader" Text="7" /></ListBoxItem>
  <ListBoxItem AutomationProperties.Name="7-Zip, 5.6 MB, verified">
    <Grid ColumnDefinitions="*,Auto,Auto" ColumnSpacing="12">
      <TextBlock Classes="label" Text="7-Zip 24.08" />
      <TextBlock Grid.Column="1" Classes="caption secondary" Text="5.6 MB" VerticalAlignment="Center" />
      <Border Grid.Column="2" Classes="badge success"><TextBlock Text="Verified" /></Border>
    </Grid>
  </ListBoxItem>
  <ListBoxItem Classes="header"><TextBlock Classes="groupHeader" Text="N" /></ListBoxItem>
  <ListBoxItem AutomationProperties.Name="Notepad++, 14.2 MB, not signed">
    <Grid ColumnDefinitions="*,Auto,Auto" ColumnSpacing="12">
      <TextBlock Classes="label" Text="Notepad++ 8.6" />
      <TextBlock Grid.Column="1" Classes="caption secondary" Text="14.2 MB" VerticalAlignment="Center" />
      <Border Grid.Column="2" Classes="badge caution"><TextBlock Text="Not signed" /></Border>
    </Grid>
  </ListBoxItem>
</ListBox>
```

Group header in a list: a `ListBoxItem` with the class `header` that holds a `TextBlock.groupHeader`. The class sets `Focusable="False"`, `IsHitTestVisible="False"`, `MinHeight="0"`, `Padding="0"`, `Margin="0"` and `BorderThickness="0"`. Result: the header is 24 high (not 40, and with no second padding around the text), the pointer cannot select it, and the Up and Down keys go past it. When the list has an `ItemsSource`, add the class to the container in a handler of the `ContainerPrepared` event of the `ListBox`, and remove it in `ContainerClearing`, because the list uses a container again for another item.
Limit: Ctrl+A in a list with `SelectionMode="Multiple"` selects each item, also a header item. The view model must ignore header items in its selection.
Secondary text in a row has the classes `caption secondary` and no `Foreground` of its own. The row styles give it the color for each state.

Give a row `HorizontalContentAlignment="Stretch"` when its content has columns. Keep the default `VirtualizingStackPanel` for a long list.
A selected row shows the stock Windows 11 selection indicator: an accent pill (3 x 16, radius 1.5) on its left edge, with the fill (see open-points.md, O-01).
Windows 11 puts no space between rows (the space is inside the row). The baseline keeps that: no space between rows.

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

  <!-- A row is a round rectangle: fill on pointer over; fill and the accent selection pill on the left edge when selected. -->
  <Style Selector="ListBoxItem">
    <Setter Property="MinHeight" Value="{DynamicResource RowHeight}" />
    <Setter Property="Padding" Value="12,0" />
    <Setter Property="Margin" Value="{DynamicResource RowGap}" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="BorderThickness" Value="0" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
    <!-- The template adds the selection pill (3 x 16, radius 1.5) as a child of the item. It shows when the item is selected. -->
    <Setter Property="Template">
      <ControlTemplate>
        <Panel>
          <ContentPresenter Name="PART_ContentPresenter"
                            Background="{TemplateBinding Background}"
                            BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="{TemplateBinding BorderThickness}"
                            CornerRadius="{TemplateBinding CornerRadius}"
                            ContentTemplate="{TemplateBinding ContentTemplate}"
                            Content="{TemplateBinding Content}"
                            Padding="{TemplateBinding Padding}"
                            HorizontalContentAlignment="{TemplateBinding HorizontalContentAlignment}"
                            VerticalContentAlignment="{TemplateBinding VerticalContentAlignment}" />
          <Border Name="SelectionPill" Width="3" Height="16" CornerRadius="1.5"
                  HorizontalAlignment="Left" VerticalAlignment="Center"
                  Background="{DynamicResource AccentFillColorDefaultBrush}"
                  IsVisible="False" IsHitTestVisible="False" />
        </Panel>
      </ControlTemplate>
    </Setter>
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
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:selected /template/ Border#SelectionPill">
    <Setter Property="IsVisible" Value="True" />
  </Style>
  <Style Selector="ListBoxItem:selected:not(:focus) /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:selected:pointerover /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTertiaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:selected:pressed /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <!--
    Secondary text in a row. The fill of these states is the highlight color in a contrast theme,
    so the secondary text takes the color that goes with that fill.
  -->
  <Style Selector="ListBoxItem:pointerover TextBlock.secondary, ListBoxItem:pressed TextBlock.secondary, ListBoxItem:selected TextBlock.secondary">
    <Setter Property="Foreground" Value="{DynamicResource ControlGlyphFillColorActiveBrush}" />
  </Style>
  <Style Selector="ListBoxItem:disabled TextBlock.secondary">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <!--
    Header item: a group header that is an item of the list. It takes no focus, no pointer input and no selection,
    and it has no row padding, so the TextBlock.groupHeader in it keeps its own height of 24.
  -->
  <Style Selector="ListBoxItem.header">
    <Setter Property="Focusable" Value="False" />
    <Setter Property="IsHitTestVisible" Value="False" />
    <Setter Property="MinHeight" Value="0" />
    <Setter Property="Padding" Value="0" />
    <Setter Property="Margin" Value="0" />
    <Setter Property="BorderThickness" Value="0" />
  </Style>
  <Style Selector="ListBoxItem:disabled /template/ ContentPresenter#PART_ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
</Styles>
```
