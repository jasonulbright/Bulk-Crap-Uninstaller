using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The long paths of the leftover window wrap in the row and are not cut (upstream issue 634). The row keeps
    ///     the minimum height of DESIGN.md and grows only as far as its text needs. The tooltip and the accessible
    ///     name of a path give the full path.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static readonly string[] LongPaths =
        {
            @"C:\Program Files\Short\a.dll",
            @"C:\Users\someone\AppData\Local\Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalCache\Local\Microsoft\Windows\Caches\cversions.2.db",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\{8F5C3B5D-2F6A-4C7D-9E1B-0A1B2C3D4E5F}\InstallProperties\Very.Long.Value.Name",
            @"C:\ProgramData\" + new string('x', 180),
            "\\\\server\\share\\" + string.Concat(Enumerable.Repeat("department\\project-archive\\", 8)) + "file.dat"
        };

        private static LeftoverScanResult LongLeftovers() => new(LongPaths.Select((path, i) => new LeftoverItem
        {
            Path = path,
            Application = "Git",
            Kind = i == 2 ? "Registry key" : "Folder",
            Confidence = LeftoverConfidence.VeryGood
        }).ToList());

        /// <summary>The wrapped path texts of a leftover list or of the results: one entry for each row.</summary>
        private static List<TextBlock> PathTexts(MainWindow window, string name) =>
            window.GetVisualDescendants().OfType<TextBlock>().Where(x => x.Name == name && x.IsEffectivelyVisible).ToList();

        /// <summary>The failures of the path rows in one open dialog: a line that is wider than its text block, a row that is taller or shorter than its rule, a wrong tooltip or name.</summary>
        private static List<string> CheckPathRows(MainWindow window, string name, string where, double rowHeight)
        {
            var failures = new List<string>();
            var texts = PathTexts(window, name);
            if (texts.Count != LongPaths.Length) failures.Add(where + ": " + texts.Count + " rows and not " + LongPaths.Length);
            var dialog = window.FindControl<Control>("FlowDialog")!;
            var dialogRect = RectIn(window, dialog);
            foreach (var text in texts)
            {
                var path = text.DataContext is LeftoverItemViewModel item ? item.Path : ((LeftoverResultRowViewModel)text.DataContext!).Path;
                var label = where + " '" + Short(path) + "'";
                var rect = RectIn(window, text);
                if (rect.Left < dialogRect.Left - 0.5 || rect.Right > dialogRect.Right + 0.5) failures.Add(label + " leaves the dialog " + rect + " " + dialogRect);
                foreach (var line in text.TextLayout.TextLines)
                    if (line.WidthIncludingTrailingWhitespace > text.Bounds.Width + 0.5)
                        failures.Add(label + " has a line of " + Num(line.WidthIncludingTrailingWhitespace) + " in " + Num(text.Bounds.Width));
                if (text.TextLayout.TextLines.Any(x => x.HasCollapsed)) failures.Add(label + " ends in an ellipsis");
                if (text.TextTrimming != null && text.TextTrimming != Avalonia.Media.TextTrimming.None) failures.Add(label + " is trimmed");
                text.Measure(new Size(text.Bounds.Width, double.PositiveInfinity));
                if (text.DesiredSize.Height > text.Bounds.Height + 0.5) failures.Add(label + " is " + Num(text.Bounds.Height) + " high and needs " + Num(text.DesiredSize.Height));

                // The full path is the tooltip and the accessible name; the zero width spaces are only in the shown text
                if (!Equals(ToolTip.GetTip(text), path)) failures.Add(label + " has the tooltip '" + ToolTip.GetTip(text) + "'");
                if (AutomationProperties.GetName(text) != path) failures.Add(label + " has the name '" + AutomationProperties.GetName(text) + "'");
                if (text.Text != null && text.Text.Replace(PathText.BreakOpportunity.ToString(), "") != path) failures.Add(label + " shows other text than the path");

                // The row has the minimum height and grows only as far as its content needs
                var row = text.GetVisualAncestors().OfType<Border>().First(x => x.Classes.Contains("row"));
                var content = text.GetVisualAncestors().OfType<StackPanel>().First();
                var needed = Math.Max(rowHeight, content.Bounds.Height + row.Padding.Top + row.Padding.Bottom + row.BorderThickness.Top + row.BorderThickness.Bottom);
                if (row.Bounds.Height < rowHeight - 0.5) failures.Add(label + " row is " + Num(row.Bounds.Height) + " high, the minimum is " + Num(rowHeight));
                if (row.Bounds.Height > needed + 1) failures.Add(label + " row is " + Num(row.Bounds.Height) + " high and needs " + Num(needed));
            }

            // The longest path needs more than one line at this width, and the short path keeps one line
            if (texts.Count == LongPaths.Length)
            {
                var lines = texts.ToDictionary(x => ((x.DataContext as LeftoverItemViewModel)?.Path ?? (x.DataContext as LeftoverResultRowViewModel)!.Path), x => x.TextLayout.TextLines.Count);
                if (lines[LongPaths[3]] < 2) failures.Add(where + ": the path of 180 characters is on one line");
                // A path of short folder names breaks after a separator, not in the middle of a name
                var unc = texts.First(x => ((x.DataContext as LeftoverItemViewModel)?.Path ?? (x.DataContext as LeftoverResultRowViewModel)!.Path) == LongPaths[4]);
                foreach (var line in unc.TextLayout.TextLines.Skip(1))
                {
                    var before = unc.Text![Math.Max(0, line.FirstTextSourceIndex - 1)];
                    if (before is not ('\\' or '-' or PathText.BreakOpportunity)) failures.Add(where + ": a line of the long folder path starts after '" + before + "'");
                }

                if (lines[LongPaths[0]] != 1) failures.Add(where + ": the short path is on " + lines[LongPaths[0]] + " lines");
            }

            return failures;
        }

        private static void OpenLongLeftovers(MainWindowViewModel viewModel, FakeUninstallService service)
        {
            service.Leftovers = LongLeftovers();
            RunToResults(viewModel, service);
            WaitFor(viewModel.Flow.FindLeftoversAsync());
        }

        private static Task RunLongPathCase(string culture, double scale, bool results, List<string> failures)
        {
            return InCulture(culture, () => RunDemo(1040, 560, (window, viewModel, service) =>
            {
                DisplayScale.Apply(window, scale);
                OpenLongLeftovers(viewModel, service);
                if (results)
                {
                    viewModel.Flow.SelectLeftovers(LeftoverConfidence.VeryGood);
                    WaitFor(viewModel.Flow.RemoveLeftoversAsync());
                }

                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Settle(3);
                var rowHeight = (double)window.FindResource("RowHeight")!;
                var where = culture + " x" + scale.ToString(CultureInfo.InvariantCulture) + (results ? " results" : " leftovers");
                failures.AddRange(CheckPathRows(window, results ? "LeftoverResultPathText" : "LeftoverPathText", where, rowHeight));
                if (DesignCaptureSettings.IsRequested) failures.AddRange(CutTexts(window, where));
            }));
        }

        [TestMethod]
        public async Task Long_paths_of_the_leftover_window_wrap_in_four_languages_at_scale_1_and_2_and_in_all_23_with_the_real_font()
        {
            var failures = new List<string>();
            // A small set by default. All 23 languages run with the real font (BCU_DESIGN_SHOTS set), where the check is strict.
            var cultures = DesignCaptureSettings.IsRequested ? StringsTests.Cultures : StringsTests.Cultures.Where(x => x is "de" or "ar" or "ja" or "ru").ToArray();
            Assert.IsTrue(DesignCaptureSettings.IsRequested ? cultures.Length == 23 : cultures.Length == 4);
            foreach (var culture in cultures)
                foreach (var scale in new[] { 1d, 2d })
                {
                    await RunLongPathCase(culture, scale, false, failures);
                    await RunLongPathCase(culture, scale, true, failures);
                }

            Assert.AreEqual(0, failures.Count, Environment.NewLine + string.Join(Environment.NewLine, failures.Take(60)));
        }

        [TestMethod]
        public void A_path_gets_break_opportunities_and_keeps_its_text()
        {
            Assert.AreEqual(string.Empty, PathText.Breakable(null));
            Assert.AreEqual(string.Empty, PathText.Breakable(""));
            var shown = PathText.Breakable(@"C:\Program Files\App\a.dll");
            Assert.AreEqual(@"C:\Program Files\App\a.dll", shown.Replace(PathText.BreakOpportunity.ToString(), ""));
            Assert.IsTrue(shown.Contains(@"\" + PathText.BreakOpportunity));

            var longName = new string('y', PathText.LongPart * 3);
            Assert.AreEqual(longName, PathText.Breakable(longName).Replace(PathText.BreakOpportunity.ToString(), ""));
            Assert.AreEqual(2, PathText.Breakable(longName).Count(x => x == PathText.BreakOpportunity));

            // A combining mark stays with its base character: no break before it, at a separator or inside a long part
            var marked = new string('a', PathText.LongPart - 1) + "e\u0301" + new string('b', 30) + "\\\u0301x";
            var markedBroken = PathText.Breakable(marked);
            Assert.AreEqual(marked, markedBroken.Replace(PathText.BreakOpportunity.ToString(), ""));
            for (var i = 1; i < markedBroken.Length; i++)
                if (markedBroken[i] == '\u0301') Assert.AreNotEqual(PathText.BreakOpportunity, markedBroken[i - 1], "break before a combining mark at " + i);
            Assert.IsTrue(markedBroken.Contains(PathText.BreakOpportunity), "the long part still breaks somewhere else");

            // A pair of surrogates is never split
            var emoji = new string('a', PathText.LongPart - 1) + "\U0001F600" + "b";
            var broken = PathText.Breakable(emoji);
            Assert.IsFalse(broken.Contains("\uD83D" + PathText.BreakOpportunity));
            Assert.AreEqual(emoji, broken.Replace(PathText.BreakOpportunity.ToString(), ""));
        }
    }
}
