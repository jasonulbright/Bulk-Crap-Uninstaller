---
name: fluent2-desktop-avalonia
description: Avalonia implementation layer of the frontend-design skill. Build and audit a Windows desktop user interface in Avalonia 11 on the stock Fluent 2 / Windows 11 baseline. Use it with frontend-design for each change to a view, a style or a theme file of an Avalonia application, and for each visual review of one. Use it for each change to a view, a style or a theme file of an Avalonia application, and for each visual review of one.
---

# Fluent 2 desktop skill for Avalonia

This skill tells the author of a view how to build a Windows desktop user interface in Avalonia 11.3, and it tells the reviewer how to audit it. The author and the reviewer can be persons or automated agents.
The result looks and behaves as a Windows 11 application does: Fluent 2 tokens, Windows 11 control shapes, light, dark and high contrast themes, full keyboard operation and correct UI Automation data.

The skill replaces web design guidance for desktop work. Guidance for HTML and CSS does not apply to an Avalonia view. Do not use it for one.

## 1. The fact that makes this skill necessary

`FluentTheme` of Avalonia is not the Windows 11 design. It implements the control set of Windows 10 (the "RS5" resources: `SystemBaseHighColor`, `SystemChromeLowColor`, radius 3, outlines of `#99000000`).
An application that only adds `<FluentTheme />` gets a black switch outline, a flat grey disabled combo box, square list rows and a black focus rectangle.
[gap-table.md](gap-table.md) gives each difference with its measured value.

This skill puts a layer of styles on `FluentTheme`. The layer gives each control the Windows 11 values. It replaces one template only (the thumb of the slider).
Do not add a theme package (for example FluentAvalonia) as a dependency. You can read such a package as a reference.

## 2. Files of the skill

| File | Content | When to read it |
|---|---|---|
| `SKILL.md` | Rules, layout patterns, method | First, each time |
| [build-recipe.md](build-recipe.md) | The theme files and how to add them to an application | Before you add or change the theme |
| [token-map.md](token-map.md) | Each token: Fluent 2 name, Windows 11 name, Avalonia key, value per theme | When you need a color, a size or a duration |
| [controls/](controls/index.md) | One card per control: anatomy, sizes, tokens per state, keys, UI Automation, Avalonia mapping, XAML | Before you use or style that control |
| [gap-table.md](gap-table.md) | Avalonia default against the target, per control | When you audit a view that does not use the theme |
| [review-checklist.md](review-checklist.md) | The checks of an audit, and the screenshot protocol | Before you report a view as complete |
| [open-points.md](open-points.md) | Each case that Microsoft does not specify for the desktop or for Avalonia, as a decision with a reason | When a card sends you there, and when you find a case with no rule |

Each XAML and C# block in the skill that starts with a `file:` comment is a complete file. Copy it to the path in the comment. Make one change only: in `Fluent2.axaml`, replace `App` in each `avares://App/` with the assembly name of the application. The assembly name is in three places in all: `Fluent2.axaml`, the two `ResourceInclude` lines and the `StyleInclude` line of `App.axaml`, and the call of `Fluent2Motion.Apply` in `App.axaml.cs` (see [build-recipe.md](build-recipe.md), section 3).
Each block that starts with `snippet` is an example of use. Each block was loaded and rendered with Avalonia 11.3.24 before this skill was published.

## 3. Method

Do these steps in this sequence.

1. Read the view code and list each control type in it. Read the card of each control.
2. Make sure that the application has the theme (see [build-recipe.md](build-recipe.md)). If it does not, add the theme first. Make it a separate commit when the task includes commits.
3. Select the layout pattern (section 6). Set the sizes of the regions from the pattern before you place controls.
4. Place the controls. Use the classes of the cards (`accent`, `subtle`, `chip`, `bar`, `card`, `badge`, `label`). Do not set a color, a radius, a height or a font size on a control in a view. The size of a region (the height of a bar, the width of a pane, the size of the window) is set on the `Border` of the region or on the `Window`, with the keys of section 6.
5. Give each control its automation name and each list its keyboard path (section 8).
6. Run the review checklist. Capture the states that the protocol lists, in light, dark and high contrast, at 100%, 125%, 150% and 200%.
7. Compare each capture with the card. Correct the view. Capture again.

Do not guess a value. If a card and the token map do not give a value, look in [open-points.md](open-points.md). If it is not there, add an open point with a decision and a reason in the same change.

## 4. Baseline: stock Fluent 2

Stock Fluent 2 (Windows 11) is the **baseline** of this skill. It is the starting point of every value. It is not the final word.

Owner, 2026-12-26: "Stock fluent is what I'm trying to achieve. That was the point of the skill."
Owner, 2026-12-26: "Stock is a baseline not the final word and I never had a proper baseline."

Rules:

