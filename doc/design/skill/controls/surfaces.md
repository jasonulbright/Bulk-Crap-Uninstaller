# Surfaces: bar, card, row, dialog, badge, info bar, divider

Sources: [Fluent 2: Dialog](https://fluent2.microsoft.design/components/web/react/core/dialog/usage), [Fluent 2: Badge](https://fluent2.microsoft.design/components/web/react/core/badge/usage), [Fluent 2: MessageBar](https://fluent2.microsoft.design/components/web/react/core/messagebar/usage), [Fluent 2: Divider](https://fluent2.microsoft.design/components/web/react/core/divider/usage), [Fluent 2: Card](https://fluent2.microsoft.design/components/web/react/core/card/usage), [Fluent 2: Toolbar](https://fluent2.microsoft.design/components/web/react/core/toolbar/usage), [Windows: Dialogs](https://learn.microsoft.com/windows/apps/develop/ui/controls/dialogs-and-flyouts/dialogs), [Windows: Info bar](https://learn.microsoft.com/windows/apps/develop/ui/controls/infobar), [Windows: Command bar](https://learn.microsoft.com/windows/apps/develop/ui/controls/command-bar), [Windows: Layering and elevation](https://learn.microsoft.com/windows/apps/design/signature-experiences/layering).

## When to use

Avalonia has no control for these Fluent 2 components. Each is a `Border` (or a `Rectangle`, a `TextBlock`) with a class.

| Class | Fluent 2 component | Use |
|---|---|---|
| `Border.bar` | Toolbar | Command bar (height 48) and status bar (height 32) |
| `Border.card` | Card | A pane, a group of content, a settings row |
| `Border.row` | List item | A row that is not a `ListBoxItem`. Add the class `selected` for the selected state, and a `Border.selectionPill` as the first child in a `Panel` with the content of the row. The pill has the left margin -13 (row padding 12 plus outline 1), so it sits on the left edge of the row. |
| `Border.row.static` | List item | A row that only shows information and takes no pointer input, for example a result in a dialog. It has a fill and an outline at rest and no pointer-over state. The class `selected` marks a row that a check box in it selects. |
| `Border.card.inner` | Card | A card in a card: a group of controls in a pane, an expander or a dialog |
| `TextBlock.groupHeader` | List group header | The letter above a group of rows |
| `Border.smoke` + `Border.dialog` | Dialog | A modal dialog as an overlay in the window |
| `Border.badge` | Badge | A state as text. Second class: `success`, `caution`, `critical`, `attention`, or none (neutral). |
| `Border.infoBar` | MessageBar | A message in the layout that does not stop the work. Second class: `success`, `caution`, `critical`, or none (information). |
| `Rectangle.divider` | Divider | A line of 1 px between two groups in one surface. Second class `vertical` for a command bar. |

## Anatomy

Each surface except the bar is a closed round rectangle with a fill and an outline of 1 on all four sides. The bar has a fill and no outline of its own.
Dialog: the smoke layer covers the window; the dialog is in the centre. From the top: title, body, a row of buttons. All on one fill.
Badge: a pill with a text. Info bar: an icon, a title (`bodyStrong`), a message, and optional a button and a close button, in one row.

## Sizes

| Property | Value |
|---|---|
| Bar | height 48 (command bar) or 32 (status bar), radius 4, padding 8,0 |
| Card | radius 8, padding 16 |
| Card in a card | radius 4, padding 12 |
| Row | minimum height 40, radius 4, padding 12,0, no space between rows |
| Static row | minimum height 40, radius 4, padding 12,8 |
| Group header | height 24, text 12, regular weight |
| Dialog | width 320 to 548, radius 8, padding 24 (set it on the content), shadow `ShadowDialog` |
| Dialog title to body | 12 |
| Dialog body to buttons | 24 |
| Dialog buttons | space 8, each 96 wide or more |
| Badge | height 20, radius 10, padding 8,0, text 12 |
| Info bar | minimum height 48, radius 4, padding 16,0, icon 16, space 12 between icon and text |
| Divider | 1; vertical: 1 x 20 |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Surface | Fill | Outline | Text |
|---|---|---|---|
| bar | `LayerFillColorDefault` | none | `TextFillColorPrimary` |
| card | `CardBackgroundFillColorDefault` | `CardStrokeColorDefault` | `TextFillColorPrimary` |
| card in a card | `CardBackgroundFillColorSecondary` | `CardStrokeColorDefault` | `TextFillColorPrimary` |
| row, rest | `SubtleFillColorTransparent` | none | `TextFillColorPrimary`; secondary text `TextFillColorSecondary` |
| row, pointer over | `SubtleFillColorSecondary` | none | `ControlTextFillColorActive`; secondary text `ControlGlyphFillColorActive` |
| row, selected | `SubtleFillColorSecondary` | none; pill `AccentFillColorDefault` | `ControlTextFillColorActive`; secondary text `ControlGlyphFillColorActive` |
| static row, rest and pointer over | `CardBackgroundFillColorDefault` | `CardStrokeColorDefault` | `TextFillColorPrimary`; secondary text `TextFillColorSecondary` |
| static row, selected | `SubtleFillColorSecondary` | none; pill `AccentFillColorDefault` | `ControlTextFillColorActive`; secondary text `ControlGlyphFillColorActive` |
| smoke | `SmokeFillColorDefault` |  |  |
| dialog | `SolidBackgroundFillColorQuarternary` | `SurfaceStrokeColorFlyout` | `TextFillColorPrimary` |
| badge, neutral | `SystemFillColorNeutralBackground` | `ControlStrokeColorDefault` | `TextFillColorPrimary` |
| badge, success / caution / critical / attention | `SystemFillColor`...Background | `ControlStrokeColorDefault` | `TextFillColorPrimary` |
| info bar | `SystemFillColorAttentionBackground` (or the Success, Caution, Critical background) | `CardStrokeColorDefault` | `TextFillColorPrimary`; icon `SystemFillColorAttention` (or Success, Caution, Critical) |
| divider | `DividerStrokeColorDefault` |  |  |

## Focus

A surface does not take the focus. A `Border.row` that the user can select must be in a control that handles the keyboard; use a `ListBox` when you can.

## Motion

Dialog: opacity from 0 to 1 in 250 ms with the curve 0,0,0,1. The rule is `Border.dialog[IsVisible=True]` in `Motion.axaml`, so it runs each time `IsVisible` of the dialog changes to `True`, and only when Windows shows animations. Show and hide the dialog with `IsVisible`. All other surfaces: none.

## Keyboard

| Key | Action |
|---|---|
| Esc | Closes the dialog as Cancel (`IsCancel="True"` on the cancel button). |
| Enter | Starts the default button of the dialog (`IsDefault="True"`). |
| Tab, Shift+Tab | Stay in the dialog: `KeyboardNavigation.TabNavigation="Cycle"` on the dialog. |
| F6 | Moves the focus between the bars and panes of the window (a key binding of the window). |

## UI Automation

A `Border` is not in the automation tree. Give the meaning to the content:
- Dialog: put the dialog content in a `ContentControl` or `UserControl` with `AutomationProperties.Name` (the title) and move the focus into it when it opens. For a modal `Window`, the window title is the name.
- Badge: the `TextBlock` is the automation element. When the badge is in a row, put its text in the automation name of the row ("7-Zip, verified").
- Info bar: set `AutomationProperties.LiveSetting="Assertive"` on the message text for an error and `"Polite"` for other messages.
- Bar: set `AutomationProperties.Name` on the panel in the bar ("Commands").

## Avalonia mapping

| Item | Value |
|---|---|
| Types | `Border`, `Rectangle`, `TextBlock`; no ControlTheme |
| Pseudo-classes | `Border.row:pointerover` |
| Modal window option | `Window.ShowDialog(owner)` with `SystemDecorations`, `WindowStartupLocation="CenterOwner"`, `CanResize="False"` |

## Difference from the Avalonia default

Avalonia has no `ContentDialog`, `InfoBar`, `InfoBadge`, `CommandBar` or card control.

## Use in a view

```xml
<!-- snippet -->
<Panel Width="640" Height="420">
  <DockPanel>
    <Border Classes="bar" DockPanel.Dock="Top" Height="48">
      <StackPanel Orientation="Horizontal" Spacing="4" VerticalAlignment="Center" AutomationProperties.Name="Commands">
        <Button Classes="subtle" Content="Refresh" />
        <Button Classes="subtle" Content="Export" />
        <Rectangle Classes="divider vertical" Margin="{DynamicResource PadHorizontalXS}" />
        <Button Classes="subtle" Content="Properties" />
      </StackPanel>
    </Border>
    <Border Classes="infoBar caution" DockPanel.Dock="Top" Margin="{DynamicResource MarginTopSM}">
      <StackPanel Orientation="Horizontal" Spacing="12" VerticalAlignment="Center">
        <TextBlock Classes="icon caution" Text="&#xE7BA;" AutomationProperties.AccessibilityView="Raw" />
        <TextBlock Classes="bodyStrong" Text="Restart necessary" />
        <TextBlock Text="2 applications need a restart." AutomationProperties.LiveSetting="Polite" />
      </StackPanel>
    </Border>
    <Border Classes="card" Margin="{DynamicResource MarginTopSM}">
      <StackPanel>
        <TextBlock Classes="groupHeader" Text="N" />
        <Border Classes="row selected">
          <Panel>
            <Border Classes="selectionPill" />
            <Grid ColumnDefinitions="*,Auto" ColumnSpacing="12">
              <TextBlock Text="Notepad++ 8.6" VerticalAlignment="Center" />
              <Border Grid.Column="1" Classes="badge caution"><TextBlock Text="Not signed" /></Border>
            </Grid>
          </Panel>
        </Border>
      </StackPanel>
    </Border>
  </DockPanel>

  <!-- The dialog layer. Show it with IsVisible. It is over the content and takes all pointer input. -->
  <Border Classes="smoke" />
  <Border Classes="dialog" KeyboardNavigation.TabNavigation="Cycle">
    <StackPanel Margin="{DynamicResource PadXL}" AutomationProperties.Name="Uninstall 3 applications?">
      <TextBlock Classes="subtitle" Text="Uninstall 3 applications?" />
      <TextBlock Margin="{DynamicResource MarginTopMD}" TextWrapping="Wrap" Text="The applications are removed from this computer." />
      <StackPanel Orientation="Horizontal" Spacing="8" Margin="{DynamicResource MarginTopXL}" HorizontalAlignment="Right">
        <Button Classes="accent" Content="Uninstall" MinWidth="96" IsDefault="True" />
        <Button Content="Cancel" MinWidth="96" IsCancel="True" />
      </StackPanel>
    </StackPanel>
  </Border>
</Panel>
```

While the dialog layer shows, set `IsEnabled="False"` on the content below it (the `DockPanel` in the example), so that Tab and access keys cannot reach it. Set it back when the dialog closes, and give the focus back to the control that opened the dialog.
For a destructive action, move the first focus to Cancel.
A card in a card: give the inner card the classes `card inner`. It has radius 4, padding 12 and the fill `CardBackgroundFillColorSecondary`.
A row that only shows information (a result, a plan) has the classes `row static`: it does not change with the pointer over it. When it is selected, it has the fill, no outline and the `Border.selectionPill`, like a selected row.

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/Surfaces.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- Bar: a command bar, a status bar. It has no outline of its own: it is part of the window surface. -->
  <Style Selector="Border.bar">
    <Setter Property="Background" Value="{DynamicResource LayerFillColorDefaultBrush}" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="Padding" Value="8,0" />
  </Style>
  <!--
    Selection pill: the stock selection indicator of a selected row. It is the first child of a Border.row,
    in a Panel with the content of the row. The left margin -13 (padding 12 plus outline 1) puts the pill on the left edge of the row. It shows when the row has the class selected.
  -->
  <Style Selector="Border.selectionPill">
    <Setter Property="Width" Value="3" />
    <Setter Property="Height" Value="16" />
    <Setter Property="Margin" Value="-13,0,0,0" />
    <Setter Property="CornerRadius" Value="1.5" />
    <Setter Property="HorizontalAlignment" Value="Left" />
    <Setter Property="VerticalAlignment" Value="Center" />
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="IsVisible" Value="False" />
    <Setter Property="IsHitTestVisible" Value="False" />
  </Style>
  <!--
    Row: a row that is not a ListBoxItem, for example in an ItemsControl. A closed round rectangle.
    Give the row a Background (Transparent or more) so that the pointer hits all of it.
  -->
  <Style Selector="Border.row">
    <Setter Property="MinHeight" Value="{DynamicResource RowHeight}" />
    <Setter Property="Margin" Value="{DynamicResource RowGap}" />
    <Setter Property="Padding" Value="12,0" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="TextElement.Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>
  <!--
    The fill of these states is the highlight color in a contrast theme, so the text of the row changes with it.
    TextElement.Foreground gives the color to each text in the row that has no color of its own.
  -->
  <Style Selector="Border.row:pointerover">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="TextElement.Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="Border.row.selected">
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="TextElement.Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="Border.row.selected Border.selectionPill">
    <Setter Property="IsVisible" Value="True" />
  </Style>
  <Style Selector="Border.row:pointerover TextBlock.secondary, Border.row.selected TextBlock.secondary">
    <Setter Property="Foreground" Value="{DynamicResource ControlGlyphFillColorActiveBrush}" />
  </Style>
  <!--
    Static row: a row that only shows information, for example a result in a dialog. It has a fill and an outline
    at rest and no pointer-over state. These styles are after the row styles, so they win over them.
  -->
  <Style Selector="Border.row.static">
    <Setter Property="Padding" Value="12,8" />
    <Setter Property="Background" Value="{DynamicResource CardBackgroundFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource CardStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="Border.row.static:pointerover">
    <Setter Property="Background" Value="{DynamicResource CardBackgroundFillColorDefaultBrush}" />
    <Setter Property="TextElement.Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="Border.row.static:pointerover TextBlock.secondary">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="Border.row.static.selected">
    <Setter Property="BorderBrush" Value="{DynamicResource SubtleFillColorTransparentBrush}" />
    <Setter Property="Background" Value="{DynamicResource SubtleFillColorSecondaryBrush}" />
    <Setter Property="TextElement.Foreground" Value="{DynamicResource ControlTextFillColorActiveBrush}" />
  </Style>
  <Style Selector="Border.row.static.selected Border.selectionPill">
    <Setter Property="IsVisible" Value="True" />
  </Style>
  <Style Selector="Border.row.static.selected TextBlock.secondary">
    <Setter Property="Foreground" Value="{DynamicResource ControlGlyphFillColorActiveBrush}" />
  </Style>

  <!-- Group header: slim, one letter, no count. -->
  <Style Selector="TextBlock.groupHeader">
    <Setter Property="Height" Value="24" />
    <Setter Property="Padding" Value="12,4,0,0" />
    <Setter Property="FontFamily" Value="{DynamicResource FontFamilySmall}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeCaption}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorSecondaryBrush}" />
  </Style>
  <!-- Card: a pane or a group of content. Radius 8. -->
  <Style Selector="Border.card">
    <Setter Property="Background" Value="{DynamicResource CardBackgroundFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource CardStrokeColorDefaultBrush}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="CornerRadius" Value="{DynamicResource OverlayCornerRadius}" />
    <Setter Property="Padding" Value="16" />
  </Style>
  <!-- A card in a card: radius 4 and the secondary card fill. -->
  <Style Selector="Border.card.inner">
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="Background" Value="{DynamicResource CardBackgroundFillColorSecondaryBrush}" />
    <Setter Property="Padding" Value="12" />
  </Style>

  <!-- Smoke: the layer between a dialog and the window. -->
  <Style Selector="Border.smoke">
    <Setter Property="Background" Value="{DynamicResource SmokeFillColorDefaultBrush}" />
  </Style>
  <!-- Dialog: radius 8, outline on all sides, shadow 64. -->
  <Style Selector="Border.dialog">
    <Setter Property="Background" Value="{DynamicResource SolidBackgroundFillColorQuarternaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource SurfaceStrokeColorFlyoutBrush}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="CornerRadius" Value="{DynamicResource OverlayCornerRadius}" />
    <Setter Property="BoxShadow" Value="{DynamicResource ShadowDialog}" />
    <Setter Property="MinWidth" Value="{DynamicResource DialogMinWidth}" />
    <Setter Property="MaxWidth" Value="{DynamicResource DialogMaxWidth}" />
    <Setter Property="HorizontalAlignment" Value="Center" />
    <Setter Property="VerticalAlignment" Value="Center" />
  </Style>
  <!-- Divider: a line of 1 px. -->
  <Style Selector="Rectangle.divider">
    <Setter Property="Fill" Value="{DynamicResource DividerStrokeColorDefaultBrush}" />
    <Setter Property="Height" Value="1" />
    <Setter Property="HorizontalAlignment" Value="Stretch" />
  </Style>
  <Style Selector="Rectangle.divider.vertical">
    <Setter Property="Width" Value="1" />
    <Setter Property="Height" Value="20" />
    <Setter Property="HorizontalAlignment" Value="Center" />
  </Style>

  <!-- Badge: a state as a text in a pill. The text gives the state; the color only supports it. -->
  <Style Selector="Border.badge">
    <Setter Property="Height" Value="{DynamicResource BadgeHeight}" />
    <Setter Property="CornerRadius" Value="{DynamicResource BadgeCornerRadius}" />
    <Setter Property="Padding" Value="8,0" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="Background" Value="{DynamicResource SystemFillColorNeutralBackgroundBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrokeColorDefaultBrush}" />
    <Setter Property="HorizontalAlignment" Value="Left" />
    <Setter Property="VerticalAlignment" Value="Center" />
  </Style>
  <Style Selector="Border.badge > TextBlock">
    <Setter Property="FontFamily" Value="{DynamicResource FontFamilySmall}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeCaption}" />
    <Setter Property="VerticalAlignment" Value="Center" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
  </Style>
  <Style Selector="Border.badge.success">
    <Setter Property="Background" Value="{DynamicResource SystemFillColorSuccessBackgroundBrush}" />
  </Style>
  <Style Selector="Border.badge.caution">
    <Setter Property="Background" Value="{DynamicResource SystemFillColorCautionBackgroundBrush}" />
  </Style>
  <Style Selector="Border.badge.critical">
    <Setter Property="Background" Value="{DynamicResource SystemFillColorCriticalBackgroundBrush}" />
  </Style>
  <Style Selector="Border.badge.attention">
    <Setter Property="Background" Value="{DynamicResource SystemFillColorAttentionBackgroundBrush}" />
  </Style>

  <!-- Info bar: a message in the layout. An icon and a text give the kind of the message. -->
  <Style Selector="Border.infoBar">
    <Setter Property="MinHeight" Value="48" />
    <Setter Property="Padding" Value="16,0" />
    <Setter Property="CornerRadius" Value="{DynamicResource ControlCornerRadius}" />
    <Setter Property="BorderThickness" Value="{DynamicResource StrokeThin}" />
    <Setter Property="BorderBrush" Value="{DynamicResource CardStrokeColorDefaultBrush}" />
    <Setter Property="Background" Value="{DynamicResource SystemFillColorAttentionBackgroundBrush}" />
  </Style>
  <Style Selector="Border.infoBar.success">
    <Setter Property="Background" Value="{DynamicResource SystemFillColorSuccessBackgroundBrush}" />
  </Style>
  <Style Selector="Border.infoBar.caution">
    <Setter Property="Background" Value="{DynamicResource SystemFillColorCautionBackgroundBrush}" />
  </Style>
  <Style Selector="Border.infoBar.critical">
    <Setter Property="Background" Value="{DynamicResource SystemFillColorCriticalBackgroundBrush}" />
  </Style>
  <Style Selector="TextBlock.icon.attention">
    <Setter Property="Foreground" Value="{DynamicResource SystemFillColorAttentionBrush}" />
  </Style>
  <Style Selector="TextBlock.icon.success">
    <Setter Property="Foreground" Value="{DynamicResource SystemFillColorSuccessBrush}" />
  </Style>
  <Style Selector="TextBlock.icon.caution">
    <Setter Property="Foreground" Value="{DynamicResource SystemFillColorCautionBrush}" />
  </Style>
  <Style Selector="TextBlock.icon.critical">
    <Setter Property="Foreground" Value="{DynamicResource SystemFillColorCriticalBrush}" />
  </Style>

  <!--
    A checked box in a row that has the selection or the pointer. In a contrast theme the row has the highlight
    color, which is also the fill of the box, so the outline of the box takes the color of the text on the
    highlight. In light and dark the key is the accent color, and the box does not change.
  -->
  <Style Selector="ListBoxItem:pointerover CheckBox:checked /template/ Border#NormalRectangle, ListBoxItem:selected CheckBox:checked /template/ Border#NormalRectangle, ListBoxItem:pointerover CheckBox:indeterminate /template/ Border#NormalRectangle, ListBoxItem:selected CheckBox:indeterminate /template/ Border#NormalRectangle">
    <Setter Property="BorderBrush" Value="{DynamicResource AccentStrokeColorOnSelectionBrush}" />
  </Style>
  <Style Selector="Border.row:pointerover CheckBox:checked /template/ Border#NormalRectangle, Border.row.selected CheckBox:checked /template/ Border#NormalRectangle, Border.row:pointerover CheckBox:indeterminate /template/ Border#NormalRectangle, Border.row.selected CheckBox:indeterminate /template/ Border#NormalRectangle">
    <Setter Property="BorderBrush" Value="{DynamicResource AccentStrokeColorOnSelectionBrush}" />
  </Style>
</Styles>
```
