using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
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
    ///     The folder for the design captures. It comes from the environment variable BCU_DESIGN_SHOTS. Without
    ///     the variable no capture is made and the tests use the headless drawing.
    /// </summary>
    internal static class DesignCaptureSettings
    {
        public const string Variable = "BCU_DESIGN_SHOTS";

        public static string? Folder
        {
            get
            {
                var value = Environment.GetEnvironmentVariable(Variable);
                return string.IsNullOrWhiteSpace(value) ? null : value;
            }
        }

        public static bool IsRequested => Folder != null;
    }

    /// <summary>
    ///     The layout rules of DESIGN.md in the real XAML with the demo data: the columns of a narrow window, the
    ///     size of the pointer targets, the contrast theme, and the captures of each screen for the design check.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static Task RunDemo(double width, double height, Action<MainWindow, MainWindowViewModel, FakeUninstallService> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var service = new FakeUninstallService();
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(FakeApplicationSource.CreateDemoData()), service);
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel, Width = width, Height = height };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    test(window, viewModel, service);
                }
                finally
                {
                    window.Close();
                    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
                    Themes.AppDensity.Apply(Application.Current!, Models.DensityLevel.Standard);
                }
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task Demo_list_shows_the_default_view_of_80_applications()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                // The default view hides the two protected applications and the two system components
                Assert.AreEqual(76, viewModel.VisibleRows.Count);
                Assert.AreEqual(viewModel.Entries.Count, window.FindControl<ListBox>("ProgramList")!.ItemCount);
                Assert.IsTrue(window.ShowPublisherColumn && window.ShowVersionColumn && window.ShowInstalledColumn);
            });
        }

        [TestMethod]
        public Task Narrow_window_hides_three_columns_and_keeps_the_name_readable()
        {
            return RunDemo(1040, 560, (window, _, _) =>
            {
                Assert.IsFalse(window.ShowPublisherColumn || window.ShowVersionColumn || window.ShowInstalledColumn);

                var list = window.FindControl<ListBox>("ProgramList")!;
                var rows = RowCells(list);
                Assert.IsTrue(rows.Count > 0);
                foreach (var row in rows)
                {
                    var cells = row.Children;
                    // Column 1 is the name. It keeps a useful width when the other columns are hidden.
                    Assert.IsTrue(cells[1].Bounds.Width >= 160, "name cell is " + cells[1].Bounds.Width);
                    Assert.IsFalse(cells.OfType<TextBlock>().Any(x => x.IsVisible && Grid.GetColumn(x) is 2 or 4 or 5));
                }

                Assert.IsFalse(window.FindControl<Button>("PublisherHeader")!.IsEffectivelyVisible);
                Assert.IsTrue(window.FindControl<Button>("NameHeader")!.IsEffectivelyVisible);
                Assert.IsTrue(window.FindControl<Button>("SizeHeader")!.IsEffectivelyVisible);

                window.Width = 1320;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(window.ShowPublisherColumn && window.ShowVersionColumn && !window.ShowInstalledColumn);
            });
        }

        [TestMethod]
        public Task Column_names_line_up_with_the_cells_of_a_row()
        {
            return RunDemo(1440, 900, (window, _, _) =>
            {
                var headers = window.FindControl<Grid>("ColumnHeaders")!;
                var list = window.FindControl<ListBox>("ProgramList")!;
                var cells = RowCells(list)[0];

                Assert.AreEqual(headers.ColumnDefinitions.Count, cells.ColumnDefinitions.Count);
                for (var i = 0; i < headers.ColumnDefinitions.Count; i++)
                {
                    Assert.AreEqual(headers.ColumnDefinitions[i].ActualWidth, cells.ColumnDefinitions[i].ActualWidth, 0.5,
                        "column " + i);
                }

                var headerLeft = headers.TranslatePoint(default, window)!.Value.X;
                var cellsLeft = cells.TranslatePoint(default, window)!.Value.X;
                Assert.AreEqual(headerLeft, cellsLeft, 0.5);
            });
        }

        [TestMethod]
        public Task Every_pointer_target_is_24_by_24_or_more()
        {
            return RunDemo(1040, 560, (window, viewModel, _) =>
            {
                viewModel.SelectedEntry = viewModel.VisibleRows[0];
                Dispatcher.UIThread.RunJobs();

                var targets = window.GetVisualDescendants()
                    .Where(x => x is Button or CheckBox or ToggleSwitch or ComboBox or TextBox)
                    .Cast<Control>()
                    // A part of another control, such as an arrow of a scroll bar, belongs to the theme
                    .Where(x => x.TemplatedParent == null && x.IsEffectivelyVisible && x.Bounds.Width > 0)
                    .ToList();
                Assert.IsTrue(targets.Count > 30, "only " + targets.Count + " controls were found");
                foreach (var target in targets)
                {
                    Assert.IsTrue(target.Bounds.Width >= 24 && target.Bounds.Height >= 24,
                        target.GetType().Name + " " + target.Name + " is " + target.Bounds.Width + " by " + target.Bounds.Height);
                }
            });
        }

        [TestMethod]
        public Task Quick_filters_wrap_inside_the_list_card()
        {
            return RunDemo(1040, 560, (window, _, _) =>
            {
                var chips = window.FindControl<ItemsControl>("ChipList")!;
                var buttons = chips.GetVisualDescendants().OfType<Button>().Where(x => x.IsVisible).ToList();
                Assert.IsTrue(buttons.Count >= 5);
                foreach (var button in buttons)
                {
                    var right = button.TranslatePoint(new Point(button.Bounds.Width, 0), chips)!.Value.X;
                    Assert.IsTrue(right <= chips.Bounds.Width + 0.5, "a quick filter is cut off at " + right);
                }
            });
        }

        /// <summary>The cells of each application row that the list shows: the grid in the item of the list box.</summary>
        private static List<Grid> RowCells(ListBox list)
        {
            return list.GetVisualDescendants().OfType<ListBoxItem>()
                .Where(x => x.DataContext is ApplicationRowViewModel)
                .Select(x => x.GetVisualDescendants().OfType<Grid>().First())
                .ToList();
        }

        [TestMethod]
        public Task Notes_of_a_flow_step_leave_room_for_the_list_and_the_buttons_in_the_smallest_window()
        {
            return RunDemo(1040, 560, (window, viewModel, _) =>
            {
                OpenConfirm(viewModel);
                Dispatcher.UIThread.RunJobs();
                window.FindControl<Expander>("OptionsExpander")!.IsExpanded = true;
                Dispatcher.UIThread.RunJobs();

                var dialog = window.FindControl<Border>("FlowDialog")!;
                var lead = window.FindControl<ScrollViewer>("FlowLead")!;
                var list = window.FindControl<ItemsControl>("PlanList")!.FindAncestorOfType<ScrollViewer>()!;
                var start = window.FindControl<Button>("FlowStartButton")!;

                // The notes with the open options are higher than the dialog, so they scroll
                Assert.IsTrue(lead.Extent.Height > lead.Viewport.Height, "the notes do not scroll");
                Assert.IsTrue(list.Bounds.Height >= 120 - 0.5, "the list has a height of " + list.Bounds.Height);
                var bottom = start.TranslatePoint(new Point(0, start.Bounds.Height), dialog)!.Value.Y;
                Assert.IsTrue(bottom <= dialog.Bounds.Height, "the buttons are outside the dialog");
            });
        }

        [TestMethod]
        public Task Dimmed_layer_covers_the_title_bar_and_lets_the_window_move()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                OpenConfirm(viewModel);
                Dispatcher.UIThread.RunJobs();

                var overlay = window.FindControl<Panel>("FlowOverlay")!;
                Assert.AreEqual(0d, overlay.TranslatePoint(default, window)!.Value.Y);
                var layers = ((Grid)overlay.Children[0]).Children.OfType<Border>().ToList();
                Assert.AreEqual(2, layers.Count);
                Assert.IsFalse(layers[0].IsHitTestVisible, "the layer over the title bar takes pointer input");
                Assert.AreEqual(48d, layers[0].Bounds.Height);
                Assert.IsTrue(layers[1].IsHitTestVisible);
                // The dialog starts below the title bar
                var dialog = window.FindControl<Border>("FlowDialog")!;
                Assert.IsTrue(dialog.TranslatePoint(default, window)!.Value.Y >= 48);
            });
        }

        [DataTestMethod]
        [DataRow(400d, 120d, 12d, 268d)]
        [DataRow(100d, 120d, 12d, 0d)]
        [DataRow(400d, -5d, -5d, 400d)]
        [DataRow(double.PositiveInfinity, 120d, 12d, double.PositiveInfinity)]
        public void Lead_limit_leaves_the_minimum_to_the_rest(double available, double minimumRest, double spacing, double expected)
        {
            Assert.AreEqual(expected, LeadPanel.LeadLimit(available, minimumRest, spacing));
        }

        [TestMethod]
        public Task Lead_panel_gives_a_short_lead_its_height_and_the_rest_the_remainder()
        {
            return _session!.DispatchSafe(() =>
            {
                var lead = new Border { Height = 50 };
                var rest = new Border();
                var panel = new LeadPanel { MinimumRest = 120, Spacing = 12, Children = { lead, rest } };

                panel.Measure(new Size(300, 400));
                panel.Arrange(new Rect(0, 0, 300, 400));
                Assert.AreEqual(new Rect(0, 0, 300, 50), lead.Bounds);
                Assert.AreEqual(new Rect(0, 62, 300, 338), rest.Bounds);

                // A lead that is too high is cut to the limit. In the window it is a scroll viewer, which then scrolls.
                var tall = new Decorator { Child = new Border { Height = 900 } };
                var below = new Border();
                var small = new LeadPanel { MinimumRest = 120, Spacing = 12, Children = { tall, below } };
                small.Measure(new Size(300, 400));
                small.Arrange(new Rect(0, 0, 300, 400));
                Assert.AreEqual(268d, tall.Bounds.Height);
                Assert.AreEqual(new Rect(0, 280, 300, 120), below.Bounds);

                // A lead with no height has no gap
                var empty = new LeadPanel { MinimumRest = 120, Spacing = 12, Children = { new Border(), new Border() } };
                empty.Measure(new Size(300, 400));
                empty.Arrange(new Rect(0, 0, 300, 400));
                Assert.AreEqual(new Rect(0, 0, 300, 400), empty.Children[1].Bounds);
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task Demo_title_is_shown_in_the_title_bar()
        {
            return RunDemo(1440, 900, (window, _, _) =>
            {
                window.Title = "Title for the test";
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual("Title for the test", window.FindControl<TextBlock>("TitleText")!.Text);
            });
        }

        private static void SelectLongRow(MainWindowViewModel viewModel)
        {
            viewModel.VisibleRows.First(x => x.Name.StartsWith("Cedar", StringComparison.Ordinal)).IsChecked = true;
            viewModel.SelectedEntry = viewModel.VisibleRows.First(x => x.Name.StartsWith("Flint", StringComparison.Ordinal));
        }

        private static void OpenConfirm(MainWindowViewModel viewModel)
        {
            viewModel.ShowProtected = true;
            foreach (var name in new[] { "Cedar Code Editor", "Calculator", "Microsoft Edge", "Raven Registry Cleaner", "Git", "Example Old Tool" })
                viewModel.VisibleRows.Single(x => x.Name == name).IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
        }

        private static void RunToResults(MainWindowViewModel viewModel, FakeUninstallService service)
        {
            service.Outcomes["Git"] = new UninstallItemStatus
            {
                Outcome = UninstallOutcome.Failed,
                Message = "The uninstaller ended with exit code 1603."
            };
            OpenConfirm(viewModel);
            WaitFor(viewModel.Flow.StartAsync());
        }
    }
}
