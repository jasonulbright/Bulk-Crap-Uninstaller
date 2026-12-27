using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>Entry point of the headless test session. No display and no real window is used.</summary>
    public static class HeadlessTestApp
    {
        public static AppBuilder BuildAvaloniaApp()
        {
            // The design captures need real drawing. Every other run uses the headless drawing, which is faster.
            return DesignCaptureSettings.IsRequested
                ? AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                : AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
        }
    }

    /// <summary>
    ///     Loads the real XAML of the main window on the headless platform with the fake source. These tests find
    ///     XAML that compiles but fails when it loads: a missing resource, a wrong selector or a bad path geometry.
    /// </summary>
    [TestClass]
    public partial class MainWindowHeadlessTests
    {
        private static HeadlessUnitTestSession? _session;

        [ClassInitialize]
        public static void StartSession(TestContext context)
        {
            _session = HeadlessUnitTestSession.StartNew(typeof(HeadlessTestApp));
        }

        [ClassCleanup]
        public static void StopSession()
        {
            // A dispose that cannot finish fails the class cleanup with a report; it does not hold the test host
            _session?.DisposeWithin(TimeSpan.FromSeconds(30));
            _session = null;
        }

        private static Task Run(Action<MainWindow, MainWindowViewModel> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var viewModel = new MainWindowViewModel(new FakeApplicationSource());
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    test(window, viewModel);
                }
                finally
                {
                    window.Close();
                    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
                }
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task Window_loads_and_shows_rows_and_slim_headers()
        {
            return Run((window, viewModel) =>
            {
                var list = window.FindControl<ListBox>("ProgramList")!;
                Assert.AreEqual(viewModel.Entries.Count, list.ItemCount);

                // The item of the list box is the row. Its outline is closed on all four sides and has rounded corners.
                var rows = list.GetVisualDescendants().OfType<ListBoxItem>()
                    .Where(x => x.DataContext is ApplicationRowViewModel).ToList();
                Assert.IsTrue(rows.Count > 0, "no row was created");
                foreach (var row in rows)
                {
                    Assert.AreEqual(new Thickness(1), row.BorderThickness);
                    Assert.AreEqual(new CornerRadius(4), row.CornerRadius);
                    Assert.IsTrue(row.Bounds.Height >= 40, "a row has a height of " + row.Bounds.Height);
                    var outline = row.GetVisualDescendants().OfType<ContentPresenter>().First(x => x.Name == "PART_ContentPresenter");
                    Assert.AreEqual(new Thickness(1), outline.BorderThickness);
                    Assert.AreEqual(new CornerRadius(4), outline.CornerRadius);
                }

                var badges = list.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("badge")).ToList();
                Assert.AreEqual(rows.Count, badges.Count);
                foreach (var badge in badges)
                    Assert.IsFalse(string.IsNullOrWhiteSpace(((TextBlock)badge.Child!).Text), "a badge has no text");
            });
        }

        [TestMethod]
        public Task Group_header_takes_no_focus_and_a_row_does()
        {
            return Run((window, _) =>
            {
                var list = window.FindControl<ListBox>("ProgramList")!;
                var containers = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();

                Assert.IsTrue(containers.Count > 0);
                foreach (var container in containers)
                {
                    var isRow = container.DataContext is ApplicationRowViewModel;
                    Assert.AreEqual(!isRow, container.Classes.Contains("header"));
                    Assert.AreEqual(isRow, container.Focusable);
                    Assert.AreEqual(isRow, container.IsHitTestVisible);
                }
            });
        }

        [TestMethod]
        public Task Selecting_a_row_fills_the_details_pane()
        {
            return Run((window, viewModel) =>
            {
                var details = window.FindControl<ScrollViewer>("DetailsView")!;
                Assert.IsFalse(details.IsVisible);

                var list = window.FindControl<ListBox>("ProgramList")!;
                var row = viewModel.VisibleRows[0];
                list.SelectedItem = row;
                Dispatcher.UIThread.RunJobs();

                Assert.AreSame(row, viewModel.Current);
                Assert.IsTrue(details.IsVisible);
                Assert.AreEqual(row.Name, window.FindControl<TextBlock>("DetailsName")!.Text);
            });
        }

        [TestMethod]
        public Task Search_box_filters_the_list()
        {
            return Run((window, viewModel) =>
            {
                var list = window.FindControl<ListBox>("ProgramList")!;
                window.FindControl<TextBox>("SearchBox")!.Text = "git";
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual("git", viewModel.SearchText);
                Assert.AreEqual(viewModel.Entries.Count, list.ItemCount);
                CollectionAssert.AreEqual(new[] { "Git" }, viewModel.Names());
            });
        }

        [TestMethod]
        public Task Theme_switch_changes_the_theme_of_the_application()
        {
            return Run((window, viewModel) =>
            {
                viewModel.SelectedTheme = viewModel.ThemeOptions.Single(x => x.Value == ThemeChoice.Dark);
                Assert.AreEqual(ThemeVariant.Dark, Application.Current!.RequestedThemeVariant);
                Assert.AreEqual(ThemeVariant.Dark, window.ActualThemeVariant);

                viewModel.SelectedTheme = viewModel.ThemeOptions.Single(x => x.Value == ThemeChoice.Light);
                Assert.AreEqual(ThemeVariant.Light, window.ActualThemeVariant);

                viewModel.SelectedTheme = viewModel.ThemeOptions.Single(x => x.Value == ThemeChoice.System);
                Assert.AreEqual(ThemeVariant.Default, Application.Current.RequestedThemeVariant);
            });
        }

        [TestMethod]
        public Task Material_switch_asks_for_mica_and_falls_back_to_solid()
        {
            return Run((window, viewModel) =>
            {
                // The headless platform has no Mica, as Windows 10 has none: the window asks for it and stays solid.
                // The class "mica" makes the background transparent, so it must be absent.
                CollectionAssert.Contains(window.TransparencyLevelHint.ToList(), WindowTransparencyLevel.Mica);
                Assert.IsFalse(window.IsMicaActive);
                Assert.IsFalse(window.Classes.Contains("mica"));
                Assert.IsTrue(window.Background is ISolidColorBrush { Color.A: 255 }, "the window has no solid background");

                viewModel.UseMica = false;
                CollectionAssert.DoesNotContain(window.TransparencyLevelHint.ToList(), WindowTransparencyLevel.Mica);
                Assert.IsFalse(window.Classes.Contains("mica"));
            });
        }

        [TestMethod]
        public Task Closing_the_window_during_a_scan_cancels_the_scan()
        {
            return _session!.DispatchSafe(() =>
            {
                var source = new PendingSource();
                var viewModel = new MainWindowViewModel(source);
                _ = viewModel.ReloadAsync();
                var window = new MainWindow { DataContext = viewModel };
                window.Show();
                Assert.IsTrue(viewModel.IsLoading);

                window.Close();

                Assert.IsTrue(source.Token.IsCancellationRequested);
                Assert.IsFalse(viewModel.IsLoading);
            }, CancellationToken.None);
        }

        private static Task RunWithService(FakeUninstallService service, Action<MainWindow, MainWindowViewModel> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(), service);
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    test(window, viewModel);
                }
                finally
                {
                    window.Close();
                    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
                }
            }, CancellationToken.None);
        }

        private static void WaitFor(Task task)
        {
            // The continuation of a step can be queued on the dispatcher, so the jobs run until the step ends.
            for (var i = 0; i < 200 && !task.IsCompleted; i++)
            {
                Dispatcher.UIThread.RunJobs();
                if (!task.IsCompleted) Thread.Sleep(10);
            }
            Assert.IsTrue(task.IsCompleted, "the step did not end");
            Dispatcher.UIThread.RunJobs();
        }

        private static void AssertEnclosedRows(Control list, int expectedCount)
        {
            var rows = list.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("row") && x.Classes.Contains("static")).ToList();
            Assert.AreEqual(expectedCount, rows.Count);
            foreach (var row in rows)
            {
                // A row is a closed outline: the same border on all four sides and rounded corners.
                Assert.AreEqual(new Thickness(1), row.BorderThickness);
                Assert.IsTrue(row.CornerRadius.TopLeft > 0 && row.CornerRadius.IsUniform);
                Assert.IsNotNull(row.BorderBrush);
            }
        }

        [TestMethod]
        public Task Uninstall_buttons_are_enabled_with_a_service_and_a_selection()
        {
            return RunWithService(new FakeUninstallService(), (window, viewModel) =>
            {
                var uninstall = window.FindControl<Button>("UninstallButton")!;
                var quiet = window.FindControl<Button>("UninstallQuietlyButton")!;
                Assert.IsFalse(uninstall.IsEffectivelyEnabled);
                Assert.AreEqual(Strings.Command_SelectFirstTooltip, ToolTip.GetTip(uninstall));

                viewModel.SelectAllCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(uninstall.IsEffectivelyEnabled);
                Assert.IsTrue(quiet.IsEffectivelyEnabled);
                Assert.IsTrue(window.FindControl<Button>("UninstallSelectedButton")!.IsEffectivelyEnabled);
                Assert.AreEqual(Strings.Command_UninstallTooltip, ToolTip.GetTip(uninstall));
                Assert.AreEqual(Strings.Command_UninstallQuietlyTooltip, ToolTip.GetTip(quiet));
                Assert.AreEqual(viewModel.SelectionText, window.FindControl<TextBlock>("SelectedCount")!.Text);
                Assert.IsFalse(window.FindControl<Panel>("FlowOverlay")!.IsVisible);
            });
        }

        [TestMethod]
        public Task Confirmation_opens_over_the_disabled_window_and_lists_enclosed_rows()
        {
            var service = new FakeUninstallService();
            return RunWithService(service, (window, viewModel) =>
            {
                viewModel.ShowProtected = true;
                viewModel.SelectAllCommand.Execute(null);
                var count = viewModel.CheckedCount;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(window.FindControl<Panel>("FlowOverlay")!.IsVisible);
                Assert.IsFalse(window.FindControl<Grid>("MainContent")!.IsEffectivelyEnabled);
                Assert.AreEqual(Strings.Flow_ConfirmTitle, window.FindControl<TextBlock>("FlowTitle")!.Text);
                Assert.AreEqual(viewModel.Flow.ConfirmSummary, window.FindControl<TextBlock>("ConfirmSummary")!.Text);

                var list = window.FindControl<ItemsControl>("PlanList")!;
                Assert.IsTrue(list.IsEffectivelyVisible);
                AssertEnclosedRows(list, count);

                // The state and the method are texts in the row.
                var texts = list.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text).ToList();
                Assert.IsTrue(texts.Contains(Strings.Plan_WillRun));
                Assert.IsTrue(texts.Contains(Strings.Outcome_Skipped), "the protected sample application is shown as skipped");
                Assert.IsTrue(texts.Contains(Strings.Method_Loud));
                Assert.IsTrue(texts.Contains(Strings.Method_Store));

                var start = window.FindControl<Button>("FlowStartButton")!;
                Assert.IsTrue(start.IsEffectivelyVisible && start.IsEffectivelyEnabled);
                Assert.AreEqual(viewModel.Flow.StartText, start.Content);
                Assert.IsTrue(window.FindControl<Button>("FlowCancelButton")!.IsEffectivelyVisible);
                Assert.IsFalse(window.FindControl<Button>("FlowCloseButton")!.IsEffectivelyVisible);
                Assert.AreEqual(0, service.Runs.Count);
            });
        }

        [TestMethod]
        public Task Quiet_switch_of_the_confirmation_changes_the_methods()
        {
            return RunWithService(new FakeUninstallService(), (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                var list = window.FindControl<ItemsControl>("PlanList")!;
                Assert.IsTrue(list.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == Strings.Method_Loud));

                window.FindControl<ToggleSwitch>("QuietSwitch")!.IsChecked = true;
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(viewModel.Flow.PreferQuiet);
                Assert.IsTrue(list.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == Strings.Method_Quiet));
            });
        }

        [TestMethod]
        public Task Results_and_leftovers_show_states_and_confidence_as_text()
        {
            var service = new FakeUninstallService();
            service.Outcomes["Git"] = new UninstallItemStatus
            {
                Outcome = UninstallOutcome.Failed,
                Message = "1 item was not deleted",
                FailedItems = new[] { new FailedItemInfo(@"C:\Program Files\Git\git.exe", "In use", "The file is open.") }
            };
            return RunWithService(service, (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.VisibleRows.Single(x => x.Name == "HashTools").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                WaitFor(viewModel.Flow.StartAsync());

                Assert.AreEqual(FlowStep.Results, viewModel.Flow.Step);
                Assert.AreEqual(Strings.Flow_ResultsTitle, window.FindControl<TextBlock>("FlowTitle")!.Text);
                var status = window.FindControl<ItemsControl>("StatusList")!;
                Assert.IsTrue(status.IsEffectivelyVisible);
                AssertEnclosedRows(status, 2);
                var statusTexts = status.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text).ToList();
                Assert.IsTrue(statusTexts.Contains(Strings.Outcome_Completed));
                Assert.IsTrue(statusTexts.Contains(Strings.Outcome_Failed));
                Assert.IsTrue(statusTexts.Contains(Strings.Results_FailedItems));
                Assert.IsTrue(statusTexts.Contains(@"C:\Program Files\Git\git.exe"));
                Assert.AreEqual(viewModel.Flow.ProgressText, window.FindControl<TextBlock>("FlowProgressText")!.Text);
                Assert.IsTrue(window.FindControl<Button>("FlowCloseButton")!.IsEffectivelyVisible);
                Assert.IsFalse(window.FindControl<Button>("FlowCancelButton")!.IsEffectivelyVisible);

                WaitFor(viewModel.Flow.FindLeftoversAsync());

                Assert.AreEqual(FlowStep.Leftovers, viewModel.Flow.Step);
                var leftovers = window.FindControl<ItemsControl>("LeftoverList")!;
                Assert.IsTrue(leftovers.IsEffectivelyVisible);
                AssertEnclosedRows(leftovers, viewModel.Flow.LeftoverItems.Count);
                var leftoverTexts = leftovers.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text?.Replace(PathText.BreakOpportunity.ToString(), "")).ToList();
                Assert.IsTrue(leftoverTexts.Contains(Strings.Confidence_VeryGood));
                Assert.IsTrue(leftoverTexts.Contains(Strings.Confidence_Questionable));
                Assert.IsTrue(leftoverTexts.Contains(@"C:\Program Files\HashTools"));

                var boxes = leftovers.GetVisualDescendants().OfType<CheckBox>().ToList();
                Assert.AreEqual(viewModel.Flow.LeftoverItems.Count, boxes.Count);
                foreach (var box in boxes)
                {
                    var item = (LeftoverItemViewModel)box.DataContext!;
                    Assert.AreEqual(item.IsChecked, box.IsChecked);
                    Assert.AreEqual(item.CanSelect, box.IsEffectivelyEnabled);
                    Assert.AreEqual(item.AccessibleName, Avalonia.Automation.AutomationProperties.GetName(box));
                    Assert.AreEqual(item.Confidence >= LeftoverConfidence.Good && item.CanSelect, box.IsChecked == true);
                }
                Assert.AreEqual(viewModel.Flow.LeftoverSelectionText, window.FindControl<TextBlock>("LeftoverSelectionText")!.Text);
                Assert.AreEqual(viewModel.Flow.RemoveLeftoversText, window.FindControl<Button>("FlowRemoveLeftoversButton")!.Content);

                WaitFor(viewModel.Flow.RemoveLeftoversAsync());

                Assert.AreEqual(FlowStep.LeftoverResults, viewModel.Flow.Step);
                var results = window.FindControl<ItemsControl>("LeftoverResultList")!;
                AssertEnclosedRows(results, service.Removals.Single().Count);
                Assert.IsTrue(results.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == Strings.LeftoverOutcome_Deleted));

                viewModel.Flow.Close();
                Dispatcher.UIThread.RunJobs();

                Assert.IsFalse(window.FindControl<Panel>("FlowOverlay")!.IsVisible);
                Assert.IsTrue(window.FindControl<Grid>("MainContent")!.IsEffectivelyEnabled);
            });
        }

        [TestMethod]
        public Task A_selected_Questionable_leftover_shows_a_confirmation_line_that_gates_the_removal()
        {
            return RunWithService(new FakeUninstallService(), (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                WaitFor(viewModel.Flow.StartAsync());
                WaitFor(viewModel.Flow.FindLeftoversAsync());

                var confirm = window.FindControl<CheckBox>("LowConfidenceConfirm")!;
                var remove = window.FindControl<Button>("FlowRemoveLeftoversButton")!;
                Assert.IsFalse(confirm.IsEffectivelyVisible);
                Assert.IsTrue(remove.IsEffectivelyEnabled);

                viewModel.Flow.LeftoverItems.First(x => x.Confidence == LeftoverConfidence.Questionable).IsChecked = true;
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(confirm.IsEffectivelyVisible);
                Assert.AreEqual(string.Format(Strings.Leftovers_ConfirmLow, 1), confirm.Content);
                Assert.AreEqual(confirm.Content, Avalonia.Automation.AutomationProperties.GetName(confirm));
                Assert.AreNotEqual(true, confirm.IsChecked);
                Assert.IsFalse(remove.IsEffectivelyEnabled);

                confirm.IsChecked = true;
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(viewModel.Flow.LowConfidenceConfirmed);
                Assert.IsTrue(remove.IsEffectivelyEnabled);

                // An item below the floor shows the reason as text and has a disabled check box.
                var list = window.FindControl<ItemsControl>("LeftoverList")!;
                Assert.IsTrue(list.GetVisualDescendants().OfType<TextBlock>()
                    .Any(x => x.Text == Strings.Leftovers_TooUncertain && x.IsEffectivelyVisible));
            });
        }

        [TestMethod]
        public Task Window_stays_open_and_asks_for_a_cancel_while_an_uninstall_runs()
        {
            var service = new FakeUninstallService { RunGate = new TaskCompletionSource<bool>() };
            return RunWithService(service, (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                var run = viewModel.Flow.StartAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(FlowStep.Running, viewModel.Flow.Step);
                Assert.AreEqual(Strings.Run_Cancel, window.FindControl<Button>("FlowCancelButton")!.Content);

                window.Close();
                WaitFor(run);

                Assert.IsTrue(window.IsVisible, "the window closed while an uninstall ran");
                Assert.AreEqual(FlowStep.Results, viewModel.Flow.Step);
                Assert.AreEqual(Strings.Results_Cancelled, viewModel.Flow.Message);
            });
        }

        [TestMethod]
        public Task Uninstall_buttons_are_disabled_and_explain_why_without_an_uninstall_service()
        {
            return Run((window, viewModel) =>
            {
                viewModel.SelectAllCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                var buttons = window.GetVisualDescendants().OfType<Button>()
                    .Where(x => ReferenceEquals(x.Command, viewModel.UninstallCommand) || ReferenceEquals(x.Command, viewModel.UninstallQuietlyCommand))
                    .ToList();

                Assert.AreEqual(3, buttons.Count);
                foreach (var button in buttons)
                {
                    Assert.IsFalse(button.IsEffectivelyEnabled);
                    Assert.AreEqual(Strings.Command_NotAvailableTooltip, ToolTip.GetTip(button));
                    Assert.IsTrue(ToolTip.GetShowOnDisabled(button));
                }
            });
        }

        // ---- Settings, size map and uninstall options ----

        private static Task RunWith(Func<MainWindowViewModel> create, Action<MainWindow, MainWindowViewModel> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var viewModel = create();
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    test(window, viewModel);
                }
                finally
                {
                    window.Close();
                    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
                }
            }, CancellationToken.None);
        }

        private static string? NameOf(Control control) => Avalonia.Automation.AutomationProperties.GetName(control);

        [TestMethod]
        public Task Size_map_replaces_the_list_and_shows_one_enclosed_rounded_bar_with_text_for_each_application()
        {
            return Run((window, viewModel) =>
            {
                var list = window.FindControl<ListBox>("ProgramList")!;
                var map = window.FindControl<ListBox>("SizeMapList")!;
                Assert.IsTrue(list.IsVisible);
                Assert.IsFalse(map.IsVisible);

                var toggle = window.FindControl<ToggleSwitch>("SizeMapSwitch")!;
                Assert.AreEqual(Strings.Toggle_ShowSizeMap, NameOf(toggle));
                toggle.IsChecked = true;
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(viewModel.ShowSizeMap);
                Assert.IsFalse(list.IsVisible);
                Assert.IsTrue(map.IsVisible);
                Assert.AreEqual(Strings.SizeMap_AccessibleName, NameOf(map));
                Assert.IsTrue(viewModel.SizeBars.Count > 1);
                Assert.AreEqual(viewModel.SizeBars.Count, map.ItemCount);
                Assert.AreEqual(viewModel.SizeMapSummary, window.FindControl<TextBlock>("SizeMapSummary")!.Text);

                var bars = map.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("sizeBar")).ToList();
                // The item of the list box is the row
                var rows = map.GetVisualDescendants().OfType<ListBoxItem>().ToList();
                Assert.IsTrue(bars.Count > 1, "no bar was created");
                Assert.AreEqual(bars.Count, rows.Count);
                var brushes = bars.Select(x => x.Background?.ToString()).Distinct().ToList();
                Assert.AreEqual(1, brushes.Count, "the color of a bar must carry no meaning");
                foreach (var bar in bars)
                {
                    // A bar is a closed outline: the same border on all four sides and rounded corners.
                    Assert.AreEqual(new Thickness(1), bar.BorderThickness);
                    Assert.IsTrue(bar.CornerRadius.TopLeft > 0 && bar.CornerRadius.IsUniform);
                    Assert.IsNotNull(bar.BorderBrush);
                    Assert.IsNotNull(bar.Background);
                    Assert.IsTrue(bar.Bounds.Width > 0 && bar.Bounds.Height > 0, "a bar has no size");
                }
                foreach (var row in rows)
                {
                    Assert.AreEqual(new Thickness(1), row.BorderThickness);
                    Assert.IsTrue(row.CornerRadius.IsUniform);
                    var bar = (SizeBarViewModel)row.DataContext!;
                    var texts = row.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text).ToList();
                    CollectionAssert.Contains(texts, bar.Name);
                    CollectionAssert.Contains(texts, bar.SizeText);
                    CollectionAssert.Contains(texts, bar.ShareText);
                }

                // The largest bar is the longest and each bar has its fraction of that length
                var first = bars.Single(x => ReferenceEquals(x.DataContext, viewModel.SizeBars[0]));
                Assert.AreEqual(bars.Max(x => x.Bounds.Width), first.Bounds.Width);
                foreach (var bar in bars)
                {
                    var data = (SizeBarViewModel)bar.DataContext!;
                    var panel = (FractionPanel)bar.Parent!;
                    Assert.AreEqual(FractionPanel.ChildWidth(panel.Bounds.Width, data.Fraction, panel.MinimumChildWidth), bar.Bounds.Width, 1.0);
                }

                foreach (var container in map.GetVisualDescendants().OfType<ListBoxItem>())
                {
                    Assert.AreEqual(((SizeBarViewModel)container.DataContext!).AccessibleName, NameOf(container));
                }
            });
        }

        [TestMethod]
        public Task Selecting_a_bar_of_the_size_map_fills_the_details_pane()
        {
            return Run((window, viewModel) =>
            {
                viewModel.ShowSizeMap = true;
                Dispatcher.UIThread.RunJobs();
                var map = window.FindControl<ListBox>("SizeMapList")!;

                map.SelectedItem = viewModel.SizeBars[1];
                Dispatcher.UIThread.RunJobs();

                Assert.AreSame(viewModel.SizeBars[1].Row, viewModel.Current);
                Assert.AreEqual(viewModel.SizeBars[1].Name, window.FindControl<TextBlock>("DetailsName")!.Text);

                viewModel.SearchText = "zzzqqqxxx";
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(window.FindControl<TextBlock>("SizeMapEmpty")!.IsVisible);
                Assert.IsFalse(viewModel.IsListEmpty, "two texts for an empty view");
                Assert.AreEqual(0, map.ItemCount);
            });
        }

        [TestMethod]
        public Task Sort_box_changes_the_order_of_the_list()
        {
            return Run((window, viewModel) =>
            {
                var box = window.FindControl<ComboBox>("SortBox")!;
                Assert.AreEqual(Strings.Sort_Label, NameOf(box));
                Assert.AreEqual(viewModel.SortOptions.Count, box.ItemCount);
                Assert.AreSame(viewModel.SelectedSort, box.SelectedItem);

                box.SelectedItem = viewModel.SortOptions.Single(x => x.Value == SortOrder.Size);
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(SortOrder.Size, viewModel.SelectedSort.Value);
                var sizes = viewModel.VisibleRows.Select(x => x.Info.SizeBytes).ToList();
                CollectionAssert.AreEqual(sizes.OrderByDescending(x => x).ToList(), sizes);
                Assert.AreEqual(viewModel.Entries.Count, window.FindControl<ListBox>("ProgramList")!.ItemCount);
            });
        }

        [TestMethod]
        public Task Window_opens_with_the_saved_settings_and_saves_its_size_when_it_closes()
        {
            var store = new InMemorySettingsStore(new AppSettings
            {
                Theme = ThemeChoice.Dark, UseMica = false, ShowSizeMap = true, Sort = SortOrder.Publisher,
                WindowWidth = 1180, WindowHeight = 760
            });
            MainWindow? opened = null;
            return RunWith(() => new MainWindowViewModel(new FakeApplicationSource(), null, store), (window, viewModel) =>
            {
                opened = window;
                Assert.AreEqual(ThemeVariant.Dark, Application.Current!.RequestedThemeVariant);
                Assert.IsFalse(window.IsMicaActive);
                Assert.AreEqual(1180d, window.Width);
                Assert.AreEqual(760d, window.Height);
                Assert.IsTrue(window.FindControl<ListBox>("SizeMapList")!.IsVisible);
                Assert.AreEqual(true, window.FindControl<ToggleSwitch>("SizeMapSwitch")!.IsChecked);
                Assert.AreEqual(SortOrder.Publisher, ((SortOption)window.FindControl<ComboBox>("SortBox")!.SelectedItem!).Value);
                Assert.AreEqual(0, store.SaveCount, "opening the window saved the settings");

                window.Width = 1300;
                window.Height = 800;
                Dispatcher.UIThread.RunJobs();
                window.Close();
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(1, store.SaveCount);
                Assert.AreEqual(1300d, store.Settings.WindowWidth);
                Assert.AreEqual(800d, store.Settings.WindowHeight);
                Assert.IsFalse(store.Settings.IsMaximized);
                Assert.AreEqual(ThemeChoice.Dark, store.Settings.Theme);
            });
        }

        [TestMethod]
        public Task A_saved_size_below_the_smallest_window_is_raised_to_the_smallest_window()
        {
            var store = new InMemorySettingsStore(new AppSettings { WindowWidth = 250, WindowHeight = 210 });
            return RunWith(() => new MainWindowViewModel(new FakeApplicationSource(), null, store), (window, _) =>
            {
                Assert.AreEqual(window.MinWidth, window.Width);
                Assert.AreEqual(window.MinHeight, window.Height);
            });
        }

        [TestMethod]
        public Task Confirmation_shows_the_uninstall_options_with_accessible_names()
        {
            var service = new FakeUninstallService();
            return RunWithService(service, (window, viewModel) =>
            {
                viewModel.SelectAllCommand.Execute(null);
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                var flow = viewModel.Flow;

                var simulate = window.FindControl<ToggleSwitch>("SimulateSwitch")!;
                Assert.AreEqual(Strings.Confirm_Simulate, NameOf(simulate));
                Assert.IsTrue(simulate.IsEffectivelyEnabled);
                Assert.IsFalse(window.FindControl<TextBlock>("SimulationOnlyText")!.IsVisible);

                var expander = window.FindControl<Expander>("OptionsExpander")!;
                Assert.AreEqual(Strings.Options_Header, NameOf(expander));
                expander.IsExpanded = true;
                Dispatcher.UIThread.RunJobs();

                var restore = window.FindControl<CheckBox>("RestorePointCheck")!;
                var processes = window.FindControl<CheckBox>("ProcessCheck")!;
                var commands = window.FindControl<CheckBox>("RunCommandsCheck")!;
                var pre = window.FindControl<TextBox>("PreCommandsBox")!;
                var post = window.FindControl<TextBox>("PostCommandsBox")!;
                Assert.AreEqual(Strings.Options_RestorePoint, NameOf(restore));
                Assert.AreEqual(Strings.Options_CheckProcesses, NameOf(processes));
                Assert.AreEqual(Strings.Options_Commands, NameOf(commands));
                Assert.AreEqual(Strings.Options_PreCommands, NameOf(pre));
                Assert.AreEqual(Strings.Options_PostCommands, NameOf(post));
                Assert.AreNotEqual(true, restore.IsChecked);
                Assert.AreEqual(true, processes.IsChecked);
                Assert.IsFalse(pre.IsEffectivelyEnabled, "the command boxes are off until the choice is on");

                restore.IsChecked = true;
                commands.IsChecked = true;
                simulate.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(pre.IsEffectivelyEnabled);
                pre.Text = "one.exe /a\r\ntwo.exe";
                post.Text = "three.exe";
                Dispatcher.UIThread.RunJobs();

                var options = flow.CurrentOptions();
                Assert.IsTrue(options.Simulate);
                Assert.IsTrue(options.CreateRestorePoint);
                CollectionAssert.AreEqual(new[] { "one.exe /a", "two.exe" }, options.PreCommands.ToArray());
                CollectionAssert.AreEqual(new[] { "three.exe" }, options.PostCommands.ToArray());
                Assert.AreEqual(flow.StartText, window.FindControl<Button>("FlowStartButton")!.Content);
                Assert.AreEqual(string.Format(Strings.Confirm_StartSimulation, flow.RunnableCount), flow.StartText);

                // The Store scope is a group of two radio buttons with text
                Assert.AreEqual(flow.HasStoreApps, window.FindControl<Border>("StoreScopeGroup")!.IsVisible);
                var user = window.FindControl<RadioButton>("StoreCurrentUserRadio")!;
                var all = window.FindControl<RadioButton>("StoreAllUsersRadio")!;
                Assert.AreEqual(Strings.Options_StoreCurrentUser, user.Content);
                Assert.AreEqual(Strings.Options_StoreAllUsers, all.Content);
                Assert.AreEqual(true, user.IsChecked);
                all.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(flow.StoreAllUsers);
                Assert.AreNotEqual(true, user.IsChecked);
            });
        }

        [TestMethod]
        public Task A_running_program_shows_an_enclosed_warning_and_the_run_starts_after_the_confirmation()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(new RunningProcessInfo(4120, "git-gui", @"C:\Program Files\Git\git-gui.exe"));
            return RunWithService(service, (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                var warning = window.FindControl<Border>("RunningProcessWarning")!;
                Assert.IsFalse(warning.IsVisible);

                WaitFor(viewModel.Flow.StartAsync());

                Assert.AreEqual(FlowStep.Confirm, viewModel.Flow.Step);
                Assert.IsTrue(warning.IsEffectivelyVisible);
                Assert.AreEqual(new Thickness(1), warning.BorderThickness);
                Assert.IsTrue(warning.CornerRadius.TopLeft > 0 && warning.CornerRadius.IsUniform);
                Assert.AreEqual(viewModel.Flow.RunningProcessText, window.FindControl<TextBlock>("RunningProcessText")!.Text);
                var list = window.FindControl<ItemsControl>("RunningProcessList")!;
                var line = list.GetVisualDescendants().OfType<TextBlock>().Single();
                var text = string.Concat(line.Inlines!.OfType<Avalonia.Controls.Documents.Run>().Select(x => x.Text));
                Assert.AreEqual("git-gui - " + string.Format(Strings.Process_Id, 4120) + @" - C:\Program Files\Git\git-gui.exe", text);
                Assert.AreEqual(viewModel.Flow.RunningProcesses.Single().AccessibleName, NameOf(line));

                var acknowledge = window.FindControl<CheckBox>("RunningProcessAcknowledge")!;
                Assert.AreEqual(Strings.Confirm_ProcessAcknowledge, NameOf(acknowledge));
                acknowledge.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                WaitFor(viewModel.Flow.StartAsync());

                Assert.AreEqual(FlowStep.Results, viewModel.Flow.Step);
                Assert.AreEqual(1, service.Runs.Count);
            });
        }

        [TestMethod]
        public Task Without_the_rights_for_a_real_run_the_window_offers_a_simulation_with_a_preview_of_the_leftovers()
        {
            var service = new FakeUninstallService { UnavailableReason = "needs administrator rights" };
            return RunWithService(service, (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(window.FindControl<Button>("UninstallButton")!.IsEffectivelyEnabled);
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                var only = window.FindControl<TextBlock>("SimulationOnlyText")!;
                Assert.IsTrue(only.IsEffectivelyVisible);
                StringAssert.Contains(only.Text, "needs administrator rights");
                var simulate = window.FindControl<ToggleSwitch>("SimulateSwitch")!;
                Assert.AreEqual(true, simulate.IsChecked);
                Assert.IsFalse(simulate.IsEffectivelyEnabled);

                WaitFor(viewModel.Flow.StartAsync());

                Assert.IsTrue(service.Runs.Single().Options.Simulate);
                var notes = window.FindControl<ItemsControl>("RunNoteList")!;
                Assert.IsTrue(notes.IsEffectivelyVisible);
                Assert.IsTrue(notes.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == Strings.Note_Simulated));

                WaitFor(viewModel.Flow.FindLeftoversAsync());

                Assert.IsTrue(viewModel.Flow.IsLeftoverPreview);
                Assert.IsFalse(window.FindControl<WrapPanel>("LeftoverSelectionBar")!.IsVisible);
                Assert.IsFalse(window.FindControl<Button>("FlowRemoveLeftoversButton")!.IsEffectivelyVisible);
                var list = window.FindControl<ItemsControl>("LeftoverList")!;
                var boxes = list.GetVisualDescendants().OfType<CheckBox>().ToList();
                Assert.IsTrue(boxes.Count > 0);
                Assert.IsTrue(boxes.All(x => !x.IsEffectivelyEnabled && x.IsChecked != true));

                viewModel.Flow.Cancel();
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(0, service.Removals.Count);
                Assert.IsFalse(window.FindControl<Panel>("FlowOverlay")!.IsVisible);
            });
        }
    }
}