1. Every value starts at stock Fluent 2 / Windows 11: control corner radius 4, overlay corner radius 8, standard control height 32, the accent color of Windows (the system accent; no fixed hex value), and text on the accent as WinUI 3 has it (white in light, black in dark).
2. A later change is allowed only as a deliberate deviation from the baseline. A deviation cites a dated, quoted owner instruction and is listed in the deviations table of `source/BCU.Avalonia/DESIGN.md`. An "owner rule" with no exact dated quote of the owner stating it as a rule is a defect: withdraw it and return the value to stock.
3. Feedback that the owner gives before the stock baseline is finished is queued and not applied. It is not a standing rule. A rule that has no dated, quoted owner instruction is withdrawn (see the list of defects in section 8 of `source/BCU.Avalonia/DESIGN.md`).
4. Finish the stock baseline completely first: apply it to every view and meet the test bar. Ask the owner for feedback only after that. The owner may ask to see work in progress and comment on it. That feedback is not applied during the baseline. Write it down word for word, with the date, in the "Post-baseline feedback queue" of `source/BCU.Avalonia/DESIGN.md`, and keep building stock Fluent 2. Review the queue only after the baseline is finished. Owner, 2026-12-26: "If I ask him to see a work in progress and leave feedback. That feedback does not jump the queue and just be re evaluated post baseline". A remark made in passing never becomes a rule.
5. Review of the queue: the default is to accept each item as a dated deviation. An agent must not drop or reject an item because it deviates from the baseline or from stock Fluent 2, or for any similar reason: every piece of feedback is a deviation by definition. The only valid reasons to drop an item are: it cannot be built in Avalonia (with evidence); it fails accessibility, contrast or high-contrast checks (with the measured result); it directly conflicts with another accepted item; or the owner later withdrew it in writing. Any other drop is a defect.
6. Finish or explicitly close out unfinished UI work. Do not leave half-applied changes.

The earlier "Owner rules" 5, 6 and 8 of this skill (control radius 6, control height 36, fixed accent `#0078D4`) had no dated owner quote. They are withdrawn. The earlier "Owner rules" 1 to 4 (enclosed rounded rows and bars, no left-edge strips, slim letter group headers, text badges) were recorded only as an agent paraphrase of 2026-12-24, with no exact quote of the owner. They are withdrawn as rules. They are in the post-baseline feedback queue of `source/BCU.Avalonia/DESIGN.md` for review after the baseline is finished. Until then the stock Fluent 2 value applies, including the Windows 11 selection indicator (an accent pill on the left edge of a selected item).

### Workflow

The `frontend-design` skill is the workflow for every UI task: read the spec, audit and unify tokens, build, code audit, render and screenshot, inspect, fix, report. This skill is its Avalonia implementation layer: it gives the stock Fluent 2 values and the Avalonia styles that apply them. Invoke `frontend-design` first, then this skill. Where this skill and the baseline disagree, the baseline wins.

### Baseline values and withdrawn departures

| Subject | Stock Fluent 2 / Windows 11 (baseline) | Earlier skill value (withdrawn) | Now |
|---|---|---|---|
| Control corner radius | 4 | 6 | 4 |
| Overlay corner radius (dialog, menu, list of a combo box) | 8 | 8 | 8 |
| Control height | 32 | 36 | 32 |
| Menu and combo box item height | 32 (`MenuFlyoutThemeMinHeight`) | 36 | 32 |
| Row height | 40 (one line) | 40 | 40 |
| Smallest text | 12 (Caption); body 14 | 12; body 14 | 12; body 14 |
| Accent color | The accent color of Windows: `SystemAccentColorDark1` in light, `SystemAccentColorLight2` in dark | `#0078D4` in light and dark | The system accent |
| Text on the accent | White in light, black in dark | White in light and dark | White in light, black in dark |
| Selected item | Fill and an accent pill on the left edge | Fill and an accent outline of 1 on all four sides | Stock: fill and accent pill |
| Selected tab | An accent line below the tab | Fill and an accent outline on all four sides | Stock |
| Rows of a list | No space between rows; a row has a margin inside | 4 between rows | Stock |
| Command bar | No outline; it is part of the window surface | A bar with an outline on all sides | Stock |
| Text input | An outline with a strong bottom edge; an accent bottom edge with the focus | The same | Stock |
| Check box radius | 4 | 4 | 4 |
| Switch text | "On" and "Off" next to the switch (Windows) | Label only, no state text | Stock: the state text is shown (see open-points.md, O-03) |
| Menu and list shadow | Shadow 16 | None | See open-points.md, O-06 (Avalonia platform limit) |
| Acrylic on menus | Acrylic | Solid fill | See open-points.md, O-05 (Avalonia platform limit) |

## 5. Foundations

### Color

Use a token, never a hex value, in a view. A token is a brush resource: `{DynamicResource TextFillColorPrimaryBrush}`. Always `DynamicResource`, so that a change of theme changes the brush.

