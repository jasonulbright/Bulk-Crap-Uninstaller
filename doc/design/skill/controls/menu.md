# ContextMenu, MenuItem and Separator (Fluent 2: Menu)

Sources: [Fluent 2: Menu](https://fluent2.microsoft.design/components/web/react/core/menu/usage), [Fluent 2: Divider](https://fluent2.microsoft.design/components/web/react/core/divider/usage), [Windows: Menus and context menus](https://learn.microsoft.com/windows/apps/develop/ui/controls/menus-and-context-menus).

## When to use

Use a context menu for the commands of one item. Each command of a context menu is also in the command bar or the detail pane: a context menu is a shortcut, not the only way.
Put the most used command first. Put a separator between groups. Show the shortcut key of a command on the right.

## Anatomy

The menu is a flyout surface with an outline on all sides and radius 8. An item is a closed round rectangle with a fill on pointer over and on keyboard selection.
`MenuItem` parts: `PART_LayoutRoot` (fill), `PART_IconPresenter`, `PART_HeaderPresenter`, `PART_InputGestureText`, `PART_ChevronPath`, `PART_Popup`.

## Sizes

| Property | Value |
|---|---|
| Menu: radius | 8 |
| Menu: padding | 0,2 |
| Item: height | 32 (`MenuItemHeight`) |
| Item: margin | 4,2 |
| Item: padding | 11,0 |
| Item: radius | 6 |
| Text | 14; shortcut text 12 |
| Icon | 16 |
| Separator | 1 high, margin 0,2 |
| Minimum width | 160 is usual; the Fluent theme sets no minimum |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Part | State | Fill | Outline | Text |
|---|---|---|---|---|
| menu |  | `FlyoutSolidBackgroundFillColor` | `SurfaceStrokeColorFlyout` |  |
| item | rest | `SubtleFillColorTransparent` | none | `TextFillColorPrimary`; shortcut `TextFillColorSecondary` |
| item | selected (pointer over or keyboard) | `SubtleFillColorSecondary` | none | `ControlTextFillColorActive`; shortcut `ControlGlyphFillColorActive` |
| item | pressed | `SubtleFillColorTertiary` | none | `ControlTextFillColorActive` |
| item | disabled | `SubtleFillColorTransparent` | none | `TextFillColorDisabled` |
| separator |  | `DividerStrokeColorDefault` |  |  |

## Focus

The selected fill shows the item that has the keyboard focus. A menu item has no focus outline.

## Motion

None (see open-points.md, O-11).

## Keyboard

| Key | Action |
|---|---|
| Shift+F10, Menu key | Opens the context menu of the control that has the focus. |
| Up, Down | Moves to the previous or the next item. |
| Right | Opens a submenu. |
| Left | Closes a submenu. |
| Enter, Space | Starts the command. |
| Esc | Closes the menu. |
| An access key letter | Starts the command. |

## UI Automation

Menu: control type Menu. Item: control type MenuItem. The name of an item is its header text. A `MenuItem` with `ToggleType="CheckBox"` or `"Radio"` shows a mark; use it for an item that has a state.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.ContextMenu`, `Avalonia.Controls.MenuItem`, `Avalonia.Controls.Separator`, `MenuFlyoutPresenter` (for `MenuFlyout`) |
| ControlTheme | `Controls/ContextMenu.xaml`, `Controls/MenuItem.xaml`, `Controls/Separator.xaml`, `Controls/MenuFlyoutPresenter.xaml` |
| Template parts | see Anatomy |
| Pseudo-classes | item: `:selected`, `:pressed`, `:disabled`, `:open`, `:icon`, `:separator`, `:checked`, `:toggle`, `:radio` |
| Properties | `Header`, `Icon`, `InputGesture`, `HotKey`, `Command`, `ToggleType` |
| Keys of the Fluent theme that the styles replace | `MenuFlyoutPresenterBackground`, `MenuFlyoutPresenterBorderBrush`, `MenuFlyoutItemBackground*`, `MenuFlyoutItemForeground*`, `MenuFlyoutItemKeyboardAcceleratorTextForeground*` |

## Difference from the Avalonia default

Avalonia default: menu radius 5, item with square corners and no margin, item padding 11,4,11,7 (`MenuFlyoutItemThemePaddingNarrow`, the key that the `MenuItem` theme of 11.3.24 reads), separator `#66000000`.

## Use in a view

```xml
<!-- snippet -->
<Border Classes="row" Height="40" Width="240" Background="Transparent">
  <Border.ContextMenu>
    <ContextMenu>
      <MenuItem Header="_Uninstall" InputGesture="Delete" />
      <MenuItem Header="Open install _location" />
      <Separator />
      <MenuItem Header="_Properties" InputGesture="Alt+Enter" />
    </ContextMenu>
  </Border.ContextMenu>
  <TextBlock Text="7-Zip 24.08" VerticalAlignment="Center" Margin="{DynamicResource PadHorizontalMD}" />
</Border>
```

`InputGesture` only shows the text of the shortcut. Add a `KeyBinding` to the window or the list for the shortcut to work.

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/Menu.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- The surface of a context menu and of a menu flyout: outline on all sides, radius 8 -->
  <Style Selector="ContextMenu, MenuFlyoutPresenter">
    <Setter Property="Background" Value="{DynamicResource FlyoutSolidBackgroundFillColorBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SurfaceStrokeColorFlyoutBrush}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="CornerRadius" Value="{DynamicResource OverlayCornerRadius}" />
    <Setter Property="Padding" Value="0,2" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
  </Style>

  <!-- An item is a closed round rectangle with a fill on pointer over and on keyboard selection. -->
  <Style Selector="MenuItem">
    <Setter Property="MinHeight" Value="{DynamicResource MenuItemHeight}" />
    <Setter Property="Padding" Value="11,0" />
    <Setter Property="Margin" Value="4,2" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="MenuItem:not(:disabled) /template/ TextBlock#PART_InputGestureText">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorSecondaryBrush}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeCaption}" />
  </Style>
  <Style Selector="MenuItem:selected /template/ Border#PART_LayoutRoot">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="MenuItem:selected /template/ ContentPresenter#PART_HeaderPresenter">
    <Setter Property="Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="MenuItem:selected /template/ TextBlock#PART_InputGestureText">
    <Setter Property="Foreground" Value="{DynamicResource ControlGlyphFillColorActiveBrush}" />
  </Style>
  <Style Selector="MenuItem:pressed /template/ Border#PART_LayoutRoot:pointerover">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTertiaryBrush}" />
  </Style>
  <Style Selector="MenuItem:disabled /template/ Border#PART_LayoutRoot">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
  </Style>
  <Style Selector="MenuItem:disabled /template/ ContentPresenter#PART_HeaderPresenter">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <Style Selector="MenuItem:disabled /template/ TextBlock#PART_InputGestureText">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>

  <!-- A line of 1 px between groups of commands, and a divider in a layout -->
  <Style Selector="Separator">
    <Setter Property="Background" Value="{DynamicResource DividerStrokeColorDefaultBrush}" />
    <Setter Property="Height" Value="1" />
    <Setter Property="Margin" Value="0,2" />
  </Style>
</Styles>
```
