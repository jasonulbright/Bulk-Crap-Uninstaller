# Design specification: Avalonia main window

This page is the design specification of `BCU.Avalonia`. A change to the window follows this page. A change to a rule changes this page in the same pull request.

## 1. Design system

- Design system: stock Fluent 2, Windows 11 (Microsoft Learn, "Design and code Windows apps"), as the baseline (section 2).
- Skill: `doc/design/skill/` (start at `SKILL.md`). It holds the tokens, the style of each control, the layout rules, the open points and the review checklist. The author of a change reads it first. Where this page and the skill differ, this page applies. The `frontend-design` skill is the workflow; the skill in `doc/design/skill/` is its Avalonia implementation layer.
- Control library: Avalonia `FluentTheme` with the style layer of the skill on top (`Themes/Fluent2/`). No other control library.
- Mockup: `doc/design/avalonia-main-window/`. Light with Mica is the default. Dark with Mica is approved too. The mockup values that differ from stock Fluent 2 (corner radius 6, control height 36, a fixed accent) are not the baseline; see section 2.
- Theme files. They are the only files with a spacing, size, radius, font size or color value.

| File | Content | Source |
|---|---|---|
| `Themes/Fluent2/Palette.axaml` | The colors of the light and the dark theme | The skill (`build-recipe.md`). Do not edit it here: change the skill and extract the file again. |
| `Themes/Fluent2/Metrics.axaml` | Sizes, spacing, radius, type | The skill |
| `Themes/Fluent2/Fluent2.axaml`, `Themes/Fluent2/Controls/*.axaml` | The style of each control and each surface class | The skill (`controls/*.md`) |
| `Themes/Fluent2/Motion.axaml`, `Fluent2Motion.cs` | Transitions, only while Windows shows animations | The skill |
| `Themes/Fluent2/Fluent2HighContrast.cs` | The contrast theme from the Windows system colors | The skill |
| `Themes/Fluent2/Fluent2Backdrop.cs` | Mica, and the class `mica` on the window while Windows supplies it | The skill |
| `Themes/DesignTokens.axaml` | Tokens of this application only: the tile colors, the tracks and the paddings of the window | This project |
| `Themes/AppStyles.axaml` | Styles of this application only: cells, tiles, the size map bar, the flow dialog | This project |
| `Themes/AppTheme.cs` | The theme choice of the user, and the contrast theme before it | This project |

`App.axaml` loads them in this order: `Palette.axaml`, `Metrics.axaml`, `DesignTokens.axaml`, then the styles `FluentTheme`, `Fluent2.axaml`, `AppStyles.axaml`. A view sets no color, size or weight of its own: it uses a class of the skill (`Button.accent`, `Button.subtle`, `ToggleButton.chip`, `Border.bar`, `Border.card`, `Border.row`, `Border.badge`, `Border.dialog`, `TextBlock.caption`, `TextBlock.bodyStrong`, `TextBlock.label` and the others in `controls/surfaces.md` and `controls/base.md`).

## 2. Baseline and deviations

Stock Fluent 2 (Windows 11) is the **baseline** of this window. It is the starting point of every value. It is not the final word.

Owner instruction, 2026-12-26: the goal is stock Fluent 2, which is the purpose of the skill. Stock is a baseline and not the final word. Before this instruction the window had no proper baseline.

Rules:

1. Every value starts at stock Fluent 2 / Windows 11: control corner radius 4, overlay corner radius 8, standard control height 32, the accent color of Windows (the system accent), and text on the accent as WinUI 3 has it (white in light, black in dark). A selected list row, navigation item or combo box item shows the stock selection indicator: an accent pill (3 x 16, radius 1.5) on its left edge, with the fill.
2. A later change is allowed only as a deliberate deviation from the baseline. A deviation cites a dated, quoted owner instruction and is listed in the deviations table below.
3. Feedback that the owner gave before the stock baseline was finished is not a standing rule. An earlier "owner rule" stays only if there is an exact dated quote of the owner stating it as a rule. Otherwise it is withdrawn and the value goes back to stock. Feedback that the owner gives before the baseline is finished is queued, not applied (rule 4).
4. Finish the stock baseline completely first: apply it to every view and meet the test bar. Ask the owner for feedback only after that. The owner may ask to see work in progress and comment on it. That feedback is not applied during the baseline. Write it down word for word, with the date, in the post-baseline feedback queue below, and keep building stock Fluent 2. Review the queue only after the baseline is finished. Owner instruction, 2026-12-26: feedback on work in progress does not jump the queue. It is evaluated after the baseline. A remark made in passing never becomes a rule.
5. Review of the queue: the default is to accept each item as a dated deviation. An agent must not drop or reject an item because it deviates from the baseline or from stock Fluent 2, or for any similar reason: every piece of feedback is a deviation by definition. The only valid reasons to drop an item are: it cannot be built in Avalonia (with evidence); it fails accessibility, contrast or high-contrast checks (with the measured result); it directly conflicts with another accepted item; or the owner later withdrew it in writing. Any other drop is a defect.
6. Finish or explicitly close out unfinished UI work. Do not leave half-applied changes.

The workflow of the `frontend-design` skill applies to every change of this window. The skill in `doc/design/skill/` is its Avalonia implementation layer.

Baseline items that are not yet at the stock value in the code are tracked in section 8. The post-baseline queue was reviewed on 2026-12-26: Q-1 is satisfied by the baseline, Q-2 and Q-3 are accepted as deviations D-1 and D-2, Q-4 is closed because no owner instruction exists, and Q-5 is accepted (see the queue).

### Earlier items recorded as owner rules

| Earlier item | Record | Exact dated owner quote? | Status |
|---|---|---|---|
| Rows and bars are closed rounded rectangles; no left-edge color strips; no open-sided bars | Agent session note, 2026-12-24 (agent paraphrase) | No (the instruction is recorded in Q-1) | Withdrawn as a rule. Reviewed as Q-1: the baseline satisfies the quote. |
| Corner radius 6 | Mockup value, matched in PR 177 (agent record) | No (the sign-off is in Q-3, and its exact words are in D-2) | Withdrawn as a baseline value. Accepted as deviation D-2: the Comfortable density level. |
| Control height 36 | Mockup value, matched in PR 177 (agent record) | No (the sign-off is in Q-3, and its exact words are in D-2) | Withdrawn as a baseline value. Accepted as deviation D-2: the Comfortable density level. |
| Fixed accent `#0078D4` | `DESIGN.md` at PR 179 (agent record) | No | Withdrawn. Q-4 is closed: no owner instruction exists. Baseline: system accent. |
| Slim letter group headers, no counts | Recorded as part of the approved mockup (agent record) | No (the exact words are in D-1) | Withdrawn as a rule. Accepted as deviation D-1. |
| Certificate state as a text badge | Mockup intent (agent record) | No | Kept as an accessibility requirement: a state is never shown by color alone (WCAG 1.4.1). |
| Light and dark with Mica | Mockup approved by the owner, 2026-12-24 and 2026-12-25 (agent record) | No exact quote | Kept: light and dark themes with Mica are stock Windows 11. |

### Deviations from the baseline

| Id | Deviation | Dated owner quote | Date | Status |
|---|---|---|---|---|
| D-1 (Q-2) | Group headers of the list are slim (24 high), show the letter only, and show no count. The stock baseline has no slim, letter-only group header, so this is a deviation. | "what value do these letter rows provide? are they in the og current ui?" then "slimmer only. no one cares about letter count." | 2026-12-24 | Accepted. In the code now (`TextBlock.groupHeader`, `Themes/Fluent2/Controls/Surfaces.axaml`). It stays when the density level changes. |
| D-2 (Q-3) | Corner radius 6 and control height 36 are accepted values of the signed-off mockup. They are the Comfortable density level (control 36, row 44, control radius 6). The default level is Standard (the stock baseline). | "i'll sign off on that" (the final mockup, which used corner radius 6 and control height 36) | 2026-12-24 | Accepted. Built in section 10 as the Comfortable level of the density slider. The default is Standard. The owner can choose the default level after seeing it: it is the value `Density` of `AppSettings` (one line). |

### Post-baseline feedback queue

Reviewed only after the stock baseline is finished on every view and meets the test bar. Each item is then accepted as a dated deviation, or dropped only for one of the valid reasons in rule 5.

| Id | Feedback, as recorded | Date recorded | Source | Status |
|---|---|---|---|---|
| Q-1 | Owner instruction, 2026-12-24: the rows must be fully enclosed rounded rectangles like native Windows 11 rows, with no one-sided edge strip. | 2026-12-24 | Owner, chat | Closed 2026-12-26 as satisfied by the baseline. No deviation. See the decision below. |
| Q-2 | Owner, 2026-12-24: asked what value the letter rows give, and asked for slimmer group headers with no letter count. The exact words are in D-1. | 2026-12-24 | Owner, chat | Accepted 2026-12-26 as D-1. |
| Q-3 | Owner, 2026-12-24: signed off the final mockup (corner radius 6, control height 36). The exact words are in D-2. | 2026-12-24 | Owner, chat | Accepted 2026-12-26 as D-2, as the Comfortable density level (Q-5). |
| Q-4 | One fixed accent color `#0078D4`, not the accent color of Windows. The entry was an agent record of the mockup. No owner message asks for a fixed accent. | 2026-12-25 (agent record) | `doc/design/avalonia-main-window/README.md` | Closed 2026-12-26: no owner instruction exists. The stock system accent stays. Not built, and not a deviation. See the decision below. |
| Q-5 | Owner, 2026-12-26 13:46 ET: a request for a display scaling slider with density effects, so that the user can run the default density or a leaner, slimmer UI. The owner accepted the request on 2026-12-26 13:47 ET. | 2026-12-26 | Owner, chat | Accepted and built (pull request "Add a density setting"). See "Q-5 approach and status" and section 10. |

#### Review of Q-1 to Q-4 (2026-12-26)

Q-1. The instruction bans two shapes: a heavy left-side mark that looks like a parenthesis, and bars that run on with no right end. The strip of the mockup was `box-shadow: inset 3px 0 0` in the color of the certificate state. It ran along the full height of the row, followed the corner radius of the row, and had no counterpart on the right side (mockup commit `319edaa8` removed it). The owner also names the positive target: the standard border drawing of Avalonia for rows, which looks native in Windows 11. The baseline has these facts, which a read of the theme files shows (`Themes/Fluent2/Controls/ListBox.axaml`, `Surfaces.axaml`):

- A row is a fully enclosed rounded rectangle (radius on all four corners, a 1 px outline that is transparent at rest). `Border.bar` is a rounded rectangle too. No style uses a one-sided `BorderThickness`, except the stock TextBox underline (`1,1,1,2`), which is the one stock exception.
- The only mark on the left edge is the stock WinUI selection indicator: 3 x 16, radius 1.5, in the middle of the row height (16 of 40, so 40% of the height), shown only on the selected row, with the fill as the second sign. It is not a strip that runs along the row, it carries no certificate state, and it does not look like a parenthesis. It is the standard Windows 11 drawing that the instruction asks for.
- No bar runs open-ended: the size map bar is a rounded bar with all four sides.

Decision: the stock pill does not violate the instruction, so the selected row does not change to an accent outline. Q-1 is closed as satisfied. If the owner sees the pill and wants the accent outline instead, that is a new instruction and starts a new queue item.

Q-4. The vault records a fixed accent only as an agent record of the mockup. No message of the owner asks for it. Q-4 is therefore not owner feedback and cannot be a deviation. It is closed with the reason "no owner instruction exists; stock system accent stays". Nothing is built. The accent follows the accent color of Windows. The Windows accent setting is not changed by this work.

#### Q-5 approach and status

Recorded with Q-5. Status 2026-12-26: accepted and built. Section 10 is the design as built. The points of the first approach and what became of them:

- A density setting in discrete steps. Built: a slider with three steps, Compact, Standard (the default) and Comfortable. Steps, not a continuous slider, because Fluent uses a 4 px grid.
- Compact follows the Compact density of WinUI (about 24 px control height). Built with 28, not 24 (section 10 gives the reason). `FluentTheme` `DensityStyle="Compact"` was not used: the skill layer sets the heights of the controls itself, from the keys of `Metrics.axaml`, so the density files change these keys.
- Each step swaps a resource dictionary at run time (heights, paddings, gaps, radius), applied with `DynamicResource`. Built: `Themes/Density/*.axaml` and `Themes/AppDensity.cs`. The views changed from `StaticResource` to `DynamicResource` for these keys.
- Type size stays tied to Windows text scaling and is not reduced by density. Built: no font size and no pointer target floor is in a density file (a test checks it).
- An optional separate whole-UI zoom: not built. It is not part of the request that the owner accepted.

## 3. Layout

