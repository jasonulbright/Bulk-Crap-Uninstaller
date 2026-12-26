# Design specification: Avalonia main window

This page is the design specification of `BCU.Avalonia`. A change to the window follows this page. A change to a rule changes this page in the same pull request.

## 1. Design system

- Design system: Fluent 2, Windows 11 (Microsoft Learn, "Design and code Windows apps").
- Control library: Avalonia `FluentTheme`.
- Approved mockup: `doc/design/avalonia-main-window/`. Light with Mica is the default. Dark with Mica is approved too. Where the mockup and Fluent 2 differ, the mockup applies: corner radius 6 and control height 36. Two differences from the mockup stay: the smallest text is 12 (mockup: 11), and the accent is one fixed color.
- Token file: `Themes/DesignTokens.axaml`. It is the only file with a spacing, size, radius, font size or color value.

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
| Window | Default 1440 x 900. Minimum 1040 x 560. |
| Title bar | 48 high (the height of a title bar with a search box). Icon 16 x 16, 16 from the left edge. Title 16 from the icon. Search box in the center, 520 wide at most. |
| Command bar | 48 high. One primary button (accent). |
| Body | Three columns: filter pane 256, list card (free width), details pane 320. |
| Status bar | 32 high. |
| List card | A card with an outline on all four sides, radius 8. It holds the quick filter chips, the column names and the rows. |
| Row | 40 high, radius 6, 4 between rows. |
| Group header | 24 high, letter only. |
| Flow dialog | Radius 8, shadow, 900 wide at most, over a dimmed layer on the whole window. The notes scroll and leave 120 or more to the list. The buttons stay in view. |

Width rules (`Views/ListColumnRules.cs`). The widths are widths of the window.

| Window width | Columns |
|---|---|
| 1408 or more | Name, Publisher, Certificate, Version, Installed, Size |
| 1312 to 1407 | Installed is hidden |
| 1216 to 1311 | Installed and Version are hidden |
| less than 1216 | Installed, Version and Publisher are hidden |

The name column takes the free width up to 560. The rest of the width goes to an empty track after the size column. The details pane shows each hidden value.

## 4. Tokens

Spacing (multiples of 4).

| Token | Value |
|---|---|
| `SpaceXS` | 4 |
| `SpaceSM` | 8 |
| `SpaceMD` | 12 |
| `SpaceLG` | 16 |
| `SpaceXL` | 24 |

Radius.

| Token | Value | Use |
|---|---|---|
| `RadiusControl` | 6 | Rows, bars, buttons, boxes, tiles (the value of the approved mockup) |
| `RadiusOverlay` | 8 | Cards, the dialog |
| `RadiusPillBadge` | 10 | Badges (height 20) |
| `RadiusPillChip` | 18 | Chips (height 36) |

Type. The font is Segoe UI Variable Text, then Segoe UI. The icons are Segoe Fluent Icons, then Segoe MDL2 Assets.

| Token | Size | Weight | Use |
|---|---|---|---|
| `FontCaption` | 12 | Regular | Second line of a row, column names, badges, labels of the details |
| `FontBody` | 14 | Regular or Semibold | Text, buttons, section names |
| `FontBodyLarge` | 18 | Semibold | Name in the details pane |
| `FontSubtitle` | 20 | Semibold | Title of the dialog |

Only Regular and Semibold are in use. Semibold is never smaller than 14. No text is smaller than 12. No text is bold or italic. Text is in sentence case.

Sizes.

| Token | Value |
|---|---|
| `TargetMin` | 24 |
| `ControlHeight` | 36 |
| `RowHeight` | 40 |
| `GroupHeaderHeight` | 24 |
| `BadgeHeight` | 20 |
| `IconSize` | 16 |
| `TileSize` / `TileLargeSize` | 24 / 40 |
| `StrokeThin` / `StrokeFocus` | 1 / 2 |

Color. Each brush has a light value and a dark value in `Themes/DesignTokens.axaml`. The view uses the brushes only by key. The accent of the theme controls is fixed (`App.axaml`), so that the switches, the primary button and the selection have one accent with a known contrast.

## 5. Components

| Component | Rule |
|---|---|
| Button | 36 high. One accent button for each view. A button with only an icon has an accessible name and a tooltip. |
| Chip (quick filter) | Pill, outline with a contrast of 3:1 or more, dot and text and count. The active chip has an accent outline and a fill. The chips wrap. |
| Badge | Pill, 20 high, text 12. The text gives the state. |
| Switch | The label is a text to the left. The switch has the label as its accessible name. |
| Row | Check box, letter tile, name with kind line, columns. Hover: fill. Selected: fill and accent outline on all four sides. Keyboard focus: outline of 2 on all four sides. |
| Size map bar | One rounded outline with a fill. All bars have the same color. Name, size and share are text. |
| Dialog (flow) | One primary button, the first of the buttons. The button that changes nothing is always there. |
| Search box | Glyph on the left, placeholder text, in the title bar. |

## 6. Accessibility

- Contrast: text 4.5:1 or more, parts of controls and state marks 3:1 or more, in light and in dark, on the Mica base color and on the solid colors. `DesignTokenTests` calculates the ratios from the token file.
- Target: each pointer target is 24 x 24 or more. `Every_pointer_target_is_24_by_24_or_more` measures the window.
- Keyboard: each function works with the keyboard. Each focused control shows a focus outline.
- Names: each control has an accessible name. A row has an accessible name of its own.
- State: never by color only.
- High contrast: the window takes the Mica material away and gets the class `contrast`. Controls then have a text-colored outline. The colors come from the theme, not from the Windows system colors (open item).
- Resize: the window works at 1040 x 560 and at 150% scale. A text that does not fit ends with an ellipsis, and the details pane shows the full value.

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

The run writes the main view, the details, the narrow view, the size map, the confirmation, the progress, the results and the leftovers in light and in dark, and a wide view, a contrast view and two views at 150%. Screenshots are not committed.

The real window with Mica: `BCU.Avalonia.exe --demo`. Do not start an uninstall for a design check: the offscreen run shows the flow.

Checklist for a change:

1. No fixed value in `Views/MainWindow.axaml` (the tests fail).
2. Each new brush has a light value and a dark value and a contrast test.
3. Each view is checked at 1040 x 560, 1440 x 900 and a wide size, in light and in dark.
4. The owner rules in section 2 hold in each screenshot.
