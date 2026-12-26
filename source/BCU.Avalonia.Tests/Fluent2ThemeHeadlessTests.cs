using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Fluent2;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The Fluent 2 theme in the real window with the demo data: the values that a control draws in each state,
    ///     the rows of the filter pane, the one accent button, and the contrast theme of Windows.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static Color ResourceColor(Control scope, string key)
        {
            Assert.IsTrue(scope.TryFindResource(key, scope.ActualThemeVariant, out var value), "no resource " + key);
            return ((ISolidColorBrush)value!).Color;
        }

        private static Color ColorOf(IBrush? brush)
        {
            Assert.IsInstanceOfType(brush, typeof(ISolidColorBrush));
            return ((ISolidColorBrush)brush!).Color;
        }

        private static T Part<T>(Control control, string name) where T : Control
        {
            return control.GetVisualDescendants().OfType<T>().First(x => x.Name == name);
        }

        private static ListBoxItem ContainerOf(MainWindow window, ApplicationRowViewModel row)
        {
            return window.FindControl<ListBox>("ProgramList")!.GetVisualDescendants().OfType<ListBoxItem>()
                .First(x => ReferenceEquals(x.DataContext, row));
        }

        [TestMethod]
        public Task Each_key_of_the_palette_is_in_the_contrast_theme()
        {
            return RunDemo(1040, 560, (_, _, _) =>
            {
                var app = Application.Current!;
                Fluent2HighContrast.Apply(app, ContrastPalette("hc-aquatic"));
                var contrast = (ResourceDictionary)app.Resources.ThemeDictionaries[Fluent2HighContrast.Variant];

                var keys = DesignTokenTests.PaletteKeys("Light");
                Assert.IsTrue(keys.Count > 60, "The palette was not read: " + keys.Count);
                var missing = keys.Where(x => !contrast.ContainsKey(x)).ToList();
                Assert.AreEqual(0, missing.Count, "Add these keys to the map of Fluent2HighContrast: " + string.Join(", ", missing));
                foreach (var key in keys)
                    Assert.IsInstanceOfType(contrast[key], typeof(ISolidColorBrush), key + " must have one color in a contrast theme");
            });
        }

        private static Color BaseHigh(MainWindow window)
        {
            // A key of the Fluent theme of Avalonia only: the palette of the contrast theme does not set it
            Assert.IsTrue(Application.Current!.TryGetResource("SystemBaseHighColor", window.ActualThemeVariant, out var value));
            return (Color)value!;
        }

        [TestMethod]
        public Task A_dark_contrast_theme_followed_by_a_light_one_in_one_run_reaches_the_controls()
        {
            return RunDemo(1040, 560, (window, viewModel, _) =>
            {
                var app = Application.Current!;
                ApplyCaptureTheme("hc-aquatic");
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(ThemeVariant.Dark, window.ActualThemeVariant.InheritVariant);
                Assert.AreEqual(Colors.White, BaseHigh(window));
                Assert.AreEqual(ContrastPalette("hc-aquatic").Window, ColorOf(window.Background));

                ApplyCaptureTheme("hc-desert");
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(AppTheme.IsContrast(app));
                Assert.AreEqual(Fluent2HighContrast.Variant, window.ActualThemeVariant);
                Assert.AreEqual(ThemeVariant.Light, window.ActualThemeVariant.InheritVariant);
                Assert.AreEqual(Colors.Black, BaseHigh(window));
                Assert.AreEqual(ContrastPalette("hc-desert").Window, ColorOf(window.Background));

                // And back to the dark one
                ApplyCaptureTheme("hc-aquatic");
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(ThemeVariant.Dark, window.ActualThemeVariant.InheritVariant);
                Assert.AreEqual(Colors.White, BaseHigh(window));
            });
        }

        [TestMethod]
        public Task A_second_dark_contrast_theme_replaces_the_colors_of_the_first()
        {
            return RunDemo(1040, 560, (window, viewModel, _) =>
            {
                var app = Application.Current!;
                var first = ContrastPalette("hc-aquatic");
                Fluent2HighContrast.Activate(app, first);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(first.Window, ColorOf(window.Background));

                var second = first with { Window = Color.Parse("#000000"), WindowText = Color.Parse("#FFFF00") };
                Fluent2HighContrast.Activate(app, second);
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(Fluent2HighContrast.Variant, window.ActualThemeVariant);
                Assert.AreEqual(second.Window, ColorOf(window.Background));
                Assert.AreEqual(second.WindowText, ColorOf(window.FindControl<TextBlock>("HideMicrosoftLabel")!.Foreground));
            });
        }

        [TestMethod]
        public void Only_the_two_contrast_keys_are_contrast_variants()
        {
            Assert.IsTrue(Fluent2HighContrast.IsContrastVariant(new ThemeVariant(Fluent2HighContrast.DarkKey, ThemeVariant.Dark)));
            Assert.IsTrue(Fluent2HighContrast.IsContrastVariant(new ThemeVariant(Fluent2HighContrast.LightKey, ThemeVariant.Light)));
            Assert.IsFalse(Fluent2HighContrast.IsContrastVariant(ThemeVariant.Dark));
            Assert.IsFalse(Fluent2HighContrast.IsContrastVariant(ThemeVariant.Default));
            Assert.IsFalse(Fluent2HighContrast.IsContrastVariant(null));
        }

        [DataTestMethod]
        [DataRow("light", "SystemAccentColorDark1")]
        [DataRow("dark", "SystemAccentColorLight2")]
        public Task System_accent_resolves_at_run_time_in_the_accent_brushes(string theme, string shade)
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                ApplyCaptureTheme(theme);
                Dispatcher.UIThread.RunJobs();

                // The brushes are references to the accent keys of Windows. The rig has no Windows accent, so the keys
                // have the default accent of the Fluent theme; the brush must be opaque, not black, and the same color.
                Assert.IsTrue(window.TryFindResource(shade, window.ActualThemeVariant, out var accent), "no resource " + shade);
                var expected = (Color)accent!;
                var fill = ResourceColor(window, "AccentFillColorDefaultBrush");
                Assert.AreEqual(255, fill.A, theme);
                Assert.AreNotEqual(Colors.Black, fill, theme);
                Assert.AreEqual(expected, fill, theme);
                Assert.AreEqual(expected, ResourceColor(window, "AccentStrokeColorOnSelectionBrush"), theme);
                Assert.AreEqual(expected.R, ResourceColor(window, "AccentFillColorSecondaryBrush").R, theme);
                Assert.IsTrue(window.TryFindResource("AccentFillColorSecondaryBrush", window.ActualThemeVariant, out var hover));
                Assert.IsTrue(window.TryFindResource("AccentFillColorTertiaryBrush", window.ActualThemeVariant, out var pressed));
                Assert.AreEqual(230, ((ISolidColorBrush)hover!).Opacity * 255, 1, theme + " hover fill at 90%");
                Assert.AreEqual(204, ((ISolidColorBrush)pressed!).Opacity * 255, 1, theme + " pressed fill at 80%");

            });
        }

        [TestMethod]
        public Task A_group_header_in_the_selection_shows_no_pill_and_no_fill()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                ApplyCaptureTheme("light");
                Dispatcher.UIThread.RunJobs();
                var header = window.GetVisualDescendants().OfType<ListBoxItem>().First(x => x.Classes.Contains("header") && x.IsEffectivelyVisible);
                header.IsSelected = true;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(header.IsSelected);
                Assert.IsFalse(Part<Border>(header, "SelectionIndicator").IsVisible, "a header shows no pill");
                Assert.AreEqual(0, ColorOf(Part<ContentPresenter>(header, "PART_ContentPresenter").Background).A, "a header shows no fill");
            });
        }

        [TestMethod]
        public Task Checked_chip_has_the_accent_fill_the_text_on_the_accent_and_no_outline()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                foreach (var theme in new[] { "light", "dark" })
                {
                    ApplyCaptureTheme(theme);
                    Dispatcher.UIThread.RunJobs();
                    var chips = window.GetVisualDescendants().OfType<ToggleButton>().Where(x => x.Classes.Contains("chip")).ToList();
                    var active = chips.First(x => x.IsChecked == true);
                    var rest = chips.First(x => x.IsChecked != true && x.IsVisible);
                    var presenter = Part<ContentPresenter>(active, "PART_ContentPresenter");
                    Assert.AreEqual(ResourceColor(window, "AccentFillColorDefaultBrush"), ColorOf(presenter.Background), theme);
                    Assert.AreEqual(ResourceColor(window, "TextOnAccentFillColorPrimaryBrush"), ColorOf(presenter.Foreground), theme);
                    Assert.AreEqual(0, ColorOf(presenter.BorderBrush).A, theme + ": no outline");
                    // A chip that is off keeps its outline
                    var off = Part<ContentPresenter>(rest, "PART_ContentPresenter");
                    Assert.AreEqual(ResourceColor(window, "ControlStrongStrokeColorDefaultBrush"), ColorOf(off.BorderBrush), theme);
                    Assert.AreEqual(new CornerRadius(16), presenter.CornerRadius, theme);
                }
            });
        }

        [DataTestMethod]
        [DataRow("hc-aquatic", true)]
        [DataRow("hc-desert", false)]
        public Task Contrast_theme_gives_the_system_colors_and_takes_the_material_away(string theme, bool isDark)
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var app = Application.Current!;
                var palette = ContrastPalette(theme);
                try
                {
                    // The window is open: the change must show with no restart
                    ApplyCaptureTheme(theme);
                    Dispatcher.UIThread.RunJobs();

                    Assert.IsTrue(AppTheme.IsContrast(app));
                    Assert.AreEqual(Fluent2HighContrast.Variant, window.ActualThemeVariant);
                    Assert.AreEqual(isDark ? ThemeVariant.Dark : ThemeVariant.Light, Fluent2HighContrast.Variant.InheritVariant);
                    Assert.IsTrue(viewModel.UseMica, "the saved choice does not change");
                    Assert.IsFalse(window.IsMicaActive);
                    Assert.AreEqual(palette.Window, ColorOf(window.Background));

                    // Each card is the window color with an outline in the text color. A bar has no outline of its own
                    // (stock Windows 11): it is the window color too.
                    foreach (var name in new[] { "CommandBarRegion", "FilterPane", "ListCard", "DetailsPane", "StatusBar" })
                    {
                        var region = window.FindControl<Border>(name)!;
                        Assert.AreEqual(palette.Window, ColorOf(region.Background), name);
                        if (region.Classes.Contains("bar"))
                        {
                            Assert.AreEqual(new Thickness(0), region.BorderThickness, name);
                            continue;
                        }

                        Assert.AreEqual(palette.WindowText, ColorOf(region.BorderBrush), name);
                        Assert.AreEqual(new Thickness(1), region.BorderThickness, name);
                    }

                    Assert.AreEqual(palette.WindowText, ColorOf(window.FindControl<TextBlock>("HideMicrosoftLabel")!.Foreground));
                    // The primary button has the gray text color while it is off, and the highlight color while it is on
                    var uninstall = Part<ContentPresenter>(window.FindControl<Button>("UninstallButton")!, "PART_ContentPresenter");
                    Assert.AreEqual(palette.GrayText, ColorOf(uninstall.Background));
                    viewModel.VisibleRows[3].IsChecked = true;
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreEqual(palette.Highlight, ColorOf(uninstall.Background));
                    Assert.AreEqual(palette.HighlightText, ColorOf(uninstall.Foreground));
                    var off = window.FindControl<ToggleSwitch>("HideMicrosoftSwitch")!;
                    Assert.AreEqual(palette.ButtonText, ColorOf(Part<Border>(off, "OuterBorder").BorderBrush));
                    Assert.AreEqual(palette.ButtonText, ColorOf(Part<Ellipse>(off, "SwitchKnobOff").Fill));

                    // A selected row has the highlight color and the text of the highlight
                    var row = viewModel.VisibleRows[0];
                    viewModel.SelectedEntry = row;
                    Dispatcher.UIThread.RunJobs();
                    var presenter = Part<ContentPresenter>(ContainerOf(window, row), "PART_ContentPresenter");
                    Assert.AreEqual(palette.Highlight, ColorOf(presenter.Background));
                    // No outline: the pill on the left edge is the sign of the selection, in the text color of the highlight
                    Assert.AreEqual(0, ColorOf(presenter.BorderBrush).A);
                    Assert.AreEqual(palette.HighlightText, ColorOf(presenter.Foreground));
                    Assert.AreEqual(palette.HighlightText, ColorOf(Part<Border>(ContainerOf(window, row), "SelectionIndicator").Background));

                    // A checked box in the selected row keeps an outline: the text color of the highlight
                    row.IsChecked = true;
                    Dispatcher.UIThread.RunJobs();
                    var box = ContainerOf(window, row).GetVisualDescendants().OfType<CheckBox>().First();
                    Assert.AreEqual(palette.HighlightText, ColorOf(Part<Border>(box, "NormalRectangle").BorderBrush));
                    row.IsChecked = false;
                    Dispatcher.UIThread.RunJobs();

                    // The certificate state is a text in a badge with an outline
                    var badge = ContainerOf(window, row).GetVisualDescendants().OfType<Border>().First(x => x.Classes.Contains("badge"));
                    Assert.AreEqual(palette.Window, ColorOf(badge.Background));
                    Assert.AreEqual(palette.ButtonText, ColorOf(badge.BorderBrush));
                    Assert.AreEqual(palette.WindowText, ColorOf(((TextBlock)badge.Child!).Foreground));

                    // A theme that the user chooses while the contrast theme is on waits
                    AppTheme.Choose(app, ThemeVariant.Light);
                    Assert.IsTrue(AppTheme.IsContrast(app));

                    // The contrast theme goes off: the colors of the chosen theme come back
                    app.RequestedThemeVariant = ThemeVariant.Light;
                    Dispatcher.UIThread.RunJobs();
                    Assert.IsFalse(AppTheme.IsContrast(app));
                    var pane = window.FindControl<Border>("FilterPane")!;
                    Assert.AreEqual(ResourceColor(window, "CardStrokeColorDefaultBrush"), ColorOf(pane.BorderBrush));
                    Assert.AreNotEqual(palette.WindowText, ColorOf(pane.BorderBrush));
                }
                finally
                {
                    AppTheme.Choose(app, ThemeVariant.Default);
                }
            });
        }

        [DataTestMethod]
        [DataRow("light")]
        [DataRow("dark")]
        public Task Off_switch_has_the_gray_outline_and_knob_of_the_palette(string theme)
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                ApplyCaptureTheme(theme);
                Dispatcher.UIThread.RunJobs();

                var off = window.FindControl<ToggleSwitch>("HideMicrosoftSwitch")!;
                Assert.AreEqual(false, off.IsChecked);
                var outline = Part<Border>(off, "OuterBorder");
                var knob = Part<Ellipse>(off, "SwitchKnobOff");
                Assert.AreEqual(ResourceColor(window, "ControlStrongStrokeColorDefaultBrush"), ColorOf(outline.BorderBrush));
                Assert.AreEqual(ResourceColor(window, "ControlGlyphFillColorDefaultBrush"), ColorOf(knob.Fill));
                // Not the opaque black of the theme without the palette
                Assert.IsTrue(ColorOf(outline.BorderBrush).A < 255 && ColorOf(knob.Fill).A < 255);
                Assert.AreEqual(new Thickness(1), outline.BorderThickness);
                Assert.AreEqual(new Size(40, 20), outline.Bounds.Size);
                Assert.AreEqual(new Size(12, 12), knob.Bounds.Size);
                // A switch shows its state as a text beside the track, as Windows 11 does
                Assert.AreEqual(Strings.Switch_On, off.OnContent);
                Assert.AreEqual(Strings.Switch_Off, off.OffContent);
                Assert.IsNull(off.Content);
                Assert.AreEqual(Strings.Switch_Off, ((TextBlock)Part<ContentPresenter>(off, "PART_OffContentPresenter").Child!).Text);

                var on = window.FindControl<ToggleSwitch>("MicaSwitch")!;
                Assert.AreEqual(true, on.IsChecked);
                Assert.AreEqual(ResourceColor(window, "AccentFillColorDefaultBrush"), ColorOf(Part<Border>(on, "SwitchKnobBounds").Background));
            });
        }

        [DataTestMethod]
        [DataRow(1040d, 560d)]
        [DataRow(1440d, 900d)]
        public Task Filter_pane_has_one_line_labels_and_one_column_of_switches(double width, double height)
        {
            return RunDemo(width, height, (window, _, _) =>
            {
                var pane = window.FindControl<Border>("FilterPane")!;
                Assert.AreEqual(256d, pane.Bounds.Width);
                var switches = pane.GetVisualDescendants().OfType<ToggleSwitch>().ToList();
                Assert.AreEqual(10, switches.Count);

                var rights = new List<double>();
                var lefts = new List<double>();
                foreach (var item in switches)
                {
                    var row = (Grid)item.Parent!;
                    // A row is 32 high, and higher while the label has a second line
                    Assert.IsTrue(row.Bounds.Height >= 32d, item.Name);
                    // The track is the part that shows. The template has an empty column after it.
                    var track = Part<Border>(item, "OuterBorder");
                    Assert.AreEqual(new Size(40, 20), track.Bounds.Size, item.Name);
                    // The switch is the track and its state text. The text has the width of the longer of "On" and "Off".
                    rights.Add(item.TranslatePoint(new Point(item.Bounds.Width, 0), pane)!.Value.X);
                    lefts.Add(track.TranslatePoint(default, pane)!.Value.X);

                    var label = row.Children.OfType<TextBlock>().Single();
                    Assert.IsTrue(label.Classes.Contains("label"), item.Name);
                    // The label takes the width that the switch and its state text leave, and has two lines at most
                    Assert.IsTrue(label.Classes.Contains("wrap"), item.Name);
                    Assert.AreEqual(TextWrapping.Wrap, label.TextWrapping, label.Text);
                    Assert.IsTrue(label.TextLayout.TextLines.Count <= 2, label.Text);
                    // The headless drawing has no real font. A capture run has one, and measures the text.
                    if (DesignCaptureSettings.IsRequested)
                        Assert.IsFalse(label.TextLayout.TextLines.Any(x => x.HasCollapsed), "the label is cut: " + label.Text);
                    // The tooltip gives the whole text, or a longer description
                    Assert.IsFalse(string.IsNullOrWhiteSpace(ToolTip.GetTip(label) as string), "no tooltip: " + label.Text);
                    var labelRight = label.TranslatePoint(new Point(label.Bounds.Width, 0), pane)!.Value.X;
                    var switchLeft = track.TranslatePoint(default, pane)!.Value.X;
                    Assert.IsTrue(switchLeft - labelRight >= 12 - 0.5, "the label touches the switch: " + label.Text);
                }

                // One column: each switch ends at the same place, 16 from the edge of the pane
                Assert.AreEqual(0d, rights.Max() - rights.Min(), 0.5);
                Assert.AreEqual(0d, lefts.Max() - lefts.Min(), 0.5);
                Assert.AreEqual(pane.Bounds.Width - 16 - 1, rights[0], 0.5);

                // A box takes the width of the pane and has its label above it
                foreach (var name in new[] { "SortBox", "ThemeBox" })
                {
                    var box = window.FindControl<ComboBox>(name)!;
                    Assert.AreEqual(32d, box.Bounds.Height, name);
                    Assert.AreEqual(pane.Bounds.Width - 2 * 16 - 2, box.Bounds.Width, 0.5, name);
                    var frame = Part<Border>(box, "Background");
                    Assert.AreEqual(new CornerRadius(4), frame.CornerRadius, name);
                    Assert.AreEqual(new Thickness(1), frame.BorderThickness, name);
                    Assert.AreEqual(ResourceColor(window, "ControlFillColorDefaultBrush"), ColorOf(frame.Background), name);
                    Assert.IsTrue(window.TryFindResource("ControlElevationBorderBrush", window.ActualThemeVariant, out var stroke));
                    Assert.AreSame(stroke, frame.BorderBrush, name);
                }
            });
        }

        [TestMethod]
        public Task Window_and_each_step_of_the_dialog_have_one_accent_button()
        {
            return RunDemo(1440, 900, (window, viewModel, service) =>
            {
                List<Button> Accent(Control root) => root.GetVisualDescendants().OfType<Button>()
                    .Where(x => x.Classes.Contains("accent") && x.IsEffectivelyVisible).ToList();

                SelectLongRow(viewModel);
                Dispatcher.UIThread.RunJobs();
                var content = window.FindControl<Grid>("MainContent")!;
                Assert.AreEqual("UninstallButton", Accent(content).Single().Name);
                // The buttons of the command bar have no outline
                var bar = window.FindControl<Border>("CommandBarRegion")!;
                var others = bar.GetVisualDescendants().OfType<Button>().Where(x => !x.Classes.Contains("accent")).ToList();
                Assert.IsTrue(others.Count >= 6);
                foreach (var button in others)
                    Assert.IsTrue(button.Classes.Contains("subtle"), button.Name);

                var dialog = window.FindControl<Border>("FlowDialog")!;
                OpenConfirm(viewModel);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual("FlowStartButton", Accent(dialog).Single().Name);
                // The uninstall is destructive: no button of the confirmation is the default, Cancel has the focus
                Assert.IsFalse(dialog.GetVisualDescendants().OfType<Button>().Any(x => x.IsDefault), "a default button in the confirmation");
                Assert.AreEqual("FlowCancelButton", window.FocusManager?.GetFocusedElement() is Control focused ? focused.Name : null);

                WaitFor(viewModel.Flow.StartAsync());
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual("FlowFindLeftoversButton", Accent(dialog).Single().Name);

                WaitFor(viewModel.Flow.FindLeftoversAsync());
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual("FlowRemoveLeftoversButton", Accent(dialog).Single().Name);
            });
        }

        [TestMethod]
        public Task Selected_row_has_a_fill_and_the_accent_selection_indicator_on_the_left_edge()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                ApplyCaptureTheme("light");
                var row = viewModel.VisibleRows[1];
                var other = viewModel.VisibleRows[2];
                viewModel.SelectedEntry = row;
                Dispatcher.UIThread.RunJobs();

                var selected = Part<ContentPresenter>(ContainerOf(window, row), "PART_ContentPresenter");
                Assert.AreEqual(ResourceColor(window, "SubtleFillColorSecondaryBrush"), ColorOf(selected.Background));
                // No outline of the accent color: the selection is the fill and the pill on the left edge
                Assert.AreEqual(0, ColorOf(selected.BorderBrush).A);
                Assert.AreEqual(new Thickness(1), selected.BorderThickness);
                Assert.AreEqual(new CornerRadius(4), selected.CornerRadius);
                var pill = Part<Border>(ContainerOf(window, row), "SelectionIndicator");
                Assert.IsTrue(pill.IsVisible);
                Assert.AreEqual(3d, pill.Bounds.Width, 0.01);
                Assert.AreEqual(16d, pill.Bounds.Height, 0.01);
                Assert.AreEqual(new CornerRadius(1.5), pill.CornerRadius);
                Assert.AreEqual(ResourceColor(window, "AccentStrokeColorOnSelectionBrush"), ColorOf(pill.Background));
                var rowBounds = ContainerOf(window, row).Bounds;
                Assert.AreEqual(0d, pill.Bounds.X, 0.01, "the pill is on the left edge of the row");
                Assert.AreEqual((rowBounds.Height - 16) / 2, pill.Bounds.Y, 0.5, "the pill is centered");

                // In light and dark a checked box in the selected row has the accent color as its outline
                row.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                var box = ContainerOf(window, row).GetVisualDescendants().OfType<CheckBox>().First();
                Assert.AreEqual(ResourceColor(window, "AccentFillColorDefaultBrush"), ColorOf(Part<Border>(box, "NormalRectangle").BorderBrush));

                // A row at rest has no fill and no outline, and keeps the space of the outline
                var rest = Part<ContentPresenter>(ContainerOf(window, other), "PART_ContentPresenter");
                Assert.AreEqual(0, ColorOf(rest.BorderBrush).A);
                Assert.AreEqual(0, ColorOf(rest.Background).A);
                Assert.AreEqual(new Thickness(1), rest.BorderThickness);
                Assert.AreEqual(selected.Bounds.Size, rest.Bounds.Size);
            });
        }

        [TestMethod]
        public Task First_focus_is_on_the_list_and_F6_goes_through_the_regions()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                Control? Focused() => window.FocusManager?.GetFocusedElement() as Control;
                string? Region() => window.Regions()
                    .Where(x => Focused() is { } focused && (ReferenceEquals(x.Container, focused) || x.Container.IsVisualAncestorOf(focused)))
                    .Select(x => x.Container.Name).FirstOrDefault();

                var list = window.FindControl<ListBox>("ProgramList")!;
                Assert.IsInstanceOfType(Focused(), typeof(ListBoxItem), "the first focus is on " + Focused());
                Assert.IsTrue(list.IsVisualAncestorOf(Focused()!));
                Assert.IsInstanceOfType(Focused()!.DataContext, typeof(ApplicationRowViewModel));

                // No row is selected: the details pane has nothing that takes the focus and is not a stop
                var order = new List<string?>();
                for (var i = 0; i < 4; i++)
                {
                    window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    order.Add(Region());
                }
                CollectionAssert.AreEqual(new[] { "TitleBar", "CommandBarRegion", "FilterPane", "ListCard" }, order);

                viewModel.SelectedEntry = viewModel.VisibleRows[0];
                Dispatcher.UIThread.RunJobs();
                window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual("DetailsPane", Region());
                window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.Shift);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual("ListCard", Region());

                // The focus stays in the dialog while the uninstall flow is open
                OpenConfirm(viewModel);
                Dispatcher.UIThread.RunJobs();
                var dialog = window.FindControl<Border>("FlowDialog")!;
                Assert.IsTrue(dialog.IsVisualAncestorOf(Focused()!), "the focus is not in the dialog");
                Assert.AreEqual("FlowCancelButton", Focused()!.Name);
                window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(dialog.IsVisualAncestorOf(Focused()!), "F6 took the focus out of the dialog");
            });
        }

        [DataTestMethod]
        [DataRow(1040d)]
        [DataRow(1056d)]
        [DataRow(1100d)]
        [DataRow(1215d)]
        [DataRow(1216d)]
        [DataRow(1311d)]
        [DataRow(1312d)]
        [DataRow(1407d)]
        [DataRow(1408d)]
        [DataRow(1920d)]
        public Task Column_name_is_never_narrower_than_its_text(double width)
        {
            return RunDemo(width, 560, (window, _, _) =>
            {
                // The columns follow the width of the list card: the window less the two panes and the spaces
                var card = window.FindControl<Border>("ListCard")!;
                Assert.AreEqual(width - 608, card.Bounds.Width, 0.5);
                var rules = ListColumnRules.ForWidth(card.Bounds.Width);
                Assert.AreEqual(rules, new ListColumnRules(window.ShowPublisherColumn, window.ShowVersionColumn, window.ShowInstalledColumn));

                var headers = window.FindControl<Grid>("ColumnHeaders")!;
                var buttons = headers.GetVisualDescendants().OfType<Button>().Where(x => x.IsEffectivelyVisible).ToList();
                Assert.AreEqual(3 + (rules.ShowPublisher ? 1 : 0) + (rules.ShowVersion ? 1 : 0) + (rules.ShowInstalled ? 1 : 0), buttons.Count);
                foreach (var button in buttons)
                {
                    var content = (StackPanel)button.Content!;
                    var label = content.Children.OfType<TextBlock>().First();
                    // The width that the text needs, with no limit
                    content.Measure(Avalonia.Size.Infinity);
                    var needed = content.DesiredSize.Width;
                    headers.InvalidateMeasure();
                    Dispatcher.UIThread.RunJobs();
                    Assert.IsTrue(needed > 0 && label.Bounds.Width > 0, button.Name);
                    // A column name that is squeezed has a width of some pixels only
                    Assert.IsTrue(label.Bounds.Width >= 24, button.Name + " has a text width of " + label.Bounds.Width + " at " + width);
                    // The headless drawing has no real font, and its letters are wider. A capture run has the real
                    // font, and there the whole text must show.
                    if (DesignCaptureSettings.IsRequested)
                    {
                        Assert.IsTrue(content.Bounds.Width >= needed - 0.5,
                            button.Name + " shows " + content.Bounds.Width + " of " + needed + " at " + width);
                        Assert.IsTrue(button.Bounds.Width >= needed, button.Name + " is " + button.Bounds.Width + " wide at " + width);
                    }
                    // The button is inside its column
                    var right = button.TranslatePoint(new Point(button.Bounds.Width, 0), headers)!.Value.X;
                    Assert.IsTrue(right <= headers.Bounds.Width + 0.5, button.Name + " ends outside the list at " + width);
                }

                // The name keeps its smallest width
                Assert.IsTrue(headers.ColumnDefinitions[1].ActualWidth >= 160, "the name column is " + headers.ColumnDefinitions[1].ActualWidth);
            });
        }

        [TestMethod]
        public Task No_control_has_a_type_name_as_its_accessible_name()
        {
            return RunDemo(1440, 900, (window, viewModel, service) =>
            {
                var typeName = new System.Text.RegularExpressions.Regex(@"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_`]*)+$");
                var seen = 0;
                var problems = new List<string>();

                void Check(string step)
                {
                    Dispatcher.UIThread.RunJobs();
                    var controls = window.GetVisualDescendants().OfType<Control>()
                        .Where(x => x is Button or ToggleSwitch or CheckBox or RadioButton or ComboBox or TextBox or Expander
                                    || x is ListBoxItem { Focusable: true })
                        // A part of another control, such as the button of a combo box, belongs to the theme
                        .Where(x => x.IsEffectivelyVisible && (x.TemplatedParent == null || x is ListBoxItem))
                        .ToList();
                    foreach (var control in controls)
                    {
                        var name = Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(control).GetName();
                        var what = step + ": " + control.GetType().Name + " " + control.Name;
                        if (string.IsNullOrWhiteSpace(name)) problems.Add(what + " has no accessible name");
                        else if (typeName.IsMatch(name) || name.StartsWith("Avalonia", StringComparison.Ordinal)
                                 || name.StartsWith("BCU.", StringComparison.Ordinal)) problems.Add(what + " has the name " + name);
                        seen++;
                    }
                }

                SelectLongRow(viewModel);
                Check("window");
                viewModel.ShowSizeMap = true;
                Check("size map");
                viewModel.ShowSizeMap = false;

                service.Outcomes["Git"] = new UninstallItemStatus { Outcome = UninstallOutcome.Failed, Message = "The uninstaller ended with exit code 1603." };
                OpenConfirm(viewModel);
                Dispatcher.UIThread.RunJobs();
                window.FindControl<Expander>("OptionsExpander")!.IsExpanded = true;
                Check("confirmation");
                WaitFor(viewModel.Flow.StartAsync());
                Check("results");
                WaitFor(viewModel.Flow.FindLeftoversAsync());
                Check("leftovers");
                Assert.AreEqual(0, problems.Count, string.Join("\n", problems.Distinct()));
                Assert.IsTrue(seen > 150, "only " + seen + " controls were checked");
            });
        }

        [TestMethod]
        public Task Click_on_the_active_quick_filter_leaves_it_on()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var chips = window.FindControl<ItemsControl>("ChipList")!.GetVisualDescendants().OfType<ToggleButton>().ToList();
                Assert.IsTrue(chips.Count >= 5);
                foreach (var chip in chips)
                {
                    Assert.IsTrue(chip.Classes.Contains("chip"));
                    Assert.AreEqual(((FilterChipViewModel)chip.DataContext!).IsActive, chip.IsChecked);
                }

                void Click(Control target)
                {
                    var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
                    window.MouseDown(point, MouseButton.Left);
                    window.MouseUp(point, MouseButton.Left);
                    Dispatcher.UIThread.RunJobs();
                }

                var active = chips.Single(x => x.IsChecked == true);
                Click(active);
                Assert.AreEqual(true, active.IsChecked, "the active quick filter went off");
                Assert.IsTrue(((FilterChipViewModel)active.DataContext!).IsActive);

                var next = chips.First(x => x.IsChecked != true);
                Click(next);
                Assert.AreEqual(true, next.IsChecked);
                Assert.AreEqual(false, active.IsChecked);
                Assert.AreEqual(1, chips.Count(x => x.IsChecked == true));
                Assert.AreEqual(1, viewModel.Chips.Count(x => x.IsActive));
            });
        }
    }
}
