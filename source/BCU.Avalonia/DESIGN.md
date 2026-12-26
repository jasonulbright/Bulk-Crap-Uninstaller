# Design specification: Avalonia main window

This page is the design specification of `BCU.Avalonia`. A change to the window follows this page. A change to a rule changes this page in the same pull request.

## 1. Design system

- Design system: Fluent 2, Windows 11 (Microsoft Learn, "Design and code Windows apps").
- Skill: `doc/design/skill/` (start at `SKILL.md`). It holds the tokens, the style of each control, the layout rules, the open points and the review checklist. The author of a change reads it first. Where this page and the skill differ, this page applies.
- Control library: Avalonia `FluentTheme` with the style layer of the skill on top (`Themes/Fluent2/`). No other control library.
- Approved mockup: `doc/design/avalonia-main-window/`. Light with Mica is the default. Dark with Mica is approved too. Differences from Fluent 2 that stay: corner radius 6 (Fluent 2: 4), control height 36 (Fluent 2: 32), the smallest text is 12 and body text is 14, the accent is the fixed color `#0078D4` in light and in dark, and a row is 40 high.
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

## 2. Owner rules

These rules come before every other rule on this page.

1. A row and a bar are closed rounded rectangles. Each has an outline or a fill on all four sides.
2. No element has a color strip on its left edge.
3. No bar has an open side. No element has a border on one side only.
4. A group header is slim. It shows only the letter. It shows no count.
5. A certificate state and each other state is a text badge. Color only supports the text.
6. The approved looks are light with Mica and dark with Mica. A solid background is the fallback.

## 3. Layout

| Part | Rule |
|---|---|
| Window | Default 1440 x 900. Minimum 1040 x 560. Padding 8 around the regions below the title bar, and 8 between two regions. |
| Region | Each region is a closed round rectangle with an outline on all four sides: the command bar and the status bar are a `Border.bar` (radius 6), the filter pane, the list card and the details pane are a `Border.card` (radius 8). The window background, or Mica, shows between them. |
| Title bar | 48 high (the height of a title bar with a search box). Icon 16 x 16, 16 from the left edge. Title 16 from the icon. Search box in the center, 520 wide at most. No surface of its own. |
| Command bar | 48 high. The commands are subtle buttons (no outline at rest). One primary button (accent) at the right edge: Uninstall. The commands that are used less are in the menu of the "More commands" button (`Button.subtle.icon` with a flyout). A command of the context menu of the list is also in the command bar, in that menu or in the details pane. While a search for an application by window, folder or file runs, the command bar shows the subtle button "Stop the search"; Escape does the same. |
| Body | Three regions: filter pane 256, list card (free width), details pane 320. |
| Details pane | The values (name, badges, rows of values) are in a scroll area (`DetailsView`). The actions of the application (Copy details, Open install folder, Open registry key, Open website) and the Uninstall button are below the scroll area, in a block that does not scroll, so an action is never cut by the edge of the scroll area and stays reachable at 1040 x 560 and at 150%. `Details_actions_are_reachable_for_each_size_and_scale` measures it. The scroll area takes the keyboard focus (Tab, with the focus outline of the skill, and the name "Application details"), and Page up, Page down, Home, End and the arrow keys scroll it, so a keyboard user reaches the last values at 1040 x 560 and 150%. Enter on Copy details replaces the text on the clipboard with the details text of the application, as the button says, and does nothing else. |
| Filter pane | Each setting is a row of height 36: the label takes the free width and has one line, and the switch is at the right edge. All switches are in one column. A label has 24 characters at most (172 wide) and a tooltip. A switch has no state text. A combo box has its label above it and takes the width of the pane. The scroll bar is in the padding of the card, not over the switches. |
| Status bar | 32 high. |
| List card | It holds the quick filter chips, the view bar, the bar of an active advanced filter, the column names and the rows. |
| View bar | One line below the chips: the label "View", the view box (240 wide at most), and two subtle icon buttons at the right edge: Advanced filter and List options. List options opens a menu with the commands Columns, Advanced filter and Open uninstall list, and four check items: Check boxes, Command bar, Settings pane, Status bar. The view bar is in the list card, so it stays when the settings pane is hidden. |
| Advanced filter bar | A `Border.infoBar` (closed outline, radius 6) below the view bar while an advanced filter is on: a text with the count of filters, and the buttons Edit and Clear. When a regular expression of a filter took too long, or the filters could not be tested, the bar has the class `caution` and the text gives the names of the filters or the reason. While it shows, the view box and the "Show in list" switches are disabled and a caption in the pane says why. |
| Hidden regions | The command bar, the settings pane and the status bar can be hidden. The list card and the details pane take the room. |
| Message bar | While the status bar is hidden, a status text that reports a failure shows in a `Border.infoBar.critical` in the place of the status bar: the text (live region, assertive) and a subtle icon button "Close the message". It goes away with the next status text, when the user closes it, or when the status bar shows again. A text `StatusAnnouncer` with no opacity and no hit test keeps the status text in the accessible tree as a polite live region while the status bar is hidden. It is empty while the message bar shows, so a failure is announced one time. |
| Row | 40 high, radius 6, 4 between rows. The item of the list box is the row. At rest it has no fill and no outline. |
| Group header | Slim, letter only, Regular weight, no count. It takes no focus and no pointer input. |
| List dialog | The Columns dialog and the Advanced filter dialog are a `Border.dialog` over the smoke layer, as the flow dialog: the window below is disabled, Tab stays in the dialog, the buttons are 96 wide or more, one is the accent button (Apply), and Cancel is the last button and has the focus when the dialog opens. Escape cancels. The focus returns to the control that opened the dialog. Columns: one `Border.row.static` for each column with a check box, the buttons Move up and Move down, and a width box of 96. Advanced filter: one `Border.card.inner` for each filter with its name, its kind (include or exclude) and one `Border.row.static` for each condition; 900 wide at most. A message of a file is a `Border.infoBar`. |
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