| Need | Token |
|---|---|
| Window background (no Mica) | `SolidBackgroundFillColorBase` |
| A bar on the window (command bar, status bar): `Border.bar` | `LayerFillColorDefault` |
| A pane and a card: `Border.card` | `CardBackgroundFillColorDefault` |
| A menu, a list of a combo box, a tooltip | `FlyoutSolidBackgroundFillColor` |
| A dialog | `SolidBackgroundFillColorQuarternary` |
| Text | `TextFillColorPrimary` |
| Less important text, icons of inputs | `TextFillColorSecondary` |
| Disabled text | `TextFillColorDisabled` |
| A link | `AccentTextFillColorPrimary` |
| The outline of a card, a pane | `CardStrokeColorDefault` |
| A divider | `DividerStrokeColorDefault` |
| The outline of an input, a switch, a check box, a chip | `ControlStrongStrokeColorDefault` (contrast 3:1 or more) |
| The primary action, the on state, the selection pill | `AccentFillColorDefault` |
| State: success, caution, critical | `SystemFillColorSuccess`, `SystemFillColorCaution`, `SystemFillColorCritical` with the `...Background` token as fill, and always with a text or an icon |

Text on a control that can have the highlight color in a contrast theme uses the control text tokens: `ControlTextFillColorPrimary` (rest), `ControlTextFillColorActive` (pointer over, selected), `ControlTextFillColorPressed`. In light and dark they have the values of `TextFillColorPrimary` and `TextFillColorSecondary`. In high contrast they change to `ButtonText` and `HighlightText`. If you use `TextFillColorPrimary` on a row that can be selected, the text has no contrast in a contrast theme.

Text in a row: do not set a `Foreground` on a text in a `ListBoxItem`, a `ComboBoxItem` or a `Border.row`. A text with no class takes the text color of the row state. A text with the class `secondary` takes `TextFillColorSecondary` at rest and `ControlGlyphFillColorActive` when the row has the pointer over it or is selected. In light and dark the two have the same value; in a contrast theme the second is `HighlightText`, which is readable on the `Highlight` fill of the row.

### Type

Font: Segoe UI Variable. It is on each Windows 11 system. Windows 10 does not have it; the font keys fall back to Segoe UI.
Segoe UI Variable has three family names in Avalonia, one per optical size. Use the keys, not the names.

| Class on `TextBlock` | Size / line height | Weight | Family key | Use |
|---|---|---|---|---|
| `caption` | 12 / 16 | Regular | `FontFamilySmall` | Secondary text in a row (with the class `secondary`), a badge, a shortcut, a tooltip |
| `body` or none | 14 / 20 | Regular | `FontFamilyText` | All other text, labels, control text |
| `bodyStrong` | 14 / 20 | Semibold | `FontFamilyText` | The title of a group, a column header |
| `bodyLarge` | 18 / 24 | Semibold | `FontFamilyText` | The title of a pane |
| `subtitle` | 20 / 28 | Semibold | `FontFamilyDisplay` | The title of a dialog or a page |
| `title` | 28 / 36 | Semibold | `FontFamilyDisplay` | The title of a first-run or an empty state. One per window at most. |

Rules: sentence case for all text, also titles and buttons. No text below 12. No bold weight other than Semibold. Left-align text. One line for a label of a control: a text that is too long ends with an ellipsis (`TextTrimming="CharacterEllipsis"`) and has a tooltip with the full text. A paragraph of help text can have more lines.

