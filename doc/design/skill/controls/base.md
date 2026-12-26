# Base: window, focus outline and text

Sources: [Fluent 2: Typography](https://fluent2.microsoft.design/typography), [Fluent 2: Accessibility](https://fluent2.microsoft.design/accessibility), [Windows: Typography](https://learn.microsoft.com/windows/apps/design/signature-experiences/typography), [Windows: Keyboard interactions (focus visuals)](https://learn.microsoft.com/windows/apps/develop/input/keyboard-interactions).

## When to use

This file gives the window its background, text color and font, defines the focus outline of each control, and defines the text classes.
Each view gets these styles from the application. A view does not set a font family or a text color on its root.

## Anatomy

Focus outline: two nested borders in the adorner layer. Both lines are outside the bounds of the control. The outer border is 2 px in `FocusStrokeColorOuter`: it starts 3 px outside the edge of the control and ends 1 px outside it. The inner border is 1 px in `FocusStrokeColorInner`: it fills the last pixel between the outer line and the edge of the control. The inner line makes the outline visible on a dark and on a light neighbor.

## Sizes

| Property | Value |
|---|---|
| Focus outline | 2 outer + 1 inner |
| Position | `SystemControlFocusVisualMargin` = -3. Outer line: 3 px to 1 px outside the control. Inner line: 1 px to 0 px outside the control. Nothing is drawn inside the control. |
| Radius of the focus outline | 7 outer, 5 inner: the radius of the control (4) plus 3 and plus 1 |
| Other radii | Chip (radius 16): 19 and 17. Switch track (radius 10): 13 and 11. Each has its own `FocusAdorner`. |
| Text classes | see SKILL.md, section 5, "Type" |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| Element | Token |
|---|---|
| Window background | SolidBackgroundFillColorBase; transparent with class `mica` |
| Window text | `TextFillColorPrimary` |
| Focus outline, outer | `FocusStrokeColorOuter` |
| Focus outline, inner | `FocusStrokeColorInner` |
| `TextBlock.secondary` | `TextFillColorSecondary` |

## Focus

This card defines it.

## Motion

None. The focus outline shows and hides with no motion.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus and shows the outline. |
| A click | Moves the focus and does not show the outline. |

## UI Automation

`TextBlock`: control type Text. A text that names a control is connected to it with `AutomationProperties.LabeledBy` on the control. An icon that decorates a text: `AutomationProperties.AccessibilityView="Raw"`.

## Avalonia mapping

| Item | Value |
|---|---|
| Focus outline | `AdornerLayer.DefaultFocusAdorner` (a `FocusAdornerTemplate`). A control can set its own with the property `FocusAdorner`. |
| Pseudo-class | `:focus-visible` is set for keyboard focus, `:focus` for each focus |
| Keys of the Fluent theme | `Controls/AdornerLayer.xaml` defines `SystemControlFocusVisualMargin` (0), `SystemControlFocusVisualPrimaryThickness` (2) and `SystemControlFocusVisualSecondaryThickness` (1), and its template reads the brushes `SystemControlFocusVisualPrimaryBrush` and `SystemControlFocusVisualSecondaryBrush`. The skill sets the three sizes in `Metrics.axaml` and replaces the template, so the two brush keys are not used. |
| Window | `{x:Type Window}` in `Controls/Window.xaml`: background `SystemRegionBrush`, foreground `SystemControlForegroundBaseHighBrush`, font `ContentControlThemeFontFamily` at `ControlContentThemeFontSize` |

## Difference from the Avalonia default

Avalonia default: focus outline is a square rectangle on the edge of the control (margin 0); window background white (light) and black (dark); no text classes.

## Use in a view

```xml
<!-- snippet -->
<StackPanel Spacing="4">
  <TextBlock Classes="subtitle" Text="Uninstall 3 applications?" />
  <TextBlock Text="The applications are removed from this computer." />
  <TextBlock Classes="caption secondary" Text="Version 24.08, 1.5 MB" />
  <StackPanel Orientation="Horizontal" Spacing="8">
    <TextBlock Classes="icon" Text="&#xE946;" AutomationProperties.AccessibilityView="Raw" />
    <TextBlock Classes="bodyStrong" Text="Details" />
  </StackPanel>
</StackPanel>
```

A control with a radius other than 4 needs its own focus adorner. Its radii are the radius of the control plus 3 (outer) and plus 1 (inner) (see the chip in [toggle-button](toggle-button.md) and the switch in [toggle-switch](toggle-switch.md)).

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/Base.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- Window surface and text. The solid background is the fallback for Mica. -->
  <Style Selector="Window">
    <Setter Property="Background" Value="{DynamicResource SolidBackgroundFillColorBaseBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorPrimaryBrush}" />
    <Setter Property="FontFamily" Value="{DynamicResource FontFamilyText}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
  </Style>

  <!-- Fluent2Backdrop sets this class while Windows supplies Mica. -->
  <Style Selector="Window.mica">
    <Setter Property="Background" Value="Transparent" />
  </Style>

  <!--
    Keyboard focus: two lines, both outside the control. The outer line is 2 px and is 1 px to 3 px from the edge
    of the control. The inner line is 1 px and touches the edge of the control. Radius: the radius of the control
    plus 3 (outer) and plus 1 (inner). The lines are outside the bounds of the control, so the clip of the adorner is off.
  -->
  <Style Selector="AdornerLayer">
    <Setter Property="DefaultFocusAdorner">
      <FocusAdornerTemplate>
        <Border AdornerLayer.IsClipEnabled="False" Margin="{DynamicResource SystemControlFocusVisualMargin}"
                BorderThickness="{DynamicResource SystemControlFocusVisualPrimaryThickness}"
                BorderBrush="{DynamicResource FocusStrokeColorOuterBrush}"
                CornerRadius="7">
          <Border BorderThickness="{DynamicResource SystemControlFocusVisualSecondaryThickness}"
                  BorderBrush="{DynamicResource FocusStrokeColorInnerBrush}"
                  CornerRadius="5" />
        </Border>
      </FocusAdornerTemplate>
    </Setter>
  </Style>

  <!-- Type ramp. A text takes a class; a text without a class is Body. -->
  <Style Selector="TextBlock.caption">
    <Setter Property="FontFamily" Value="{DynamicResource FontFamilySmall}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeCaption}" />
    <Setter Property="LineHeight" Value="{DynamicResource LineHeightCaption}" />
  </Style>
  <Style Selector="TextBlock.body">
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="LineHeight" Value="{DynamicResource LineHeightBody}" />
  </Style>
  <Style Selector="TextBlock.bodyStrong">
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBody}" />
    <Setter Property="LineHeight" Value="{DynamicResource LineHeightBody}" />
    <Setter Property="FontWeight" Value="SemiBold" />
  </Style>
  <Style Selector="TextBlock.bodyLarge">
    <Setter Property="FontSize" Value="{DynamicResource FontSizeBodyLarge}" />
    <Setter Property="LineHeight" Value="{DynamicResource LineHeightBodyLarge}" />
    <Setter Property="FontWeight" Value="SemiBold" />
  </Style>
  <Style Selector="TextBlock.subtitle">
    <Setter Property="FontFamily" Value="{DynamicResource FontFamilyDisplay}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeSubtitle}" />
    <Setter Property="LineHeight" Value="{DynamicResource LineHeightSubtitle}" />
    <Setter Property="FontWeight" Value="SemiBold" />
  </Style>
  <Style Selector="TextBlock.title">
    <Setter Property="FontFamily" Value="{DynamicResource FontFamilyDisplay}" />
    <Setter Property="FontSize" Value="{DynamicResource FontSizeTitle}" />
    <Setter Property="LineHeight" Value="{DynamicResource LineHeightTitle}" />
    <Setter Property="FontWeight" Value="SemiBold" />
  </Style>
  <Style Selector="TextBlock.secondary">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorSecondaryBrush}" />
  </Style>
  <!--
    Label: the text that names a control in the same row. One line; a text that is too long ends with an ellipsis.
    Set IsEnabled="False" on the row (the Grid) to disable the control and its label together.
  -->
  <Style Selector="TextBlock.label">
    <Setter Property="VerticalAlignment" Value="Center" />
    <Setter Property="TextTrimming" Value="CharacterEllipsis" />
    <Setter Property="TextWrapping" Value="NoWrap" />
  </Style>
  <Style Selector="TextBlock.label:disabled">
    <Setter Property="Foreground" Value="{DynamicResource TextFillColorDisabledBrush}" />
  </Style>
  <Style Selector="TextBlock.icon">
    <Setter Property="FontFamily" Value="{DynamicResource FontFamilyIcon}" />
    <Setter Property="FontSize" Value="{DynamicResource IconSize}" />
    <Setter Property="VerticalAlignment" Value="Center" />
  </Style>
</Styles>
```
