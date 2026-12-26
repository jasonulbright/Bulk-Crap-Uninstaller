# ComboBox (Fluent 2: Dropdown, Combobox, Select)

Sources: [Fluent 2: Dropdown](https://fluent2.microsoft.design/components/web/react/core/dropdown/usage), [Fluent 2: Combobox](https://fluent2.microsoft.design/components/web/react/core/combobox/usage), [Fluent 2: Select](https://fluent2.microsoft.design/components/web/react/core/select/usage), [Windows: Combo box](https://learn.microsoft.com/windows/apps/develop/ui/controls/combo-box).

## When to use

Use a combo box for one choice from a list of more than five options, or when there is no room for radio buttons. Fluent 2 has three web components for this (Dropdown, Combobox, Select). On the desktop all three are the `ComboBox` control: `IsEditable="False"` is a Dropdown or a Select, `IsEditable="True"` is a Combobox.

## Anatomy

Closed: the same fill and outline as a standard button, the selected text on the left, a chevron on the right.
Open: a list on a flyout surface below the control. The list has an outline on all sides and radius 8. Each item is a round rectangle of radius 4. The selected item has a fill and the accent selection indicator on its left edge.
Template parts: `Background` (fill and outline), `HighlightBackground` (keyboard focus), `ContentPresenter`, `PlaceholderTextBlock`, `DropDownGlyph`, `DropDownOverlay`, `PART_EditableTextBox`, `PART_Popup`, `PopupBorder`, `PART_ItemsPresenter`. The item style replaces the template of `ComboBoxItem` (`PART_ContentPresenter` and `SelectionPill`).

## Sizes

| Property | Value |
|---|---|
| Height | 32 |
| Padding | 12,0,0,0 |
| Corner radius | 4 |
| Outline | 1 |
| Chevron | 12, in a column of 32 |
| Text | 14 |
| List: radius | 8 (`OverlayCornerRadius`) |
| List: padding | 0,2 |
| Item: height | 32 (`MenuItemHeight`) |
| Item: margin | 4,2 |
| Item: padding | 11,0 |
| Item: radius | 4 |
| Width | Stretch to the width of its column (`HorizontalAlignment="Stretch"`). The width of a combo box that takes its width from its content changes with the selected item, so do not use that in a pane or a form. |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Part | State | Fill | Outline | Text or glyph |
|---|---|---|---|---|
| control | rest | `ControlFillColorDefault` | `ControlElevationBorder` | `ControlTextFillColorPrimary`; chevron `ControlGlyphFillColorDefault` |
| control | pointer over | `ControlFillColorSecondary` | `ControlElevationBorder` | `ControlTextFillColorActive`; chevron `ControlGlyphFillColorActive` |
| control | pressed | `ControlFillColorTertiary` | `ControlStrokeColorDefault` | `ControlTextFillColorPressed` |
| control | disabled | `ControlFillColorDisabled` | `ControlStrokeColorDefault` | `TextFillColorDisabled` |
| control | error | the fill of the state | `SystemFillColorCritical` |  |
| placeholder | all |  |  | `TextFillColorSecondary` |
| list | open | `FlyoutSolidBackgroundFillColor` | `SurfaceStrokeColorFlyout` |  |
| item | rest | `SubtleFillColorTransparent` | none | `TextFillColorPrimary` |
| item | pointer over | `SubtleFillColorSecondary` | none | `ControlTextFillColorActive` |
| item | pressed | `SubtleFillColorTertiary` | none | `ControlTextFillColorPressed` |
| item | selected | `SubtleFillColorSecondary` | pill `AccentFillColorDefault` | `ControlTextFillColorActive` |
| item | selected, pointer over | `SubtleFillColorTertiary` | pill `AccentFillColorDefault` | `ControlTextFillColorActive` |
| item | disabled | `SubtleFillColorTransparent` | none | `TextFillColorDisabled` |

## Focus

An outline of 2 px (`FocusStrokeColorOuter`) on the edge of the control. The Fluent theme uses the part `HighlightBackground` for the keyboard focus of a combo box; the style makes this part a transparent outline. The Fluent theme fills it with the accent color at 40%.

## Motion

Fill: 83 ms. The list opens with no motion (see open-points.md, O-11).

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus. |
| F4, Alt+Down, Alt+Up | Opens and closes the list. |
| Space, Enter | Opens the list. In the open list: selects the item and closes the list. |
| Up, Down | Selects the previous or the next item. The list can be closed. |
| Home, End | Selects the first or the last item. |
| Esc | Closes the list. |
| A letter | Selects the next item that starts with the letter (`IsTextSearchEnabled="True"`). |

## UI Automation

Control type ComboBox. Patterns: ExpandCollapse, Selection; Value when it is editable. An item has the control type ListItem (`ComboBoxItem`) and the pattern SelectionItem. Set `AutomationProperties.Name` or `LabeledBy`: the selected value is not a name.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.ComboBox`, `Avalonia.Controls.ComboBoxItem` |
| ControlTheme | `{x:Type ComboBox}` in `Controls/ComboBox.xaml`, `{x:Type ComboBoxItem}` in `Controls/ComboBoxItem.xaml` |
| Template parts | see Anatomy. `ComboBoxItem` has one part, `PART_ContentPresenter`. |
| Pseudo-classes | `:pointerover`, `:pressed`, `:disabled`, `:focus-visible`, `:dropdownopen`, `:error`; item: `:selected`, `:pointerover`, `:pressed`, `:disabled` |
| Properties | `PlaceholderText`, `IsEditable`, `MaxDropDownHeight`, `IsTextSearchEnabled` |
| Keys of the Fluent theme that the styles replace | `ComboBoxBackground*`, `ComboBoxBorderBrush*`, `ComboBoxForeground*`, `ComboBoxDropDownGlyphForeground*`, `ComboBoxDropDownBackground`, `ComboBoxDropDownBorderBrush`, `ComboBoxItemBackground*`, `ComboBoxItemForeground*` |

## Difference from the Avalonia default

Avalonia default (measured, light): fill `#66FFFFFF`, outline `#99000000` on all sides, radius 3, height 32; disabled fill `#33000000` (flat grey) with grey text; keyboard focus fills the control with the accent color at 40%; list fill `#F2F2F2`, radius 5; selected item is an accent fill at 40% with square corners and no margin.

## Use in a view

```xml
<!-- snippet -->
<StackPanel Spacing="8" Width="200">
  <TextBlock x:Name="SortLabel" Text="Sort by" />
  <ComboBox SelectedIndex="0" HorizontalAlignment="Stretch"
            AutomationProperties.LabeledBy="{Binding #SortLabel}">
    <ComboBoxItem Content="Name" />
    <ComboBoxItem Content="Size" />
    <ComboBoxItem Content="Install date" />
  </ComboBox>
  <ComboBox PlaceholderText="Select a publisher" IsEnabled="False" HorizontalAlignment="Stretch"
            AutomationProperties.Name="Publisher" />
</StackPanel>
```

Label position: the label is above the combo box with a space of 8, and the combo box has the width of its column. In a filter pane all combo boxes then have the same width. A label on the left of the combo box is correct only in a form where all controls start at one x position.
The selected item shows the stock Windows 11 selection indicator: an accent pill (3 x 16, radius 1.5) on its left edge, with the fill (see open-points.md, O-01).
The list style uses `ComboBox:dropdownopen /template/ Border#PopupBorder`. The chevron style uses `ComboBox:not(:disabled)`. Both parts take their values from the template, so a selector with no state has no effect on them.

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/ComboBox.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="ComboBox">
    <Setter Property="MinHeight" Value="{DynamicResource ControlHeight}" />
    <Setter Property="Padding" Value="12,0,0,0" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="Background" Value="{DynamicResource ControlFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlElevationBorderBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPrimaryBrush}" />
    <Setter Property="PlaceholderForeground" Value="{DynamicResource TextFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="ComboBox:not(:disabled) /template/ PathIcon#DropDownGlyph">
    <Setter Property="Foreground" Value="{DynamicResource ControlGlyphFillColorDefaultBrush}" />
  </Style>

  <Style Selector="ComboBox:pointerover /template/ Border#Background">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlElevationBorderBrush}" />
  </Style>
  <Style Selector="ComboBox:pointerover /template/ ContentControl#ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ComboBox:pointerover /template/ PathIcon#DropDownGlyph">
    <Setter Property="Foreground" Value="{DynamicResource ControlGlyphFillColorActiveBrush}" />
  </Style>

  <Style Selector="ComboBox:pressed /template/ Border#Background">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="ComboBox:pressed /template/ ContentControl#ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPressedBrush}" />
  </Style>

  <!-- Keyboard focus: the fill stays. An outline of 2 px shows the focus. -->
  <Style Selector="ComboBox:focus-visible /template/ Border#HighlightBackground">
    <Setter Property="Background" Value="Transparent" />
    <Setter Property="BorderBrush" Value="{DynamicResource FocusStrokeColorOuterBrush}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeFocus}" />
  </Style>
  <Style Selector="ComboBox:focus-visible /template/ ContentControl#ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="ComboBox:focus-visible /template/ PathIcon#DropDownGlyph">
    <Setter Property="Foreground" Value="{DynamicResource ControlGlyphFillColorDefaultBrush}" />
  </Style>

  <Style Selector="ComboBox:disabled /template/ Border#Background">
    <Setter Property="Background" Value="{DynamicResource ControlFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="ComboBox:disabled /template/ ContentControl#ContentPresenter">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <Style Selector="ComboBox:disabled /template/ TextBlock#PlaceholderTextBlock">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <Style Selector="ComboBox:disabled /template/ PathIcon#DropDownGlyph">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>

  <Style Selector="ComboBox:error /template/ Border#Background">
    <Setter Property="BorderBrush" Value="{DynamicResource SystemFillColorCriticalBrush}" />
  </Style>

  <!-- The list: a flyout surface with an outline on all sides, radius 8 -->
  <Style Selector="ComboBox:dropdownopen /template/ Border#PopupBorder">
    <Setter Property="Background" Value="{DynamicResource FlyoutSolidBackgroundFillColorBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SurfaceStrokeColorFlyoutBrush}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="CornerRadius" Value="{DynamicResource OverlayCornerRadius}" />
    <Setter Property="Padding" Value="0,2" />
  </Style>

  <!-- An item is a round rectangle. The selected item has a fill and the accent selection pill on the left edge. -->
  <Style Selector="ComboBoxItem">
    <Setter Property="MinHeight" Value="{DynamicResource MenuItemHeight}" />
    <Setter Property="Padding" Value="11,0" />
    <Setter Property="Margin" Value="4,2" />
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
  <Style Selector="ComboBoxItem:pointerover /template/ ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ComboBoxItem:pressed /template/ ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTertiaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPressedBrush}" />
  </Style>
  <Style Selector="ComboBoxItem:selected /template/ ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ComboBoxItem:selected /template/ Border#SelectionPill">
    <Setter Property="IsVisible" Value="True" />
  </Style>
  <Style Selector="ComboBoxItem:selected:pointerover /template/ ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTertiaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="ComboBoxItem:selected:pressed /template/ ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorPressedBrush}" />
  </Style>
  <Style Selector="ComboBoxItem:pointerover TextBlock.secondary, ComboBoxItem:pressed TextBlock.secondary, ComboBoxItem:selected TextBlock.secondary">
    <Setter Property="Foreground" Value="{DynamicResource ControlGlyphFillColorActiveBrush}" />
  </Style>
  <Style Selector="ComboBoxItem:disabled /template/ ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
</Styles>
```