Keys of the window. The first six are `Window.KeyBindings`: F1 and Alt+Enter in `MainWindow.axaml`, the next four in `MainWindow.AddListKeys`. Each of these four is also a command of the command bar and an item of the row menu, which shows the key:

| Key | Command |
|---|---|
| F1 | Help |
| Alt+Enter | Properties of the selected application |
| F5 | Reload |
| Ctrl+A | Select all. Not while a text box has the focus: there the key keeps its own function and selects the text. |
| Ctrl+Shift+A | Select none. Not while a text box has the focus. |
| Ctrl+I | Invert selection. Not while a text box has the focus. |
| F6, Shift+F6 | Next region, region before |
| Enter on a row | The action of a double click |
| Escape | Cancel a list dialog |

The help page (F1) lists these keys. A key of the first six rows does nothing while the uninstall flow, a command dialog or a list dialog is open.

Hidden command bar: a hidden region is not in the accessible tree, so each command of the command bar has a second path. The row menu (`RowMenu`) has each command of the command bar and of its "More commands" menu. The menu of the view bar has a "More commands" submenu (`ViewMoreCommandsMenuItem`) with the commands that need no selected row: Reload, Export, Uninstall, Uninstall quietly, Uninstall by window, by folder and by file, Help and About. A command that is new in the command bar goes into the row menu too; a test checks this.

Without check boxes the selection of the list is the set of marked applications. When the view model changes the marks (`ChecksReplaced`: select all, a filter, a bar of the size map), the list selects the marked rows. When the list changes the selection, the view model gets the rows and the list does not select again.

## 4. Tokens

The values are in `Themes/Fluent2/Metrics.axaml` and `Themes/Fluent2/Palette.axaml`. The table of each token, with its Fluent 2 name and its value in light, dark and a contrast theme, is in `doc/design/skill/token-map.md`. This section gives the values that the owner set.