| Part | Rule |
|---|---|
| Window | Default 1440 x 900. Minimum 1040 x 560. Padding 8 around the regions below the title bar, and 8 between two regions. |
| Region | The filter pane, the list card and the details pane are a `Border.card` (radius 8) with an outline. The command bar and the status bar are a `Border.bar` (radius 4) with no outline of their own, as in stock Windows 11. The window background, or Mica, shows between them. |
| Title bar | 48 high (the height of a title bar with a search box). Icon 16 x 16, 16 from the left edge. Title 16 from the icon. Search box in the center, 520 wide at most. No surface of its own. |
| Command bar | 48 high. The commands are subtle buttons (no outline at rest). One primary button (accent) at the right edge: Uninstall. The commands that are used less are in the menu of the "More commands" button (`Button.subtle.icon` with a flyout). A command of the context menu of the list is also in the command bar, in that menu or in the details pane. While a search for an application by window, folder or file runs, the command bar shows the subtle button "Stop the search"; Escape does the same. |
| Body | Three regions: filter pane 256, list card (free width), details pane 320. |
| Details pane | The values (name, badges, rows of values) are in a scroll area (`DetailsView`). The actions of the application (Copy details, Open install folder, Open registry key, Open website) and the Uninstall button are below the scroll area, in a block that does not scroll, so an action is never cut by the edge of the scroll area and stays reachable at 1040 x 560 and at 150%. `Details_actions_are_reachable_for_each_size_and_scale` measures it. The scroll area takes the keyboard focus (Tab, with the focus outline of the skill, and the name "Application details"), and Page up, Page down, Home, End and the arrow keys scroll it, so a keyboard user reaches the last values at 1040 x 560 and 150%. Enter on Copy details replaces the text on the clipboard with the details text of the application, as the button says, and does nothing else. |
| Filter pane | Each setting is a row of minimum height 32: the label takes the free width and the switch is at the right edge. The switch shows the state text "On" or "Off" after the track, so the label has the 172 less the gap of 12 and the width of the state text. A label has two lines at most (class `label wrap`), then an ellipsis, and a tooltip with the whole text; the row grows to 40 for two lines. All switches are in one column, with the track and the state text at the same place in each row. A combo box has its label above it and takes the width of the pane. The Appearance group ends with the density slider (section 10): the label and the name of the level on one line, the slider below. The scroll bar is in the padding of the card, not over the switches. |
| Status bar | 32 high. |
| List card | It holds the quick filter chips, the view bar, the bar of an active advanced filter, the column names and the rows. |
| View bar | One line below the chips: the label "View", the view box (240 wide at most), and two subtle icon buttons at the right edge: Advanced filter and List options. List options opens a menu with the commands Columns, Advanced filter and Open uninstall list, and four check items: Check boxes, Command bar, Settings pane, Status bar. The view bar is in the list card, so it stays when the settings pane is hidden. |
| Advanced filter bar | A `Border.infoBar` (closed outline, radius 4) below the view bar while an advanced filter is on: a text with the count of filters, and the buttons Edit and Clear. When a regular expression of a filter took too long, or the filters could not be tested, the bar has the class `caution` and the text gives the names of the filters or the reason. While it shows, the view box and the "Show in list" switches are disabled and a caption in the pane says why. |
| Hidden regions | The command bar, the settings pane and the status bar can be hidden. The list card and the details pane take the room. |
| Message bar | While the status bar is hidden, a status text that reports a failure shows in a `Border.infoBar.critical` in the place of the status bar: the text (live region, assertive) and a subtle icon button "Close the message". It goes away with the next status text, when the user closes it, or when the status bar shows again. A text `StatusAnnouncer` with no opacity and no hit test keeps the status text in the accessible tree as a polite live region while the status bar is hidden. It is empty while the message bar shows, so a failure is announced one time. |
| Row | 40 high at least, radius 4, no space between rows (the Standard density level; Compact is 32 and Comfortable is 44 with radius 6, see section 10). The row has no fixed height: it is as high as its content needs. The icon size setting can make the content taller than the minimum: the row is then the icon plus the 2 pixels of the outline (section 12). The item of the list box is the row. At rest it has no fill and no outline. |
| Group header | Slim (24 high), letter only, Regular weight, no count. It takes no focus and no pointer input. This is the accepted deviation D-1 (Q-2). |
| List dialog | The Columns dialog and the Advanced filter dialog are a `Border.dialog` over the smoke layer, as the flow dialog: the window below is disabled, Tab stays in the dialog, the buttons are 96 wide or more, one is the accent button (Apply), and Cancel is the last button and has the focus when the dialog opens. Escape cancels. The focus returns to the control that opened the dialog. Columns: one `Border.row.static` for each column with a check box, the buttons Move up and Move down, and a width box of 96. Advanced filter: one `Border.card.inner` for each filter with its name, its kind (include or exclude) and one `Border.row.static` for each condition; 900 wide at most. A message of a file is a `Border.infoBar`. |
| Startup manager dialog | A `Border.dialog wide` over the smoke layer, as the list dialogs: the window below is disabled, Tab stays in the dialog, F6 and Shift+F6 move between three regions (search and type, list, buttons), and Escape ends the delete question first and then closes the dialog. The list is a `ListBox.detail` with one card row for each entry; the state is a badge with a word (Enabled, Disabled or Unknown), the type is a text. The delete question replaces the list inside the dialog: one accent button (Delete), Cancel has the focus. The status line is a `Border.infoBar` and a live region; a failure uses the class `critical`. No new deviation from stock Fluent 2. |
| Flow dialog | `Border.dialog`: radius 8, shadow, padding 24, 900 wide at most, over the smoke layer on the whole window. The notes scroll and leave 120 or more to the list. The buttons stay in view, are 96 wide or more, and one is the accent button. An item of a plan or a result list is a `Border.row.static`. A group of options is a `Border.card.inner`. |
| Command dialog | `Border.dialog.tool`: the dialog of one command (Modify, MsiExec, properties, the list of windows, help, about), over the same smoke layer. A confirmation and the about page are 548 wide at most. A dialog with a list has the class `wide` and the size of the flow dialog. The command dialog and the flow dialog are never open together. |

Width rules (`Views/ListColumnRules.cs`). The measure is the width of the list card: the width of the window less 608 (the two panes and the spaces). The window follows the card from its first layout on, so the rule holds at each window size and each display scale.

| List card width | Window width | Columns |
|---|---|---|
| 800 or more | 1408 or more | Name, Publisher, Certificate, Version, Installed, Size |
| 704 to 799 | 1312 to 1407 | Installed is hidden |
| 608 to 703 | 1216 to 1311 | Installed and Version are hidden |
| less than 608 | less than 1216 | Installed, Version and Publisher are hidden |

The name column takes the free width, 160 at least and 560 at most. The rest of the width goes to an empty track after the last column. A column shows only when the name keeps its width, so no column name is cut. The details pane shows each hidden value.

Columns of the user (`Models/ListColumns.cs`, `Views/ColumnGrid.cs`). The table above is the result of the general rule for the default columns. The user chooses the columns, their order and their widths (48 to 800, a multiple of 4) in the Columns dialog. The general rule: the name, the certificate and the size always show. The fixed part is 48 (the paddings and outlines around a row), 32 for the check boxes when they show, 184 for the name, and the widths of the certificate and the size when they are chosen. The other columns are taken in the order of the user. A column shows while the sum of the widths fits in the list card. The first column that does not fit, and each column after it that can be hidden, is hidden. The column names and each row use one layout object, so a cell always starts where its column name starts. Only the six default columns have a name that is a button and sorts the list; the name of each other column is a text.

Check boxes off: the column of the check boxes has no width, the list selects more than one row, and the selected rows are the marked applications.

Keyboard: Tab goes through the regions in the order search box, command bar, filter pane, list, details pane (the tree holds the three columns in a `Grid` with auto, fill and auto columns in that order, which lays out the same as the former dock). The command bar has more than five buttons, so it is one tab stop (`KeyboardNavigation.TabNavigation="Once"`): Left and Right move between its buttons (the keys swap in a right to left window), Home and End go to the first and the last, and Tab comes back to the button that had the focus last (`Tab_goes_through_the_regions_in_visual_order_and_the_command_bar_is_one_stop`). In the dialogs of the columns and of the advanced filter Apply is the default button (Enter); the confirmation of the uninstall has no default button and Cancel has the focus, because the uninstall is destructive. The first focus is on a row of the list (on the search box while the list is empty). F6 moves the focus to the next region and Shift+F6 to the region before: search box, command bar, filter pane, list, details pane. A region with nothing that takes the focus is not a stop, and a hidden region is not a stop. While the flow dialog, a command dialog or a list dialog is open the focus stays in it, and Escape cancels a list dialog. F1 opens the help page. Alt+Enter opens the properties of the selected application. A key that a menu shows has a `KeyBinding` on the window. Enter on a row is the keyboard path of a double click on the row: by the setting "Double click on a row" it moves the focus to the details pane, opens the confirmation of the uninstall flow, or does nothing. Only the uninstall changes the marks: a row that is not marked becomes the only marked row.

Keys of the window. The first seven are `Window.KeyBindings`: F1 and Alt+Enter in `MainWindow.axaml`, the next five in `MainWindow.AddListKeys` (F5, Ctrl+A, Ctrl+Shift+A, Ctrl+I and Ctrl+F). Each of the first four of these five (not Ctrl+F) is also a command of the command bar and an item of the row menu, which shows the key:

| Key | Command |
|---|---|
| F1 | Help |
| Alt+Enter | Properties of the selected application |
| F5 | Reload |
| Ctrl+A | Select all. Not while a text box has the focus: there the key keeps its own function and selects the text. |
| Ctrl+Shift+A | Select none. Not while a text box has the focus. |
| Ctrl+I | Invert selection. Not while a text box has the focus. |
| Ctrl+F | Focus the search box in the title bar and select its text. Not while a dialog or the uninstall flow is open, and not while another text box has the focus. |
| F6, Shift+F6 | Next region, region before |
| Enter on a row | The action of a double click |
| Escape | Cancel a list dialog |

The help page (F1) lists these keys, except Ctrl+F. A key of the first seven rows does nothing while the uninstall flow, a command dialog or a list dialog is open.

Hidden command bar: a hidden region is not in the accessible tree, so each command of the command bar has a second path. The row menu (`RowMenu`) has each command of the command bar and of its "More commands" menu, except the startup manager. The menu of the view bar has a "More commands" submenu (`ViewMoreCommandsMenuItem`) with the 10 commands that need no selected row: Reload, Export, Uninstall, Uninstall quietly, Uninstall by window, by folder and by file, Startup manager, Help and About. The startup manager is in this submenu only, so the submenu is its second path. A command that is new in the command bar goes into the row menu or into this submenu; a test checks that each command of the bar is in one of them.

Without check boxes the selection of the list is the set of marked applications. When the view model changes the marks (`ChecksReplaced`: select all, a filter, a bar of the size map), the list selects the marked rows. When the list changes the selection, the view model gets the rows and the list does not select again.

## 4. Tokens

The values are in `Themes/Fluent2/Metrics.axaml` and `Themes/Fluent2/Palette.axaml`. The table of each token, with its Fluent 2 name and its value in light, dark and a contrast theme, is in `doc/design/skill/token-map.md`. This section gives the values of the Standard density level, which is the stock baseline (section 2). The other two levels replace the keys that section 10 lists. Code values that still differ from the baseline are listed in section 8.

| Token | Value | Use |
|---|---|---|
| `SpaceXS`, `SpaceSM`, `SpaceMD`, `SpaceLG`, `SpaceXL` | 4, 8, 12, 16, 24 | Spacing: multiples of 4 |
| `ControlCornerRadius` | 4 | Rows, bars, buttons, boxes, tiles |
| `OverlayCornerRadius` | 8 | Cards, the dialog, flyouts |
| `SmallCornerRadius`, `ToolTipCornerRadius` | 4 | The box of a check box, a tooltip |
| `BadgeCornerRadius` | 10 | Badges (height 20) |
| `ChipCornerRadius` | 16 | Chips (height 32) |
| `FontSizeCaption` | 12 | Second line of a row, badges, group headers, labels of the details |
| `FontSizeBody` | 14 | Text, controls, column names (Semibold), section names (Semibold) |
| `FontSizeBodyLarge` | 18 | Name in the details pane |
| `FontSizeSubtitle` | 20 | Title of the dialog |
| `ControlHeight` | 32 | Buttons, boxes, a setting row |
| `RowHeight` | 40 | A row of a list |
| `TargetMin` | 24 | The smallest pointer target |
| `BadgeHeight`, `IconSize` | 20, 16 | |
| `StrokeThin`, `StrokeFocus` | 1, 2 | Outline, focus outline |
| `AccentFillColorDefaultBrush` | System accent: `SystemAccentColorDark1` in light, `SystemAccentColorLight2` in dark | The primary button, the on state, the selection indicator. |

Type: the font is Segoe UI Variable, then Segoe UI. The icons are Segoe Fluent Icons, then Segoe MDL2 Assets. Only Regular and Semibold are in use. Semibold is never smaller than 14. No text is smaller than 12. No text is bold or italic. Text is in sentence case. A view sets no font weight: the class of the text sets it.

Color: a view uses the brushes of the palette only by key (`DynamicResource`). The accent follows the accent color of Windows.

Tokens of the application (`Themes/DesignTokens.axaml`): the eight tile colors with the color of the letter on them, the tracks of the window grid, the paddings of the window, and the sizes of the window. The tile colors are the same in each theme, also in a contrast theme: a tile stands for the icon of the application and gives no state.

Baseline values of the skill that this page keeps:

- O-02: the smallest text is 12, and body and control text are 14.
- O-29: a row has no outline at rest. Pointer over: fill. Selected: fill and the accent selection indicator on the left edge.

## 5. Components

| Component | Rule |
|---|---|
| Button | 32 high. Standard: fill and outline. `accent`: one for the window and one for each step of the dialog. `subtle`: no fill and no outline at rest, for the command bar and the column names. A button with only an icon, or with an icon and a text, has an accessible name; a button with only an icon has a tooltip too. |
| Chip (quick filter) | `ToggleButton.chip`: pill, outline with a contrast of 3:1 or more, text and count. The active chip has the accent fill and no outline (see section 8, item 40). A click on the active chip leaves it on. The chips wrap. |
| Badge | `Border.badge`: pill, 20 high, text 12, outline. The text gives the state. Certificate: Verified `success`, Unverified `caution`, Unregistered and Could not check `attention`, No certificate and Store app neutral. Flow: Completed and Will run `success`, Failed `critical`, Skipped, Protected and Invalid `attention`. |
| Switch | Off: outline and knob in the gray stroke color of the palette. On: accent fill. The label is a text to the left. The switch has the label as its accessible name. The switch shows the text "On" or "Off" after the track, as stock Windows 11 does (see section 8, item 38). |
| Combo box | 32 high, radius 4, fill and outline of a text control. The list is a flyout with radius 8; the selected item has a fill and the accent selection indicator on the left edge. |
| Check box, radio button | Box or circle of 20 with the strong stroke color; checked: accent fill with a white mark. |
| Row | Check box, application icon (the letter tile while there is no icon, section 12), name with kind line, columns. Pointer over: fill. Selected: fill and the accent selection indicator on the left edge. Keyboard focus: outline of 2 on all four sides. A checked row keeps the look of its state: the check box shows the check. |
| Size map bar | A rounded bar with the accent fill and no outline of its own (see section 8, item 37). All bars have the same color. Name, size and share are text. |
| Dialog (flow) | One accent button, the first of the buttons. The button that changes nothing is always there, and it has the focus when a step opens. |
| Dialog (list) | The same rules. A text box with a value that is not valid has the critical outline (`TextBox.error`), a text below the list gives the valid range, and Apply is disabled. Each control of a row of the dialog has an accessible name with the name of its column or its filter. |
| Menu with switches | A `MenuItem` with `ToggleType="CheckBox"`: the check mark is the state. |
| Dialog (command) | One accent button at most, the first of the buttons: the button that starts the command or uses the selection. A dialog that only shows information has none. The last button is Cancel or Close, and it has the focus when the dialog opens. Escape cancels or closes. It does not end the wait for a program that runs: "Stop waiting" does. A command that starts a program shows the command line before the start. The pages of the properties are chips, and one is on. |
| Search box | Glyph on the left, placeholder text, in the title bar. |
| Scroll bar, tooltip, menu, expander, progress bar, slider | The style of the skill. No change in a view. |

## 6. Accessibility

