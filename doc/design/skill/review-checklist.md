# Review checklist and screenshot protocol

The reviewer runs this checklist for each view and for each control type in the view. The author runs it before the view is reported as complete.
Sequence: code first, then measured values, then images. Look at an image only for a question that the code and the measured values cannot answer.

Write the result as a table: check id, pass or fail, the file and line or the measured value, and the correction.

## A. Code checks (per view)

Run these as text searches on the `.axaml` files of the view. Each hit is a finding unless the line has a comment that gives the reason.

| Id | Check | Search |
|---|---|---|
| A1 | No hex color in a view | `#[0-9A-Fa-f]{6,8}` |
| A2 | No brush, radius, control height or font size as a local value on a control | `(Background\|BorderBrush\|Foreground\|CornerRadius\|FontSize)="` on `Button`, `ToggleSwitch`, `ComboBox`, `TextBox`, `CheckBox`, `RadioButton`, `ListBoxItem`, `MenuItem` |
| A3 | `DynamicResource` for each brush, not `StaticResource` | `StaticResource [A-Za-z]*Brush` |
| A4 | No transition and no animation in a view or a control file | `Transition`, `Animation` outside `Motion.axaml` |
| A5 | No line on one side | `BorderThickness="` with values that are not equal on four sides (allowed: the content of an open expander, a text input with the focus) |
| A6 | Selected item uses the stock selection indicator | The selected list row, navigation item or combo box item has the fill and the accent pill on its left edge. A decorative left-edge color strip is not the baseline. The earlier "no left-edge strips" item is Q-1 in the post-baseline feedback queue, not a baseline rule. |
| A7 | The label of a control has the class `label` and no `TextWrapping="Wrap"` | `TextWrapping` near `ToggleSwitch`, `ComboBox`, `CheckBox` rows |
| A8 | Each label that can be cut has an ellipsis and a tooltip | `TextTrimming="CharacterEllipsis"` with `ToolTip.Tip` |
| A9 | Each control with no text content has an automation name | `ToggleSwitch`, `ComboBox`, `TextBox`, `Slider`, `ProgressBar`, `Button` with an icon: `AutomationProperties.Name` or `LabeledBy` |
| A10 | One accent button at most per window and per dialog | Count `Classes="accent"` |
| A11 | Toolbar buttons are `subtle` and are in a `Border.bar`. One `accent` button for the primary action is permitted (A10). | Each `Button` in a bar has `Classes="subtle"` or `accent`; none has a `BorderBrush` or a `BorderThickness` |
| A12 | No count in a group header | The header template has one text: the letter |
| A13 | Each state has a text | Each `badge` has a `TextBlock`; no element whose only state signal is a brush |
| A14 | Distances are on the 4 grid | Numbers other than 4, 8, 12, 16 and 24 (and 0) in `Margin`, `Padding`, `Spacing`. `Spacing` uses the `Space` keys. |
| A15 | The theme is complete | `App.axaml` has `Palette.axaml`, `Metrics.axaml`, `FluentTheme`, `Fluent2.axaml` in this order; the application calls `Fluent2HighContrast.Follow` and `Fluent2Motion.Apply` |
| A16 | Each palette key is in the high contrast map | Compare the keys of `Palette.axaml` with the map of `Fluent2HighContrast.cs` |

## B. Per-control checks

For each control type in the view, open its card and check these points. "Measured" means a value read from the running control with the state sheet (section D).

| Id | Check | Pass when |
|---|---|---|
| B1 | Size | Measured height, padding, radius and outline are the values of the card |
| B2 | Rest state | Measured fill, outline and text brush are the tokens of the card, in light and in dark |
| B3 | Pointer over | The same, for `:pointerover` |
| B4 | Pressed | The same, for `:pressed`; the control does not change size |
| B5 | Disabled | The same; the outline of the control is still there; the text is `TextFillColorDisabled`; no opacity on the control |
| B6 | Checked, selected, open, error | Each state that the card lists has the tokens of the card |
| B7 | Keyboard focus | A focus outline shows after Tab; it is outside the control and has round corners; it does not show after a click |
| B8 | Keys | Each key of the card does what the card says |
| B9 | Automation | Control type and pattern of the card; the name is correct and is not empty (check with Accessibility Insights or `inspect.exe`, or read the automation peer in a headless test) |
| B10 | High contrast | Text and fill are a pair (`WindowText` on `Window`, `ButtonText` on `ButtonFace`, `HighlightText` on `Highlight`, `GrayText` for disabled); each surface and control has a visible outline |
| B11 | 125%, 150% and 200% | No cut text, no blurred outline, the same layout as at 100% |
| B12 | Contrast | Text 4.5:1 or more; the outline of an input, a switch, a check box and a selected item 3:1 or more |
| B13 | Target | 24 x 24 or more |
| B14 | Baseline | Stock Fluent 2 / Windows 11 values (SKILL.md, section 4); no state by color alone |