| Token | Value | Use |
|---|---|---|
| `SpaceXS`, `SpaceSM`, `SpaceMD`, `SpaceLG`, `SpaceXL` | 4, 8, 12, 16, 24 | Spacing: multiples of 4 |
| `ControlCornerRadius` | 6 | Rows, bars, buttons, boxes, tiles |
| `OverlayCornerRadius` | 8 | Cards, the dialog, flyouts |
| `SmallCornerRadius`, `ToolTipCornerRadius` | 4 | The box of a check box, a tooltip |
| `BadgeCornerRadius` | 10 | Badges (height 20) |
| `ChipCornerRadius` | 18 | Chips (height 36) |
| `FontSizeCaption` | 12 | Second line of a row, badges, group headers, labels of the details |
| `FontSizeBody` | 14 | Text, controls, column names (Semibold), section names (Semibold) |
| `FontSizeBodyLarge` | 18 | Name in the details pane |
| `FontSizeSubtitle` | 20 | Title of the dialog |
| `ControlHeight` | 36 | Buttons, boxes, a setting row |
| `RowHeight` | 40 | A row of a list |
| `TargetMin` | 24 | The smallest pointer target |
| `BadgeHeight`, `IconSize` | 20, 16 | |
| `StrokeThin`, `StrokeFocus` | 1, 2 | Outline, focus outline |
| `AccentFillColorDefaultBrush` | `#0078D4` | The primary button, the on state, the selected outline. The same in light and dark. |

Type: the font is Segoe UI Variable, then Segoe UI. The icons are Segoe Fluent Icons, then Segoe MDL2 Assets. Only Regular and Semibold are in use. Semibold is never smaller than 14. No text is smaller than 12. No text is bold or italic. Text is in sentence case. A view sets no font weight: the class of the text sets it.

Color: a view uses the brushes of the palette only by key (`DynamicResource`). The accent does not follow the accent color of the user.

Tokens of the application (`Themes/DesignTokens.axaml`): the eight tile colors with the color of the letter on them, the tracks of the window grid, the paddings of the window, and the sizes of the window. The tile colors are the same in each theme, also in a contrast theme: a tile stands for the icon of the application and gives no state.

Open assumptions of the skill that this page keeps. The owner can change each with one value:

- O-02: the smallest text is 12, and body and control text are 14.
- O-29: a row has no outline at rest. The outline shows with the pointer over the row (fill) and on the selected row (fill and accent outline).

## 5. Components

| Component | Rule |
|---|---|
| Button | 36 high. Standard: fill and outline. `accent`: one for the window and one for each step of the dialog. `subtle`: no fill and no outline at rest, for the command bar and the column names. A button with only an icon, or with an icon and a text, has an accessible name; a button with only an icon has a tooltip too. |
| Chip (quick filter) | `ToggleButton.chip`: pill, outline with a contrast of 3:1 or more, text and count. The active chip has an accent outline and a fill. A click on the active chip leaves it on. The chips wrap. |
| Badge | `Border.badge`: pill, 20 high, text 12, outline. The text gives the state. Certificate: Verified `success`, Unverified `caution`, Unregistered and Could not check `attention`, No certificate and Store app neutral. Flow: Completed and Will run `success`, Failed `critical`, Skipped, Protected and Invalid `attention`. |
| Switch | Off: outline and knob in the gray stroke color of the palette. On: accent fill. The label is a text to the left. The switch has the label as its accessible name. No "On" or "Off" text. |
| Combo box | 36 high, radius 6, fill and outline of a text control. The list is a flyout with radius 8; the selected item has a fill and an accent outline on all four sides. |
| Check box, radio button | Box or circle of 20 with the strong stroke color; checked: accent fill with a white mark. |
| Row | Check box, letter tile, name with kind line, columns. Pointer over: fill. Selected: fill and accent outline on all four sides. Never a strip on the left edge. Keyboard focus: outline of 2 on all four sides. A checked row keeps the look of its state: the check box shows the check. |
| Size map bar | One rounded outline with the accent fill. All bars have the same color. Name, size and share are text. |
| Dialog (flow) | One accent button, the first of the buttons. The button that changes nothing is always there, and it has the focus when a step opens. |
| Dialog (list) | The same rules. A text box with a value that is not valid has the critical outline (`TextBox.error`), a text below the list gives the valid range, and Apply is disabled. Each control of a row of the dialog has an accessible name with the name of its column or its filter. |
| Menu with switches | A `MenuItem` with `ToggleType="CheckBox"`: the check mark is the state. |
| Dialog (command) | One accent button at most, the first of the buttons: the button that starts the command or uses the selection. A dialog that only shows information has none. The last button is Cancel or Close, and it has the focus when the dialog opens. Escape cancels or closes. It does not end the wait for a program that runs: "Stop waiting" does. A command that starts a program shows the command line before the start. The pages of the properties are chips, and one is on. |
| Search box | Glyph on the left, placeholder text, in the title bar. |
| Scroll bar, tooltip, menu, expander, progress bar, slider | The style of the skill. No change in a view. |

