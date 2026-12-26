# Gap table: Avalonia FluentTheme against Fluent 2 and Windows 11

Method: each control of the Avalonia Control Catalog set was rendered with Avalonia 11.3.24 and `<FluentTheme />` in each state (rest, pointer over, pressed, keyboard focus, disabled, and checked, selected or error where the control has them), in light and dark. The brushes and bounds of the template parts were read from the running controls. The resource values come from the resolved resource table of `Avalonia.Themes.Fluent` (938 keys). The target values come from the WinUI 3 theme resources (`microsoft-ui-xaml`, `controls/dev/*/*_themeresources.xaml`) and the Fluent 2 pages.

Values are for the light theme unless the row says other. "Skill" is the value that the theme of this skill gives.

Cause of all color gaps: `FluentTheme` uses the Windows 10 resource set (`SystemBaseHighColor`, `SystemBaseMediumHighColor`, `SystemChromeLowColor`, ...). It has no Windows 11 tokens (`ControlFillColorDefault`, `ControlStrongStrokeColorDefault`, ...).

## Foundations

| Subject | Avalonia default | Fluent 2 / Windows 11 | Skill | Difference |
|---|---|---|---|---|
| Control radius | 3 (`ControlCornerRadius`) | 4 | 6 | Owner value |
| Overlay radius | 5 (`OverlayCornerRadius`) | 8 | 8 | 3 too small |
| Control height | 32 | 32 | 36 | Owner value |
| Accent | `#0078D7` | The accent color of the user. `AccentFillColorDefault` is `SystemAccentColorDark1` in light and `SystemAccentColorLight2` in dark. The value changes with the accent that the user sets. | `#0078D4` in light and dark: the fixed accent, a documented difference (SKILL.md, section 4; open-points.md, O-25) | Old default blue; and the skill does not follow the user accent |
| Font | The default font of the platform (Segoe UI on Windows), or Inter when the application calls `WithInterFont()` | Segoe UI Variable | Segoe UI Variable | Wrong typeface for Windows |
| Body text | 14 | 14 / 20 | 14 / 20 | No line height set |
| Focus outline | Black (light) or white (dark) rectangle, 2 px outer and 1 px inner, square corners, inside the edge of the control (margin 0) | 2 px + 1 px, round corners, outside the control | 2 px + 1 px, both outside the control (margin -3), radius 9 / 7 | Square, and it covers the outline of the control |
| High contrast | No variant. The application stays light or dark. | Eight system colors | A third variant from the system colors | Not supported |
| Motion setting of Windows | Not read | Animations stop when the user turns them off | `Motion.axaml` is not loaded | Not supported |
| Window background | `SystemRegionColor`: white (light), black (dark) | Mica, or `#F3F3F3` (light), `#202020` (dark) | Mica with that fallback | Pure white and pure black |
| Disabled content | Fill `#33000000`, text `#66000000`, no outline | Fill `ControlFillColorDisabled` `#4DF9F9F9`, text `#5C000000`, the outline stays | The Windows 11 values | Disabled controls look like grey blocks |

## Controls