## C. Per-view checks

| Id | Check | Pass when |
|---|---|---|
| C1 | Regions | Title bar, command bar, panes and status bar have the sizes of SKILL.md, section 6 |
| C2 | Minimum window | At 1040 x 560 no control is cut and there is no horizontal scroll bar |
| C3 | Alignment | All switches of a pane are in one column; all rows of a pane have one height; text baselines in a row agree |
| C4 | Labels | No label of a control has two lines |
| C5 | Tab order | Tab goes through the regions in visual order; a list and a radio group are one stop |
| C6 | First focus | On the main list or the search box |
| C7 | Dialog | Focus stays in the dialog; Esc cancels; Enter starts the default button; focus goes back to the opener |
| C8 | Mica | With Mica the panes are layers; without Mica the window has the solid background |
| C9 | Theme change | The view follows a change of light, dark and contrast while it is open; no brush stays from the old theme |
| C10 | Empty, loading and error states | Each list has all three; each has a text |

## D. State sheet: measured values

A state sheet renders one control in each state and writes the brushes and bounds of its template parts to a table. It runs headless, so the pointer, the focus and the theme are the same in each run.

Packages for the test project: `Avalonia.Headless`, `Avalonia.Skia`, `Avalonia.Themes.Fluent` (the versions of the application).
Start the headless platform with real drawing: `UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })`.

```csharp
// snippet: state sheet core (C#)
static (Bitmap? image, string values) RenderState(Func<Control> create, string state, ThemeVariant theme, string[] parts, double scale = 1)
{
    var control = create();
    var host = new Border { Padding = new Thickness(16), Child = control };
    Control content = scale == 1 ? host : new LayoutTransformControl { LayoutTransform = new ScaleTransform(scale, scale), Child = host };
    var window = new Window
    {
        Width = 240 * scale, Height = 80 * scale, Content = content,
        SystemDecorations = SystemDecorations.None, RequestedThemeVariant = theme,
    };
    window.Show();
    Dispatcher.UIThread.RunJobs();

    // A state is a pseudo-class. Set it directly: no pointer and no timing.
    var pseudo = (IPseudoClasses)control.Classes;
    switch (state)
    {
        case "pointerover": pseudo.Set(":pointerover", true); break;
        case "pressed": pseudo.Set(":pointerover", true); pseudo.Set(":pressed", true); break;
        case "focus": control.Focus(NavigationMethod.Tab); break;   // Tab gives :focus-visible
        case "disabled": control.IsEnabled = false; break;
        case "selected": pseudo.Set(":selected", true); break;
    }
    Dispatcher.UIThread.RunJobs();
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    Dispatcher.UIThread.RunJobs();

    var values = new StringBuilder();
    foreach (var name in parts)
    {
        var part = control.GetVisualDescendants().OfType<Control>().FirstOrDefault(x => x.Name == name);
        if (part is null) { values.AppendLine($"{name}\t(missing)"); continue; }
        var fill = part switch { Border b => b.Background, ContentPresenter p => p.Background, Shape s => s.Fill, TemplatedControl t => t.Background, _ => null };
        var outline = part switch { Border b => b.BorderBrush, ContentPresenter p => p.BorderBrush, Shape s => s.Stroke, _ => null };
        values.AppendLine($"{name}\t{part.Bounds.Width}x{part.Bounds.Height}\tfill={fill}\toutline={outline}");
    }
    var image = window.CaptureRenderedFrame();
    window.Close();
    return (image, values.ToString());
}
```

Rules for the state sheet:
- Do not load `Motion.axaml`. A transition makes the measured brush a value between two states.
- For a part in a popup (the list of a combo box), set `IsDropDownOpen = true`, run the jobs, and read the part from `comboBox.GetTemplateChildren()`. For an item, use `ContainerFromIndex`.
- For high contrast, call `Fluent2HighContrast.Activate(app, palette)` with a fixed test palette. Use one dark and one light test palette, and run both in one test (dark, then light) to prove that the change reaches the controls while the window is open. Do not read the palette of the test machine.
- Compare the measured values with the card. A value that is not in the card is a finding.

Reference values of this skill for the light theme with the default Windows accent (measured with the files of this skill):

