using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The display scale matrix (DESIGN.md, section 9). The main window with the demo data and each dialog, at the
    ///     scales 1, 1.25, 1.5 and 2, at each density level, in the themes light, dark and the two contrast themes,
    ///     at 1040 x 560 and at 1440 x 900. The scale is the render scaling of the headless window, not a transform.
    ///     Without BCU_DESIGN_SHOTS the run checks the layout with the headless drawing. With it the run uses the real
    ///     font and the real drawing and adds the checks of the text and of the pixels, and it writes the measured
    ///     numbers and the frames to the folder.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static readonly double[] MatrixScales = { 1, 1.25, 1.5, 2 };

        private static readonly (string Name, int Step)[] MatrixDensities = { ("Compact", 0), ("Standard", 1), ("Comfortable", 2) };

        private static readonly (double Width, double Height)[] MatrixSizes = { (1040, 560), (1440, 900) };

        /// <summary>The main window, and the five dialogs of the flow and of the commands. The settings are the pane of the window, scrolled to its end.</summary>
        private static readonly string[] MatrixScreens = { "main", "settings", "confirm", "progress", "results", "leftovers", "about", "startup", "startup-confirm", "hunter", "hunter-found", "hunter-nomatch", "hunter-failed", "hunter-list", "easy", "easy-confirm", "easy-leftovers" };

        private static MainState ScreenState(string screen)
        {
            static MainState Named(string name) => MainStates(full: true).First(x => x.Name == name);
            return screen switch
            {
                "main" => Named("row-selected"),
                "confirm" => Named("dialog-confirm-options"),
                "progress" => Named("dialog-progress"),
                "results" => Named("dialog-results-error"),
                "leftovers" => Named("dialog-leftovers"),
                "easy" => Named("easy-main"),
                "easy-confirm" => Named("easy-confirm"),
                "easy-leftovers" => Named("easy-leftovers"),
                "about" => Named("tool-about"),
                "startup" => ListViewStates().First(x => x.Name == "dialog-startup"),
                "startup-confirm" => ListViewStates().First(x => x.Name == "dialog-startup-confirm"),
                "settings" => new MainState("settings", (window, _, _) =>
                {
                    // The settings are the pane at the left: the end of it holds the Appearance group with the theme and the density
                    var viewer = window.FindControl<Control>("FilterPane")!.GetVisualDescendants().OfType<ScrollViewer>().First();
                    window.UpdateLayout();
                    viewer.Offset = new Vector(0, viewer.Extent.Height);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    OpenCombo(window, "ThemeBox");
                }),
                _ => throw new ArgumentOutOfRangeException(nameof(screen), screen, null)
            };
        }

        private static bool IsDialogScreen(string screen) => screen is "confirm" or "progress" or "results" or "leftovers" or "about" or "startup" or "startup-confirm" or "easy-confirm" or "easy-leftovers";

        /// <summary>Lets the tree and the drawing catch up with a change, without the wait of Settle().</summary>
        private static void Settle(int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }

            Dispatcher.UIThread.RunJobs();
        }

        private static string CaseName(string theme, double scale, string density, double width, double height, string screen)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0} {1:0}% {2} {3:0}x{4:0} {5}", theme, scale * 100, density, width, height, screen);
        }

        /// <summary>
        ///     Opens the window in one case of the matrix and runs the checks. With pixels the frames are real; the
        ///     first frame of the case (nothing has the focus) is saved to the folder when it is given.
        /// </summary>
        private static Task RunScaleCase(string theme, double scale, (string Name, int Step) density, double width, double height, string screen,
            bool pixels, string? folder, ScaleReport report, TextSizeLevel textSize = TextSizeLevel.Standard, string? tag = null)
        {
            if (IsHunterScreen(screen)) return RunHunterCase(theme, scale, density, screen, pixels, folder, report, textSize, tag);
            return _session!.DispatchSafe(() =>
            {
                var where = CaseName(theme, scale, density.Name, width, height, screen) + (textSize == TextSizeLevel.Standard ? "" : " text " + textSize) + (tag == null ? "" : " " + tag);
                var state = ScreenState(screen);
                var service = new FakeUninstallService();
                var data = FakeApplicationSource.CreateDemoData();
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(FakeApplicationSource.CreateDemoData()), service, null, new FakeApplicationTools(),
                    new FakeApplicationActions { Known = data }, new FakeWindowPicker(), new UninstallListFilterService(), new FakeFilePicker { OpenPath = @"C:\Lists\not-there.bcul" }, new FakeStartupSystem());
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel, Width = width, Height = height };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    ApplyCaptureTheme(theme);
                    viewModel.DensityStep = density.Step;
                    viewModel.SelectedTextSize = viewModel.TextSizeOptions.First(x => x.Value == textSize);
                    DisplayScale.Apply(window, scale);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    state.Arrange(window, viewModel, service);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    Settle(3);
                    report.Windows++;

                    FramePixels? Capture()
                    {
                        if (!pixels) return null;
                        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                        Dispatcher.UIThread.RunJobs();
                        using var frame = window.CaptureRenderedFrame();
                        Assert.IsNotNull(frame, where + ": the window was not drawn");
                        var result = new FramePixels(frame!, scale);
                        Assert.AreEqual((int)Math.Round(width * scale), result.Width, where + ": the frame has the size of the scale");
                        return result;
                    }

                    Assert.AreEqual(scale, window.RenderScaling, 0.0001, where);
                    Assert.AreEqual(width, window.Bounds.Width, 0.5, where);
                    var dialog = IsDialogScreen(screen);
                    if (dialog) Assert.IsTrue(window.GetVisualDescendants().OfType<Control>().Any(x => DialogRegions.Contains(x.Name) && x.IsEffectivelyVisible), where + ": the dialog is not open");

                    CheckTargets(window, where, report);
                    CheckClipped(window, where, report, pixels);
                    if (pixels) CheckCutText(window, where, report);

                    var first = Capture();
                    if (first != null)
                    {
                        if (folder != null)
                        {
                            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                            using var frame = window.CaptureRenderedFrame();
                            frame!.Save(Path.Combine(folder, FileName("scale", theme, scale, width, height, screen + "-" + density.Name.ToLowerInvariant())));
                        }

                        CheckTextContrast(window, where, report, first);
                        CheckComponentContrast(window, where, report, first);
                    }

                    // An open list holds the focus, so the keyboard focus of the regions is checked with the list closed
                    if (screen == "settings")
                    {
                        window.FindControl<ComboBox>("ThemeBox")!.IsDropDownOpen = false;
                        Settle(2);
                    }

                    CheckFocusSemantics(window, where, report, dialog, pixels ? Capture : null);

                    // A run that waits at its gate is let go, so that the window can close
                    service.RunGate?.TrySetResult(true);
                    viewModel.CancelLookup();
                    // ... and the run ends before the window closes, so that nothing of it runs against a closed window
                    for (var i = 0; i < 100 && viewModel.Flow.IsBusy; i++)
                    {
                        Thread.Sleep(20);
                        Dispatcher.UIThread.RunJobs();
                    }

                    Dispatcher.UIThread.RunJobs();
                }
                finally
                {
                    window.Close();
                    ResetCaptureTheme();
                    AppDensity.Apply(Application.Current!, DensityLevel.Standard);
                    AppTextSize.Apply(Application.Current!, TextSizeLevel.Standard);
                }
            }, CancellationToken.None);
        }

        /// <summary>The numbers of a run: the worst value of each check, with the case and the element, and the number of the cases.</summary>
        private static string Summarize(ScaleReport report)
        {
            var text = new StringBuilder();
            text.AppendLine("windows: " + report.Windows + ", failures: " + report.Failures.Count);
            text.AppendLine("check | worst value | limit | where | element");
            foreach (var group in report.Measures.GroupBy(x => x.Check).OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                var worst = group.OrderBy(x => x.Value).First();
                text.AppendLine(string.Join(" | ", group.Key, Num(worst.Value), Num(worst.Limit), worst.Where, worst.Element));
            }

            return text.ToString();
        }

        private static string FailureText(IEnumerable<string> failures)
        {
            // The same defect at many scales is one line with a count of the cases: the text after the first bar names the check
            var groups = failures.GroupBy(x => string.Join(" | ", x.Split(" | ").Skip(1).Take(2).Select(p => System.Text.RegularExpressions.Regex.Replace(p, @"[0-9.]+", "#")))).ToList();
            var lines = groups.Select(x => x.Count() + "x " + x.First()).ToList();
            return string.Join(Environment.NewLine, lines.Take(80)) + (lines.Count > 80 ? Environment.NewLine + "... " + (lines.Count - 80) + " more kinds" : "");
        }

        private static void WriteMatrixFiles(string folder, string name, ScaleReport report)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "scale-check-" + name + "-summary.txt"), Summarize(report));
            File.WriteAllLines(Path.Combine(folder, "scale-check-" + name + "-failures.txt"), report.Failures);
            File.WriteAllLines(Path.Combine(folder, "scale-check-" + name + "-measures.csv"),
                new[] { "where;check;value;limit;element" }.Concat(report.Measures.Select(x => string.Join(";", x.Where, x.Check, Num(x.Value), Num(x.Limit), x.Element.Replace(';', ',')))));
        }

        private static async Task RunMatrix(string theme, bool pixels, string? folder, IEnumerable<double> scales, IEnumerable<(string Name, int Step)> densities,
            IEnumerable<(double Width, double Height)> sizes, IEnumerable<string> screens)
        {
            var report = new ScaleReport();
            if (folder != null) Directory.CreateDirectory(folder);
            foreach (var scale in scales)
                foreach (var density in densities)
                    foreach (var size in sizes)
                        foreach (var screen in screens)
                        {
                            if (SkipHunterRepeat(screen, size, sizes)) continue;
                            try
                            {
                                await RunScaleCase(theme, scale, density, size.Width, size.Height, screen, pixels, folder, report);
                            }
                            catch (Exception exception) when (exception is not AssertFailedException)
                            {
                                throw new InvalidOperationException("Case " + CaseName(theme, scale, density.Name, size.Width, size.Height, screen) + " after " + report.Windows + " windows", exception);
                            }
                        }

            if (folder != null) WriteMatrixFiles(folder, theme, report);
            Assert.AreEqual(0, report.Failures.Count, theme + ": " + report.Failures.Count + " failures in " + report.Windows + " windows" + Environment.NewLine + FailureText(report.Failures));
        }

        // ---- The outline of a check box in a row ----

        [TestMethod]
        public Task A_pressed_or_disabled_unchecked_box_in_a_row_with_the_pointer_keeps_its_stock_outline_in_light_and_dark()
        {
            return RunDemo(1440, 900, (window, _, _) =>
            {
                foreach (var theme in new[] { "light", "dark" })
                {
                    ApplyCaptureTheme(theme);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    var box = window.GetVisualDescendants().OfType<CheckBox>().First(x => x.IsChecked == false && x.FindAncestorOfType<ListBoxItem>() != null && x.IsEffectivelyVisible);
                    var row = box.FindAncestorOfType<ListBoxItem>()!;
                    var outline = Part<Border>(box, "NormalRectangle");
                    var rowPseudo = (IPseudoClasses)row.Classes;
                    var boxPseudo = (IPseudoClasses)box.Classes;
                    rowPseudo.Set(":pointerover", true);
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreEqual(ResourceColor(window, "ControlStrongStrokeColorOnHighlightBrush"), ColorOf(outline.BorderBrush), theme + ": rest box in a row with the pointer");
                    boxPseudo.Set(":pressed", true);
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreEqual(ResourceColor(window, "ControlStrongStrokeColorDisabledBrush"), ColorOf(outline.BorderBrush), theme + ": pressed box in a row with the pointer");
                    boxPseudo.Set(":pressed", false);
                    box.IsEnabled = false;
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreEqual(ResourceColor(window, "ControlStrongStrokeColorDisabledBrush"), ColorOf(outline.BorderBrush), theme + ": disabled box in a row with the pointer");
                    box.IsEnabled = true;
                    rowPseudo.Set(":pointerover", false);
                }
            });
        }

        // ---- The scale itself ----

        [DataTestMethod]
        [DataRow(1d)]
        [DataRow(1.25d)]
        [DataRow(1.5d)]
        [DataRow(2d)]
        public Task The_window_runs_at_the_render_scaling_and_keeps_its_size_in_logical_pixels(double scale)
        {
            return RunDemo(1040, 560, (window, _, _) =>
            {
                DisplayScale.Apply(window, scale);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.AreEqual(scale, window.RenderScaling, 0.0001);
                Assert.AreEqual(new Size(1040, 560), window.ClientSize);
                // The layout rounds to device pixels: the bounds of the command bar are a whole number of device pixels
                var bar = window.FindControl<Control>("CommandBarRegion")!;
                var device = bar.Bounds.Height * scale;
                Assert.AreEqual(Math.Round(device), device, 0.001, "the command bar is " + bar.Bounds.Height + " high at the scale " + scale);
                var top = bar.TranslatePoint(default, window)!.Value.Y * scale;
                Assert.AreEqual(Math.Round(top), top, 0.001, "the command bar starts at " + top);
            });
        }

        [TestMethod]
        public Task The_frame_has_the_size_of_the_scale_in_device_pixels()
        {
            return RunDemo(1040, 560, (window, _, _) =>
            {
                if (!DesignCaptureSettings.IsRequested) Assert.Inconclusive("The headless drawing makes no frame. Set " + DesignCaptureSettings.Variable + " for this check.");
                DisplayScale.Apply(window, 1.5);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Settle(3);
                using var frame = window.CaptureRenderedFrame();
                Assert.AreEqual(new PixelSize(1560, 840), frame!.PixelSize);
            });
        }

        [TestMethod]
        public void Contrast_math_gives_the_known_ratios()
        {
            Assert.AreEqual(21d, ContrastMath.Ratio(Colors.Black, Colors.White), 0.001);
            Assert.AreEqual(1d, ContrastMath.Ratio(Colors.White, Colors.White), 0.001);
            // #767676 on white is the lowest gray that has 4.5:1
            Assert.AreEqual(4.54, ContrastMath.Ratio(Color.Parse("#767676"), Colors.White), 0.01);
            // 60% black over white is #666666 (a rounded 0.4 * 255 = 102)
            Assert.AreEqual(Color.Parse("#666666"), ContrastMath.Over(Colors.Black, 0.6, Colors.White));
            // The opacity of the brush counts with the alpha of the color
            Assert.AreEqual(Color.Parse("#7F7F7F"), ContrastMath.Over(Color.FromArgb(128, 0, 0, 0), 1, Colors.White), "a half transparent black over white");
        }

        // ---- The layout matrix: runs in each test run, with the headless drawing ----

        [TestMethod]
        public async Task Layout_matrix_without_cut_content_at_each_scale_and_density_in_each_theme()
        {
            // The headless drawing gives each letter the same width, so only the layout is checked here: the targets, the
            // clipped content and the focus outline of the keyboard. The real font and the pixels run with BCU_DESIGN_SHOTS.
            if (DesignCaptureSettings.IsRequested) Assert.Inconclusive("With " + DesignCaptureSettings.Variable + " the matrix tests below run the same cases with the real font.");
            foreach (var theme in CaptureThemes)
                await RunMatrix(theme, false, null, MatrixScales, MatrixDensities, MatrixSizes, MatrixScreens);
        }

        // ---- The full matrix: the real font and the pixels (BCU_DESIGN_SHOTS) ----

        private static async Task RunFullMatrix(string theme)
        {
            RequireRealFont();
            var root = DesignCaptureSettings.Folder!;
            await RunMatrix(theme, true, Path.Combine(root, "scale"), MatrixScales, MatrixDensities, MatrixSizes, MatrixScreens);
        }

        [TestMethod]
        public Task Display_scale_matrix_light() => RunFullMatrix("light");

        [TestMethod]
        public Task Display_scale_matrix_dark() => RunFullMatrix("dark");

        [TestMethod]
        public Task Display_scale_matrix_high_contrast_Aquatic() => RunFullMatrix("hc-aquatic");

        [TestMethod]
        public Task Display_scale_matrix_high_contrast_Desert() => RunFullMatrix("hc-desert");
    }
}