Source: [Typography in Windows](https://learn.microsoft.com/windows/apps/design/signature-experiences/typography) gives the minimum as "14px Semibold, 12px Regular".

### Spacing

Each distance is a multiple of 4. The keys `SpaceXS` 4, `SpaceSM` 8, `SpaceMD` 12, `SpaceLG` 16, `SpaceXL` 24 are numbers (`x:Double`): use them for `Spacing`, `ColumnSpacing` and `RowSpacing`. `Margin` and `Padding` are of the type `Thickness` and cannot take these number keys. Use the `Thickness` resources of `Metrics.axaml` instead: `PadXS` (4), `PadSM` (8), `PadMD` (12), `PadLG` (16), `PadXL` (24), `PadHorizontalXS` (4,0), `PadBottomXS` (0,0,0,4), `PadTopLGSM` (0,12,0,4), `MarginTopSM` (0,8,0,0), `MarginRegionLeft` (0,8,8,0), `MarginScrollEdge` (0,0,-12,0) and `PadRightMD` (0,0,12,0). Do not write a number in a `Margin` or a `Padding` of a view.

| Between | Distance | Source |
|---|---|---|
| Two buttons; a control and its header | 8 | Microsoft |
| A control and its label on the same line; two content areas; two cards | 12 | Microsoft |
| The edge of a surface and its text | 16 | Microsoft |
| Buttons in a command bar; rows of a list; setting rows of a pane | 4 | This skill |
| The edge of a dialog and its content; two sections of a page | 24 | This skill (24 is the dialog padding of WinUI 3) |
| An icon and its text | 8 | This skill |

"Microsoft" means: the value is on the page [Content layout and spacing](https://learn.microsoft.com/windows/apps/design/basics/content-basics). "This skill" means: that page does not give the value, and the skill sets it.

### Shape

| Element | Radius | Key |
|---|---|---|
| Control, row, bar, item of a menu | 4 | `ControlCornerRadius` |
| Dialog, menu, list of a combo box, card, pane | 8 | `OverlayCornerRadius` |
| Check box, tooltip | 4 | `SmallCornerRadius`, `ToolTipCornerRadius` |
| Badge, chip, switch | Half of the height | `BadgeCornerRadius`, `ChipCornerRadius` |

An element in a container has a radius that is not larger than the radius of the container. Two elements that touch (the header and the content of an open expander) have no radius on the side where they touch.

### Elevation and material

- The main window has Mica when Windows gives it: `TransparencyLevelHint="Mica"` and a transparent window background. When Windows does not give it (Windows 10, a contrast theme, transparency effects off, a remote session), the window has `SolidBackgroundFillColorBase`. The view code must set the fallback; see [build-recipe.md](build-recipe.md), "Mica".
- Bars on Mica use `LayerFillColorDefault`; panes and cards use `CardBackgroundFillColorDefault`. Both let the material through. Do not put an opaque fill on the full window: it hides Mica.
- A dialog has `ShadowDialog`. Menus and lists of combo boxes are separate windows in Avalonia and get no shadow from this skill (O-06).
- Do not use a shadow to separate two areas of the window. Use a fill of a different layer or an outline.

Source: [Mica material](https://learn.microsoft.com/windows/apps/design/style/mica), [Materials in Windows apps](https://learn.microsoft.com/windows/apps/develop/ui/materials).

### Icons

Use Segoe Fluent Icons (Windows 11) with Segoe MDL2 Assets as fallback (Windows 10): `<TextBlock Classes="icon" Text="&#xE72C;" />`. The fallback is not verified: the Microsoft pages do not say that the two fonts have the same glyph at each code point. Before you rely on the fallback for a glyph, find its code point in the list of each font.
Size 16 in a control and a row. Take the code point from the [Segoe Fluent Icons list](https://learn.microsoft.com/windows/apps/design/style/segoe-fluent-icons-font) and check the glyph in a capture. Common glyphs: Refresh `E72C`, Delete `E74D`, More `E712`, Search `E721`, Settings `E713`, Copy `E8C8`, Save `E74E`, Add `E710`, Cancel `E711`, Check mark `E73E`, Filter `E71C`, Sort `E8CB`, Folder `E8B7`, Download `E896`, Information `E946`, Warning `E7BA`, Error `E783`, Chevron down `E70D`, Chevron right `E76C`.
An icon that is the only content of a button needs an automation name and a tooltip. An icon that only decorates a text is not in the automation tree: `AutomationProperties.AccessibilityView="Raw"`.

### Motion

| Change | Duration | Curve |
|---|---|---|
| Fill of a control | 83 ms | linear |
| Size or position of a part (knob, dot) | 167 ms | 0,0,0,1 |
| A dialog that opens: opacity from 0 to 1 (the rule `Border.dialog[IsVisible=True]` in `Motion.axaml`) | 250 ms | 0,0,0,1 |

Motion is in one file, `Motion.axaml`. The application adds it only when Windows shows animations (Settings, Accessibility, Visual effects, Animation effects). Do not put a transition in a view or in another style file: a transition there does not stop when the user turns animations off.

### Focus

Each control that takes the keyboard focus shows it with two lines, and both are outside the control. The outer line is 2 px in `FocusStrokeColorOuter` and is 1 px to 3 px from the edge of the control. The inner line is 1 px in `FocusStrokeColorInner` and is between the outer line and the edge of the control. The radius is the radius of the control plus 3 (outer) and plus 1 (inner). Text inputs show the accent bottom edge and the caret. Menu items and the items of an open list show the selected fill.
The outline shows only for keyboard focus (`:focus-visible`), not after a click.

## 6. Desktop layout patterns

Sizes are in device-independent pixels at 100%. Avalonia scales them with the display scale.

### Window

| Region | Size | Rule |
|---|---|---|
| Window | Default 1440 x 900; minimum 1040 x 560 | Set `Width`, `Height`, `MinWidth` and `MinHeight` on the `Window`. The layout must work at the minimum size without a horizontal scroll bar. |
| Title bar | 48 high when the content goes into the title bar; 32 for the system title bar | Icon 16 and title in `caption`. Keep 138 clear on the right for the three caption buttons. |
| Window padding | 8 around the regions below the title bar | The regions are round rectangles on Mica. |
| Space between regions | 8 | |

### Command bar

A `Border.bar` of height 48 (`Height="{DynamicResource CommandBarHeight}"`) across the content area. It holds `Button.subtle` items with a space of 4, a `Rectangle.divider.vertical` between groups, and at most one `Button.accent` at the right end for the primary action. Layout: a `DockPanel` in the bar, the accent button with `DockPanel.Dock="Right"`, and a horizontal `StackPanel` with the subtle buttons.
A button shows an icon and a text (see [controls/button.md](controls/button.md), "Use in a view"). When the width is too small, the less used buttons go into a "More" menu (`Button.subtle.icon` with a `MenuFlyout`). Do not remove the text of the most used buttons first.
The bar is one tab stop when it has more than five buttons: set `KeyboardNavigation.TabNavigation="Once"` on the panel and move the focus with the Left and Right keys in a `KeyDown` handler. With five buttons or fewer, each button is a tab stop.

### Navigation pane and filter pane (left)

Width 256 (`Width="{DynamicResource PaneWidth}"`; the range is 240 to 320). A `Border.card` (padding 16, from the class) with its own vertical `ScrollViewer`.
The scroll bar is on top of the right edge of the content. Give the `ScrollViewer` the margin `{DynamicResource MarginScrollEdge}` and its content the margin `{DynamicResource PadRightMD}`: the bar is then in the padding of the card and does not cover the switches (see [controls/scroll-bar.md](controls/scroll-bar.md)).
Content from the top: an optional pane title (`bodyLarge`), a search box (if the pane filters), then groups. A group has a `bodyStrong` title and setting rows of height 32 (`ControlHeight`: a setting row holds a control and is not a list row) with a space of 4. Two groups have a space of 16 between them.

A row that holds a switch is a `Grid ColumnDefinitions="*,Auto"` with `ColumnSpacing="12"` and `Height="{DynamicResource ControlHeight}"`: the label (`TextBlock.label`) on the left, the switch on the right.
- The label has one line, an ellipsis (from the class `label`) and a tooltip with the same text. The tooltip has a function only when the label is cut.
- The usable label width in a pane of 256 with a switch is 256 - 32 (padding) - 12 (spacing) - 40 (track) - 12 (space after the track) - the width of the state text "On" or "Off". Write labels that fit. Shorten the text before you let it wrap. Two words are better than five.
- All switches of the pane are in one column on the right edge. All rows have the same height.
- To disable a setting, set `IsEnabled="False"` on the row `Grid`. The label then has the disabled text color.

A combo box or a text box in the pane has its label above it (space 8) and takes the full width of the pane (`HorizontalAlignment="Stretch"`). All combo boxes of the pane then have the same width.

A navigation pane (pages) is a `ListBox` with rows of 40 (`RowHeight`): icon 16, text, optional badge. The selected page has the selected row style: the stock Windows 11 selection indicator, an accent pill on the left edge.

### List and detail

The main list is in the centre and takes the width that is left. The detail pane is on the right, width 320 (range 280 to 400), a `Border.card`.

Narrow windows:
- BCU: the project design page `source/BCU.Avalonia/DESIGN.md` is the rule and comes before this skill. The window keeps its three columns (filter pane 256, list card, details pane 320) down to the minimum width of 1040. The list hides columns by the width rules of that page. There is no drawer.
- Generic rule, for an application that has no such design page: when the window is narrower than 1200, the detail pane closes and opens over the list as a drawer (see [controls/other-controls.md](controls/other-controls.md), `SplitView`).

A table is a `ListBox` in which each row has a `Grid` with fixed column widths. A header row above the list has the same `Grid` columns, the same padding and `bodyStrong`, secondary text. A header that sorts is a `Button.subtle` with the column name and an arrow icon; its automation name says the sort direction.
Do not draw lines between rows or columns. Right-align numbers. Put the unit in the header when all rows have the same unit.

Group headers are `TextBlock.groupHeader`: 24 high, one letter, regular weight, no count. A group header in a `ListBox` is a `ListBoxItem` with the class `header`: it takes no focus, no pointer input and no selection (see [controls/list-box.md](controls/list-box.md)).
Rows are 40 high (`RowHeight`). Controls and the setting rows of a pane are 32 high (`ControlHeight`). Bars are 48 (command bar) and 32 (status bar).

### Status bar

A `Border.bar` of height 32 (`Height="{DynamicResource StatusBarHeight}"`) at the bottom. Text in `caption`. The left side says the state of the list ("214 applications, 3 selected"). The right side shows a running operation: a text and a progress bar of width 120.
A status text that changes has `AutomationProperties.LiveSetting="Polite"`.

### Dialog

Use a dialog only for a decision that stops the work: a confirmation of a destructive action, an input that the action must have. Use an info bar for a message that does not need a decision.

| Part | Rule |
|---|---|
| Layer | `Border.smoke` over the full window, then the `Border.dialog` in the centre |
| Width | 320 to 548. A dialog that shows a list can be wider, 900 at most. |
| Radius | 8 |
| Padding | 24 |
| Title | `subtitle`, one line, says the action: "Uninstall 3 applications?" |
| Body | `body`; 12 below the title |
| Buttons | A row at the bottom, 24 below the body, on the same surface. The buttons are right-aligned with a space of 8. Each is 96 wide or more, and all have the same width. |
| Button order | Primary action on the left of Cancel (the Windows order). The primary button has `accent` and `IsDefault="True"`. Cancel has `IsCancel="True"`. |
| Destructive action | The primary button text is the verb ("Uninstall"), not "OK" or "Yes". The focus starts on Cancel. |

Keyboard: the focus stays in the dialog (`KeyboardNavigation.TabNavigation="Cycle"` on the dialog root). Esc closes it as Cancel. Enter starts the default button. When the dialog closes, the focus goes back to the control that opened it.
Avalonia has no `ContentDialog`. Build the dialog as an overlay in the window (a `Panel` over the content) or as a modal `Window` (`ShowDialog`). The overlay is the default for a dialog in the main window, because it keeps one window and the smoke layer. See [controls/surfaces.md](controls/surfaces.md).

A list in a dialog whose items take no selection and no pointer action (a plan, a list of results): each item is a `Border.row.static`. A group of options inside a dialog or a card: a `Border.card.inner`. Both are in [controls/surfaces.md](controls/surfaces.md).

### Settings page

A column of 1000 wide at most, left-aligned, padding 24. Each setting is a `Border.card` row of height 68 at least: icon 20, a title (`body`) with a description (`caption`, secondary) below it, and the control on the right edge. Related rows have a space of 4; groups have a `bodyStrong` title and a space of 24 above it.
A setting with more options is an `Expander` with the same header layout.

### Example: a window with a command bar, a filter pane, a list and a status bar

The block is the content of a `Window` that has `Width="1440" Height="900" MinWidth="1040" MinHeight="560"`.

```xml
<!-- snippet -->
<DockPanel Margin="{DynamicResource PadSM}">
  <Border Classes="bar" DockPanel.Dock="Top" Height="{DynamicResource CommandBarHeight}">
    <DockPanel AutomationProperties.Name="Commands">
      <Button Classes="accent" DockPanel.Dock="Right" VerticalAlignment="Center" Content="_Uninstall" />
      <StackPanel Orientation="Horizontal" Spacing="{DynamicResource SpaceXS}" VerticalAlignment="Center">
        <Button Classes="subtle" AutomationProperties.Name="Refresh" ToolTip.Tip="Refresh (F5)" HotKey="F5">
          <StackPanel Orientation="Horizontal" Spacing="{DynamicResource SpaceSM}">
            <TextBlock Classes="icon" Text="&#xE72C;" AutomationProperties.AccessibilityView="Raw" />
            <AccessText Text="_Refresh" VerticalAlignment="Center" />
          </StackPanel>
        </Button>
        <Button Classes="subtle" Content="_Export list" />
        <Rectangle Classes="divider vertical" Margin="{DynamicResource PadHorizontalXS}" />
        <Button Classes="subtle icon" AutomationProperties.Name="More options" ToolTip.Tip="More options">
          <TextBlock Classes="icon" Text="&#xE712;" />
        </Button>
      </StackPanel>
    </DockPanel>
  </Border>

  <Border Classes="bar" DockPanel.Dock="Bottom" Height="{DynamicResource StatusBarHeight}" Margin="{DynamicResource MarginTopSM}">
    <TextBlock Classes="caption" VerticalAlignment="Center" Text="214 applications, 1 selected"
               AutomationProperties.LiveSetting="Polite" />
  </Border>

  <Border Classes="card" DockPanel.Dock="Left" Width="{DynamicResource PaneWidth}" Margin="{DynamicResource MarginRegionLeft}">
    <ScrollViewer>
      <StackPanel Spacing="{DynamicResource SpaceXS}">
        <TextBlock Classes="bodyStrong" Text="Filters" Margin="{DynamicResource PadBottomXS}" />
        <Grid ColumnDefinitions="*,Auto" ColumnSpacing="{DynamicResource SpaceMD}" Height="{DynamicResource ControlHeight}">
          <TextBlock x:Name="SystemLabel" Classes="label" Text="Show system components" ToolTip.Tip="Show system components" />
          <ToggleSwitch Grid.Column="1" AutomationProperties.LabeledBy="{Binding #SystemLabel}" />
        </Grid>
        <Grid ColumnDefinitions="*,Auto" ColumnSpacing="{DynamicResource SpaceMD}" Height="{DynamicResource ControlHeight}">
          <TextBlock x:Name="StoreLabel" Classes="label" Text="Show Store apps" ToolTip.Tip="Show Store apps" />
          <ToggleSwitch Grid.Column="1" IsChecked="True" AutomationProperties.LabeledBy="{Binding #StoreLabel}" />
        </Grid>
        <Grid ColumnDefinitions="*,Auto" ColumnSpacing="{DynamicResource SpaceMD}" Height="{DynamicResource ControlHeight}" IsEnabled="False">
          <TextBlock x:Name="UpdatesLabel" Classes="label" Text="Show updates" ToolTip.Tip="Show updates" />
          <ToggleSwitch Grid.Column="1" AutomationProperties.LabeledBy="{Binding #UpdatesLabel}" />
        </Grid>

        <TextBlock Classes="bodyStrong" Text="View" Margin="{DynamicResource PadTopLGSM}" />
        <TextBlock x:Name="SortLabel" Classes="label" Text="Sort by" Margin="{DynamicResource PadBottomXS}" />
        <ComboBox SelectedIndex="0" HorizontalAlignment="Stretch" AutomationProperties.LabeledBy="{Binding #SortLabel}">
          <ComboBoxItem Content="Name" />
          <ComboBoxItem Content="Install date" />
          <ComboBoxItem Content="Size" />
        </ComboBox>
      </StackPanel>
    </ScrollViewer>
  </Border>

  <Border Classes="card" Margin="{DynamicResource MarginTopSM}" Padding="{DynamicResource PadSM}">
    <ListBox SelectedIndex="3" AutomationProperties.Name="Applications">
      <ListBoxItem Classes="header"><TextBlock Classes="groupHeader" Text="7" /></ListBoxItem>
      <ListBoxItem>
        <Grid ColumnDefinitions="*,96,Auto" ColumnSpacing="{DynamicResource SpaceMD}">
          <TextBlock Classes="label" Text="7-Zip 24.08" />
          <TextBlock Grid.Column="1" Classes="caption secondary" Text="5.6 MB" TextAlignment="Right" VerticalAlignment="Center" />
          <Border Grid.Column="2" Classes="badge success"><TextBlock Text="Verified" /></Border>
        </Grid>
      </ListBoxItem>
      <ListBoxItem Classes="header"><TextBlock Classes="groupHeader" Text="N" /></ListBoxItem>
      <ListBoxItem>
        <Grid ColumnDefinitions="*,96,Auto" ColumnSpacing="{DynamicResource SpaceMD}">
          <TextBlock Classes="label" Text="Notepad++ 8.6" />
          <TextBlock Grid.Column="1" Classes="caption secondary" Text="14.2 MB" TextAlignment="Right" VerticalAlignment="Center" />
          <Border Grid.Column="2" Classes="badge caution"><TextBlock Text="Not signed" /></Border>
        </Grid>
      </ListBoxItem>
    </ListBox>
  </Border>
</DockPanel>
```

## 7. How a style overrides the Fluent theme

These four facts decide if a style has an effect.

1. **A style with a state wins over a value of the template.** The value order in Avalonia is: animation, local value, style with a trigger, template, style with no trigger. A template part that has `Background="{DynamicResource X}"` in the template keeps that value against `Selector="ToggleSwitch /template/ Border#OuterBorder"`. Add a state to the selector: `ToggleSwitch:unchecked /template/ Border#OuterBorder`. For a part that has no state pseudo-class, use `:not(:disabled)` for the rest state and a second style for `:disabled`.
2. **There is no specificity.** Between two styles of the same kind, the later one wins. The styles of the application come after the ControlTheme. In the application, the order of the files in `Fluent2.axaml` decides. A style for `Expander` that must win over a style for `ToggleButton` comes later.
3. **A local value stops all styles.** `Background="..."` on a control in a view wins over each state style. Never set a brush, a size or a radius as a local value on a control that has state styles.
4. **A resource key is the way to change a value that the template reads.** `Application.Resources` come before the resources of `FluentTheme`. Metrics.axaml uses this for `ControlCornerRadius`, `ScrollBarSize`, `CheckBoxMinHeight`, `TextControlPlaceholderOpacity` and `SliderTrackThemeHeight`.

When you write a style for a control that has no card, open its ControlTheme in the Avalonia source (`src/Avalonia.Themes.Fluent/Controls/<Control>.xaml`, tag 11.3.x). Copy each selector of the ControlTheme that sets a brush. Write the same selector with the token of this skill. Then render each state and read the values back (see [review-checklist.md](review-checklist.md), "State sheet").

## 8. Keyboard and UI Automation

- Each action works with the keyboard only. Tab order follows the visual order: left to right, top to bottom, region by region.
- A group of items of one kind (a list, a set of radio buttons, a menu, a long command bar) is one tab stop. Arrow keys move in the group.
- The window has access keys or shortcut keys for the most used commands. A shortcut shows in the tooltip of its button and in its menu item.
- F6 moves the focus between the regions of the window (command bar, panes, list). Shift+F6 goes back. Implement it in the code of the window (see the example below).
- The first focus of a window is on the main list or the search box. It is never on a destructive button. Set it in the `Opened` handler of the window.
- A `ListBox` takes no focus itself (`Focusable` is false). To give the focus to a list, give it to a row: `list.ContainerFromIndex(index)` of the selected row or of the first row, after `list.ScrollIntoView(index)`. A call of `list.Focus()` does nothing.
- A `Button` whose content is a panel (an icon and a text) has the type name of the panel as its UI Automation name (`Avalonia.Controls.StackPanel`). Give such a button `AutomationProperties.Name`. A test must read the name from the automation peer of each control (`ControlAutomationPeer.CreatePeerForElement(control).GetName()`) and fail on an empty name or a type name.
- Each control has an automation name. A text content is the name. A control with no text content gets `AutomationProperties.Name`, or `AutomationProperties.LabeledBy` when a visible label names it.
- A state is never color alone. A badge has a text. A chip and a switch report their toggle state.
- A text that changes without user action (status, progress, error) has `AutomationProperties.LiveSetting`.
- Each pointer target is 24 x 24 or larger. Standard controls are 32 high.
- Text has a contrast of 4.5:1 or more against its background (3:1 for text of 24 px or more). The outline of an input and the parts that give a state have 3:1 or more.

```csharp
// snippet: F6 and first focus (in the window class)
// Each region is a pair: the container of the region, and the control in the region that takes the focus.
// The regions are in visual order, for example:
// EnableRegionKeys(new (Control, Control)[] { (CommandBar, RefreshButton), (FilterPane, FirstFilterSwitch), (ListCard, AppList) }, AppList);
private void EnableRegionKeys((Control Container, Control Target)[] regions, Control first)
{
    // No navigation method: the focus outline shows from the first key on, not when the window opens.
    Opened += (_, _) => first.Focus();
    AddHandler(KeyDownEvent, (_, e) =>
    {
        if (e.Key != Key.F6) return;
        var focused = FocusManager?.GetFocusedElement() as Visual;
        var current = Array.FindIndex(regions, r => focused is not null && (ReferenceEquals(r.Container, focused) || r.Container.IsVisualAncestorOf(focused)));
        var back = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var next = current < 0
            ? (back ? regions.Length - 1 : 0)
            : (current + (back ? -1 : 1) + regions.Length) % regions.Length;
        regions[next].Target.Focus(NavigationMethod.Tab);
        e.Handled = true;
    }, RoutingStrategies.Tunnel);
}
```

The handler finds the current region with `Container.IsVisualAncestorOf(focused)`: the region whose container holds the control that has the focus. F6 gives the focus to the `Target` of the next region, and Shift+F6 to the `Target` of the region before. From the last region F6 goes to the first. Each region has its own container (the `Border` of the bar, the pane or the list card) and its own target. Usings: `Avalonia`, `Avalonia.Controls`, `Avalonia.Input`, `Avalonia.Interactivity`, `Avalonia.VisualTree`.

Each card gives the keys and the control type of its control. Sources: [Keyboard interactions](https://learn.microsoft.com/windows/apps/develop/input/keyboard-interactions), [Keyboard accessibility](https://learn.microsoft.com/windows/apps/design/accessibility/keyboard-accessibility), [Accessibility checklist](https://learn.microsoft.com/windows/apps/design/accessibility/accessibility-checklist).

## 9. High contrast

A contrast theme of Windows gives eight colors. The theme of this skill maps each token to one of them (see [token-map.md](token-map.md)).

| System color | Use |
|---|---|
| `Window` / `WindowText` | Surfaces and their text |
| `ButtonFace` / `ButtonText` | Controls at rest and their text and outline |
| `Highlight` / `HighlightText` | Pointer over, pressed, selected, on, and the accent button |
| `GrayText` | Disabled content |
| `Hotlight` | Links |

Rules for a view:
- Use the tokens. A hex value in a view does not change in a contrast theme.
- Each surface that you separate with a fill in light and dark also has an outline. In a contrast theme all surfaces have the `Window` color, and only the outline separates them. `Border.card` and `Border.dialog` have one. `Border.bar` has no outline of its own (stock Windows 11).
- Mica is off. The window root uses the solid background.
- Do not use opacity to make a disabled state. Use `TextFillColorDisabled`.

Avalonia does not follow a contrast theme of Windows by itself: `FluentTheme` has a light and a dark variant only. `Fluent2HighContrast.cs` adds the third variant and follows the Windows setting (see [build-recipe.md](build-recipe.md)).
Source: [Contrast themes](https://learn.microsoft.com/windows/apps/design/accessibility/high-contrast-themes).

## 10. Display scale

Avalonia is per-monitor DPI aware. All sizes in this skill are device-independent. Rules:
- Do not use a bitmap for an icon. Use the icon font or a vector `Path`. An application icon in a list is a bitmap from the system: request it at the size times the scale.
- Keep `UseLayoutRounding` on (the default). An outline of 1 then stays one device pixel wide at 100% and is not between two pixels at 150%.
- Check each view at 100%, 125%, 150% and 200%. At 150% a window of 1040 x 560 device-independent pixels needs 1560 x 840 device pixels; the layout does not change, but text that fits by one pixel at 100% can be cut at 150%. Leave 4 of reserve in each text column.
- A headless check does not prove the real scale of Windows. The window is also run at 125%, 150% and 200% on a real Windows session (`tools/ci/real-window-check.ps1`, see `source/BCU.Avalonia/DESIGN.md` section 9). On the hosted runner only the screen mode 1600 x 1200 offers 200%, and the minimum window of 1040 x 560 DIP needs 2106 x 1191 px there, so the minimum size at 200% is not held.

## 11. What not to do

- Do not set a hex color, a `CornerRadius`, a `Height` of a control or a `FontSize` in a view. Use a class or a key.
- Do not give a toolbar button an outline.
- Do not show a state with color alone.
- Do not draw a border on one side of a control where stock Fluent 2 draws a closed outline.
- Do not let a control label go to a second line.
- Do not use more than one accent button in a window or a dialog.
- Do not use the classes or tokens of the web skill (`rem`, breakpoints, CSS variables). They do not exist here.
- Do not copy a full ControlTemplate from Avalonia or from another theme into the application to change a color. Use a style with a state selector.
- Do not report a view as complete from the code alone. Capture it (see [review-checklist.md](review-checklist.md)).