- Contrast: text 4.5:1 or more, the outline of a check box, a radio button and a switch and the focus outline 3:1 or more, in light and in dark, on the window color, on a card, on a row with the pointer over it and on a flyout. The accent color has 3:1 or more against the window and a card. `DesignTokenTests` calculates the ratios from the palette. The selection pill of a selected row is the accent color and follows the accent rule above; the fill is the second sign of the selection.
- Target: each pointer target is 24 x 24 or more. `Every_pointer_target_is_24_by_24_or_more` measures the window, and the same measure runs at each density step (`Every_pointer_target_is_24_by_24_or_more_and_the_regions_fit_at_each_step_of_the_smallest_window`). Density never changes `TargetMin` (24) or a font size.
- Keyboard: each function works with the keyboard. Each focused control shows a focus outline when the focus came from the keyboard. See the keyboard rule in section 3.
- Dialogs: a dialog is an overlay in the main window, so each dialog has its own element for UI Automation: `DialogRegion` has the role window and the title of the dialog as its name (the Uninstall flow, the Columns dialog, the Advanced filter dialog and the command dialog). The name of the flow dialog and of the command dialog follows the title of the step. The content behind a dialog is disabled while it is open, and the focus moves into the dialog, so a screen reader announces the name when the focus enters it. The close button of a dialog has the name "Close <title>", so it differs from the Close button of the title bar. `Each_dialog_has_a_name_that_is_its_title_and_a_window_role` walks the peers of each dialog. Avalonia has no dialog role and no notification event, so the role window and the focus are the means; a test cannot read what Narrator says.
- Scroll bars: `ScrollBarAutomation` names each scroll bar with its region and direction ("Programs vertical scroll bar"), and sets the buttons of a scroll bar (line up, line down, page up, page down) to `AutomationProperties.AccessibilityView="Raw"`, because they are parts for the pointer and a screen reader user scrolls with the keys. A scroll viewer that has no named region above it that tells it apart sets `ScrollBarAutomation.RegionName`.
- Focus after a reload: when the focus is on a row of the list and the list is reloaded (F5 or the button), the focus returns to the row of the same application, or to the first row when the scan does not find it again. It does not move when the user put it somewhere else meanwhile. While the window is not active the focus is not moved; it is restored when the window activates.
- Names: each control has an accessible name. A row has an accessible name of its own. `No_control_has_a_type_name_as_its_accessible_name` reads the name of each control from its automation peer.
- State: never by color only.
- High contrast: a contrast theme of Windows gives a third theme variant (`HighContrastDark` or `HighContrastLight`, by the brightness of the window color; two keys, so that a change from a dark to a light contrast theme reaches the controls while the window runs). `Fluent2HighContrast` reads the eight system colors (Window, WindowText, ButtonFace, ButtonText, Highlight, HighlightText, Hotlight, GrayText) and gives each key of the palette one of them. The window follows the setting while it runs, takes the Mica material away, and takes the theme choice of the user back when the contrast theme goes off. In a contrast theme each region and each badge is the window color with an outline, a selected row and the primary button have the highlight color, and a disabled control has the gray text color. Each key of the palette must be in the map (a test checks it).
- Density slider: Tab reaches it, Left and Right (and Down and Up) move one step, Home and End go to Compact and Comfortable. Its UI Automation name is "Density" (the label of the setting) and it has the range value (0 to 2) and the value text (the name of the level, from `DensitySlider`). `The_density_slider_has_a_name_a_value_text_and_works_with_the_keyboard` tests it. A test cannot read what Narrator says.
- Resize: the window works at 1040 x 560 and at 125%, 150% and 200% scale. A text that does not fit ends with an ellipsis, and the details pane or a tooltip shows the full value.
- Shutdown: when the main window has closed, the process ends. `ShutdownGuard` ends it after 3 seconds if the message loop or a thread still waits. A second guard starts at the first request to close the window (`Closing`), with 10 seconds, because a UI Automation client can stall the UI thread before the `Closed` event and the first guard then never starts. A request that only asks a running uninstall or a setup program to stop starts no guard. A request during the check for running programs or the stop of programs of the flow closes the flow and keeps the window open, and the flow starts no run after the first accepted request (`UninstallFlowViewModel.BeginShutdown`), so a check that returns late cannot start work in a window that is gone. `Program.Main` waits while work runs before it calls `Environment.Exit`. Each guard also waits while an uninstall, the removal of leftovers, a restore point, a command or the run of a setup program is in progress (`MainWindow.IsWorkRunning`), and it ends the process only after that work has finished. `LabFindingsTests` and `MainWindowLabFindingsTests` test these rules.
- Events for a UI Automation client: each change of a live region or of an accessible name is an event that an attached client answers on the UI thread. So a text that changes many times is not bound to a live region or a name: the progress texts of a scan reach the status at most every 250 ms (`ProgressThrottle`), and the progress bar of the scan has a fixed name. The name of a row and the name of its check box ("Select" and the application name) come from data that does not change, and the binding raises no event. A glyph of an icon button is `AutomationProperties.AccessibilityView="Raw"`, so its character is not a name (`Every_glyph_of_an_icon_is_hidden_from_the_accessible_tree_or_named`).
- Published folder: a missing helper file is named in the status text of the window (`HelperPrograms`), because the names of the sources alone do not tell the cause. README.md gives the publish command.

## 7. Verification

Static checks and layout checks run with the tests:

```
dotnet test source\BCU.Avalonia.Tests\BCU.Avalonia.Tests.csproj -p:Platform=x64
```

The command also runs without `-p:Platform=x64`. The matrix of display scale, density, theme and size (section 9) runs in two forms. `Layout_matrix_without_cut_content_at_each_scale_and_density_in_each_theme` runs without the variable, with the headless drawing: it checks the layout, the targets and the focus semantics and not the text widths or the pixels. The four `Display_scale_matrix_*` tests need `BCU_DESIGN_SHOTS` and check the text, the contrast and the focus outline in the pixels. They write a summary, a list of failures and a table of all measured values per theme (`scale-check-<theme>-summary.txt`, `-failures.txt`, `-measures.csv`) and one frame per case into the `scale` folder:

```
set BCU_DESIGN_SHOTS=<folder outside the repository>
dotnet test source\BCU.Avalonia.Tests --filter Name~Display_scale_matrix
```

Screenshots of each view, offscreen, with the demo data and services that change nothing:

```
set BCU_DESIGN_SHOTS=<folder outside the repository>
dotnet test source\BCU.Avalonia.Tests\BCU.Avalonia.Tests.csproj -p:Platform=x64 --filter Name=Capture_design_screens
```

The run follows the screenshot protocol of the skill (`doc/design/skill/review-checklist.md`, part E). For each of four themes (light, dark, and the contrast themes Aquatic and Desert) it writes:

- a state sheet with each control in each state at 100%, 125%, 150% and 200%, with a text file of the measured values of each part (size, fill, outline, radius, text color);
- the open list of a combo box, a menu, a tooltip, and the focus outline of each control type;
- the main window at 1440 x 900 in each state (rest, selected row, pointer over a row, focus in each region, open boxes, menu, size map, empty, loading, and each step of the flow), four states at 1040 x 560 and at 125%, 150% and 200%, and the rest state at each width where a column comes or goes;
- the density levels Compact and Comfortable (the Standard level is each capture above): the states rest, row-selected, details-actions, combo-sort-open, dialog-confirm and menu-more-open at 1440 x 900, 1040 x 560 and 1040 x 560 at 150%, in each theme;
- the view bar and the list options at both sizes and both scales: the open view box, a view with a condition, the menu of the list options, the focus in the view bar, an active advanced filter, columns of the user, the list without check boxes, the hidden regions, the end of the details pane, the Columns dialog (also with a width that is not valid) and the Advanced filter dialog (empty and with filters).

With the variable set, the other tests use the real font too, and the tests that measure text (the labels of the filter pane, the column names, and `No_text_is_cut_at_each_step_in_any_language` for the three density steps in the 23 languages) check that no text is cut. Screenshots are not committed.

The real window with Mica: `BCU.Avalonia.exe --demo`. Do not start an uninstall for a design check: the offscreen run shows the flow.

Checklist for a change:

1. Read `doc/design/skill/SKILL.md` and the card of each control that the change uses.
2. No fixed value in `Views/MainWindow.axaml`, `Views/ColumnChooserView.axaml`, `Views/AdvancedFilterView.axaml` or `Themes/AppStyles.axaml` (the tests fail).
3. A new color is a key of the palette with a light value, a dark value and a system color for the contrast themes. Add it in the skill and extract the theme files again.
4. Run the review checklist of the skill (parts A to E) on each control and each view that changed.
5. Each view is checked at 1040 x 560 and 1440 x 900, at 100%, 125%, 150% and 200%, in light, dark and high contrast.
6. Each screenshot matches the baseline in section 2, plus each accepted deviation.

## 8. Code values that deviated from the baseline (fixed)

Each item below was a defect of the code on `feature/avalonia-ui`: a withdrawn value in place of the baseline. Each one is fixed; the Status column gives the commit. Paths are relative to `source/BCU.Avalonia/` unless they start with `source/`. The column "File and line" and the column "Current value" give the state before the fix.

| # | File and line | Current value | Baseline value | Status |
|---|---|---|---|---|
| 1 | `Themes/Fluent2/Metrics.axaml:6` | Comment: "Owner values that differ from Fluent 2: ControlHeight 36 ... ControlCornerRadius 6" | Comment: baseline values | Fixed in 2efa88ef |
| 2 | `Themes/Fluent2/Metrics.axaml:36` | `ControlCornerRadius` 6 | 4 | Fixed in 2efa88ef |
| 3 | `Themes/Fluent2/Metrics.axaml:41` | `ChipCornerRadius` 18 | 16 (half of the control height 32) | Fixed in 2efa88ef |
| 4 | `Themes/Fluent2/Metrics.axaml:44` | `CheckBoxMinHeight` 36 | 32 | Fixed in 2efa88ef |
| 5 | `Themes/Fluent2/Metrics.axaml:48` | `ControlHeight` 36 | 32 | Fixed in 2efa88ef |
| 6 | `Themes/Fluent2/Metrics.axaml:50` | `MenuItemHeight` 36 | 32 (`MenuFlyoutThemeMinHeight`) | Fixed in 2efa88ef |
| 7 | `Themes/Fluent2/Metrics.axaml:63` | `RowGap` 0,2 (4 between rows) | 0 (no space between rows) | Fixed in 2efa88ef |
| 8 | `Themes/DesignTokens.axaml` | No `Thickness` resources for view margins (`MarginTopSM`, `MarginTopMD`, `MarginTopXL`, `PadSM`, `PadMD`, `PadLG`, `MarginRegionLeft`, `PadTopLGSM`) | Add these keys to `Themes/DesignTokens.axaml` (the file for tokens of this application), with the values in `doc/design/skill/build-recipe.md`, section Metrics | Fixed in 2efa88ef |
| 9 | `Themes/Fluent2/Palette.axaml:36-38` (light) | Accent fill `#0078D4`, `#E60078D4`, `#006CBE` (PR 190 changed the pressed fill from `#CC0078D4` to `#006CBE`) | `SystemAccentColorDark1`, the same at 90%, the same at 80% | Fixed in 97659a5d |
| 10 | `Themes/Fluent2/Palette.axaml:40` (light) | `AccentStrokeColorOnSelectionBrush` `#0078D4` | `SystemAccentColorDark1` | Fixed in 97659a5d |
| 11 | `Themes/Fluent2/Palette.axaml:60` (light) | `SystemFillColorAttentionBrush` `#0078D4` | `SystemAccentColor` | Fixed in 97659a5d |
| 12 | `Themes/Fluent2/Palette.axaml:90` (light) | Focused text box bottom edge `#0078D4` | `SystemAccentColorDark1` | Fixed in 97659a5d |
| 13 | `Themes/Fluent2/Palette.axaml:125-127` (dark) | Accent fill `#0078D4`, `#E60078D4`, `#CC0078D4` | `SystemAccentColorLight2`, the same at 90%, the same at 80% | Fixed in 97659a5d |
| 14 | `Themes/Fluent2/Palette.axaml:129` (dark) | `AccentStrokeColorOnSelectionBrush` `#0078D4` | `SystemAccentColorLight2` | Fixed in 97659a5d |
| 15 | `Themes/Fluent2/Palette.axaml:105-106` (dark) | Text on accent `#FFFFFF`, `#FFFFFF` (PR 190 changed the secondary from `#B3FFFFFF` to `#FFFFFF`) | `#000000`, `#80000000` (WinUI 3 dark) | Fixed in 97659a5d |
| 16 | `Themes/Fluent2/Palette.axaml:178` (dark) | Focused text box bottom edge `#0078D4` | `SystemAccentColorLight2` | Fixed in 97659a5d |
| 17 | `App.axaml:21` | Comment: "The accent color is fixed in Palette.axaml." | Comment: the accent is the system accent | Fixed in 97659a5d |
| 18 | `Themes/Fluent2/Controls/ListBox.axaml:31-49` | Selected row: accent outline on all four sides | Selected row: fill and the accent selection indicator on the left edge | Fixed in c2f39f31 |
| 19 | `Themes/Fluent2/Controls/ComboBox.axaml:102-115` | Selected item: accent outline on all sides | Selected item: fill and the accent selection indicator on the left edge | Fixed in c2f39f31 |
| 20 | `Themes/Fluent2/Controls/Surfaces.axaml:34-37` and `58-61` | `Border.row.selected` and `Border.row.static.selected`: accent outline | Fill and the accent selection indicator on the left edge; `Border.row.static.selected` also sets `BorderBrush` to `SubtleFillColorTransparentBrush` (no card outline when selected). The pill has the left margin -13 so that it sits on the row edge | Fixed in c2f39f31 |
| 21 | `Themes/Fluent2/Controls/Surfaces.axaml:5-9` | `Border.bar`: outline on all sides | No outline of its own (stock Windows 11 command bar) | Fixed in c2f39f31 |
| 22 | `Themes/Fluent2/Controls/ToggleButton.axaml:66-68` | Chip focus outline radii 21 and 19 (chip radius 18) | 19 and 17 (chip radius 16) | Fixed in c2f39f31 |
| 23 | `source/BCU.Avalonia.Tests/DesignTokenTests.cs:148` | Test name `Corner_radius_is_6_for_a_control_and_8_for_an_overlay` | Name with 4 | Fixed in 32f1f3d1 |
| 24 | `source/BCU.Avalonia.Tests/DesignTokenTests.cs:152` | Asserts `ControlCornerRadius` "6" | "4" | Fixed in 32f1f3d1 |
| 25 | `source/BCU.Avalonia.Tests/DesignTokenTests.cs:180` | Asserts `ControlHeight` 36 | 32 | Fixed in 32f1f3d1 |
| 26 | `source/BCU.Avalonia.Tests/DesignTokenTests.cs:272-275` | Test `Accent_color_is_fixed_in_both_themes` asserts `#0078D4` | Assert that the accent brushes follow the system accent | Fixed in 32f1f3d1 |
| 27 | `source/BCU.Avalonia.Tests/MainWindowActionsHeadlessTests.cs:500` | Asserts `row.CornerRadius.TopLeft` 6 | 4 | Fixed in 32f1f3d1 |
| 28 | `Themes/Fluent2/Palette.axaml:17` (light) | `TextOnAccentFillColorSecondaryBrush` `#FFFFFF` (PR 190) | `#B3FFFFFF` (WinUI 3 light) | Fixed in 97659a5d |
| 29 | `source/BCU.Avalonia.Tests/DesignTokenTests.cs:256-269` | Test `Accent_pressed_state_has_the_contrast_of_text_and_fill` requires the PR 190 pressed colors (O-32) | Assert the stock pressed accent: accent at 80%, and secondary text `#B3FFFFFF` in light and `#80000000` in dark | Fixed in 32f1f3d1 |
| 30 | `source/BCU.Avalonia.Tests/Fluent2ThemeHeadlessTests.cs:303,306` | Asserts the combo box height 36 and `CornerRadius(6)` | 32 and 4 | Fixed in 32f1f3d1 |
| 31 | `source/BCU.Avalonia.Tests/Fluent2ThemeHeadlessTests.cs:364,367` | Selected row: asserts the accent `BorderBrush` and `CornerRadius(6)` | Assert the fill and the visible selection indicator (no outline); radius 4 | Fixed in 32f1f3d1 |
| 32 | `source/BCU.Avalonia.Tests/MainWindowHeadlessTests.cs:92,96` | Asserts the row and the `PART_ContentPresenter` radius 6 | 4 | Fixed in 32f1f3d1 |
| 33 | `source/BCU.Avalonia.Tests/MainWindowListViewHeadlessTests.cs:557,669` | Asserts the row radius 6 | 4 | Fixed in 32f1f3d1 |
| 34 | `source/BCU.Avalonia.Tests/MainWindowActionsHeadlessTests.cs:360` | Asserts a row height of 36 or more | 32 or more (`ControlHeight`) | Fixed in 32f1f3d1 |
| 35 | `source/BCU.Avalonia.Tests/DesignTokenTests.cs:237-238,265-266` | The accent contrast tests parse hex values of the accent brushes from `Palette.axaml` | Resolve the `SystemAccent*` keys with a known test accent (set the shades of one accent in the test), then compute the ratios | Fixed in 32f1f3d1 |
| 36 | `Themes/Fluent2/Palette.axaml:15,104,149` | Fixed accent-derived values: `AccentTextFillColorPrimaryBrush` `#005FB8` (light) and `#60CDFF` (dark), `SystemFillColorAttentionBrush` `#60CDFF` (dark) | `SystemAccentColorDark2` (light text), `SystemAccentColorLight3` (dark text), `SystemAccentColorLight2` (dark attention) | Fixed in 97659a5d |
| 37 | `Themes/AppStyles.axaml:77-78` | `Border.sizeBar`: an accent outline and an accent fill | Reviewed against stock: not stock. The stock accent bar (the progress bar indicator) is an accent fill with no outline of its own. Fix: the fill is `AccentFillColorDefaultBrush` (the system accent), and the outline shows only on a pointer-over or selected row in a contrast theme, where the fill of the bar equals the fill of the row | Fixed in c2f39f31 |
| 38 | `Themes/Fluent2/Controls/ToggleSwitch.axaml:10-15,111-115` and `source/BCU.Avalonia.Tests/Fluent2ThemeHeadlessTests.cs:246-249` | `OnContent` and `OffContent` are null, the margin `0,0,-12,0` removes the column after the track, the class `stateText` is the opt-in, and the test asserts that there is no state text | Stock Windows 11 shows the text "On" or "Off" after the track: keep `OnContent` and `OffContent` of the template, remove the margin and the class `stateText`, give the focus adorner the margin `-3`, and assert the state text | Fixed in 6ed0a3a4 (code), 32f1f3d1 (test) |
| 39 | `Themes/Fluent2/Controls/Base.axaml:28,31` | Default focus adorner radii 9 and 7 (computed from radius 6) | 7 and 5 (control radius 4 plus 3 and plus 1). No test locks these radii (a search of `source/BCU.Avalonia.Tests` finds no assertion on them): add one | Fixed in c2f39f31 (code), 32f1f3d1 (test) |
| 40 | `Themes/Fluent2/Controls/ToggleButton.axaml:86,91` | `ToggleButton.chip:checked` and `:checked:pointerover` have an accent outline | Stock: checked = accent fill (`AccentFillColorDefault`, `AccentFillColorSecondary` on pointer over), `TextOnAccentFillColorPrimary` text, no outline. The skill card and the Chip row of section 5 follow this | Fixed in c2f39f31 |

