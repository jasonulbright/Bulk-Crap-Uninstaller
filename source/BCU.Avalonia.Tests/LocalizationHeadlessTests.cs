using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The main window in other languages: the texts, the flow direction, and no label that the window cuts.
    ///     The headless drawing has no real font, so the width of a text is only a guide there. A run with
    ///     BCU_DESIGN_SHOTS set uses the real font (see DESIGN.md).
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        /// <summary>The parts of the window that hold text of the program (not the data of the list).</summary>
        private static readonly string[] TextRegions = { "CommandBarRegion", "FilterPane", "StatusBar", "TitleBar", "ViewBar", "ColumnHeaders", "DetailsPane", "FlowDialog", "ToolDialog", "HunterSurface", "HunterListSurface" };

        private static async Task InCulture(string culture, Func<Task> run)
        {
            var previous = CultureInfo.DefaultThreadCurrentUICulture;
            CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo(culture);
            try
            {
                await run();
            }
            finally
            {
                CultureInfo.DefaultThreadCurrentUICulture = previous;
            }
        }

        /// <summary>
        ///     The texts of the regions that a window cuts: a text that is wider than its region, a text that ends
        ///     with an ellipsis, and a text that leaves the window. Each entry names the control and the culture.
        /// </summary>
        internal static List<string> CutTexts(Window window, string culture)
        {
            var found = new List<string>();
            foreach (var regionName in TextRegions)
            {
                var region = window.FindControl<Control>(regionName);
                if (region == null || !region.IsEffectivelyVisible) continue;
                var regionRect = RectIn(window, region);
                foreach (var text in region.GetVisualDescendants().OfType<TextBlock>().Where(x => x.IsEffectivelyVisible && !string.IsNullOrWhiteSpace(x.Text)))
                {
                    if (text.Classes.Contains("icon")) continue;
                    // The status text of the list ends with an ellipsis by design; it has a tooltip and a live region
                    if (text.Name == "StatusLabel") continue;
                    var rect = RectIn(window, text);
                    var name = culture + " " + regionName + " '" + text.Text + "'";
                    if (rect.Left < regionRect.Left - 0.5 || rect.Right > regionRect.Right + 0.5)
                        found.Add(name + " leaves its region (" + Math.Round(rect.Left) + ".." + Math.Round(rect.Right) + " of " + Math.Round(regionRect.Left) + ".." + Math.Round(regionRect.Right) + ")");
                    if (text.TextWrapping == TextWrapping.NoWrap)
                    {
                        var needed = new FormattedText(text.Text!, CultureInfo.CurrentUICulture, text.FlowDirection,
                            new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize, null).Width;
                        if (needed > text.Bounds.Width + 0.5)
                            found.Add(name + " is cut: needs " + Math.Round(needed) + ", has " + Math.Round(text.Bounds.Width));
                    }
                }
            }

            // The state text of each switch is the word of the tested culture. It is set when the window loads, so a
            // culture that is set later than the start of the application reaches it. It must fit its column.
            foreach (var toggle in window.GetVisualDescendants().OfType<ToggleSwitch>().Where(x => x.IsEffectivelyVisible))
            {
                if (!Equals(toggle.OnContent, Strings.Switch_On) || !Equals(toggle.OffContent, Strings.Switch_Off))
                    found.Add(culture + " switch '" + toggle.Name + "' has the state text '" + toggle.OffContent + "' and not '" + Strings.Switch_Off + "'");
                foreach (var state in toggle.GetVisualDescendants().OfType<ContentPresenter>().Where(x => x.Name is "PART_OnContentPresenter" or "PART_OffContentPresenter" && x.IsEffectivelyVisible))
                    if (state.Child is TextBlock text && !string.IsNullOrWhiteSpace(text.Text))
                    {
                        var needed = new FormattedText(text.Text!, CultureInfo.CurrentUICulture, text.FlowDirection,
                            new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize, null).Width;
                        if (needed > state.Bounds.Width + 0.5) found.Add(culture + " switch state text '" + text.Text + "' is cut: needs " + Math.Round(needed) + ", has " + Math.Round(state.Bounds.Width));
                    }
            }

            // A label of the filter pane may use two lines: the second line must not end in an ellipsis that hides words
            foreach (var label in window.GetVisualDescendants().OfType<TextBlock>().Where(x => x.IsEffectivelyVisible && x.Classes.Contains("wrap") && !string.IsNullOrWhiteSpace(x.Text)))
                if (label.TextLayout.TextLines.Any(x => x.HasCollapsed))
                    found.Add(culture + " label '" + label.Text + "' needs more than two lines");

            // The badges of the rows (the state of the certificate) have a fixed column: their text must fit
            foreach (var row in (window.FindControl<ListBox>("ProgramList")?.GetVisualDescendants() ?? Enumerable.Empty<Visual>()).OfType<ListBoxItem>().Where(x => x.IsEffectivelyVisible).Take(40))
            {
                foreach (var text in row.GetVisualDescendants().OfType<TextBlock>().Where(x => x.IsEffectivelyVisible && !string.IsNullOrWhiteSpace(x.Text)
                             && x.GetVisualAncestors().OfType<Border>().Any(b => b.Classes.Contains("badge"))))
                {
                    var needed = new FormattedText(text.Text!, CultureInfo.CurrentUICulture, text.FlowDirection,
                        new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize, null).Width;
                    if (needed > text.Bounds.Width + 0.5) found.Add(culture + " badge '" + text.Text + "' is cut: needs " + Math.Round(needed) + ", has " + Math.Round(text.Bounds.Width));
                }
            }

            return found;
        }

        private static Rect RectIn(Visual root, Visual control)
        {
            var origin = control.TranslatePoint(new Point(0, 0), root) ?? default;
            var end = control.TranslatePoint(new Point(control.Bounds.Width, control.Bounds.Height), root) ?? default;
            return new Rect(new Point(Math.Min(origin.X, end.X), Math.Min(origin.Y, end.Y)), new Point(Math.Max(origin.X, end.X), Math.Max(origin.Y, end.Y)));
        }

        [TestMethod]
        [DataRow("ar", FlowDirection.RightToLeft)]
        [DataRow("ja", FlowDirection.LeftToRight)]
        [DataRow("de", FlowDirection.LeftToRight)]
        [DataRow("ru", FlowDirection.LeftToRight)]
        public Task The_window_shows_the_texts_and_the_flow_direction_of_the_culture(string culture, FlowDirection direction)
        {
            return InCulture(culture, () => RunDemo(1440, 900, (window, _, _) =>
            {
                Assert.AreEqual(direction, window.FlowDirection);
                var expected = Strings.ResourceManager.GetString("Command_Reload", new CultureInfo(culture));
                Assert.AreNotEqual(Strings.ResourceManager.GetString("Command_Reload", CultureInfo.InvariantCulture), expected);
                var texts = window.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text).ToList();
                Assert.IsTrue(texts.Contains(expected), "the reload command does not show '" + expected + "'");
                Assert.IsFalse(texts.Contains(Strings.ResourceManager.GetString("Toggle_HideMicrosoft", CultureInfo.InvariantCulture)));
                Assert.AreEqual(Strings.ResourceManager.GetString("App_Title", new CultureInfo(culture)), window.Title);
            }));
        }

        [TestMethod]
        public Task The_window_in_English_is_left_to_right()
        {
            return InCulture("en-US", () => RunDemo(1440, 900, (window, _, _) => Assert.AreEqual(FlowDirection.LeftToRight, window.FlowDirection)));
        }

        [TestMethod]
        public Task Right_to_left_mirrors_the_three_regions()
        {
            return InCulture("ar", () => RunDemo(1440, 900, (window, _, _) =>
            {
                var pane = RectIn(window, window.FindControl<Control>("FilterPane")!);
                var details = RectIn(window, window.FindControl<Control>("DetailsPane")!);
                var list = RectIn(window, window.FindControl<Control>("ListCard")!);
                // The filter pane is the first region, so it is at the right. The details pane is at the left.
                Assert.IsTrue(pane.Left > list.Right - 1, "pane " + pane + " list " + list);
                Assert.IsTrue(details.Right < list.Left + 1, "details " + details + " list " + list);
                Assert.AreEqual(1440, pane.Right, 20);
                Assert.IsTrue(window.Bounds.Width >= 1000);
            }));
        }

        /// <summary>
        ///     The strict check needs the real font. The headless drawing gives each letter the same width, so the
        ///     result of this check there says nothing. Run it with BCU_DESIGN_SHOTS set (see DESIGN.md).
        /// </summary>
        private static void RequireRealFont()
        {
            if (!DesignCaptureSettings.IsRequested)
                Assert.Inconclusive("Set " + DesignCaptureSettings.Variable + " to run this check with the real font.");
        }

        [TestMethod]
        public async Task No_text_of_the_main_window_is_cut_in_Arabic_Japanese_and_German_at_both_sizes()
        {
            RequireRealFont();
            var failures = new List<string>();
            foreach (var culture in new[] { "ar", "ja", "de" })
            {
                await InCulture(culture, () => RunDemo(1440, 900, (window, _, _) => failures.AddRange(CutTexts(window, culture + " 1440x900"))));
                await InCulture(culture, () => RunDemo(1040, 560, (window, _, _) => failures.AddRange(CutTexts(window, culture + " 1040x560"))));
            }

            Assert.AreEqual(0, failures.Count, Environment.NewLine + string.Join(Environment.NewLine, failures));
        }

        [TestMethod]
        public async Task No_text_of_the_main_window_is_cut_in_any_language()
        {
            RequireRealFont();
            var failures = new List<string>();
            foreach (var culture in StringsTests.Cultures)
            {
                await InCulture(culture, () => RunDemo(1440, 900, (window, _, _) => failures.AddRange(CutTexts(window, culture))));
                await InCulture(culture, () => RunDemo(1040, 560, (window, _, _) => failures.AddRange(CutTexts(window, culture + " narrow"))));
            }

            Assert.AreEqual(0, failures.Count, Environment.NewLine + string.Join(Environment.NewLine, failures));
        }

        [TestMethod]
        public async Task No_text_of_the_confirmation_dialog_is_cut_in_any_language()
        {
            RequireRealFont();
            var failures = new List<string>();
            foreach (var culture in StringsTests.Cultures)
            {
                await InCulture(culture, () => RunDemo(1440, 900, (window, viewModel, _) =>
                {
                    OpenConfirm(viewModel);
                    Dispatcher.UIThread.RunJobs();
                    Assert.IsTrue(window.FindControl<Control>("FlowDialog")!.IsEffectivelyVisible, culture);
                    failures.AddRange(CutTexts(window, culture + " dialog"));
                    foreach (var text in window.FindControl<Control>("FlowDialog")!.GetVisualDescendants().OfType<TextBlock>()
                                 .Where(x => x.IsEffectivelyVisible && x.TextWrapping != TextWrapping.NoWrap && !string.IsNullOrWhiteSpace(x.Text)))
                    {
                        // A text that wraps keeps the height that it needs
                        text.Measure(new Size(text.Bounds.Width, double.PositiveInfinity));
                        if (text.DesiredSize.Height > text.Bounds.Height + 0.5)
                            failures.Add(culture + " dialog '" + text.Text + "' is " + text.Bounds.Height + " high and needs " + text.DesiredSize.Height);
                    }
                }));
            }

            Assert.AreEqual(0, failures.Count, Environment.NewLine + string.Join(Environment.NewLine, failures));
        }

        [TestMethod]
        public async Task The_regions_stay_inside_the_window_in_each_language()
        {
            // True with each font: the width of a region does not depend on its text
            foreach (var culture in StringsTests.Cultures)
            {
                await InCulture(culture, () => RunDemo(1040, 560, (window, _, _) =>
                {
                    var bounds = new Rect(0, 0, window.Bounds.Width, window.Bounds.Height);
                    foreach (var name in new[] { "FilterPane", "ListCard", "DetailsPane", "CommandBarRegion", "StatusBar" })
                    {
                        var rect = RectIn(window, window.FindControl<Control>(name)!);
                        Assert.IsTrue(rect.Left >= -0.5 && rect.Right <= bounds.Width + 0.5 && rect.Bottom <= bounds.Height + 0.5, culture + " " + name + " " + rect);
                    }
                }));
            }
        }

        [TestMethod]
        [DataRow("ar", FlowDirection.RightToLeft)]
        [DataRow("de", FlowDirection.LeftToRight)]
        public Task Menus_and_flyouts_follow_the_flow_direction_and_stay_inside_the_window(string culture, FlowDirection direction)
        {
            return InCulture(culture, () => RunDemo(1440, 900, (window, viewModel, _) =>
            {
                viewModel.SelectedEntry = viewModel.VisibleRows.First(x => x.Info.ProductCode.Length > 0 && !x.Info.IsProtected);
                Dispatcher.UIThread.RunJobs();
                foreach (var name in new[] { "MoreButton", "ViewOptionsButton" })
                {
                    var button = window.FindControl<Button>(name)!;
                    button.Flyout!.ShowAt(button);
                    Dispatcher.UIThread.RunJobs();
                    var presenter = window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().Cast<Control>().FirstOrDefault(x => x.IsEffectivelyVisible);
                    Assert.IsNotNull(presenter, culture + " " + name + ": the flyout is not in the window");
                    Assert.AreEqual(direction, presenter!.FlowDirection, culture + " " + name);
                    var rect = RectIn(window, presenter);
                    Assert.IsTrue(rect.Left >= -0.5 && rect.Right <= window.Bounds.Width + 0.5 && rect.Bottom <= window.Bounds.Height + 0.5,
                        culture + " " + name + " flyout " + rect + " in a window of " + window.Bounds.Size);
                    button.Flyout!.Hide();
                    Dispatcher.UIThread.RunJobs();
                }
            }));
        }

        /// <summary>
        ///     Captures of the main window and of the confirmation dialog in other languages, light theme at 100%.
        ///     The folder is BCU_DESIGN_SHOTS and gets a subfolder for each culture. BCU_LOCALE_SHOTS gives the
        ///     cultures, for example "de,ja,ar,ru" (the default). Run it alone:
        ///     dotnet test --filter Name=Capture_localized_screens. The captures are not committed.
        /// </summary>
        [TestMethod]
        public async Task Capture_localized_screens()
        {
            var folder = DesignCaptureSettings.Folder;
            if (folder == null) Assert.Inconclusive("Set " + DesignCaptureSettings.Variable + " to a folder to make the captures.");
            var cultures = (Environment.GetEnvironmentVariable("BCU_LOCALE_SHOTS") ?? "de,ja,ar,ru").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var states = MainStates(full: true).Concat(ListViewStates())
                .Where(x => x.Name is "rest" or "row-selected" or "dialog-confirm" or "menu-more-open" or "view-options-menu")
                .GroupBy(x => x.Name).Select(x => x.First()).OrderBy(x => x.Name != "rest").ToList();
            foreach (var culture in cultures)
            {
                var target = System.IO.Path.Combine(folder!, culture);
                System.IO.Directory.CreateDirectory(target);
                await InCulture(culture, async () =>
                {
                    foreach (var state in states) await CaptureMain(target, "light", 1440, 900, 1, state);
                    await CaptureMain(target, "light", 1040, 560, 1, states[0]);
                });
            }
        }
    }
}
