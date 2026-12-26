# ToggleSwitch (Fluent 2: Switch)

Sources: [Fluent 2: Switch](https://fluent2.microsoft.design/components/web/react/core/switch/usage), [Windows: Toggle switches](https://learn.microsoft.com/windows/apps/develop/ui/controls/toggles).

## When to use

Use a switch for a setting that has two states and that changes immediately. Use a check box when the change needs a second step, for example a button "Apply".
The label is a noun or a short noun phrase that names the setting. The label is a separate `TextBlock` on the left of the switch. The switch is on the right edge of its row.

## Anatomy

Track: a pill of 40 x 20. Knob: a circle in the track. The knob moves 20 from the left side (off) to the right side (on).
Off: the track has an outline of 1 and a weak fill. The knob has the color of secondary text.
On: the track has the accent fill and no outline. The knob is white.
Template parts: `OuterBorder` (track, off), `SwitchKnobBounds` (track, on), `SwitchKnobOff` and `SwitchKnobOn` (knob), `PART_MovingKnobs`, `SwitchAreaGrid` (hit area and focus target).

## Sizes

| Property | Value |
|---|---|
| Track | 40 x 20, radius 10 |
| Outline of the track (off) | 1 |
| Knob | 12 at rest, 14 on pointer over, 17 x 14 when pressed |
| Height of the control | 32 (`ControlHeight`): the hit area |
| Space between label and switch | 12 or more (`SpaceMD`) |
| Space after the track | 0. The template has a column of 12 after the track; the style removes it with a margin of -12. |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| State | Track fill | Track outline | Knob |
|---|---|---|---|
| off, rest | `ControlAltFillColorSecondary` | `ControlStrongStrokeColorDefault` | `ControlGlyphFillColorDefault`, 12 |
| off, pointer over | `ControlAltFillColorTertiary` | `ControlStrongStrokeColorDefault` | `ControlGlyphFillColorActive`, 14 |
| off, pressed | `ControlAltFillColorQuarternary` | `ControlStrongStrokeColorDefault` | `ControlGlyphFillColorActive`, 17 x 14 |
| off, disabled | `ControlAltFillColorDisabled` | `ControlStrongStrokeColorDisabled` | `TextFillColorDisabled`, 12 |
| on, rest | `AccentFillColorDefault` | `AccentFillColorDefault` | `TextOnAccentFillColorPrimary`, 12 |
| on, pointer over | `AccentFillColorSecondary` | `AccentFillColorSecondary` | `TextOnAccentFillColorPrimary`, 14 |
| on, pressed | `AccentFillColorTertiary` | `AccentFillColorTertiary` | `TextOnAccentFillColorPrimary`, 17 x 14 |
| on, disabled | `AccentFillColorDisabled` | `AccentFillColorDisabled` | `TextOnAccentFillColorDisabled`, 12 |

## Focus

The two focus lines around the track, both outside it: the outer line of 2 px with radius 13 and the inner line of 1 px with radius 11 (the track radius 10 plus 3 and plus 1). The style sets its own `FocusAdorner`.

## Motion

Knob position: 167 ms, curve 0,0,0,1. Knob size: 167 ms. Track fill: 83 ms.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus. |
| Space, Enter | Changes the state. |

## UI Automation

Control type Button. Pattern: Toggle (on, off). The switch has no content, so it has no name of its own.
Set `AutomationProperties.Name` to the text of the label, or set `AutomationProperties.LabeledBy` to the label `TextBlock`.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.ToggleSwitch` |
| ControlTheme | `{x:Type ToggleSwitch}` in `Controls/ToggleSwitch.xaml` |
| Template parts | `SwitchAreaGrid`, `OuterBorder`, `SwitchKnobBounds`, `PART_SwitchKnob`, `PART_MovingKnobs`, `SwitchKnobOn`, `SwitchKnobOff`, `PART_ContentPresenter`, `PART_OnContentPresenter`, `PART_OffContentPresenter` |
| Pseudo-classes | `:checked`, `:unchecked`, `:pointerover`, `:pressed`, `:disabled`, `:dragging` |
| Properties | `IsChecked`, `OnContent`, `OffContent`, `KnobTransitions` |
| Keys of the Fluent theme that the styles replace | `ToggleSwitchFillOff*`, `ToggleSwitchStrokeOff*`, `ToggleSwitchFillOn*`, `ToggleSwitchKnobFillOff*`, `ToggleSwitchKnobFillOn*` |

## Difference from the Avalonia default

Avalonia default (measured, light): off outline `#99000000` at rest, `#CC000000` on pointer over, black when pressed; knob 10 x 10, black; track fill transparent; on fill `#0078D7`. This is the heavy black switch of Windows 10.
Target: off outline `#72000000`, knob 12 x 12 `#9E000000`, on fill: the system accent.

## Use in a view

```xml
<!-- snippet -->
<Grid ColumnDefinitions="*,Auto" ColumnSpacing="12" Height="{DynamicResource ControlHeight}" Width="232">
  <TextBlock x:Name="SystemLabel" Classes="label" Text="Show system components"
             ToolTip.Tip="Show system components" />
  <ToggleSwitch Grid.Column="1" AutomationProperties.LabeledBy="{Binding #SystemLabel}" />
</Grid>
```

The label has the class `label`: one line, ellipsis, centre, and the disabled text color. To disable a setting, set `IsEnabled="False"` on the row (the `Grid`), not on the switch only: the label then shows the disabled color too.
The tooltip of the label has the same text as the label. It has a function only when the label is cut. `LabeledBy` gives the full text to a screen reader also when the label is cut.
The rest state styles use `ToggleSwitch:unchecked` and `ToggleSwitch:checked`. A selector with no state has no effect on these parts, because the template sets their values (see SKILL.md, section "How a style overrides the Fluent theme").
The label has one line. When the label is too long for the pane, it ends with an ellipsis and a tooltip gives the full text. Do not let the label go to a second line, and do not make the text smaller.
The style sets `OnContent` and `OffContent` to null. For a switch that shows "On" and "Off", add the class `stateText` and set `OnContent` and `OffContent` in the view (see open-points.md, O-03).

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/ToggleSwitch.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="ToggleSwitch">
    <Setter Property="MinHeight" Value="{DynamicResource ControlHeight}" />
    <Setter Property="MinWidth" Value="0" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
    <Setter Property="VerticalAlignment" Value="Center" />
    <!-- The label is a separate TextBlock. The switch has no "On" and "Off" text. -->
    <Setter Property="OnContent" Value="{x:Null}" />
    <Setter Property="OffContent" Value="{x:Null}" />
    <!-- The template keeps a column of 12 px after the track. The margin removes it. -->
    <Setter Property="Margin" Value="0,0,-12,0" />
    <!-- The focus outline goes around the track (40 x 20), with the radius of a pill. -->
    <Setter Property="FocusAdorner">
      <FocusAdornerTemplate>
        <Border AdornerLayer.IsClipEnabled="False" Margin="-3,0,9,0" BorderThickness="2" CornerRadius="13"
                BorderBrush="{DynamicResource FocusStrokeColorOuterBrush}">
          <Border BorderThickness="1" CornerRadius="11"
                  BorderBrush="{DynamicResource FocusStrokeColorInnerBrush}" />
        </Border>
      </FocusAdornerTemplate>
    </Setter>
  </Style>
  <!-- Off: track 40 x 20, outline 1, knob 12 -->
  <Style Selector="ToggleSwitch:unchecked /template/ Border#OuterBorder">
    <Setter Property="Background" Value="{DynamicResource ControlAltFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
    <Setter Property="BorderThickness" Value="1" />
  </Style>
  <Style Selector="ToggleSwitch:unchecked /template/ Ellipse#SwitchKnobOff">
    <Setter Property="Fill" Value="{DynamicResource ControlGlyphFillColorDefaultBrush}" />
    <Setter Property="Width" Value="12" />
    <Setter Property="Height" Value="12" />
  </Style>
  <!-- On: accent track without an outline, knob 12 -->
  <Style Selector="ToggleSwitch:checked /template/ Border#SwitchKnobBounds">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorDefaultBrush}" />
    <Setter Property="BorderThickness" Value="1" />
  </Style>
  <Style Selector="ToggleSwitch:checked /template/ Ellipse#SwitchKnobOn">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
    <Setter Property="Width" Value="12" />
    <Setter Property="Height" Value="12" />
  </Style>

  <!-- Pointer over: knob 14 -->
  <Style Selector="ToggleSwitch:pointerover /template/ Border#OuterBorder">
    <Setter Property="Background" Value="{DynamicResource ControlAltFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="ToggleSwitch:pointerover /template/ Ellipse#SwitchKnobOff">
    <Setter Property="Fill" Value="{DynamicResource ControlGlyphFillColorActiveBrush}" />
    <Setter Property="Width" Value="14" />
    <Setter Property="Height" Value="14" />
  </Style>
  <Style Selector="ToggleSwitch:pointerover /template/ Border#SwitchKnobBounds">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="ToggleSwitch:pointerover /template/ Ellipse#SwitchKnobOn">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
    <Setter Property="Width" Value="14" />
    <Setter Property="Height" Value="14" />
  </Style>

  <!-- Pressed: knob 17 x 14 -->
  <Style Selector="ToggleSwitch:pressed /template/ Border#OuterBorder">
    <Setter Property="Background" Value="{DynamicResource ControlAltFillColorQuarternaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDefaultBrush}" />
  </Style>
  <Style Selector="ToggleSwitch:pressed /template/ Ellipse#SwitchKnobOff">
    <Setter Property="Fill" Value="{DynamicResource ControlGlyphFillColorActiveBrush}" />
    <Setter Property="Width" Value="17" />
    <Setter Property="Height" Value="14" />
  </Style>
  <Style Selector="ToggleSwitch:pressed /template/ Border#SwitchKnobBounds">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
  </Style>
  <Style Selector="ToggleSwitch:pressed /template/ Ellipse#SwitchKnobOn">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorPrimaryBrush}" />
    <Setter Property="Width" Value="17" />
    <Setter Property="Height" Value="14" />
  </Style>

  <!-- Disabled -->
  <Style Selector="ToggleSwitch:disabled">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <Style Selector="ToggleSwitch:disabled /template/ Border#OuterBorder">
    <Setter Property="Background" Value="{DynamicResource ControlAltFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource ControlStrongStrokeColorDisabledBrush}" />
  </Style>
  <Style Selector="ToggleSwitch:disabled /template/ Ellipse#SwitchKnobOff">
    <Setter Property="Fill" Value="{DynamicResource TextFillColorDisabledBrush}" />
    <Setter Property="Width" Value="12" />
    <Setter Property="Height" Value="12" />
  </Style>
  <Style Selector="ToggleSwitch:disabled /template/ Border#SwitchKnobBounds">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDisabledBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource AccentFillColorDisabledBrush}" />
  </Style>
  <Style Selector="ToggleSwitch:disabled /template/ Ellipse#SwitchKnobOn">
    <Setter Property="Fill" Value="{DynamicResource TextOnAccentFillColorDisabledBrush}" />
    <Setter Property="Width" Value="12" />
    <Setter Property="Height" Value="12" />
  </Style>

  <!-- A switch that shows "On" and "Off": set OnContent and OffContent in the view. -->
  <Style Selector="ToggleSwitch.stateText">
    <Setter Property="Margin" Value="0" />
  </Style>
</Styles>
```