## 6. Accessibility

- Contrast: text 4.5:1 or more, the outline of a check box, a radio button and a switch and the focus outline 3:1 or more, in light and in dark, on the window color, on a card, on a row with the pointer over it and on a flyout. The accent color has 3:1 or more against the window and a card. `DesignTokenTests` calculates the ratios from the palette. Known value: in dark the accent outline of a selected row in a card has 2.6:1 against the fill of the row and 3.1:1 against the card around it (skill open points O-01 and O-25); the fill is the second sign of the selection.
- Target: each pointer target is 24 x 24 or more. `Every_pointer_target_is_24_by_24_or_more` measures the window.
- Keyboard: each function works with the keyboard. Each focused control shows a focus outline when the focus came from the keyboard. See the keyboard rule in section 3.
- Dialogs: a dialog is an overlay in the main window, so each dialog has its own element for UI Automation: `DialogRegion` has the role window and the title of the dialog as its name (the Uninstall flow, the Columns dialog, the Advanced filter dialog and the command dialog). The name of the flow dialog and of the command dialog follows the title of the step. The content behind a dialog is disabled while it is open, and the focus moves into the dialog, so a screen reader announces the name when the focus enters it. The close button of a dialog has the name "Close <title>", so it differs from the Close button of the title bar. `Each_dialog_has_a_name_that_is_its_title_and_a_window_role` walks the peers of each dialog. Avalonia has no dialog role and no notification event, so the role window and the focus are the means; a test cannot read what Narrator says.
- Scroll bars: `ScrollBarAutomation` names each scroll bar with its region and direction ("Programs vertical scroll bar"), and sets the buttons of a scroll bar (line up, line down, page up, page down) to `AutomationProperties.AccessibilityView="Raw"`, because they are parts for the pointer and a screen reader user scrolls with the keys. A scroll viewer that has no named region above it that tells it apart sets `ScrollBarAutomation.RegionName`.
- Focus after a reload: when the focus is on a row of the list and the list is reloaded (F5 or the button), the focus returns to the row of the same application, or to the first row when the scan does not find it again. It does not move when the user put it somewhere else meanwhile. While the window is not active the focus is not moved; it is restored when the window activates.
- Names: each control has an accessible name. A row has an accessible name of its own. `No_control_has_a_type_name_as_its_accessible_name` reads the name of each control from its automation peer.
- State: never by color only.
- High contrast: a contrast theme of Windows gives a third theme variant (`HighContrastDark` or `HighContrastLight`, by the brightness of the window color; two keys, so that a change from a dark to a light contrast theme reaches the controls while the window runs). `Fluent2HighContrast` reads the eight system colors (Window, WindowText, ButtonFace, ButtonText, Highlight, HighlightText, Hotlight, GrayText) and gives each key of the palette one of them. The window follows the setting while it runs, takes the Mica material away, and takes the theme choice of the user back when the contrast theme goes off. In a contrast theme each region and each badge is the window color with an outline, a selected row and the primary button have the highlight color, and a disabled control has the gray text color. Each key of the palette must be in the map (a test checks it).
- Resize: the window works at 1040 x 560 and at 150% scale. A text that does not fit ends with an ellipsis, and the details pane or a tooltip shows the full value.
- Shutdown: when the main window has closed, the process ends. `ShutdownGuard` ends it after 3 seconds if the message loop or a thread still waits. A second guard starts at the first request to close the window (`Closing`), with 10 seconds, because a UI Automation client can stall the UI thread before the `Closed` event and the first guard then never starts. A request that only asks a running uninstall or a setup program to stop starts no guard. A request during the check for running programs or the stop of programs of the flow closes the flow and keeps the window open, and the flow starts no run after the first accepted request (`UninstallFlowViewModel.BeginShutdown`), so a check that returns late cannot start work in a window that is gone. `Program.Main` waits while work runs before it calls `Environment.Exit`. Each guard also waits while an uninstall, the removal of leftovers, a restore point, a command or the run of a setup program is in progress (`MainWindow.IsWorkRunning`), and it ends the process only after that work has finished. `LabFindingsTests` and `MainWindowLabFindingsTests` test these rules.
- Events for a UI Automation client: each change of a live region or of an accessible name is an event that an attached client answers on the UI thread. So a text that changes many times is not bound to a live region or a name: the progress texts of a scan reach the status at most every 250 ms (`ProgressThrottle`), and the progress bar of the scan has a fixed name. The name of a row and the name of its check box ("Select" and the application name) come from data that does not change, and the binding raises no event. A glyph of an icon button is `AutomationProperties.AccessibilityView="Raw"`, so its character is not a name (`Every_glyph_of_an_icon_is_hidden_from_the_accessible_tree_or_named`).
- Published folder: a missing helper file is named in the status text of the window (`HelperPrograms`), because the names of the sources alone do not tell the cause. README.md gives the publish command.