`source/BCU.Avalonia.Tests/MainWindowActionsHeadlessTests.cs:501` ("no strip on the left") checks that the left and right borders of a static About row are equal. Reviewed after items 18 to 20: a static row at rest keeps a closed outline, and only a selected row shows the pill, so the check stays and its message says so. The pill itself is tested in `Selected_row_has_a_fill_and_the_accent_selection_indicator_on_the_left_edge`.

## 9. Open observations (measured, 2026-12-26)

These are measured numbers of the baseline. They are recorded and not changed here: a change of a rule needs an owner instruction (section 2). The accent keys of the palette are resolved in `DesignTokenTests` with a known accent: the Windows default accent (#0078D4, the fallback when no accent is read) with the Windows 11 shades, and a second accent (Violet, #744DA9). The shades of an accent other than the default are made in the test from its hue and saturation with the steps of lightness of the default accent. Windows makes its own shades, so the numbers of an accent other than the default show the trend, not the value of a given PC.

| Pair | Windows default, light | Windows default, dark | Violet, light | Violet, dark | Rule |
|---|---|---|---|---|---|
| Text on the accent fill | 6.31 | 10.47 | 7.40 | 8.60 | 4.5 (test) |
| Text on the hover fill (accent at 90%) | 5.23 | 8.82 | 5.92 | 7.36 | 4.5 (test) |
| Primary text on the pressed fill (accent at 80%) | 4.32 | 7.34 | 4.70 | 6.15 | 3 (test); 4.5 not met in light, see 1 |
| Secondary text on the pressed fill (stock `#B3FFFFFF` light, `#80000000` dark) | 2.95 | 3.00 | 3.21 | 2.81 | not met, see 1 |
| Selection pill on the selected row | 5.63 | 5.93 | 6.61 | 4.88 | 3 (test) |
| Selection pill on the card | 6.10 | 7.06 | 7.15 | 5.80 | 3 (test) |
| Accent fill on the window | 5.68 | 8.12 | 6.67 | 6.67 | 3 (test) |

In a contrast theme the pill and the text on the highlight are HighlightText on Highlight: 7.89:1 in Aquatic and 7.00:1 in Desert (test `Contrast_theme_gives_text_on_the_accent_and_the_selection_indicator_enough_contrast`).

1. The stock pressed accent has less than 4.5:1 in light: the primary text is 4.32:1 on the Windows default accent, and the secondary text of the stock values is 2.95:1 (light) and 3.00:1 (dark) on it. PR 190 had changed these colors to reach 4.5:1 (open point O-32). The baseline uses the stock values, so this is open. A change needs an owner instruction.
2. Accents that are light in Windows give less than the rules in light: with the derived shades, Gold has text on the accent 2.20:1, the pill on the selected row 1.97:1 and the accent text on a card 3.01:1, and Orange has 2.95:1, 2.64:1 and 3.95:1. Red, Green and Teal pass in light and dark; Gold and Orange pass in dark. The text on the accent and the pill follow the stock rule (white on `SystemAccentColorDark1`), so a user of such an accent gets the contrast that WinUI 3 gives. The tests cover the default accent and Violet. This is open.
3. A bar (`Border.bar`) has no outline of its own, also in a contrast theme (stock Windows 11): in a contrast theme it is the window color on the window color, and only its commands show.
4. The state text of the switches takes the gap of 12 and its own width from the 172 that a filter label had. The labels wrap to two lines at the minimum window width, and a switch row is 40 high for two lines. Each switch gets its state text from `Strings.Switch_On` and `Strings.Switch_Off` of the tested language, and the capture tests of the 23 languages (section 7) check that text and the two-line labels. Italian and Slovenian words for the state were too long for two lines and are now "On"/"Off" and "Vklop"/"Izklop". After that change no label or state text is cut in the 23 languages.

5. Density, open: the Compact control height of 28 is not compared with the Compact dictionary of WinUI (no Learn page gives its values). The Compact level is below the 32 epx of a touchable target, so a touch user should stay on Standard or Comfortable. At Comfortable the quick filter chips wrap to three lines at 1040 x 560 and the list shows fewer rows; this is by design of the larger level and is not cut.
6. Q-1 depends on a reading of the instruction: the baseline keeps the stock selection pill. If the owner wants a different selected-row drawing, a new queue item decides it.

### Display scale, density and theme matrix (2026-12-26)

The tests `Display_scale_matrix_light`, `_dark`, `_high_contrast_Aquatic` and `_high_contrast_Desert` open the main window with the demo data and the screens settings (the filter pane scrolled to its end, with the open theme box), uninstall confirmation, progress, results, leftovers and about. Each runs at the render scaling 1.0, 1.25, 1.5 and 2.0, at the three density levels and at 1040 x 560 and 1440 x 900 (logical): 168 windows per theme, 672 in all, with the real font and real drawing (`BCU_DESIGN_SHOTS`). The render scaling is set on the headless window (the frame is then 1.5 times the logical size at 150%). The tests assert: no cut text, no control below 24 x 24, no control outside the area that its parents show, the focus outline for the first tab stop of each region (shown for the keyboard, not for the pointer), text contrast of 4.5:1 (3:1 for an icon and large text) and 3:1 for the outline or fill of a control. The combo box outline and the badge outline are excluded from the 3:1 check: they are measured and recorded (items 7 and 8 below). The text contrast takes the resolved brush over the pixel color behind the text. The outline and fill contrast takes the resolved brush against the surface around the control. The focus outline is measured as the change of the pixels between the frame before and after the focus. The run also counts what it measured and what it skipped, per screen, and fails when a count moves the wrong way: texts measured (lowest 81 in the main window, 69 in settings, 12 to 20 in a dialog), texts skipped for a brush that is not solid (0), parts measured (lowest 25 in the main window, 22 in settings, 5 to 9 in a dialog, 0 in the about dialog), parts skipped because they are not shown or disabled (highest 8 in the main window, 9 in settings, 54 to 72 in a dialog), and focus rings measured (6 in the main window, 5 in settings because one region is under the open list of the theme box, 1 in a dialog). Each ring needs at least one side that can be measured (the lowest count is 2 of 4, under the scroll bar). Result of the last run: 0 failures in 672 windows. Worst value of each check (the same at every scale and density):

| Check | Light | Dark | Aquatic | Desert | Rule |
|---|---|---|---|---|---|
| Text on its surface (lowest; white on the purple tile `#8A5CC2`) | 4.78 | 4.78 | 4.78 | 4.78 | 4.5 |
| Icon (lowest) | 6.17 | 8.84 | 16.29 | 10.43 | 3 |
| Switch outline, off | 3.29 | 5.28 | 16.29 | 15.65 | 3 |
| Switch track, on | 7.02 | 6.81 | 11.17 | 7.27 | 3 |
| Check box outline, off | 3.25 | 4.78 | 7.89 | 7.00 | 3 |
| Check box, on (fill or outline) | 6.72 | 5.64 | 7.89 | 7.00 | 3 |
| Radio outline, off | 3.27 | 4.69 | 16.29 | 15.65 | 3 |
| Quick filter chip outline, off | 3.29 | 5.35 | 16.29 | 15.65 | 3 |
| Quick filter chip fill, on | 7.02 | 6.81 | 11.17 | 7.27 | 3 |
| Search box outline (best side) | 3.15 | 5.93 | 16.29 | 15.65 | 3 |
| Selection pill | 6.38 | 5.64 | 7.89 | 7.00 | 3 |
| Focus outline of the first tab stop of each region (lowest) | 7.02 | 6.62 | 11.17 | 7.27 | 3 |
| Smallest pointer target (width, height) | 24 x 24 | 24 x 24 | 24 x 24 | 24 x 24 | 24 x 24 |

The smallest targets are the check box of a row (24 wide) and the column header button (24 high). The matrix checks 46 target types per window, 257 controls for clipping and 12 texts in the lowest case.

Defect found and fixed: in a contrast theme the outline of an unchecked check box in a row with the pointer over it or the selection was `ButtonText` on the `Highlight` fill of the row (1.46:1 in Aquatic, below 3:1 in Desert). The rule in `Themes/Fluent2/Controls/Surfaces.axaml` now gives that outline the new key `ControlStrongStrokeColorOnHighlight`. It has the stock value of `ControlStrongStrokeColorDefault` in light and dark and `HighlightText` in a contrast theme (7.89:1 in Aquatic, 7.00:1 in Desert), like the rule for a checked box. No value of a theme changed. The key is in `Palette.axaml`, in the contrast map of `Fluent2HighContrast.cs` and in the skill (`doc/design/skill/token-map.md` and `build-recipe.md`). It is not a deviation.

Recorded, not fixable within stock:

7. The stock outline of a combo box is a gradient with a 1.43:1 light and 1.45:1 dark contrast on its best side (WCAG 1.4.11 asks 3:1 for the outline of a component). The text of the box and its arrow are 4.5:1 or more. The baseline keeps the stock value; a change needs an owner instruction. In a contrast theme it is 16.29:1 (Aquatic) and 15.65:1 (Desert).
8. The outline of a badge (Verified, Unverified and the others) is 1.13:1 (light), 1.24:1 (dark), 1.46:1 (Aquatic) and 2.15:1 (Desert) against its surface. A badge is a text label, not a control, and the text of a badge is 4.5:1 or more, so the state is readable. The baseline keeps the stock badge.
9. A scroll bar of a list is drawn over the right edge of a row. The focus outline of a row on that side is on the thumb or the track, so the test leaves the sides that the scroll bar covers out and measures the other sides (7.02:1 and more). Only a scroll bar of a scroll viewer that holds the control counts: a bar of the main window behind an open dialog is not drawn over the ring of the dialog (the startup manager search box at Comfortable and 1040 x 560 lost its bottom edge to such a bar before 2026-12-27).

Real window checks (2026-12-27). The workflow `.github/workflows/real-window-checks.yml` runs on a pull request and on a push to `feature/avalonia-ui` that change `source/BCU.Avalonia`, the script or the workflow, and by hand (`workflow_dispatch`, which GitHub allows only when the workflow file is on the default branch). It publishes the application, starts it with `--demo` on a throwaway GitHub-hosted runner and runs `tools/ci/real-window-check.ps1`. The script puts the runner (a disposable virtual machine; it refuses to run anywhere else) into each state while the window runs, takes a real capture of the screen (`CopyFromScreen`) and measures the pixels and the UI Automation tree. The captures go to workflow artifacts only (3 days), never to the repository, and show only the data of `--demo`.

- How each state was applied. Light and dark: the registry values `AppsUseLightTheme` and `SystemUsesLightTheme`, then the broadcast `WM_SETTINGCHANGE` with `ImmersiveColorSet`. Contrast themes: `SystemParametersInfo(SPI_SETHIGHCONTRAST)` with the scheme names High Contrast Black, High Contrast White, High Contrast #1 and High Contrast #2. This worked on `windows-latest` (Windows 10.0.26100) and needed no theme file. On this Windows the four scheme names give the four Windows 11 contrast themes: Black is Aquatic (Window #202020), White is Desert (#FFFAEF), #1 is Dusk (#2D3236) and #2 is Night sky (#000000). The theme files were not needed.
- The window follows each state while it runs, in the same process, in 0.7 to 0.9 s, from dark to each of the four contrast themes, and back to light. The runner starts in light, so the first Light state is recorded as information and the live change is proven from Dark on.
- Measured on `windows-latest` (x64), real pixels:

| State | Window background | Selected row | Text on its ground, lowest | Check box outline | Button outline |
|---|---|---|---|---|---|
| Light | #FBFBFB | not asserted | 4.78:1 | 3.30:1 | 1.43:1 (stock, recorded) |
| Dark | #2B2B2B | not asserted | 4.78:1 | 4.65:1 | 1.50:1 (stock, recorded) |
| High Contrast Black (Aquatic) | COLOR_WINDOW | COLOR_HIGHLIGHT (7.89:1 with HIGHLIGHTTEXT) | 4.78:1 | 11.17:1 | 16.29:1 |
| High Contrast White (Desert) | COLOR_WINDOW | COLOR_HIGHLIGHT (7.00:1) | 4.78:1 | 7.27:1 | 15.65:1 |
| High Contrast #1 (Dusk) | COLOR_WINDOW | COLOR_HIGHLIGHT (7.33:1) | 4.78:1 | 7.33:1 | 10.75:1 |
| High Contrast #2 (Night sky) | COLOR_WINDOW | COLOR_HIGHLIGHT (7.96:1) | 4.78:1 | 11.81:1 | 17.53:1 |
| Light again, after the contrast themes | #FBFBFB | not asserted | 4.78:1 | 3.30:1 | 1.43:1 |

- The lowest text value is the same in each state: it is the white letter on the violet tile (`3`, #8A5CC2). The tile colors are the same in each theme (see section 4) and the value is the stock 4.78:1. Each other text is higher. In each contrast theme the most common color of the window and of a list row is `COLOR_WINDOW` (difference 0), the most common color of the selected row is `COLOR_HIGHLIGHT` (difference 2 or less), a disabled command is `COLOR_GRAYTEXT`, and the glyph color of each text (the most contrasting pixel of the text, tolerance 24 of 255 per channel) is `COLOR_WINDOWTEXT`, `COLOR_BTNTEXT`, `COLOR_GRAYTEXT` or `COLOR_HOTLIGHT`, and on a `COLOR_HIGHLIGHT` ground it is `COLOR_HIGHLIGHTTEXT`. The one-letter text on an app tile is exempt (a design token) and is measured for contrast only. 82 texts per state were measured (the texts that UI Automation finds at the middle of their rectangle).
- The UI Automation tree is intact: 64 of 64 buttons, check boxes, rows, boxes and fields have a name in each state, and the names and types are the same in all seven states.
- No defect of the window was found, so no code changed.
- Not testable or not measured: (1) The `windows-11-arm` runner (Windows 10.0.26200) shows the first-run screen "Choose privacy settings" (window class `Shell_OOBEProxy`, drawn above every window, with no UI Automation children that a script can press) over the desktop, so the application is covered. The script reports the ARM64 leg as not testable and saves the screen as `covered-screen.png`; the ARM64 build itself runs the headless tests in the job `test-arm64` of `avalonia.yml` (1033 passed, 11 skipped, 0 failed on 2026-12-27). (2) A link in a contrast theme (`COLOR_HOTLIGHT`): the main window shows no link, so no pixel was measured; the mapping is in the map of `Fluent2HighContrast` and in its test. (3) The stock outline of a button in light and dark (1.43:1 and 1.50:1) is recorded, not asserted, as in the section above. (4) Mica as a blur of the wallpaper: see "Mica (2026-12-27)" below; Narrator is not tested. The display scale other than 100% is measured in the next part.

### Mica (2026-12-27)

Question: does the window get the Mica backdrop, and does it show the solid color where the design says so (a contrast theme, transparency effects off)? The script `tools/ci/real-window-check.ps1` measures this in every state of the run. Run (script commit of this section, x64 and arm64 green): https://github.com/jasonulbright/Bulk-Crap-Uninstaller/actions/runs/52131592968.

Method. Mica draws the blurred desktop wallpaper under the window, so the script sets the wallpaper (`SPI_SETDESKWALLPAPER`, a bitmap that it makes in the runner temp folder, restored at the end) to a pure red (#DC1414) and then a pure blue (#143CDC), puts the window in front (Mica draws its fallback color in a window that is not the active window) and reads the most common color of 30 points of the empty band at the edge of the client area (the 8 px padding left of, right of and below the regions; the share of the most common color was 1.0 everywhere). The same color on both wallpapers, equal to the expected solid color within 2 levels, is a solid background. A color that follows the wallpaper is Mica. The script also reads `DwmGetWindowAttribute` 38 (`DWMWA_SYSTEMBACKDROP_TYPE`) and 1029, puts a full-screen red form of its own behind the window (Mica samples the wallpaper, not windows), and sets `EnableTransparency` to 0 under `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize` with the broadcast of `ImmersiveColorSet`, in the throwaway runner only, behind the same guard as every other change.

The runner. x64: Windows Server 2025 Datacenter (installation type Server), build 26100.34034, video Microsoft Hyper-V Video 1024 x 768, one `dwm.exe`, composition enabled, `EnableTransparency` 1. ARM64: Windows 10.0.26200 Enterprise (client), the same Hyper-V video.

Measured on x64 (band colors; red wallpaper / blue wallpaper):

| State | Expected solid | Measured | Result |
|---|---|---|---|
| Light | #F3F3F3 | #F2F2F2 / #F2F2F2 | The same on both wallpapers: no wallpaper blur |
| Dark | #202020 | #202020 / #202020 | The same on both wallpapers: no wallpaper blur |
| High Contrast Black, White, #1, #2 | COLOR_WINDOW | #202020, #FFFAEF, #2D3236, #000000 (equal to COLOR_WINDOW) | Solid, as the design says. Pass |
| Light after the contrast theme | | #F2F2F2 / #F2F2F2 | Same as Light (the window leaves the solid contrast color again) |
| Light, transparency effects off, live and after a fresh start | #F3F3F3 | #F2F2F2 / #F2F2F2 | Solid, within 1 level. Pass |
| Dark, transparency effects off, live and after a fresh start | #202020 | #202020 / #202020 | Solid. Pass |
| Light, switch "Mica background" off | #F3F3F3 | #F3F3F3 / #F3F3F3 | Exact solid. Pass |
| Dark, switch "Mica background" off | #202020 | #202020 / #202020 | Exact solid. Pass |

Findings.

1. Mica as a blur of the wallpaper is not testable on the hosted runners. On x64 the band does not follow the wallpaper in Light or Dark, and the red form behind the window changes nothing (#F2F2F2 with and without it, which cannot tell the two apart for a solid color). The runner is a Server SKU with the Hyper-V video adapter and no GPU. On ARM64 the first-run screen `Shell_OOBEProxy` covers the application (the same reason as the pixel checks of the scale part), so only the runner facts and the DWM attribute are read.
2. The color of the window with the switch on and the switch off differs in Light: #F2F2F2 (switch on) and #F3F3F3 (switch off, the exact `SolidBackgroundFillColorBase`). So with the switch on the window takes the Mica path (the class `mica`, a transparent background) and the system supplies a flat color that is 1 level from the solid color. In Dark the two are equal (#202020), so Dark alone does not show the path. The pixels do not prove that Avalonia reports `WindowTransparencyLevel.Mica`; they prove that the transparent background is composited by the system.
3. DWM attribute 38 is 0 (automatic) in every state, and 1029 returns an error. That is not a defect: Avalonia 11.3.24 draws Mica through the WinUI composition surface (`ICompositionEffectsSurface.SetBlur(MicaLight or MicaDark)`), not through the DWM attribute. The attribute is recorded and not asserted.
4. The design promises the solid color in a contrast theme and with transparency effects off. Both hold on the runner: in the four contrast themes the band is exactly COLOR_WINDOW on both wallpapers; with transparency effects off the band is the solid color within 1 level, for the running window and for a fresh start. The check fails the job for a band that is not the solid color in these states. No defect was found, so the application is unchanged.
5. Not verified: the Mica material itself (the tint of a real wallpaper, the change when the window is not active) needs a PC with a GPU and a client Windows 11. The transparency effects setting was changed in the runner only. A test that follows the Windows setting while the window runs on a real PC is not done: the runner gave the solid color before and after, so it cannot show a change.

### Real display scales (2026-12-27)

The same script now runs the real window at 125%, 150% and 200% display scale, with 100% as the reference, on the same two hosted runners. The x64 and ARM64 legs both ran all four scales. Run of the first version: https://github.com/jasonulbright/Bulk-Crap-Uninstaller/actions/runs/52112680485. Run after the review (script commit 31d56c60, x64 and arm64 green): https://github.com/jasonulbright/Bulk-Crap-Uninstaller/actions/runs/52117883678. The label tolerance was then set from max(2 px, 4%) to max(2.5 px, 4%) so that a 2 px difference does not sit on the limit (`LabelShort` in the script).

How the scale was applied:

- It worked on the first call, in the running session, with no sign-out: `DisplayConfigSetDeviceInfo` with the undocumented packet type -4 (`DISPLAYCONFIG_DEVICE_INFO_SET_DPI_SCALE`), the call that the SetDPI tools use. `QueryDisplayConfig` gives the adapter and the source of the first active path, type -3 reads the minimum, current and maximum value (a distance from the recommended value, in the list 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500), and type -4 sets the distance. After 3 seconds a new instance of the application reports `GetDpiForWindow` 96, 120, 144 and 192 dpi, on x64 (Windows 10.0.26100) and on ARM64 (10.0.26200). The script is per-monitor DPI aware (v2), so all its coordinates are physical pixels.
- The second method (the per-user registry values `LogPixels`, `Win8DpiScaling` and `AppliedDPI`, then a restart of the application) and the fallback of a lower resolution are in the script. They did not run, because the first method had worked on all four scales. A lower resolution is not a scale change and the script would not count it as one.
- Windows offers a scale only when the screen mode is large enough. The runner starts at 1024 x 768 and offers 125% at most there. The script lists the modes (`EnumDisplaySettings`), reads the largest scale of each mode, and sets the mode for the session with `ChangeDisplaySettingsEx` (no registry write). It restores 1024 x 768 and 100% at the end. Largest scale per mode on both runners: 1920 x 1080 and 1680 x 1050: 175%; 1600 x 1200: 200% (the only mode with 200%); 1600 x 900, 1440 x 900 and 1280 x 1024: 150%; 1366 x 768, 1280 x 800, 1152 x 864 and 1024 x 768: 125%; 1280 x 720, 800 x 600 and 640 x 480: 100%. The limits fit a logical resolution (pixels divided by the scale) of at least 800 x 600; this is read from the table, not from a documented rule.
- The legs use 1920 x 1080 at 100%, 125% and 150%, and 1600 x 1200 at 200%. For each scale the script starts the application fresh with `--demo` and without a saved window size, so the window opens at its default size.

| Scale | Screen (px / DIP) | `GetDpiForWindow` | Window as it opens, after the screen clamp (outer px; client DIP) | Minimum size 1040 x 560 DIP (outer px) |
|---|---|---|---|---|
| 100% | 1920 x 1080 / 1920 x 1080 | 96 | 1440 x 900; 1440 x 900 | 1056 x 599 |
| 125% | 1920 x 1080 / 1536 x 864 | 120 | 1800 x 1020; 1440 x 816 | 1318 x 747 |
| 150% | 1920 x 1080 / 1280 x 720 | 144 | 1920 x 1008; 1280 x 672 | 1582 x 896 |
| 200% | 1600 x 1200 / 800 x 600 | 192 | 2106 x 1191; 1053 x 596 | 2106 x 1191 |

The window opens at 1440 x 900 DIP, cut to the working area of the screen but never below the minimum: that is why the client is 1440 x 816 DIP at 125% and 1280 x 672 DIP at 150% (the screen is 1536 x 864 and 1280 x 720 DIP). The window frame is 16, 18, 22 and 26 px wide at the four scales, so the minimum outer size does not scale in a straight line; the check allows 8 px. The minimum size at 200% needs 2106 x 1191 px and the largest screen that offers 200% is 1600 x 1200: it cannot be held. At 200% the default size is the minimum size (the window opens at least that large), 506 px wider than the screen, so the window is measured at its left edge and at its right edge, and a control counts when it is whole on the screen at one of the two places. A 1024 x 768 screen holds neither.

What each leg checks, and the measured values (x64; the ARM64 leg gives the same window DPI, window sizes and results of the geometry checks, with more texts because it has no pixel test of what is shown):

- (a) The window DPI equals the scale: 96, 120, 144 and 192 dpi. Pass.
- (b) No control below 24 x 24 DIP (rectangle of UI Automation divided by the scale; UI Automation cuts its values off to whole pixels, so 1 px is allowed): 79, 67, 57 and 41 + 33 controls (two places at 200%). Every control with a design size below 32 DIP is printed by the script with type, name, pixels and DIP at each scale. At 100%, 125% and 200% the smallest is exactly 24 DIP (24, 30, 48 px). At 150% the column header buttons (Name, Publisher, Certificate, Size) read 35 px = 23.3 DIP in all runs, while other controls of 32 DIP read 47 to 49 px. This is the cut off of UI Automation, not the layout: the script puts the pointer on each header button and measures the height of its hover fill in the capture, which is 24, 30, 36 and 48 px at the four scales (equal to round(24 x scale)). The headless tests `The_column_header_buttons_are_24_DIP_high_in_whole_device_pixels` (scale 1, 1.25, 1.5, 2) give the same: each header button is round(24 x scale) device pixels high and starts on a whole device pixel. The scroll bar parts are not counted, as in the headless matrix. The Name header button showed no hover fill at 150% and 200% (the other buttons did), so it is measured at 100% and 125% only.
- (b) Text rectangles inside their parent (the cells of the list and of the details pane are compared as well; a text that a scrolling list or pane shows in part is placed by the scroll position and is not compared): all inside; see the run for the counts.
- (b) Texts that are cut or run past their box. What the pixels can show, in three parts:
  - No text runs past its box: glyph pixels (a channel differs by 48 or more from the most common color of the rectangle) that go on without a gap from the edge of the UI Automation rectangle of a text to 3 pixels outside it. 143, 127, 81 and 62 + 49 texts, none past its box. It does not find a text that a parent cuts inside its own rectangle.
  - No text is cut at the edge of its parents: the rectangle of each text is cut by the rectangles of all its parents (the cells of the list included; a scrolling list or pane is not used as a cut, and a text it shows in part is skipped). Glyph pixels in the last 2 columns or rows at that edge, with the text rectangle going past it by 3 px or more and no glyph pixel just outside, count as a cut. The same 143, 127, 81 and 62 + 49 texts, none cut. A cut that falls in the gap between two letters is not found by this check. A first version of this check that also looked at the right edge of the text rectangle itself flagged 49 texts that end there by nature (the rectangle is as wide as the text), so it was removed.
  - A text cut at its own rectangle is found by its width: the glyph width of a text is compared with its width at 100% times the scale (all texts except list rows, which are trimmed with an ellipsis by design). It must not be shorter than max(2.5 px, 4%), that is by 3 px or more. 29 to 39 labels per capture, none short; the widest differences were 2 px (30 px against 32 px at 200%, -6.3%, and 19 against 20 px at 125%), the largest excess +2.4%. A lost letter of 3 px or more is found; a lost narrow letter (i, l) at 100% is not.
  - Proof that the checks find a cut: at the start of the run (`Self-test`) the script draws real text with GDI+: whole (not flagged), cut by a parent (flagged in 6 of 8 widths), cut at its own rectangle (flagged by width in 8 of 8) and running past its box (flagged in 6 of 8). The job fails when the whole text is flagged or a cut is not found. The calibration of the first part (115 texts in each of six captures, 0 flagged) stands. The self-test draws with GDI+, not with Avalonia: it proves the detector, not the rendering of the application.
- (b) The 12 buttons of the command bar (Reload, Select all, Select none, Invert selection, Export, More commands, Uninstall quietly, Uninstall) and of the details pane (Copy details, Open install folder, Open registry key, Open web page) are whole inside the window (the window rectangle without its invisible frame of 8 DIP at the sides and at the bottom) and, where they are whole on the screen, nothing covers the middle of them: 12 of 12 at every scale, at the default size and at the minimum size.
- (b) The Tab order and the focus ring. The application focuses the list when it opens. The script presses Tab 8 times from there and logs the element of each press. In the first version the first three Tabs went to the caption buttons of the window (Minimize `PART_MinimizeButton`, Maximize `PART_RestoreButton`, Close `PART_CloseButton`) before the search box, at every scale. That was a defect: a stock Windows window does not have its caption buttons in the Tab order. They come from Avalonia (`CaptionButtons`), not from this repository. Fixed in `Themes/AppStyles.axaml` (`IsTabStop` is false for the buttons in the template of `CaptionButtons`) and locked by the test `The_caption_buttons_of_the_window_are_not_stops_of_the_Tab_key` (it fails without the style). After the fix the Tab order from the list at 100% is: Search programs, Reload, Hide Microsoft items, Show unregistered apps, Show system components, Show protected items, Show tweaks, Show Store apps; the check `No caption button of the window is a Tab stop` passes at the four scales. The focus ring is measured on the first element that is not a caption button, the search box: the pixels that changed along its edges give a ring with 7.07:1 against the color before at 100%, 125%, 150% and 200% (needs 3:1). The earlier measure of 15.55:1 was on the Minimize button and is not valid for the window.
- (c) Text contrast in light and in dark at each scale: the lowest value is 4.78:1 everywhere (white on the violet tile `#8A5CC2`), from 143, 127, 82 and 62 + 49 texts (needs 4.5:1). The outline of a check box in a row: 3.30, 3.34, 3.30 and 3.43 in light, and 4.65, 4.70, 4.70 and 4.70 in dark. The outline of the Copy details button, recorded and not asserted (stock): 1.43, 1.39, 1.45 and 1.45 in light, and 1.50, 1.50, 1.60 and 1.60 in dark.
- (d) One PNG per scale, theme and place of the window (`Scale-125-light-default-size.png` and so on), and the focus capture of each scale, in the workflow artifact only (3 days).

The ARM64 leg applies the same scales (the same method, the same window DPI). The first-run screen (`Shell_OOBEProxy`, "Microsoft account") still covers the application there, so the pixel checks are recorded as not testable with the name of the covering window, and the geometry checks of UI Automation (the DPI, the sizes, the text rectangles in their parents, the 12 buttons inside the window, the minimum size) ran and passed.

The job fails when a scale cannot be applied. On the ARM64 leg that step is then recorded as not testable with the exact error. On x64 the job fails when the table of screen modes is empty, when no scale above 100% was measured, or when one scale fails. The only exemption on x64: all three scales fail with the same non-zero result of `DisplayConfigSetDeviceInfo` (a tooling error with its number); the legs are then informational and the number is recorded here. "No screen mode offers the scale" is a result of the table and never an exemption. Neither case happened. The registry method reports a scale as applied only after it has read the values back. The result of `Restore-Display` (`SetScale(100)` 0, `SetMode(1024x768)` 0, screen 1024 x 768 at 100%) is in the log.

Defects found and fixed: the three caption buttons were Tab stops (above). No other defect of the window was found at the three scales. The 35 px of the header buttons at 150% is not a defect (above).

Not verified by these tests:

- What Narrator says (the tests read the UI Automation names and states, not the speech).
- A physical monitor. The hosted runner has a virtual display: the scale was set with `DisplayConfigSetDeviceInfo` and the application was started fresh at each scale. Not tested: a change of the scale while the window runs (`WM_DPICHANGED`), a window that moves between two monitors with different scales, the scales 175% and above 200%, the font hinting of a real panel, the scaling of the icon of an application, and the minimum window size at 200% (the largest screen that offers 200% is 1600 x 1200, the window needs 2106 x 1191 px).
- A real Windows contrast theme on a real PC: the headless tests use the palettes Aquatic and Desert that `Fluent2HighContrast` builds. The real colors that Windows gives are checked on a hosted runner (see "Real window checks" above), not on a real display of a person.
- The open lists, menus and tooltips at a scale other than 1.0: they are separate windows, and the headless popup stays at the scale of 1.0.
- The thumb of a scroll bar as a pointer target (a scroll bar is not counted in the 24 x 24 check).

## 10. Density (Q-5, built 2026-12-26)

Owner, 2026-12-26 13:46 ET: a display scaling slider with density effects. The owner accepted it at 13:47 ET. The slider has three discrete steps. The default is Standard, the stock baseline. The Comfortable step is the signed-off mockup (deviation D-2). The owner can choose the default step after seeing it: change `Density` of `AppSettings` (`Models/AppSettings.cs`, one line) and the default of the slider follows.

Evidence for the numbers. Microsoft Learn, "Compact sizing for controls": WinUI 3 has two density levels, default and compact, and no value in between; compact reduces the height and the padding of the controls and is for productivity and data-entry apps. "Touch interactions": a touchable target is 40 x 40 epx, or 32 epx high when it is 120 epx wide or more. The Compact level (28) is below that: it is an opt-in level for mouse and keyboard use, and the Standard level stays the default. WCAG 2.5.8 gives 24 x 24, which every level meets. No Learn page gives the heights of the Compact dictionary. The Compact control height is 28 (the 4 pixel grid, and a 14 px text with a line of 20 needs 4 above and below), not the 24 of WinUI Compact. This was not compared with the Compact dictionary of WinUI, which is not available here: it is an open point for the owner.

| Value | Compact | Standard (default) | Comfortable |
|---|---|---|---|
| Control height (`ControlHeight`, `CheckBoxMinHeight`, `MenuItemHeight`) | 28 | 32 | 36 |
| Row height (`RowHeight`, a minimum) | 32 | 40 | 44 |
| Command bar, status bar (`CommandBarHeight`, `StatusBarHeight`) | 40, 28 | 48, 32 | 52, 36 |
| Control corner radius (`ControlCornerRadius`) | 4 | 4 | 6 |
| Chip corner radius (half the control height) | 14 | 16 | 18 |
| Focus outline radius (control radius plus 3 and plus 1) | 7, 5 | 7, 5 | 9, 7 |
| Gap between rows (`RowGap`) | 0 | 0 | 0 |
| Control padding (`ControlPadding`) | 8 | 12 | 16 |
| Padding of a combo box and of a combo box or menu item (`ComboBoxPadding`, `ItemPadding`) | 8 left, 7 | 12 left, 11 | 16 left, 15 |
| Spacing ramp (`SpaceXS` to `SpaceXL`) and the `Pad` and `Margin` keys that follow it | 4, 4, 8, 12, 16 | 4, 8, 12, 16, 24 | 4, 8, 12, 16, 24 |
| Line of the name in a row (`RowNameLineHeight`) | 18 | the font | the font |
| Measured row in the demo list at 100% (headless run) | 36 | 40 | 44 |

What does not change with the density: every font size and line height of the type ramp (the type follows the text scale of Windows), `TargetMin` 24, the overlay corner radius 8 of cards and dialogs, the badge, the tiles, the sizes of the panes (256 and 320), the window padding and the gaps between the regions (8), the dialogs (their paddings are the skill values), the group header (D-1) and the title bar (48). A row at Compact is 36 and not 32 because its name and kind lines need 34 and a row has a 1 px outline on each side; a row with one line (a row of a dialog) is 32.

How it works.

- `Themes/Density/Compact.axaml` and `Comfortable.axaml` hold only the keys that change. They have the key names of `Themes/Fluent2/Metrics.axaml` and `Themes/DesignTokens.axaml`. Standard has no file: it is the base files. A test (`Each_density_file_replaces_only_keys_of_the_base_files_and_keeps_the_grid_and_the_floors`) checks that each key exists in a base file, that a size is on the 4 pixel grid (`ItemPadding` is the one exception: the 1 px outline of the item adds the rest), that no font size, line height or `TargetMin` is in a file, and that the chip is a pill.
- `Themes/AppDensity.cs` adds the dictionary of the level to the resources of the application after the base dictionaries, and removes the one before it. The later dictionary wins, and each `DynamicResource` follows at once: no restart. `MainWindow` applies the level when the window opens and when the slider moves.
- The views (`MainWindow.axaml`, `ColumnChooserView.axaml`, `AdvancedFilterView.axaml`) take each spacing, size and padding with `DynamicResource`. They used `StaticResource` before, which reads the value one time. The tracks of a grid (`RowDefinition`, `ColumnDefinition`) keep `StaticResource`, because they are not elements of the tree; none of them depends on the density. The row of the column names has the height `Auto`, so it follows the height of the buttons.
- `AppSettings.Density` (`Compact`, `Standard`, `Comfortable`, saved as text) is kept in the settings file. A missing or wrong value gives Standard. The window loads it when it starts. With `--demo` and `--sample-data` the slider works and the level is kept in memory only.
- The slider is `Views/DensitySlider.cs` (a `Slider` with the value text for UI Automation) in the Appearance group of the settings pane: the label "Density" and the name of the level above it, the slider below. It has three snap points. Tab reaches it. Left and Right (or Down and Up) move one step, Home and End go to the first and the last. The name for UI Automation is "Density"; the range value is 0 to 2; the value text is the name of the level. The parts of the slider template (the two track buttons and the thumb) are left out of the accessible tree.
- Texts: five keys (`Appearance_Density`, `Appearance_DensityTooltip`, `Density_Compact`, `Density_Standard`, `Density_Comfortable`) in `Strings.resx` and the 22 satellite files (machine translation, like the rest). The native review page `doc/design/avalonia-native-review.md` lists them at its end.

Checks (headless tests in `DensityHeadlessTests.cs`, `SettingsTests.cs`):

- each step sets the keys, and the controls, the rows, the chips, the command bar and the status bar in the open window follow (`Each_step_sets_the_heights_the_radius_and_the_gaps_and_the_controls_follow`); a change needs no restart and Standard gives the stock values back (`A_change_of_the_step_needs_no_restart_and_Standard_gives_the_stock_values_back`);
- the saved level is applied when the window opens, is saved as text, and a wrong or a missing value gives Standard;
- the slider: name, value text, range value, the keys (`The_density_slider_has_a_name_a_value_text_and_works_with_the_keyboard`);
- at 1040 x 560 and each step: each pointer target is 24 x 24 or more, each region is inside the window, each command of the command bar is inside the bar, and the density slider can be scrolled into view;
- with `BCU_DESIGN_SHOTS` set and the real font: no text is cut at each step in the 23 languages, at 1440 x 900 and at 1040 x 560 (`No_text_is_cut_at_each_step_in_any_language`), and the existing check of the accessible tree (names, no unnamed button) covers the slider.

Tests that locked values that this change moved: `Corner_radius_is_4_for_a_control_and_8_for_an_overlay` (the count of the radius keys is 10, with the four focus outline radii), `Sizes_and_spacing_are_multiples_of_4` (the line height of the row name is exempt like the other line heights) and `Focus_outlines_have_the_radius_of_the_control_plus_3_and_plus_1` (the outline takes its radius from a key; the Standard values are still 7, 5, 19 and 17). The values of the Standard level did not change.

Not verified: what Narrator says for the slider (a test reads the UI Automation values, not the speech), and the real Windows 11 window with Mica at each level (the captures are offscreen; the real runner does not draw Mica, see "Mica (2026-12-27)").

## 11. Test counts

Avalonia suite (`dotnet test source\BCU.Avalonia.Tests\BCU.Avalonia.Tests.csproj -p:Platform=x64`), 2026-12-26:

| State | Passed | Skipped | Failed | With `BCU_DESIGN_SHOTS` |
|---|---|---|---|---|
| Baseline (PR 193) | 799 | 5 | 0 | 804 passed |
| With the density setting, the padding keys, the right to left test and the tolerant load | 812 | 6 | 0 | 818 passed (15 min) |
| With the display scale matrix (section 9), the contrast of the check box outline on a row in a contrast theme, and its pressed and disabled test | 819 | 11 | 0 | 829 passed, 1 skipped (25 min) |
| With the icon size setting and the link columns (section 12), 2026-12-27 | 1028 | 11 | 0 | not run |
| Run of the workflow `avalonia.yml` on 2026-12-27 (x64 job `build-and-test` and ARM64 job `test-arm64`, the same count in both) | 1033 | 11 | 0 | not run |
| With the text size setting and the last used column (section 13), local run on 2026-12-27 | 1066 | 11 | 0 | the text size matrix (1080 windows, five languages) passed with the real font; `Display_scale_matrix_light` has one known failure (section 13) |
| With the Hunter (section 14), local run on 2026-12-28 | 1101 | 11 | 0 | the display scale matrices (light, dark, Aquatic, Desert) and the text size matrix passed with the real font, with the five Hunter screens in each |
| With the Hunter review fixes (section 14), local run on 2026-12-28 with `BCU_DESIGN_SHOTS` | 1125 | 1 | 0 | the whole suite with the real font. The one skipped test is the layout matrix that runs only without `BCU_DESIGN_SHOTS`. The run without the variable had 1114 passed, 11 skipped and 1 failed (a drag test, since made independent of the state of the pointer capture). |
| With Easy mode (section 15), after the rebase on the Hunter, local run on 2026-12-28 | 1157 | 11 | 0 | whole project without `BCU_DESIGN_SHOTS` (1168 tests). With `BCU_DESIGN_SHOTS` set and the real font, run apart: `Display_scale_matrix_light`, `_dark`, `_high_contrast_Aquatic` and `_high_contrast_Desert` (288 windows each, the Hunter screens and the three Easy mode screens included) and the text size tests: 10 tests, 10 passed, 0 failed. The limit of the main window is 10 skipped parts, as before |

## 12. Icon size and link columns (requests 685 and 323, built 2026-12-27)

No new deviation. Both changes add a setting or an optional column inside the stock Fluent 2 values. The default is the former look: icon Small (24) and the two link columns hidden.

### Icon size

| Level | Icon | Row content (icon + 2 outline) | Row at Compact (32) | Row at Standard (40) | Row at Comfortable (44) |
|---|---|---|---|---|---|
| Small (default) | 24 | 26 | 32 | 40 | 44 |
| Medium | 32 | 34 | 34 | 40 | 44 |
| Large | 40 | 42 | 42 | 42 | 44 |

- Row rule: the row has no fixed height. `RowHeight` (32, 40 or 44) is its minimum, and the row is as high as its content needs. The content is a size that the content drives, not a new token: the icon plus the outline of the row (2). The icon has no margin and no new spacing token. The minimum of 40 at Standard stays. A row is taller than the minimum only when the icon needs it: Medium at Compact (34) and Large at Compact and Standard (42). This is the rule of an item of a list that holds content larger than its minimum height, so the row is stock Fluent 2 behavior and the claim "no new deviation" holds. The icon sizes 24, 32 and 40 are on the 4 px grid. The row height of Large (42) is not a token and is not on the grid, because it follows the content.
- Setting: `AppSettings.IconSize` (`Small`, `Medium`, `Large`, saved as text). A missing or wrong value gives Small. It is a combo box named "Icon size" in the Appearance group of the settings pane, before Density. The label names it (`LabeledBy`), the same text is its UI Automation name, and Tab, Up and Down work. The change is live and needs no restart.
- How it works: `Themes/IconSize/Medium.axaml` and `Large.axaml` hold the one key `RowIconSize`. `Themes/AppIconSize.cs` adds the dictionary after the base dictionaries (the way `AppDensity` does), so each `DynamicResource` follows at once. `MainWindow` applies it when it opens and when `IconSize` changes.
- The icon: `Views/AppIconImage.cs` shows the icon of `ApplicationInfo.IconPath`. The engine entry cuts the index from its `DisplayIcon` (the setter keeps only the file name), so the engine keeps the value of the registry as it is in the internal property `DisplayIconRaw` (for example `C:\App\app.exe,1`, in quotes, or with `%SystemRoot%`). `ApplicationIcons.Choose` takes that value when its file is there, and the path that the engine found when it is not. `ApplicationIcons.Parse` expands the environment variables, reads the index (a negative number is a resource id) and accepts only a path with a drive letter. The control asks `Services/ApplicationIcons.cs` for the pixel size = icon size x the render scaling of the window, so the bitmap is not stretched. A change of the display scale asks again. The cache key is the file, the index and the pixel size (at most 512 entries). `ApplicationIcons.GetAsync` reads at most four icons at one time, makes one read when two rows ask for the same icon at the same time, and makes no read for a request that was cancelled before it started (the row scrolled away or the window closed). A bitmap that the cache drops is disposed when no control shows it. A read that throws any exception gives no bitmap, is traced, and is not cached, so the next request reads the file again. `Services/ShellIconLoader.cs` reads the icon with `PrivateExtractIconsW`, and keeps the alpha channel. It only reads the file. A path that is not on a fixed local drive (a mapped network drive, a removable or an optical drive, a network path, a device path, a relative path) is not read. A file with no icon gives no bitmap and the row keeps the letter tile. The icon has the accessibility view Raw, because the row already has the name of the application.
- Scale: at the scales 1.0 and 2.0 and at each density level, the tests measure the row, the icon and the text: the row is not lower than the density row height or the icon plus 2, the icon is inside the row, the text starts after the icon, the check box ends before the icon, and no text is cut.

### Link columns

- `Support link` (`ListColumn.SupportLink`) and `Update link` (`ListColumn.UpdateLink`) are optional: hidden by default, 200 wide, in the Columns dialog, and both sort (`SortOrder.SupportLink`, `SortOrder.UpdateLink`). An entry with no link comes last in both orders. The saved sort accepts both values.
- A cell shows the display text of the link on one line (`MaxLines` 1) with an ellipsis. The display text (`ApplicationLinks.Display`) is the trimmed link with each control character (a line break, a tab, an escape) replaced by a space, cut to 2048 characters with an ellipsis at the end; only a bounded part of a long text is read. The tooltip and the accessible name of the cell are the same display text. The full raw text stays in `ApplicationInfo`. An entry with no link shows an empty cell, with no tooltip. The details pane and Copy details have a line for each link (the empty mark for no link).
- Open and Copy (the row menu: Open support link, Copy support link, Open update link, Copy update link) work only for a link that `SafeLauncher.CheckUrl` accepts: an absolute `http` or `https` link with no user name and no control, space or invisible format character (U+200B, U+202E), at most 2048 characters. Copy puts the checked form on the clipboard (the text that Open starts, as `AbsoluteUri`), so a character outside ASCII is escaped. A link of any other scheme (`mailto:`, `file:`, `javascript:`, `ms-settings:`), a network path or a relative text is shown in the cell and in the tooltip, but its commands are disabled. A link never opens by itself: only the command opens it, from `IApplicationTools.OpenLink`, with the default browser.
- Data: `ApplicationUninstallerEntry.SupportLink`, `UpdateLink` and `DisplayIconRaw` are internal properties of the engine entry (visible to the Avalonia window and to the tests). They are internal so that the Windows Forms program does not change: the properties dialog, the copy to the clipboard, the XML export and the XML cache list the public properties by reflection, and a test checks that these four places have the same result with and without the three values. A merge of two entries copies them like the other values. `RegistryFactory` reads `HelpLink` and `URLUpdateInfo` of the uninstall key (the same values that the Windows Forms program already reads for the about link; `RegistryNamesOfUrlSources` keeps its order). The Windows Forms window does not use the new properties and does not change. The console prints both fields (`doc/console.md`).

### Texts

14 keys (`Column_SupportLink`, `Column_UpdateLink`, `Command_OpenSupportLink`, `Command_CopySupportLink`, `Command_OpenUpdateLink`, `Command_CopyUpdateLink`, `Open_SupportLinkDone`, `Open_UpdateLinkDone`, `Copy_LinkDone`, `Appearance_IconSize`, `Appearance_IconSizeTooltip`, `IconSize_Small`, `IconSize_Medium`, `IconSize_Large`) in `Strings.resx` and the 22 satellite files (machine translation). The list for a native reader is at the end of `doc/design/avalonia-native-review.md`.

### Checks

- `IconSizeAndLinksTests.cs` (no window): the setting default, save and tolerant load; the three options; `PixelSize` at the scales 1, 1.25, 1.5, 2 and 4; the path rules of `ApplicationIcons.Parse`; a network path never reaches the loader; the link columns hidden by default and in the chooser; the cell text, tooltip and empty cell; Open and Copy for http and https only (a list of refused schemes); no link opens by itself; the sort with no link last in both orders; the engine tools start a process only for a web link.
- `IconSizeAndLinksHeadlessTests.cs` (open window): the icon request at size x scale for the three sizes at the scales 1, 1.25, 1.5 and 2; a new request after a change of the display scale; the rows at the scales 1.0 and 2.0 in each density level and icon size; the row heights at Standard (40, 40, 42); the live change and the saved value; the name, the label and the keyboard of the combo box; the tile while there is no icon; the link columns, their headers, cells and the row menu; the cache and the loader (the system loader test reads the icon of a file of the system folder at six sizes, checks the size and the alpha channel).
- `ConsoleLinkFieldsTests.cs`: the fields `SupportLink` and `UpdateLink` of `list --fields` in text, CSV and JSON output, the clean-up of the link text, and that the registry names and their order did not change.

The main test project (`dotnet test source\BulkCrapUninstallerTests\BulkCrapUninstallerTests.csproj`) had 2822 passed, 3 skipped, 0 failed with the console tests of this section (before: 2803). In the run of `ci.yaml` on 2026-12-27 it had 2824 passed, 1 skipped, 0 failed, on `windows-2022` and on `windows-11-arm`.

Not verified: the look of the icons on a real screen at the scales 1.25 and 1.5 (the tests use a drawn bitmap, and one test reads a real system icon), and the icon of an application whose `DisplayIcon` is empty (the engine does not search the install folder for an icon).

## 13. Text size and last used column (requests 268 and 941, built 2026-12-27)

No new deviation. The default of the first is the stock Fluent 2 type ramp (Standard). A level that the user picks (Larger, Largest) is a preference, not a deviation, and every level passes the layout rules. The second is an optional column that is hidden by default.

### Text size

| Level | Caption | Body | Body large | Subtitle | Title | Line heights |
|---|---|---|---|---|---|---|
| Standard (default, stock) | 12 | 14 | 18 | 20 | 28 | 16, 20, 24, 28, 36 |
| Larger (about 115%) | 14 | 16 | 21 | 23 | 32 | 18, 24, 28, 32, 40 |
| Largest (about 130%) | 16 | 18 | 23 | 26 | 36 | 20, 26, 32, 36, 48 |

- Setting: `AppSettings.TextSize` (`Standard`, `Larger`, `Largest`, saved as text; a missing or wrong value gives Standard). It is a combo box named "Text size" in the Appearance group of the settings pane, between Theme and Icon size. The label names it (`LabeledBy`), the same text is its UI Automation name, and Tab, Up and Down work. The change is live and needs no restart. It works in right-to-left languages.
- How it works: `Themes/TextSize/Larger.axaml` and `Largest.axaml` hold only the type keys (`FontSizeCaption`, `FontSizeBody`, `FontSizeBodyLarge`, `FontSizeSubtitle`, `FontSizeTitle`, the five `LineHeight` keys, `ControlContentThemeFontSize`) and `RowNameLineHeight` (not a number, so the name takes the height of its font). No color is in them. Standard has no file: it is the base files. `Themes/AppTextSize.cs` adds the dictionary after the base dictionaries and keeps it last (`KeepLast`, called by `AppDensity` too), so the Compact density, which sets `RowNameLineHeight` to 18, does not win over the larger text, in either order of the two settings.
- What grows. A row, a control, the command bar and the status bar have minimum heights from the density keys, and the content decides when it needs more: the command bar and the status bar use `MinHeight`, not `Height`. A row that fits stays at its size. The label of a switch row in the settings pane (256 wide, fixed) wraps to more lines at Larger and Largest (`Window.textLarger TextBlock.label`, `MaxLines` 0), because the pane keeps its width. A column of the list is as wide as its text needs: `ListColumnRules.Layout` multiplies the width of each column except the name by the scale of the level (115% or 130%) and rounds it to the 4 pixel grid, so a certificate badge or a column name is not cut. The name column is the one that ends with an ellipsis (its tooltip has the whole name), so its smallest width is divided by the scale (160 becomes 140 and 124) and the always shown columns keep their room in the smallest window. The widths that the user chose are saved unchanged. The icon font size (`IconSize` 16) does not scale: an icon is not text, and its size is the icon size setting.
- Colors: none changes. A test compares the brushes of the window in light, dark and high contrast at the three levels.
- Not built: a choice of the font family. The fixed widths of the panes, the columns and the buttons were tuned with Segoe UI Variable, a free family changes every width, and another family can lack the glyphs of a script. The window cuts text in 23 languages when the widths are wrong, so the family is not a setting. Not built: a color picker. The color part is met by the light, dark and high contrast themes of Windows and by the accent color of the system.
- Texts: five keys (`Appearance_TextSize`, `Appearance_TextSizeTooltip`, `TextSize_Standard`, `TextSize_Larger`, `TextSize_Largest`) in `Strings.resx` and the 23 satellite files (machine translation).

### Last used (estimated)

- Column `ListColumn.LastUsed` (176 wide, hidden by default, in the Columns dialog with an explanation as tooltip) and `SortOrder.LastUsed` (the most recent first; an application with no estimate comes last in both orders). The header says "Last used (estimated)". The cell shows the date (`d` format of the culture) or is empty: a missing value is shown as nothing, never as a guess. The tooltip and the accessible name of a cell name the source and say that the date can be wrong or missing; with no date the tooltip says that no source has one. The details pane and Copy details have a line for it.
- Engine: `UninstallTools/LastUsedEstimator.cs`. The sources, by order of trust: (1) the UserAssist list of the current user (HKCU, value names in ROT13, a FILETIME at offset 60 of the 72 byte record), matched by the full path of the program file (the icon file and the likely main files of the application, never its uninstaller, at most 8), and a Store app by its package family; (2) only when no path matched: the file name of the main file in the UserAssist list or in the Prefetch folder (`*.pf`, the last write time of the file), where a generic name (setup, update, launcher, java and similar, and `unins*`) is never matched by name. An icon file (DisplayIcon) with a generic name, or any program file in the Windows folder, is not a candidate for the path match either: the icon of an application can come from cmd.exe or java.exe. The last access time of a file is not a source (review of PR 212): it records reads (the scan of BCU, an antivirus, the search indexer, the install), not use, and `NtfsDisableLastAccessUpdate` says nothing about ReFS, a Dev Drive, FAT or a network volume. The newest last-write time of the files of the folder is not a source. Both sources cover only starts by the current user from the Windows shell: starts by other users, by services and from the command line are not in them, and the tooltip says so. The Prefetch folder needs administrator rights: when it can not be read the source is skipped without a message.
- All reads are read only, limited (20000 UserAssist values, 4096 Prefetch files, 8 files for each application, 10 seconds for all applications), done once for all applications on the thread of the scan (`EngineApplicationSource`, with the cancellation token), and a failure of any kind except a lack of memory is traced and ignored. An application that the time limit did not reach has the source `NotChecked`: its tooltip says "Not checked: time limit reached" (it must not say that no source has a date), and the status text of the scan says how many applications were not checked. The scan makes the estimate only when the column is shown or the list is sorted by it (`IApplicationSource.EstimateLastUsed`); showing the column later scans once more. The estimator reads the system through `ILastUsedSystem`, whose reader takes the stores `IUserAssistStore` and `IPrefetchFolder`, so that a test checks the limits of the reader and the path of an unreadable Prefetch folder without the registry or the disk. The values are internal properties of the engine entry (`LastUsedEstimate` in UTC and `LastUsedSource`), visible to the Avalonia window, the console and the tests; they are not public, so the properties dialog, the clipboard copy and the XML export and cache of the Windows Forms program do not change (a test checks the same output with and without them). The estimator reads the system through the interface `ILastUsedSystem`, and the tests use a fake.
- Console: the field `LastUsedEstimate` (ISO 8601 in UTC, or null), the last field, made only when the output has the field (`doc/console.md`).
- Texts: nine keys for the column (`Column_LastUsed`, `Column_LastUsedTooltip`, `LastUsed_Tooltip`, `LastUsed_SourceUserAssistPath`, `LastUsed_SourceUserAssistName`, `LastUsed_SourcePrefetch`, `LastUsed_NotChecked`, `LastUsed_Unknown`) and the two status texts `Status_EstimatingLastUse` and `Status_LastUseTimeLimit`, in `Strings.resx` and the 23 satellite files (machine translation). The list for a native reader is at the end of `doc/design/avalonia-native-review.md`.

### Checks

- `TextSizeTests.cs` (no window): the default, the saved value and the tolerant load, the options, that each level file scales the ramp and has type keys only, and the five texts in each language.
- `TextSizeHeadlessTests.cs` (open window): the live change, the class and the saved value; both orders of density and text size; the name, the label and the keyboard of the combo box; rows and controls grow only as the text needs; the colors do not change; and the matrix `No_text_is_cut_and_no_target_is_under_24_at_each_text_size_scale_density_and_language`: the languages en, de, ar, ja and ru, the three levels, the display scales 1.0 and 2.0, the three densities, the window sizes 1040 x 560 and 1440 x 900, and the screens main, settings, confirm, results, leftovers and startup. Each window is checked for cut text, clipped content, a pointer target under 24 x 24, the contrast of the text and of the components, and the focus outline. With `BCU_DESIGN_SHOTS` the matrix uses the real font and pixels and writes its measures to the `text-size` folder.
- `LastUsedColumnTests.cs` (no window): hidden by default, in the chooser, the cell, the tooltip for each source, the empty cell, the sort in both orders, the saved sort, and the demo data. `LastUsedEstimatorTests.cs` (main test project, with a fake of the registry and the disk): ROT13, the offset 60, a known folder id, a path match, a name match, a generic name, Prefetch (readable and not readable), shared and generic icon files, the uninstaller, a Store app, a failed source, the limits, the cancellation, the budget (marked as not checked and counted), the reader with fake stores, the failure of the estimate in the console, and the console field in JSON and CSV. `ConsoleLinkFieldsTests.cs`: the new properties are not public and the Windows Forms output is the same with and without them.

Focus ring of the search box of the startup manager (found 2026-12-27, closed): the pixel check of the focus ring (`StartupSearchBox`) measured a ratio of 1 at 1040 x 560 at the density Comfortable, at the display scales 100% and 200%, at every text size and in every language, and never at 1440 x 900. Cause: a defect of the check, not of the application. `MeasureFocusOutline` leaves out the sample points that lie under an overlay scroll bar. It took every scroll bar of the window, including the bars of the main window (filter pane, list, details pane) that are behind the open dialog and are not drawn over it. At Comfortable and 1040 x 560 the bar of the filter pane (x 247 to 259) lay on the sample column of the search box, so its top and bottom sides were dropped, the only sides left were the left and right sides (no ring there on a text box, ratio 1), and the best side was 1. The pixels of the ring were right: with the bar rule fixed the bottom edge measures 7.27:1 in that case, the same as in every other case. The ring is not clipped and is not the colour of the dialog. Fix: the check counts only a scroll bar whose scroll viewer holds the control that is measured. The exclusion in `No_text_is_cut_and_no_target_is_under_24_at_each_text_size_scale_density_and_language` (`IsKnownStartupFocusFailure`) is removed, so both matrices cover this ring again.

Not verified: the date of a real application on a real machine (no test reads the registry or the disk of a user), and the Prefetch source on a machine with administrator rights.

## 14. Hunter (request 514, built 2026-12-28)

No deviation from the stock Fluent 2 baseline (D-31). The window uses the stock controls and the existing styles only. New tokens: `HunterWidth` 380, `HunterListWidth` 560, `HunterListHeight` 480, `CrosshairSize` 64, `StrokeCrosshair` 2 and the geometry `CrosshairGeometry` (a ring with four ticks). The sizes are multiples of 4.

### What it is

A small window that stays on top of all other windows (`Topmost`). It has no owner, so it stays visible when the main window is minimized, and it closes when the main window closes. The user opens and closes it with "Hunter" in the "More" menu of the command bar and in the "More commands" menu of the view bar. It has these parts, from the top:

1. The crosshair (a border of 64 x 64, radius 4, outline `ControlStrongStrokeColorDefault`, accent outline while it is dragged) and one line of help text.
2. The program under the crosshair while the user drags it (caption text).
3. The result (an info bar with an icon, a text and a live region): success (the application is selected in the list), caution (no installed application matches, a filter hides it, or the window is ignored), critical (a call of Windows failed). Each kind has its own icon, so the color is never the only sign.
4. Two buttons: "Choose a window from a list" (the way with the keyboard) and "Uninstall" (accent, off until an application is found).

### How it finds the application

- Window: `WindowFromPoint`, then the top level window (`GetAncestor`), `GetWindowThreadProcessId`, `OpenProcess` with the right to query only, `QueryFullProcessImageName`. A window of a Store application is found through the child windows of its `ApplicationFrameWindow` (at most 512 are looked at). The title is read with `GetWindowText`, which sends no message to the program. Code: `Services/HunterNative.cs`. Each call has a fixed buffer and no wait.
- Dropped files: a shortcut stands for its target, a program file and a folder are used as they are. The files are read away from the thread of the window, within the 20 second limit. The Hunter reads at most 64 items: it skips the others and says how many. A shortcut that cannot be read is skipped and the other items continue. The shortcut reader (`WindowsTools.ResolveShortcut`) takes a target longer than MAX_PATH and releases its COM object.
- Match: the program file goes to the engine through `IApplicationActions.FindInstalledApplicationsAsync`. It uses the applications of the scan only: no folder is scanned. Only an application that owns the folder is chosen: the folder of the program file, or the dropped folder, is the install folder of that application, or is inside it (`ApplicationLookup.FindEntriesContainingDirectory`). The install location trust rules of the engine apply (a system folder matches nothing). A folder that merely holds applications (for example a games folder, with one application in each subfolder) belongs to none of them. Then nothing is selected, and the message gives the count and the names: "choose one in the list". The same holds when several applications share the closest install folder. The wait is limited to 20 seconds. Esc ends it, and the message says "cancelled", not "too long".
- The Hunter does not start while the main window loads the list, shows a dialog or runs a search or the uninstall flow, and the result of a lookup that ends after one of these starts does not change the selection. A new list (a reload) clears the applications of the last hunt, and the Uninstall button goes off.
- Ignored with a message: a window of BCU (its process or its folder), the desktop, the task bar, the file manager and the other programs of the Windows shell, a window whose program file Windows does not give (a program with higher rights: the message names the reason).
- The frame of a Store application whose real window is not found says to choose the window from the list. It is not called a shell window.
- Only the left button of the mouse ends a drag of the crosshair.
- The program of the target is never stopped, never changed and never sent a message.
- A protected application is selected and named as protected. The Uninstall button opens the normal flow, which lists it as skipped.

### Keyboard and accessibility

- The first focus is the button "Choose a window from a list". It opens a dialog with the open windows (the list of "Uninstall by window"). Enter selects, Esc cancels. The window picked is handled as if the crosshair were released on it.
- Esc ends a drag, then ends a running lookup, then closes the window.
- UI Automation names: the crosshair, both buttons, the result (a live region, polite) and the list of windows (the name of a row has the title and the file).
- Right to left: the window mirrors in the languages that need it.
- Text size and density follow the settings of the main window. The window grows in height with its text; its width is the token.

### Place

The window saves the place of its top left corner (`AppSettings.HunterLeft`, `HunterTop`, device pixels) when it closes. At the next open `WindowPlacement.ResolvePosition` uses it only when a screen shows the title bar. Otherwise the window opens at the top right of the screen of the main window.

### Texts

33 keys in `Strings.resx` (`Hunter_*` and `Command_Hunter*`) and the 23 satellite files (machine translation, D-29).

### Checks

- `HunterTests.cs` (fakes for the Windows calls): the program file of a window leads to the application that owns its folder; no match gives the plain message; a filter that hides the application is named; own windows, shell windows and windows with no readable program file are ignored with their messages; a dropped shortcut, file and folder; a protected application; the Uninstall button opens the confirmation and removes nothing; the time limit and the cancel text; folders that hold several applications (with the engine and temporary folders); the limit of 64 dropped items and a broken shortcut; the read of a drop away from the caller; no hunt while the list loads or a dialog or the flow is open; a lookup that ends after a dialog opened; the clear of the matches after a reload; the list of windows as the keyboard way; the saved place and the check against the screens; the settings file.
- `HunterRealProgramTests.cs` (real Windows calls and a real program): starts Notepad, reads its window by handle and by a point, resolves it with the code of the program, matches a listed application to its program file with the matching code of the engine, checks that Notepad is still running, and closes it by its process number. The test ends as inconclusive, and writes the reason to the log of the run, when the session has no desktop, Notepad shows no window, or another window covers the center of Notepad. On a hosted runner Notepad is in the system folder, and the test expects the engine to match nothing there.
- `HunterHeadlessTests.cs` (open window): the names, Topmost, the live result with its icon, the Uninstall button, Esc, the dialog of windows, a right button release during a drag, the menu of the main window. The Hunter and its list of windows are five screens of the display scale matrix (section 9) and of the text size matrix (section 13): the targets, the clipped content, the cut text, the contrast of the text and of the controls, and the focus ring.
- `DesignTokenTests.cs`: the two views have no fixed spacing, size, radius, font size or color.

Not verified: a drag with a real pointer onto a window of another program on a real display (the Windows calls are tested with Notepad and with fakes, the drag of the crosshair is not), the drop of a file from the Explorer, and the behavior with a program of higher rights.

## 15. Easy mode (upstream request 183, built 2026-12-28)

Easy mode is a second state of the main window and of the uninstall flow. It is not a second application. The Avalonia window only has it (the Windows Forms window is not changed). It adds no deviation from the stock Fluent 2 baseline: every control is a stock control with the classes of the theme, and every size, color and distance comes from a key.

### What the user sees

- A toggle button "Easy mode" in the command bar (after Reload) and a check item "Easy mode" in the menu of the view options (the three dots of the view bar). Both change one value. The change is live (no restart), and `settings.json` keeps it (`EasyMode`).
- The list holds the programs of a person: name, publisher, install date and size. System components, protected items and tweaks are not listed. The settings pane, the quick filters, the view bar, the advanced filter, the size map, the details pane and the menu of a row are hidden. The command bar shows Reload, Easy mode and Uninstall. The choices of the user (columns, filters, switches) are not changed: they come back when Easy mode goes off.
- The search text, the selected row and the checks of the listed programs stay when the mode changes. A program that Easy mode does not list loses its check when the mode turns on, so Uninstall never acts on a program that the user cannot see.
- First run: when no settings file exists, an info bar offers Easy mode with two buttons (Turn on, No thanks). The offer stays until the user answers, and the answer is saved (`SuggestEasyMode`). Nothing changes before the answer.
- The confirmation asks one plain question: the title is "Uninstall these programs?". The count is in the summary line ("To uninstall: N. Left alone: M.") and in the button ("Uninstall (N)"). It lists the programs without the method of the uninstaller, and it has one check box, "Also remove leftover files", which is on at the start. The quiet switch, the simulation switch and the options are not offered.
- The keys of the commands that Easy mode hides do nothing while Easy mode is on: Ctrl+A, Ctrl+Shift+A and Ctrl+I (select all, none, invert), Alt+Enter (Properties) and F1 (Help, which is in the menu of the hidden More button). The rule is the visibility of the control: F5 stays, because the Reload button shows. The commands check this in `CanExecute`, so a menu item, a key and a button follow the same rule.
- A double click on a row, or Enter on a row, does what the setting "double click" says. "Show details" does nothing in Easy mode, because there is no details pane. "Uninstall" still opens the confirmation for that program, with the same guards.
- The flow knows its mode from the call that opens it (`Flow.Open(..., easy)`). Opening a flow always resets the mode, so a flow for a lookup (by window, folder or file) or for an uninstall by hand is never an Easy flow.
- When Easy mode turns on and the focus is on a part that the mode hides (the button of the view options that opened the menu is the usual case), the focus moves to the Easy mode toggle in the command bar. A focus on a part that still shows stays where it is.
- When the check box is on, a finished run (not a simulation, not cancelled, with no failed program) starts the leftover scan by itself. A run with a failed program, or with a program that still ran after a cancel, stays on the results step, so the user reads the failure first. The search is then one button away, as in the other mode.
- The leftover step has one line above its text about the uninstall that came before it ("Removed: N. Not removed: M."). The list shows only the items with the confidence Very good or higher, with those items checked, and a note that counts the other items and says that Easy mode does not show them. The text above the list says that the files very likely belong to the removed programs. It does not say that this is proven. The Remove button is still the confirmation. The three buttons that choose a level are not shown. The run result has no signal for "restart needed", so the line does not report it.

### What does not change

The engine calls, the result-set guard, the protected items, the check for running programs, the simulation rule when the engine is not available, the confirmation before each removal and the removal floor are the same code as in the full window. `EasyModeTests` runs the same plan in both modes and compares the plan and its options.

### Texts

16 new strings in 23 languages (`Command_EasyMode` and the keys `Easy_*`). The texts are machine translations (D-29); the table of the audit is in `doc/design/avalonia-native-review.md`, "Audit 3". The count texts have no colon in the pattern, as the other count texts.

### Checks

- `EasyModeTests` (view models): the list, the ignored switches, the kept selection, search and checks, the columns, the hidden regions, the saved value (in memory and in the settings file), the first run offer, and the flow: same plan and options, plain texts, the running-program guard, the automatic leftover scan, only verified items, no scan with the box off, in a simulation or after a cancel, no automatic scan after a failed program, the one line about the run on the leftover step, the mode reset for the next flow (Easy flow, full flow, lookup flow, uninstall by hand), the keys of the hidden commands (`CanExecute`). The protected-item tests state their reach: the list holds no protected program, and the plan guard stops one that reaches the flow by another way (it uses the plan check of the fake service, not the engine).
- `EasyModeHeadlessTests` (the real XAML): the live toggle, the kept selection and search, the menu item and the toggle as one value, the focus after the mode hides the button that held it, the keys (Ctrl+A, Ctrl+Shift+A, Ctrl+I, F1, Alt+Enter) in both modes, the Enter key on the toggle and the arrow keys of the bar, the menu of a row, the offer and its names, the confirmation and the leftover step with its line about the run, the accessible name of each control, the long name, F6.
- The display scale matrix and the text size matrix have three new screens (`easy`, `easy-confirm`, `easy-leftovers`). Their counts are in `DisplayScaleChecks.Counts`.

### Fixes that the new screens made necessary

- A long name pushed over the publisher when the name column reached its largest width (560). The name cell was a grid with a star column, and a star column takes the width of its text as its smallest width. The cell is a dock panel now, so the name ends with an ellipsis (`A_long_name_ends_with_an_ellipsis_before_the_publisher_when_the_list_is_wide`). Easy mode has no panes, so the list is wide, but the fault also existed in the full window at a very wide size.
- The focus outline of a check box in a selected row had a contrast of 1.46:1 in a contrast theme (the window text color on the highlight color). The Easy leftover step has no button before the list, so the first stop of the keyboard is such a box. The outer line of the outline has the color of the text on the highlight in that case (`Surfaces.axaml`). In light and dark the color has the stock value.
- The selection pill check of the display scale matrix sets aside the pill of a row that the viewport cuts, because the pixels around such a pill are the pixels of the dialog. Such a pill is measured when it is the only pill of the window, so a window never loses all its pills, and the floors of the counts stay.
- The counts of `DisplayScaleChecks.Counts` for the confirmation, progress, results and about screens rose by one skipped part (the flow dialog has the hidden Easy mode controls).
- A switch for Easy mode in the settings pane took one switch out of view at 1040 x 560 with the real font: 11 skipped parts against the limit 10 of the main window, at the top of the pane (a hint line and a heading first, then the heading alone) and at the end of the pane (14 against 13 on the settings screen, scrolled to its end). The pane has no room for one more row. The setting is a check item in the menu of the view options now. A closed menu has no part in the window, so it costs nothing, and the toggle of the command bar is the visible control in both modes. The limits stay as they were (main 10, settings 13). The tooltip and the help text of the item hold the explaining text.

