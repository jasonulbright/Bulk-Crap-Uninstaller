using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The density setting (DESIGN.md, section 10): the metrics of each step, the live change without a restart,
    ///     the slider for the keyboard and for UI Automation, and the layout at 1040 x 560 at each step.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static readonly XNamespace XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";

        /// <summary>The values of a step, as the density files and the base files give them.</summary>
        private sealed record Step(int Index, string Name, double Control, double Row, double Radius, double CommandBar, double StatusBar, double Pad);

        private static readonly Step[] Steps =
        {
            new(0, "Compact", 28, 32, 4, 40, 28, 8),
            new(1, "Standard", 32, 40, 4, 48, 32, 12),
            new(2, "Comfortable", 36, 44, 6, 52, 36, 16)
        };

        private static double Number(string key)
        {
            Assert.IsTrue(Application.Current!.TryGetResource(key, null, out var value), "no resource " + key);
            return (double)value!;
        }

        private static Thickness Thick(string key)
        {
            Assert.IsTrue(Application.Current!.TryGetResource(key, null, out var value), "no resource " + key);
            return (Thickness)value!;
        }

        private static CornerRadius Radius(string key)
        {
            Assert.IsTrue(Application.Current!.TryGetResource(key, null, out var value), "no resource " + key);
            return (CornerRadius)value!;
        }

        private static void SetStep(MainWindow window, MainWindowViewModel viewModel, int step)
        {
            viewModel.DensityStep = step;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }

        private static string SourceOf(string relative, [System.Runtime.CompilerServices.CallerFilePath] string thisFile = "")
        {
            return Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "BCU.Avalonia", relative);
        }

        private static Dictionary<string, string> KeysOf(string relative)
        {
            return XDocument.Load(SourceOf(relative)).Root!.Elements()
                .Where(x => x.Attribute(XamlNs + "Key") != null)
                .ToDictionary(x => (string)x.Attribute(XamlNs + "Key")!, x => x.Value.Trim());
        }

        [TestMethod]
        public void Each_density_file_replaces_only_keys_of_the_base_files_and_keeps_the_grid_and_the_floors()
        {
            var baseKeys = KeysOf(Path.Combine("Themes", "Fluent2", "Metrics.axaml"));
            foreach (var pair in KeysOf(Path.Combine("Themes", "DesignTokens.axaml"))) baseKeys[pair.Key] = pair.Value;

            foreach (var file in new[] { "Compact.axaml", "Comfortable.axaml" })
            {
                var keys = KeysOf(Path.Combine("Themes", "Density", file));
                Assert.IsTrue(keys.Count > 10, file);
                foreach (var pair in keys)
                {
                    Assert.IsTrue(baseKeys.ContainsKey(pair.Key), file + " has the key " + pair.Key + " that no base file has");
                    // The type size and the pointer target floor never change with the density
                    Assert.IsFalse(pair.Key.StartsWith("FontSize", StringComparison.Ordinal) || pair.Key.StartsWith("LineHeight", StringComparison.Ordinal) || pair.Key == "TargetMin", file + " " + pair.Key);
                    if (Regex.IsMatch(pair.Value, "^-?[0-9]+(,-?[0-9]+)*$") && !pair.Key.Contains("LineHeight", StringComparison.Ordinal) && !pair.Key.Contains("Radius", StringComparison.Ordinal) && pair.Key != "ItemPadding")
                        // Each size and each gap is on the 4 pixel grid. The item padding (ItemPadding) is the one exception: it is 1 px less than the grid, because the 1 px outline of the item adds the rest.
                        foreach (var number in pair.Value.Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)))
                            Assert.AreEqual(0d, Math.Abs(number) % 4, file + " " + pair.Key + " is " + pair.Value);
                }

                var control = double.Parse(keys["ControlHeight"], CultureInfo.InvariantCulture);
                Assert.AreEqual(control / 2, double.Parse(keys["ChipCornerRadius"], CultureInfo.InvariantCulture), file + ": a chip is a pill");
                Assert.AreEqual(0d, control % 4, file + ": the control height is on the 4 pixel grid");
                Assert.IsTrue(control >= 24, file);
            }
        }

        [TestMethod]
        public Task Each_step_sets_the_heights_the_radius_and_the_gaps_and_the_controls_follow()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var heights = new Dictionary<int, double>();
                foreach (var step in Steps)
                {
                    SetStep(window, viewModel, step.Index);

                    Assert.AreEqual(step.Control, Number("ControlHeight"), step.Name);
                    Assert.AreEqual(step.Control, Number("CheckBoxMinHeight"), step.Name);
                    Assert.AreEqual(step.Control, Number("MenuItemHeight"), step.Name);
                    Assert.AreEqual(step.Row, Number("RowHeight"), step.Name);
                    Assert.AreEqual(step.CommandBar, Number("CommandBarHeight"), step.Name);
                    Assert.AreEqual(step.StatusBar, Number("StatusBarHeight"), step.Name);
                    Assert.AreEqual(new CornerRadius(step.Radius), Radius("ControlCornerRadius"), step.Name);
                    Assert.AreEqual(new CornerRadius(step.Control / 2), Radius("ChipCornerRadius"), step.Name);
                    // Radius of the focus outline: the radius of the control plus 3 and plus 1
                    Assert.AreEqual(new CornerRadius(step.Radius + 3), Radius("FocusOuterRadius"), step.Name);
                    Assert.AreEqual(new CornerRadius(step.Radius + 1), Radius("FocusInnerRadius"), step.Name);
                    Assert.AreEqual(new CornerRadius(step.Control / 2 + 3), Radius("ChipFocusOuterRadius"), step.Name);
                    // The overlay radius, the type size and the pointer target do not depend on the density
                    Assert.AreEqual(new CornerRadius(8), Radius("OverlayCornerRadius"), step.Name);
                    Assert.AreEqual(14d, Number("FontSizeBody"), step.Name);
                    Assert.AreEqual(12d, Number("FontSizeCaption"), step.Name);
                    Assert.AreEqual(24d, Number("TargetMin"), step.Name);

                    // The controls and the bars in the open window follow the key at once
                    var button = window.GetVisualDescendants().OfType<Button>().First(x => x.Name == "RefreshButton" || x.Classes.Contains("accent"));
                    Assert.IsTrue(button.Bounds.Height >= step.Control - 0.5, step.Name + " button " + button.Bounds.Height);
                    var combo = window.FindControl<ComboBox>("ThemeBox")!;
                    Assert.AreEqual(step.Control, combo.Bounds.Height, 0.5, step.Name + " combo box");
                    Assert.AreEqual(step.Pad, combo.Padding.Left, step.Name + " combo box padding");
                    Assert.AreEqual(new Thickness(step.Pad, 0, 0, 0), combo.Padding, step.Name + " combo box padding");
                    Assert.AreEqual(step.Pad - 1, Thick("ItemPadding").Left, step.Name + " item padding");
                    Assert.AreEqual(step.CommandBar, window.FindControl<Control>("CommandBarRegion")!.Bounds.Height, 0.5, step.Name + " command bar");
                    Assert.AreEqual(step.StatusBar, window.FindControl<Control>("StatusBar")!.Bounds.Height, 0.5, step.Name + " status bar");
                    var rows = window.FindControl<ListBox>("ProgramList")!.GetVisualDescendants().OfType<ListBoxItem>()
                        .Where(x => x.DataContext is ApplicationRowViewModel && x.IsEffectivelyVisible).ToList();
                    Assert.IsTrue(rows.Count > 5, step.Name);
                    foreach (var row in rows)
                    {
                        Assert.IsTrue(row.Bounds.Height >= step.Row - 0.5, step.Name + " row " + row.Bounds.Height);
                        Assert.AreEqual(new CornerRadius(step.Radius), row.CornerRadius, step.Name + " row radius");
                    }

                    heights[step.Index] = rows[0].Bounds.Height;
                }

                Assert.IsTrue(heights[0] < heights[1] && heights[1] < heights[2], "the rows are lower at Compact and higher at Comfortable: " + string.Join(", ", heights.Values));
            });
        }

        [TestMethod]
        public Task A_change_of_the_step_needs_no_restart_and_Standard_gives_the_stock_values_back()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var combo = window.FindControl<ComboBox>("ThemeBox")!;
                var stock = combo.Bounds.Height;
                Assert.AreEqual(32, stock, 0.5);
                var list = window.FindControl<ListBox>("ProgramList")!;
                var stockRow = list.GetVisualDescendants().OfType<ListBoxItem>().First(x => x.DataContext is ApplicationRowViewModel).Bounds.Height;

                SetStep(window, viewModel, 2);
                Assert.AreEqual(36, combo.Bounds.Height, 0.5);
                SetStep(window, viewModel, 0);
                Assert.AreEqual(28, combo.Bounds.Height, 0.5);
                SetStep(window, viewModel, 1);

                Assert.AreEqual(stock, combo.Bounds.Height, 0.5);
                Assert.AreEqual(stockRow, list.GetVisualDescendants().OfType<ListBoxItem>().First(x => x.DataContext is ApplicationRowViewModel).Bounds.Height, 0.5);
                Assert.AreEqual(new CornerRadius(4), Radius("ControlCornerRadius"));
                Assert.AreEqual(0, Application.Current!.Resources.MergedDictionaries.Count(x => x != null) - 3, "the density dictionary was not removed");
            });
        }

        [TestMethod]
        public Task The_window_applies_the_saved_density_when_it_opens()
        {
            return _session!.DispatchSafe(() =>
            {
                var store = new Services.InMemorySettingsStore(new AppSettings { Density = DensityLevel.Comfortable });
                var viewModel = new MainWindowViewModel(new Services.FakeApplicationSource(Services.FakeApplicationSource.CreateDemoData()), null, store);
                var window = new MainWindow { DataContext = viewModel, Width = 1440, Height = 900 };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreEqual(36, Number("ControlHeight"));
                    Assert.AreEqual(2, window.FindControl<Slider>("DensitySlider")!.Value);
                }
                finally
                {
                    window.Close();
                    viewModel.DensityStep = 1;
                    // The next test opens its own window; it applies Standard again
                    AppDensity.Apply(Application.Current!, DensityLevel.Standard);
                }
            }, System.Threading.CancellationToken.None);
        }

        [TestMethod]
        public Task The_density_slider_has_a_name_a_value_text_and_works_with_the_keyboard()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var slider = window.FindControl<DensitySlider>("DensitySlider")!;
                Assert.IsTrue(slider.IsEffectivelyVisible);
                Assert.AreEqual(0, slider.Minimum);
                Assert.AreEqual(2, slider.Maximum);
                Assert.IsTrue(slider.IsSnapToTickEnabled, "discrete steps");
                Assert.AreEqual(1, slider.TickFrequency);
                Assert.AreEqual(1, slider.Value, "Standard is the default");

                var peer = ControlAutomationPeer.CreatePeerForElement(slider);
                Assert.AreEqual(Strings.Appearance_Density, peer.GetName());
                Assert.AreEqual(AutomationControlType.Slider, peer.GetAutomationControlType());
                var value = (IValueProvider)peer;
                Assert.AreEqual(Strings.Density_Standard, value.Value);
                var range = (IRangeValueProvider)peer;
                Assert.AreEqual(1, range.Value);

                slider.Focus(NavigationMethod.Tab);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(slider.IsFocused, "the slider takes the keyboard focus");

                window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(2, viewModel.DensityStep);
                Assert.AreEqual(Strings.Density_Comfortable, ((IValueProvider)peer).Value);
                Assert.AreEqual(36, Number("ControlHeight"));

                window.KeyPressQwerty(PhysicalKey.Home, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(0, viewModel.DensityStep);
                Assert.AreEqual(Strings.Density_Compact, ((IValueProvider)peer).Value);

                window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(2, viewModel.DensityStep);
                viewModel.DensityStep = 1;
            });
        }

        [TestMethod]
        public Task The_density_slider_keeps_its_value_text_and_its_steps_in_a_right_to_left_window()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var slider = window.FindControl<DensitySlider>("DensitySlider")!;
                var peer = ControlAutomationPeer.CreatePeerForElement(slider);
                try
                {
                    slider.FlowDirection = FlowDirection.RightToLeft;
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreEqual(FlowDirection.RightToLeft, slider.FlowDirection);
                    Assert.AreEqual(Strings.Density_Standard, ((IValueProvider)peer).Value);

                    slider.Focus(NavigationMethod.Tab);
                    Dispatcher.UIThread.RunJobs();

                    // The arrow keys keep the direction of the stock slider: the right arrow raises the value
                    window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreEqual(2, viewModel.DensityStep);
                    Assert.AreEqual(Strings.Density_Comfortable, ((IValueProvider)peer).Value);
                    Assert.AreEqual(36, Number("ControlHeight"));

                    window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
                    window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreEqual(0, viewModel.DensityStep);
                    Assert.AreEqual(Strings.Density_Compact, ((IValueProvider)peer).Value);
                    Assert.AreEqual(28, Number("ControlHeight"));
                }
                finally
                {
                    slider.FlowDirection = FlowDirection.LeftToRight;
                    viewModel.DensityStep = 1;
                    Dispatcher.UIThread.RunJobs();
                }
            });
        }

        [TestMethod]
        public Task Every_pointer_target_is_24_by_24_or_more_and_the_regions_fit_at_each_step_of_the_smallest_window()
        {
            return RunDemo(1040, 560, (window, viewModel, _) =>
            {
                viewModel.SelectedEntry = viewModel.VisibleRows[0];
                foreach (var step in Steps)
                {
                    SetStep(window, viewModel, step.Index);
                    var targets = window.GetVisualDescendants()
                        .Where(x => x is Button or CheckBox or ToggleSwitch or ComboBox or TextBox or Slider)
                        .Cast<Control>()
                        .Where(x => x.TemplatedParent == null && x.IsEffectivelyVisible && x.Bounds.Width > 0)
                        .ToList();
                    Assert.IsTrue(targets.Count > 30, step.Name);
                    foreach (var target in targets)
                        Assert.IsTrue(target.Bounds.Width >= 24 && target.Bounds.Height >= 24,
                            step.Name + " " + target.GetType().Name + " " + target.Name + " is " + target.Bounds.Width + " by " + target.Bounds.Height);

                    var bounds = new Rect(0, 0, window.Bounds.Width, window.Bounds.Height);
                    foreach (var name in new[] { "FilterPane", "ListCard", "DetailsPane", "CommandBarRegion", "StatusBar" })
                    {
                        var rect = RectIn(window, window.FindControl<Control>(name)!);
                        Assert.IsTrue(rect.Left >= -0.5 && rect.Right <= bounds.Width + 0.5 && rect.Bottom <= bounds.Height + 0.5, step.Name + " " + name + " " + rect);
                    }

                    // The command bar shows each command that it showed before: none is pushed out of the bar
                    var bar = RectIn(window, window.FindControl<Control>("CommandBarRegion")!);
                    foreach (var button in window.FindControl<Control>("CommandBarRegion")!.GetVisualDescendants().OfType<Button>().Where(x => x.IsEffectivelyVisible && x.Bounds.Width > 0))
                    {
                        var rect = RectIn(window, button);
                        Assert.IsTrue(rect.Left >= bar.Left - 0.5 && rect.Right <= bar.Right + 0.5, step.Name + " command " + button.Name + " " + rect + " in " + bar);
                    }

                    // The settings pane scrolls, and its last row (the density slider) is reachable
                    var slider = window.FindControl<DensitySlider>("DensitySlider")!;
                    slider.BringIntoView();
                    Dispatcher.UIThread.RunJobs();
                    var pane = RectIn(window, window.FindControl<Control>("FilterPane")!);
                    var at = RectIn(window, slider);
                    Assert.IsTrue(at.Top >= pane.Top - 0.5 && at.Bottom <= pane.Bottom + 0.5, step.Name + " the slider " + at + " in " + pane);
                }

                viewModel.DensityStep = 1;
            });
        }

        [TestMethod]
        public async Task No_text_is_cut_at_each_step_in_any_language()
        {
            RequireRealFont();
            var failures = new List<string>();
            foreach (var culture in StringsTests.Cultures)
            {
                foreach (var step in Steps)
                {
                    await InCulture(culture, () => RunDemo(1440, 900, (window, viewModel, _) =>
                    {
                        SetStep(window, viewModel, step.Index);
                        failures.AddRange(CutTexts(window, culture + " " + step.Name));
                    }));
                    await InCulture(culture, () => RunDemo(1040, 560, (window, viewModel, _) =>
                    {
                        SetStep(window, viewModel, step.Index);
                        failures.AddRange(CutTexts(window, culture + " " + step.Name + " narrow"));
                        // The name of the level and the label of the setting fit their row
                        foreach (var name in new[] { "DensityLabel", "DensityValue" })
                        {
                            var text = window.FindControl<TextBlock>(name)!;
                            var needed = new Avalonia.Media.FormattedText(text.Text!, CultureInfo.CurrentUICulture, text.FlowDirection,
                                new Avalonia.Media.Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize, null).Width;
                            if (needed > text.Bounds.Width + 0.5)
                                failures.Add(culture + " " + step.Name + " " + name + " '" + text.Text + "' needs " + Math.Round(needed) + ", has " + Math.Round(text.Bounds.Width));
                        }
                    }));
                }
            }

            Assert.AreEqual(0, failures.Count, Environment.NewLine + string.Join(Environment.NewLine, failures));
        }
    }
}