| Control | Avalonia default | Fluent 2 / Windows 11 | Skill | Difference |
|---|---|---|---|---|
| Button, rest | Fill `#33000000`, no outline, radius 3, padding 8,5,8,6 | Fill `#B3FFFFFF`, outline 1 with stronger bottom edge, radius 4, padding 11,5,11,6 | Fill `#B3FFFFFF`, gradient outline, radius 6, padding 12,0, height 36 | Grey block with no outline |
| Button, pointer over | Fill black at 10%, no outline | Fill `#80F9F9F9`, outline stays | Windows 11 values | Grey block |
| Button, pressed | Fill `#66000000`, scale 0.98 | Fill `#4DF9F9F9`, text secondary, no scale | Windows 11 values, no scale | Dark fill and a size change |
| Button, accent | Fill `#0078D7`, pointer over `#269FFF`, pressed `#00589E` | Accent at 100%, 90%, 80%; text white | Windows 11 values | Different state colors |
| Toolbar button | No variant; the grey button | Subtle: no fill and no outline at rest, `#09000000` on pointer over | `Button.subtle` | Missing variant |
| ToggleButton, checked | Flat accent fill, no outline | Accent fill with outline | Windows 11 values | Small |
| ToggleSwitch, off | Outline `#99000000` (pointer over `#CC000000`, pressed black), no fill, knob 10 black | Outline `#72000000`, fill `#06000000`, knob 12 `#9E000000` (14 on pointer over, 17 x 14 pressed) | Windows 11 values | Heavy black outline and knob; knob has one size |
| ToggleSwitch, on | Fill `#0078D7`, knob 10 white | Accent fill, knob 12 white, 14 on pointer over | Windows 11 values | Knob size |
| ToggleSwitch, layout | "On"/"Off" text after the track, and a column of 12 after the track when the text is removed | Label, and optional state text | Label only, no space after the track | The control takes width from the label in a narrow pane |
| ToggleSwitch, focus | Rectangle around track and state text | Round outline | Pill outline around the track | Square |
| CheckBox | Box outline `#99000000`, no fill, radius 3; pressed fill `#99000000` | Outline `#72000000`, fill `#06000000`, radius 4 | Windows 11 values, radius 4 | Heavy outline |
| RadioButton | Circle outline `#99000000`; dot 8, one size | Outline `#72000000`; dot 12, 14 on pointer over, 10 pressed | Windows 11 values | Heavy outline, small dot |
| TextBox, rest | Fill `#66FFFFFF`, outline `#99000000` on all sides, radius 3 | Fill `#B3FFFFFF`, outline `#0F000000` with bottom edge `#72000000` | Windows 11 values | Heavy outline |
| TextBox, focus | Accent outline of 2 px on all four sides | Accent bottom edge of 2 px; the other sides stay | Windows 11 values | Heavy accent box |
| TextBox, placeholder | `#99000000` at opacity 0.5: below 3:1 | `TextFillColorSecondary`, 6.0:1 | Windows 11 value | Contrast failure |
| TextBox, disabled | Fill `#33000000`, text `#7A7A7A` | Fill `#4DF9F9F9`, text `#5C000000` | Windows 11 values | Grey block |
| ComboBox, rest | Fill `#66FFFFFF`, outline `#99000000`, radius 3 | The button fill and outline | Windows 11 values | Heavy outline; not the same shape as a button |
| ComboBox, disabled | Fill `#33000000`, flat grey | Fill `#4DF9F9F9`, outline stays, text `#5C000000` | Windows 11 values | Flat grey block (reported during review of the first build) |
| ComboBox, keyboard focus | The control fills with the accent at 40% | Focus outline | Outline of 2 px | Looks like a selection |
| ComboBox list | Fill `#F2F2F2`, outline black at 14%, radius 5, no padding | Acrylic, outline `#0F000000`, radius 8, padding 0,4 | Solid `#F9F9F9`, radius 8, padding 0,2 | Not a Windows 11 flyout |
| ComboBox item | Square, no margin, selected = accent fill at 40% | Radius 4, margin 5,2, selected = `#09000000` fill and accent bar | Radius 6, margin 4,2, selected = fill and accent outline | Blue block selection |
| ListBox row | Padding 12,9,12,12 (height 40 from the text), square, no space | Height 40, radius 4, hover `#09000000`, selected fill and accent bar | Height 40, radius 6, space 4, selected fill and accent outline | Blue block selection (accent at 40%, 60%, 70%), square rows |
| ContextMenu | Radius 5, fill `#F2F2F2` | Radius 8, acrylic, outline `#0F000000` | Radius 8, solid `#F9F9F9` | Radius and fill |
| MenuItem | Square, no margin, padding 11,4,11,7 (`MenuFlyoutItemThemePaddingNarrow`) | Radius 4, margin 4,2, padding 11,8,11,9 | Radius 6, margin 4,2, height 36 | Square highlight from edge to edge |
| Separator | `#66000000` | `#14000000` (`DividerStrokeColorDefault`) | Windows 11 value | Too dark |
| ToolTip | Radius 5, padding 8,5,8,7, fill `#F2F2F2`, outline black at 14%; no keyboard trigger | Radius 4, padding 9,6,9,8, max width 320 | Windows 11 values | Radius; keyboard (open point O-12) |
| ProgressBar | Height 4, radius 3, track `#33000000` | Track 1, indicator 3, radius 1.5 | Height 4, radius 2, track `#18000000` | Dark track |
| Slider | Track 2, thumb flat accent circle of 20 | Track 4, thumb 18 solid with accent dot 12 (14 on pointer over, 10 pressed) | Track 4, thumb 20 with dot | Thumb has no inner dot and no state size |
| ScrollBar | Width 16, thumb `#7A7A7A`, track `#E6E6E6` | Width 12, thumb `#72000000`, round | Width 12, Windows 11 colors | Wide |
| Expander | Header fill `#CCFFFFFF`, radius 3, chevron in a box that fills on pointer over | Card fill `#B3FFFFFF`, outline `#0F000000`, radius 4 | Card fill and outline, radius 6 | Not a card |
| TabItem | Header text 24 SemiLight, minimum height 48, accent line of 2 below the selected tab | Body text, selected indicator | No style in this skill version: use a `ListBox` (see other-controls) | Very large header text |
| NumericUpDown | Text box outline `#99000000`, spinner buttons always visible | Number box with a compact or inline spin button | Text box part takes the theme through the keys; no card | Partly covered |
| TreeViewItem | Accent fill at 40% on the selected row, square | Radius 4, fill and accent bar | No style in this skill version | Not covered |
| Dialog | No control (`ContentDialog` does not exist) | Radius 8, smoke `#4D000000`, padding 24, width 320 to 548 | `Border.smoke` + `Border.dialog` | Missing control |
| InfoBar, Badge, Tag | No control | Fluent 2 components | `Border.infoBar`, `Border.badge`, `ToggleButton.chip` | Missing controls |
| Spinner (ProgressRing) | No control in 11.3 | Ring with a stroke of 4 | Indeterminate progress bar | Missing control |
| DataGrid | Separate package `Avalonia.Controls.DataGrid` with its own theme | Table | `ListBox` rows with a header row | Not used |

## The 15 gaps with the largest visible effect

1. The switch in the off state has a black outline and a black knob (Windows 10 look).
2. A disabled combo box and a disabled text box are flat grey blocks.
3. A selected row and a selected list item are blue blocks (accent at 40%) with square corners.
4. A button is a grey block (`#33000000`) with no outline, and it becomes smaller when pressed.
5. There is no subtle button, so each toolbar button is a grey block.
6. Text inputs and combo boxes have a dark outline (`#99000000`) on all sides.
7. A text input with the focus has an accent outline of 2 px on all four sides.
8. The keyboard focus of a combo box fills the control with the accent color.
9. The focus outline is a square rectangle on the edge of the control.
10. Control radius 3 and overlay radius 5.
11. There is no high contrast variant: a contrast theme of Windows has no effect.
12. The switch has state text and a column of 12 after the track, which takes width from the label in a narrow pane.
13. Menus and combo box lists have square items with no margin and radius 5.
14. The typeface is not Segoe UI Variable.
15. The accent is `#0078D7`, and placeholder text has a contrast below 3:1.