## 7. Verification

Static checks and layout checks run with the tests:

```
dotnet test source\BCU.Avalonia.Tests\BCU.Avalonia.Tests.csproj -p:Platform=x64
```

Screenshots of each view, offscreen, with the demo data and services that change nothing:

```
set BCU_DESIGN_SHOTS=<folder outside the repository>
dotnet test source\BCU.Avalonia.Tests\BCU.Avalonia.Tests.csproj -p:Platform=x64 --filter Name=Capture_design_screens
```

The run follows the screenshot protocol of the skill (`doc/design/skill/review-checklist.md`, part E). For each of four themes (light, dark, and the contrast themes Aquatic and Desert) it writes:

- a state sheet with each control in each state at 100% and 150%, with a text file of the measured values of each part (size, fill, outline, radius, text color);
- the open list of a combo box, a menu, a tooltip, and the focus outline of each control type;
- the main window at 1440 x 900 in each state (rest, selected row, pointer over a row, focus in each region, open boxes, menu, size map, empty, loading, and each step of the flow), four states at 1040 x 560 and at 150%, and the rest state at each width where a column comes or goes;
- the view bar and the list options at both sizes and both scales: the open view box, a view with a condition, the menu of the list options, the focus in the view bar, an active advanced filter, columns of the user, the list without check boxes, the hidden regions, the end of the details pane, the Columns dialog (also with a width that is not valid) and the Advanced filter dialog (empty and with filters).

With the variable set, the other tests use the real font too, and the tests that measure text (the labels of the filter pane, the column names) check that no text is cut. Screenshots are not committed.

The real window with Mica: `BCU.Avalonia.exe --demo`. Do not start an uninstall for a design check: the offscreen run shows the flow.

Checklist for a change:

1. Read `doc/design/skill/SKILL.md` and the card of each control that the change uses.
2. No fixed value in `Views/MainWindow.axaml`, `Views/ColumnChooserView.axaml`, `Views/AdvancedFilterView.axaml` or `Themes/AppStyles.axaml` (the tests fail).
3. A new color is a key of the palette with a light value, a dark value and a system color for the contrast themes. Add it in the skill and extract the theme files again.
4. Run the review checklist of the skill (parts A to E) on each control and each view that changed.
5. Each view is checked at 1040 x 560 and 1440 x 900, at 100% and 150%, in light, dark and one contrast theme.
6. The owner rules in section 2 hold in each screenshot.