| Control and state | Part | Size | Fill | Outline |
|---|---|---|---|---|
| Button, rest | `PART_ContentPresenter` | height 32, radius 4 | `#B3FFFFFF` | gradient `#29000000` to `#0F000000` |
| Button, disabled | `PART_ContentPresenter` | | `#4DF9F9F9` | `#0F000000`; text `#5C000000` |
| Button subtle, rest | `PART_ContentPresenter` | height 32 | transparent | transparent |
| ToggleSwitch off, rest | `OuterBorder` | 40 x 20, radius 10 | `#06000000` | `#72000000`, 1 |
| ToggleSwitch off, rest | `SwitchKnobOff` | 12 x 12 | `#9E000000` | |
| ToggleSwitch off, pointer over | `SwitchKnobOff` | 14 x 14 | `#9E000000` | |
| ToggleSwitch off, pressed | `SwitchKnobOff` | 17 x 14 | `#9E000000` | |
| ToggleSwitch off, disabled | `OuterBorder` | 40 x 20 | transparent | `#37000000` |
| ToggleSwitch on, rest | `SwitchKnobBounds` | 40 x 20 | system accent | system accent |
| ToggleSwitch on, rest | `SwitchKnobOn` | 12 x 12 | white | |
| ComboBox, rest | `Background` | height 32, radius 4 | `#B3FFFFFF` | gradient `#29000000` to `#0F000000` |
| ComboBox, disabled | `Background` | | `#4DF9F9F9` | `#0F000000` |
| ComboBox, keyboard focus | `HighlightBackground` | the size of the control | transparent | `#E4000000`, 2 |
| ComboBox, open | `PopupBorder` | radius 8 | `#F9F9F9` | `#0F000000`, 1 |
| ComboBoxItem, selected | `PART_ContentPresenter` | height 32, radius 4 | `#09000000` | system accent, 1 |
| CheckBox, rest | `NormalRectangle` | 20 x 20, radius 4 | `#06000000` | `#72000000` |
| TextBox, rest | `PART_BorderElement` | height 32, radius 4 | `#B3FFFFFF` | gradient `#72000000` to `#0F000000` |
| TextBox, focus | `PART_BorderElement` | outline 1,1,1,2 | white | bottom system accent |
| ListBoxItem, selected | `PART_ContentPresenter` | height 40, radius 4 | `#09000000` | system accent, 1 |

## E. Screenshot protocol

Take images only after sections A to D pass. Each run of the protocol uses the same values, so that two runs can be compared.

| Subject | Fixed value |
|---|---|
| Window sizes | 1440 x 900 (default) and 1040 x 560 (minimum) |
| Scale | 100%, 125%, 150% and 200% (`LayoutTransformControl` with the scale around the root, window scaled by the same factor), and high contrast |
| Real display scale | The scale above is a layout transform in a headless window. The scale of Windows (per-monitor DPI, font rendering, the frame of the window) is checked in the real window by `tools/ci/real-window-check.ps1` on a hosted runner at 100%, 125%, 150% and 200% (the largest screen that offers 200% is 1600 x 1200, so the minimum size does not fit at 200%). See section 9 of `source/BCU.Avalonia/DESIGN.md`. |
| Themes | Light, dark, high contrast dark (test palette "Aquatic"), high contrast light (test palette "Desert") |
| Data | The demo data set of the application, the same rows in the same order. No data from the test machine. |
| Material | Solid background. Mica needs the desktop and is not in a headless capture. |
| Motion | Off |
| Font | Segoe UI Variable present. If the machine does not have it, write that in the report. |
| States of the view | Rest; one row with the pointer over it; one row selected; keyboard focus on the first control of each region; each dialog open; each menu and each combo box list open; empty list; operation in progress; error |
| State sheet | Each control type of the view, in each state of its card, in each theme |
| File names | `<view>-<theme>-<scale>-<size>-<state>.png` |
| Storage | A scratch folder outside the repository. Do not commit an image unless the task says so. |

Test palettes (a fixed set, so that a capture does not depend on the machine):

| Name | Window | WindowText | ButtonFace | ButtonText | Highlight | HighlightText | Hotlight | GrayText |
|---|---|---|---|---|---|---|---|---|
| Aquatic (dark) | `#202020` | `#FFFFFF` | `#202020` | `#FFFFFF` | `#8EE3F0` | `#263B50` | `#75E9FC` | `#A6A6A6` |
| Desert (light) | `#FFFAEF` | `#3D3D3D` | `#FFFAEF` | `#202020` | `#903909` | `#FFF5E3` | `#1C5E75` | `#676767` |

What to look for in an image, in this sequence:
1. Outlines: each control and each surface has a closed outline or fill; no line on one side; no heavy dark outline.
2. Rows: round rectangles with no space between them; the selected row has the accent selection indicator on the left edge.
3. Switches: grey outline and grey knob when off, accent fill and white knob when on, all in one column.
4. Text: no label on two lines; no cut text; no text below 12.
5. Disabled controls: light fill, outline still there, grey text.
6. Focus: a round outline outside the control.
7. High contrast: no grey fill from the light or dark theme; each surface has an outline.
8. 125%, 150% and 200%: the same layout; sharp outlines.

Then compare each image with the image of the same name from the run before the change. Report each difference that the task did not ask for.

In the BCU.Avalonia project the captures run with `BCU_DESIGN_SHOTS` set to the output folder and `dotnet test source\BCU.Avalonia.Tests\BCU.Avalonia.Tests.csproj -p:Platform=x64 --filter Name=Capture_design_screens` (see `source\BCU.Avalonia\DESIGN.md`).
