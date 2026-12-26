# Slider

Sources: [Fluent 2: Slider](https://fluent2.microsoft.design/components/web/react/core/slider/usage), [Windows: Sliders](https://learn.microsoft.com/windows/apps/develop/ui/controls/slider).

## When to use

Use a slider for a value in a range when the exact number is less important than the position. Show the value as text near the slider when the number is important.

## Anatomy

Track: a line of 4 with round ends. The part before the thumb has the accent fill. Thumb: a solid circle of 20 with an outline and an accent dot of 12. Template parts: `PART_Track`, `PART_DecreaseButton`, `PART_IncreaseButton`, `thumb` (horizontal) or `SliderThumb` (vertical), `TrackBackground`, `SliderContainer`.

## Sizes

| Property | Value |
|---|---|
| Track | 4 (`SliderTrackThemeHeight`) |
| Thumb | 20, outline 1 |
| Dot | 12 at rest, 14 on pointer over, 10 when pressed |
| Height of the control | 32 (the value of the Fluent theme, `SliderHorizontalHeight`) |
| Minimum width | 120 |

## Tokens per state

Each token is a brush with the key `<token>Brush`. The values per theme (light, dark, high contrast) are in [token-map.md](../token-map.md).

| State | Track before the thumb | Track after the thumb | Dot |
|---|---|---|---|
| rest | `AccentFillColorDefault` | `ControlStrongFillColorDefault` | `AccentFillColorDefault`, 12 |
| pointer over | `AccentFillColorSecondary` | `ControlStrongFillColorDefault` | `AccentFillColorSecondary`, 14 |
| pressed | `AccentFillColorTertiary` | `ControlStrongFillColorDefault` | `AccentFillColorTertiary`, 10 |
| disabled | `AccentFillColorDisabled` | `ControlStrongFillColorDisabled` | `AccentFillColorDisabled`, 12 |

## Focus

The default focus outline around the control.

## Motion

None in this version of the skill.

## Keyboard

| Key | Action |
|---|---|
| Tab, Shift+Tab | Moves the focus. |
| Left, Down | Decreases the value by `SmallChange`. |
| Right, Up | Increases the value by `SmallChange`. |
| Page Up, Page Down | Changes the value by `LargeChange`. |
| Home, End | Sets the minimum or the maximum. |

## UI Automation

Control type Slider. Pattern: RangeValue. Set `AutomationProperties.Name` or `LabeledBy`.

## Avalonia mapping

| Item | Value |
|---|---|
| Type | `Avalonia.Controls.Slider` |
| ControlTheme | `{x:Type Slider}` in `Controls/Slider.xaml`; the thumb has the theme `FluentSliderThumbTheme` |
| Template parts | see Anatomy |
| Pseudo-classes | `:horizontal`, `:vertical`, `:pointerover`, `:pressed`, `:disabled`, `:error` |
| Keys of the Fluent theme that the styles replace | `SliderTrackFill*`, `SliderTrackValueFill*`, `SliderThumbBackground*`. Metrics.axaml sets `SliderTrackThemeHeight` to 4. |

## Difference from the Avalonia default

Avalonia default: track 2, thumb a flat accent circle of 20, track `#66000000`.

## Use in a view

```xml
<!-- snippet -->
<StackPanel Width="200">
  <TextBlock x:Name="SizeLabel" Text="Minimum size" />
  <Slider Minimum="0" Maximum="100" Value="40" AutomationProperties.LabeledBy="{Binding #SizeLabel}" />
</StackPanel>
```

This is the one control for which the skill replaces a template: the thumb gets the ControlTheme `Fluent2SliderThumb`. The thumb of the Fluent theme (`FluentSliderThumbTheme`) has one layer, a `Border` with no name, and the target has two.
`InnerThumb` is not a part of the Avalonia template. It is the name that this skill gives to the accent dot in its own thumb template. The selectors `Thumb /template/ Ellipse#InnerThumb` work only with `Fluent2SliderThumb`.

## Style file

```xml
<!-- file: Themes/Fluent2/Controls/Slider.axaml -->
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Styles.Resources>
    <!-- The thumb: a solid circle of 20 with an accent dot of 12. The Fluent theme has a flat accent circle. -->
    <ControlTheme x:Key="Fluent2SliderThumb" TargetType="Thumb">
      <Setter Property="Template">
        <ControlTemplate>
          <Border Background="{DynamicResource ControlSolidFillColorDefaultBrush}"
                  BorderBrush="{DynamicResource ControlStrongStrokeColorDefaultBrush}"
                  BorderThickness="1"
                  CornerRadius="10">
            <Ellipse Name="InnerThumb" Width="12" Height="12"
                     HorizontalAlignment="Center" VerticalAlignment="Center"
                     Fill="{TemplateBinding Background}" />
          </Border>
        </ControlTemplate>
      </Setter>
    </ControlTheme>
  </Styles.Resources>

  <Style Selector="Slider">
    <Setter Property="Background" Value="{DynamicResource ControlStrongFillColorDefaultBrush}" />
    <Setter Property="Foreground" Value="{DynamicResource AccentFillColorDefaultBrush}" />
  </Style>
  <Style Selector="Slider:horizontal /template/ Thumb, Slider:vertical /template/ Thumb">
    <Setter Property="Theme" Value="{StaticResource Fluent2SliderThumb}" />
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDefaultBrush}" />
  </Style>

  <Style Selector="Slider:pointerover /template/ RepeatButton#PART_DecreaseButton">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="Slider:pointerover /template/ RepeatButton#PART_IncreaseButton">
    <Setter Property="Background" Value="{DynamicResource ControlStrongFillColorDefaultBrush}" />
  </Style>
  <Style Selector="Slider:pointerover /template/ Thumb">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorSecondaryBrush}" />
  </Style>
  <Style Selector="Slider:pointerover /template/ Thumb /template/ Ellipse#InnerThumb">
    <Setter Property="Width" Value="14" />
    <Setter Property="Height" Value="14" />
  </Style>

  <Style Selector="Slider:pressed /template/ RepeatButton#PART_DecreaseButton">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
  </Style>
  <Style Selector="Slider:pressed /template/ RepeatButton#PART_IncreaseButton">
    <Setter Property="Background" Value="{DynamicResource ControlStrongFillColorDefaultBrush}" />
  </Style>
  <Style Selector="Slider:pressed /template/ Thumb">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorTertiaryBrush}" />
  </Style>
  <Style Selector="Slider:pressed /template/ Thumb /template/ Ellipse#InnerThumb">
    <Setter Property="Width" Value="10" />
    <Setter Property="Height" Value="10" />
  </Style>

  <Style Selector="Slider:disabled /template/ RepeatButton#PART_DecreaseButton">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDisabledBrush}" />
  </Style>
  <Style Selector="Slider:disabled /template/ RepeatButton#PART_IncreaseButton">
    <Setter Property="Background" Value="{DynamicResource ControlStrongFillColorDisabledBrush}" />
  </Style>
  <Style Selector="Slider:disabled /template/ Thumb">
    <Setter Property="Background" Value="{DynamicResource AccentFillColorDisabledBrush}" />
  </Style>
</Styles>
```
