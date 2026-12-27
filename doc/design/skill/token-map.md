# Token map

This page maps each token of the skill to its Fluent 2 web token, its Windows 11 (WinUI 3) name, its Avalonia resource key and its value per theme.

- The token name is the WinUI 3 name. WinUI 3 is the Windows implementation of Fluent 2, and its names are the names in the Windows design kits.
- The Avalonia resource key of the brush is the token name plus `Brush`: `{DynamicResource TextFillColorPrimaryBrush}`. The key of the color is the token name: `{DynamicResource TextFillColorPrimary}`.
- The Fluent 2 web token is the nearest token of `@fluentui/tokens`. The two systems do not have the same set: the web tokens are opaque greys on a white surface, and the Windows tokens are black or white with alpha on Mica. Use the web name only to find the token from a Fluent 2 page. "Skill" in that column means: the token is not in WinUI 3; this skill adds it (see [build-recipe.md](build-recipe.md), section 4).
- A value is `#AARRGGBB`. "HC" is the system color of a Windows contrast theme.

Sources: [Fluent 2: Color](https://fluent2.microsoft.design/color), [Fluent 2: Design tokens](https://fluent2.microsoft.design/design-tokens), [Windows: Color](https://learn.microsoft.com/windows/apps/design/signature-experiences/color), [XAML theme resources](https://learn.microsoft.com/windows/apps/develop/platform/xaml/xaml-theme-resources), [Contrast themes](https://learn.microsoft.com/windows/apps/design/accessibility/high-contrast-themes).

## 1. Color

### Text

| Token (Avalonia key without `Brush`) | Fluent 2 web token | Light | Dark | HC |
|---|---|---|---|---|
| `TextFillColorPrimary` | colorNeutralForeground1 | `#E4000000` | `#FFFFFFFF` | WindowText |
| `TextFillColorSecondary` | colorNeutralForeground2 / 3 | `#9E000000` | `#C5FFFFFF` | WindowText |
| `TextFillColorTertiary` | colorNeutralForeground4 | `#72000000` | `#87FFFFFF` | WindowText |
| `TextFillColorDisabled` | colorNeutralForegroundDisabled | `#5C000000` | `#5DFFFFFF` | GrayText |
| `ControlTextFillColorPrimary` | Skill | `#E4000000` | `#FFFFFFFF` | ButtonText |
| `ControlTextFillColorActive` | Skill | `#E4000000` | `#FFFFFFFF` | HighlightText |
| `ControlTextFillColorPressed` | Skill | `#9E000000` | `#C5FFFFFF` | HighlightText |
| `ControlGlyphFillColorDefault` | Skill | `#9E000000` | `#C5FFFFFF` | ButtonText |
| `ControlGlyphFillColorActive` | Skill | `#9E000000` | `#C5FFFFFF` | HighlightText |
| `AccentTextFillColorPrimary` | colorBrandForegroundLink | `SystemAccentColorDark2` | `SystemAccentColorLight3` | Hotlight |
| `TextOnAccentFillColorPrimary` | colorNeutralForegroundOnBrand | `#FFFFFF` | `#000000` | HighlightText |
| `TextOnAccentFillColorSecondary` | colorNeutralForegroundOnBrand (pressed) | `#B3FFFFFF` | `#80000000` | HighlightText |
| `TextOnAccentFillColorDisabled` | colorNeutralForegroundDisabled | `#FFFFFF` | `#87FFFFFF` | Window |

### Control fill

| Token (Avalonia key without `Brush`) | Fluent 2 web token | Light | Dark | HC |
|---|---|---|---|---|
| `ControlFillColorDefault` | colorNeutralBackground1 | `#B3FFFFFF` | `#0FFFFFFF` | ButtonFace |
| `ControlFillColorSecondary` | colorNeutralBackground1Hover | `#80F9F9F9` | `#15FFFFFF` | Highlight |
| `ControlFillColorTertiary` | colorNeutralBackground1Pressed | `#4DF9F9F9` | `#08FFFFFF` | Highlight |
| `ControlFillColorDisabled` | colorNeutralBackgroundDisabled | `#4DF9F9F9` | `#0BFFFFFF` | ButtonFace |
| `ControlFillColorInputActive` | colorNeutralBackground1 (input, focus) | `#FFFFFF` | `#B31E1E1E` | ButtonFace |
| `ControlFillColorTransparent` | colorTransparentBackground | `#00FFFFFF` | `#00FFFFFF` | Transparent |
| `ControlAltFillColorSecondary` | colorNeutralBackground3 (nearest) | `#06000000` | `#19000000` | ButtonFace |
| `ControlAltFillColorTertiary` | colorNeutralBackground3Hover (nearest) | `#0F000000` | `#0BFFFFFF` | Highlight |
| `ControlAltFillColorQuarternary` | colorNeutralBackground3Pressed (nearest) | `#18000000` | `#12FFFFFF` | Highlight |
| `ControlAltFillColorDisabled` | colorTransparentBackground | `#00FFFFFF` | `#00FFFFFF` | ButtonFace |
| `ControlStrongFillColorDefault` | colorNeutralStrokeAccessible (as fill) | `#72000000` | `#8BFFFFFF` | ButtonText |
| `ControlStrongFillColorDisabled` | colorNeutralForegroundDisabled | `#51000000` | `#3FFFFFFF` | GrayText |
| `ControlSolidFillColorDefault` | colorNeutralBackground1 | `#FFFFFF` | `#454545` | ButtonFace |
| `ControlTrackFillColorDefault` | Skill | `#18000000` | `#1FFFFFFF` | ButtonText |
| `ControlFillColorInputHover` | Skill | `#80F9F9F9` | `#15FFFFFF` | ButtonFace |

### Subtle and accent fill

| Token (Avalonia key without `Brush`) | Fluent 2 web token | Light | Dark | HC |
|---|---|---|---|---|
| `SubtleFillColorTransparent` | colorSubtleBackground | `#00FFFFFF` | `#00FFFFFF` | Transparent |
| `SubtleFillColorSecondary` | colorSubtleBackgroundHover | `#09000000` | `#0FFFFFFF` | Highlight |
| `SubtleFillColorTertiary` | colorSubtleBackgroundPressed | `#06000000` | `#0AFFFFFF` | Highlight |
| `SubtleFillColorDisabled` | colorTransparentBackground | `#00FFFFFF` | `#00FFFFFF` | Transparent |
| `AccentFillColorDefault` | colorBrandBackground | `SystemAccentColorDark1` | `SystemAccentColorLight2` | Highlight |
| `AccentFillColorSecondary` | colorBrandBackgroundHover | `SystemAccentColorDark1` at 90% | `SystemAccentColorLight2` at 90% | Highlight |
| `AccentFillColorTertiary` | colorBrandBackgroundPressed | `SystemAccentColorDark1` at 80% | `SystemAccentColorLight2` at 80% | Highlight |
| `AccentFillColorDisabled` | colorNeutralBackgroundDisabled | `#37000000` | `#28FFFFFF` | GrayText |
| `AccentStrokeColorOnSelection` | colorBrandBackground (skill key: the outline of a checked box in a row that has the selection or the pointer) | `SystemAccentColorDark1` | `SystemAccentColorLight2` | HighlightText |

### Stroke

| Token (Avalonia key without `Brush`) | Fluent 2 web token | Light | Dark | HC |
|---|---|---|---|---|
| `ControlStrokeColorDefault` | colorNeutralStroke1 | `#0F000000` | `#12FFFFFF` | ButtonText |
| `ControlStrokeColorSecondary` | colorNeutralStroke1 (bottom edge) | `#29000000` | `#18FFFFFF` | ButtonText |
| `ControlStrongStrokeColorDefault` | colorNeutralStrokeAccessible | `#72000000` | `#8BFFFFFF` | ButtonText |
| `ControlStrongStrokeColorOnHighlight` | colorNeutralStrokeAccessible (skill key: the outline of an unchecked box in a row that has the selection or the pointer) | `#72000000` | `#8BFFFFFF` | HighlightText |
| `ControlStrongStrokeColorDisabled` | colorNeutralStrokeDisabled | `#37000000` | `#28FFFFFF` | GrayText |
| `CardStrokeColorDefault` | colorNeutralStroke2 / 3 | `#0F000000` | `#19000000` | WindowText |
| `DividerStrokeColorDefault` | colorNeutralStroke2 | `#0F000000` | `#15FFFFFF` | WindowText |
| `SurfaceStrokeColorFlyout` | colorTransparentStroke | `#0F000000` | `#33000000` | WindowText |
| `FocusStrokeColorOuter` | colorStrokeFocus2 | `#E4000000` | `#FFFFFF` | WindowText |
| `FocusStrokeColorInner` | colorStrokeFocus1 | `#B3FFFFFF` | `#B3000000` | Window |

### Background and surface

| Token (Avalonia key without `Brush`) | Fluent 2 web token | Light | Dark | HC |
|---|---|---|---|---|
| `SolidBackgroundFillColorBase` | colorNeutralBackground3 | `#F3F3F3` | `#202020` | Window |
| `SolidBackgroundFillColorSecondary` | colorNeutralBackground4 | `#EEEEEE` | `#1C1C1C` | Window |
| `SolidBackgroundFillColorTertiary` | colorNeutralBackground2 | `#F9F9F9` | `#282828` | Window |
| `SolidBackgroundFillColorQuarternary` | colorNeutralBackground1 | `#FFFFFF` | `#2C2C2C` | Window |
| `LayerFillColorDefault` | colorNeutralBackground2 (nearest) | `#80FFFFFF` | `#4C3A3A3A` | Window |
| `LayerFillColorAlt` | colorNeutralBackground1 | `#FFFFFF` | `#0DFFFFFF` | Window |
| `CardBackgroundFillColorDefault` | colorNeutralCardBackground | `#B3FFFFFF` | `#0DFFFFFF` | Window |
| `CardBackgroundFillColorSecondary` | colorNeutralCardBackgroundHover (nearest) | `#80F6F6F6` | `#08FFFFFF` | Window |
| `FlyoutSolidBackgroundFillColor` | Skill | `#F9F9F9` | `#2C2C2C` | Window |
| `SmokeFillColorDefault` | colorBackgroundOverlay | `#4D000000` | `#4D000000` | Window |

### Status

| Token (Avalonia key without `Brush`) | Fluent 2 web token | Light | Dark | HC |
|---|---|---|---|---|
| `SystemFillColorAttention` | colorBrandForeground1 | `SystemAccentColor` | `SystemAccentColorLight2` | WindowText |
| `SystemFillColorSuccess` | colorStatusSuccessForeground1 | `#0F7B0F` | `#6CCB5F` | WindowText |
| `SystemFillColorCaution` | colorStatusWarningForeground1 | `#9D5D00` | `#FCE100` | WindowText |
| `SystemFillColorCritical` | colorStatusDangerForeground1 | `#C42B1C` | `#FF99A4` | WindowText |
| `SystemFillColorNeutral` | colorNeutralForeground3 | `#72000000` | `#8BFFFFFF` | WindowText |
| `SystemFillColorAttentionBackground` | colorNeutralBackground3 | `#80F6F6F6` | `#08FFFFFF` | Window |
| `SystemFillColorSuccessBackground` | colorStatusSuccessBackground1 | `#DFF6DD` | `#393D1B` | Window |
| `SystemFillColorCautionBackground` | colorStatusWarningBackground1 | `#FFF4CE` | `#433519` | Window |
| `SystemFillColorCriticalBackground` | colorStatusDangerBackground1 | `#FDE7E9` | `#442726` | Window |
| `SystemFillColorNeutralBackground` | colorNeutralBackground3 | `#06000000` | `#08FFFFFF` | Window |

### Gradient outlines

| Brush key | Fluent 2 web | Light | Dark | HC |
|---|---|---|---|---|
| `ControlElevationBorderBrush` | colorNeutralStroke1 with a stronger edge | `#0F000000`, bottom edge `#29000000` | `#12FFFFFF`, top edge `#18FFFFFF` | ButtonText |
| `AccentControlElevationBorderBrush` | (none; the web button has no outline) | `#14FFFFFF`, bottom `#66000000` | `#14FFFFFF`, bottom `#23000000` | ButtonText |
| `TextControlElevationBorderBrush` | colorNeutralStroke1 with colorNeutralStrokeAccessible at the bottom | `#0F000000`, bottom `#72000000` | `#12FFFFFF`, bottom `#8BFFFFFF` | ButtonText |
| `TextControlElevationBorderFocusedBrush` | colorNeutralStroke1 with colorCompoundBrandStroke at the bottom | `#0F000000`, bottom `SystemAccentColorDark1` (light), `SystemAccentColorLight2` (dark) | `#12FFFFFF`, bottom `SystemAccentColorDark1` (light), `SystemAccentColorLight2` (dark) | Highlight |

The stops are in `Palette.axaml`.

### The system accent

Windows 11 takes the accent tokens from the accent color of the user. The baseline does the same (SKILL.md, section 4). The Avalonia `FluentTheme` provides `SystemAccentColor` and its shades from the accent color of Windows. The earlier fixed accent `#0078D4` in light and dark cited an owner rule with no dated owner quote and is withdrawn.

| Token | Light | Dark |
|---|---|---|
| `AccentFillColorDefault` | `SystemAccentColorDark1` | `SystemAccentColorLight2` |
| `AccentFillColorSecondary` | the same at 90% | the same at 90% |
| `AccentFillColorTertiary` | the same at 80% | the same at 80% |
| `TextOnAccentFillColorPrimary` | white | black |
| `AccentTextFillColorPrimary` | `SystemAccentColorDark2` | `SystemAccentColorLight3` |

## 2. Measured contrast

Computed from the palette values, composited on the window color (`#F3F3F3` light, `#202020` dark).

| Pair | Light | Dark | Need |
|---|---|---|---|
| `TextFillColorPrimary` on the window | 15.7 | 16.3 | 4.5 |
| `TextFillColorSecondary` on the window | 6.0 | 10.1 | 4.5 |
| `TextFillColorDisabled` on the window | 2.5 | 3.3 | none (disabled) |
| White on `AccentFillColorDefault` | 4.5 | 4.5 | 4.5 |
| White on `AccentFillColorSecondary` (pointer over) | 3.9 | 5.2 | 4.5 (see open-points.md, O-15) |
| `TextOnAccentFillColorSecondary` on `AccentFillColorTertiary` (pressed) | 2.4 (stock, text at 70% white) | 3.7 (stock) | See open-points.md, O-32. The code still uses the PR 190 pressed colors; that is a defect. |
| `AccentFillColorTertiary` (pressed) on the window | 3.1 (stock, accent at 80%) | see O-32 | See open-points.md, O-32. The code still uses the PR 190 pressed colors; that is a defect. |
| `AccentTextFillColorPrimary` on the window | 5.7 | 9.1 | 4.5 |
| `ControlStrongStrokeColorDefault` on the window | 3.3 | 5.8 | 3 |
| `ControlStrokeColorDefault` on the window | 1.1 | 1.2 | none (see open-points.md, O-07) |
| `AccentFillColorDefault` on the window | 4.1 | 3.6 | 3 |
| Accent selection indicator on the selected fill | 3.8 | 3.0 | 3 |
| `SystemFillColorCritical` on the window | 5.1 | 8.0 | 4.5 |
| `SystemFillColorSuccess` on the window | 4.9 | 8.0 | 4.5 |
| `SystemFillColorCaution` on the window | 4.7 | 12.3 | 4.5 |
| `TextFillColorPrimary` on each status background | 11 or more | 11 or more | 4.5 |

## 3. Size, shape and space

| Fluent 2 web token | Windows 11 | Avalonia key | Value | Note |
|---|---|---|---|---|
| borderRadiusMedium (4) | `ControlCornerRadius` (4) | `ControlCornerRadius` | 4 | Baseline. Also a key of the Fluent theme. |
| borderRadiusXLarge (8) | `OverlayCornerRadius` (8) | `OverlayCornerRadius` | 8 | Also a key of the Fluent theme. |
| borderRadiusMedium (4) | 4 | `SmallCornerRadius`, `ToolTipCornerRadius` | 4 | Check box, tooltip |
| borderRadiusCircular | (pill) | `BadgeCornerRadius`, `ChipCornerRadius` | 10, 16 | Half of the height |
| (control height medium, 32) | 32 | `ControlHeight` | 32 | Baseline |
| (list item) | 40 | `RowHeight` | 40 | |
| (menu item, 32) | 32 with margins | `MenuItemHeight` | 32 | Baseline |
| (minimum target, 24) | 24 (40 for touch) | `TargetMin` | 24 | |
| (icon 16) | 16 | `IconSize` | 16 | |
| strokeWidthThin (1) | 1 | `StrokeThin` | 1 | |
| strokeWidthThick (2) | 2 | `StrokeFocus`, `SystemControlFocusVisualPrimaryThickness` | 2 | Focus outline |
| spacingHorizontalXS (4) | 4 | `SpaceXS` | 4 | |
| spacingHorizontalS (8) | 8 | `SpaceSM` | 8 | |
| spacingHorizontalM (12) | 12 | `SpaceMD` | 12 | |
| spacingHorizontalL (16) | 16 | `SpaceLG` | 16 | |
| spacingHorizontalXXL (24) | 24 | `SpaceXL` | 24 | |
| spacingHorizontalM (12) | 11,5,11,6 | `ControlPadding` | 12,0 | The height comes from `ControlHeight`, so the vertical padding is 0. |
| spacingHorizontalMNudge (10) | 10,5,6,6 | `TextControlPadding` | 10,0,6,0 | |
| (none) | (none) | `RowGap` | 0 | Margin of a row: no space between two rows |
| (dialog) | 320 to 548 | `DialogMinWidth`, `DialogMaxWidth` | 320, 548 | |
| shadow64 | dialog shadow | `ShadowDialog` | `0 0 8 0 #1F000000, 0 32 64 0 #24000000` | |
| shadow16 | flyout shadow | `ShadowFlyout` | `0 0 2 0 #1F000000, 0 8 16 0 #24000000` | For an overlay in the window only (O-06) |

## 4. Type

| Fluent 2 web token | Windows 11 type ramp | Avalonia keys | Value |
|---|---|---|---|
| fontFamilyBase | Segoe UI Variable Text | `FontFamilyText`, `ContentControlThemeFontFamily` | `Segoe UI Variable Text, Segoe UI` |
| (optical size Small) | Segoe UI Variable Small | `FontFamilySmall` | `Segoe UI Variable Small, Segoe UI Variable Text, Segoe UI` |
| (optical size Display) | Segoe UI Variable Display | `FontFamilyDisplay` | `Segoe UI Variable Display, Segoe UI` |
| (icons) | Segoe Fluent Icons | `FontFamilyIcon` | `Segoe Fluent Icons, Segoe MDL2 Assets` |
| caption1 (12 / 16) | Caption (12 / 16) | `FontSizeCaption`, `LineHeightCaption` | 12, 16 |
| body1 (14 / 20) | Body (14 / 20) | `FontSizeBody`, `LineHeightBody`, `ControlContentThemeFontSize` | 14, 20 |
| body1Strong (14 / 20 semibold) | Body Strong | class `bodyStrong` | 14, 20, SemiBold |
| subtitle2 (16 / 22) | Body Large (18 / 24) | `FontSizeBodyLarge`, `LineHeightBodyLarge` | 18, 24 |
| subtitle1 (20 / 28 semibold) | Subtitle (20 / 28) | `FontSizeSubtitle`, `LineHeightSubtitle` | 20, 28 |
| title2 (28 / 36 semibold) | Title (28 / 36) | `FontSizeTitle`, `LineHeightTitle` | 28, 36 |

## 5. Motion

| Fluent 2 web token | Windows 11 | Where | Value |
|---|---|---|---|
| durationFaster (100 ms) | `ControlFasterAnimationDuration` (83 ms) | Fill of a control | 83 ms, linear |
| durationFast (150 ms) | `ControlFastAnimationDuration` (167 ms) | Knob, dot, thumb size and position | 167 ms |
| durationNormal (200 ms) | `ControlNormalAnimationDuration` (250 ms) | A dialog that opens (`Border.dialog[IsVisible=True]`) | 250 ms |
| curveDecelerateMax (0,0,0,1) | `ControlFastOutSlowInKeySpline` (0,0,0,1) | All size and position changes | `Easing="0,0,0,1"` |

This skill uses the Windows 11 durations. Motion values are in `Motion.axaml` as literals, not as resources, because an Avalonia `Transition` in a style does not take a `DynamicResource` for its duration.

## 6. Keys of the Fluent theme that the skill sets

These keys exist in `Avalonia.Themes.Fluent`. The skill gives them a new value in `Application.Resources`, and each template that reads the key takes the new value.

| Key | Avalonia default | Skill | File |
|---|---|---|---|
| `ControlCornerRadius` | 3 | 4 | `Metrics.axaml` |
| `OverlayCornerRadius` | 5 | 8 | `Metrics.axaml` |
| `ContentControlThemeFontFamily` | `fonts:Inter#Inter, $Default`: Inter when the application adds it, or the default font of the platform | Segoe UI Variable Text | `Metrics.axaml` |
| `ControlContentThemeFontSize` | 14 | 14 | `Metrics.axaml` |
| `SystemControlFocusVisualMargin` (defined in `Controls/AdornerLayer.xaml`) | 0 | -3 | `Metrics.axaml` |
| `SystemControlFocusVisualPrimaryThickness` | 2 | 2 | `Metrics.axaml` |
| `SystemControlFocusVisualSecondaryThickness` | 1 | 1 | `Metrics.axaml` |
| `CheckBoxMinHeight` | 32 | 32 | `Metrics.axaml` |
| `TextControlPlaceholderOpacity` | 0.5 | 1 | `Metrics.axaml` |
| `SliderTrackThemeHeight` | 2 | 4 | `Metrics.axaml` |
| `ScrollBarSize` | 16 | 12 | `Controls/ScrollBar.axaml` |

Do not set the color keys of the Fluent theme (`SystemBaseHighColor`, `ButtonBackground`, ...) to get the Windows 11 look. Most Windows 11 states need a different key per state than the Windows 10 template has, and a color key changes each control that reads it. The state styles in `Controls/` are the method.
