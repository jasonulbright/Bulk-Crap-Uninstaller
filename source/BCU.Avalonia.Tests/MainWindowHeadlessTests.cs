using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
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
            return AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
        }
    }

    /// <summary>
    ///     Loads the real XAML of the main window on the headless platform with the fake source. These tests find
    ///     XAML that compiles but fails when it loads: a missing resource, a wrong selector or a bad path geometry.
    /// </summary>
    [TestClass]
    public class MainWindowHeadlessTests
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
            _session?.Dispose();
            _session = null;
        }

        private static Task Run(Action<MainWindow, MainWindowViewModel> test)
        {
            return _session!.Dispatch(() =>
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

                var rows = list.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("row")).ToList();
                Assert.IsTrue(rows.Count > 0, "no row was created");
                foreach (var row in rows)
                {
                    // A row is closed on all four sides and has rounded corners.
                    Assert.AreEqual(new Thickness(1), row.BorderThickness);
                    Assert.AreEqual(new CornerRadius(6), row.CornerRadius);
                }

                var badges = list.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("badge")).ToList();
                Assert.AreEqual(rows.Count, badges.Count);
                foreach (var badge in badges)
                    Assert.IsFalse(string.IsNullOrWhiteSpace(((TextBlock)badge.Child!).Text), "a badge has no text");
            });
        }

        [TestMethod]
        public Task List_item_containers_draw_no_border_of_their_own()
        {
            return Run((window, _) =>
            {
                var list = window.FindControl<ListBox>("ProgramList")!;
                var containers = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();

                Assert.IsTrue(containers.Count > 0);
                foreach (var container in containers)
                {
                    Assert.AreEqual(new Thickness(0), container.BorderThickness);
                    Assert.AreEqual(new Thickness(0), container.Padding);
                    Assert.AreEqual(container.DataContext is ApplicationRowViewModel, container.Focusable);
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
                var root = window.FindControl<Panel>("Root")!;

                // The headless platform has no Mica, as Windows 10 has none: the window asks for it and stays solid.
                CollectionAssert.Contains(window.TransparencyLevelHint.ToList(), WindowTransparencyLevel.Mica);
                Assert.IsFalse(window.IsMicaActive);
                Assert.IsTrue(root.Classes.Contains("solid"));
                Assert.IsFalse(root.Classes.Contains("mica"));

                viewModel.UseMica = false;
                CollectionAssert.DoesNotContain(window.TransparencyLevelHint.ToList(), WindowTransparencyLevel.Mica);
                Assert.IsTrue(root.Classes.Contains("solid"));
            });
        }

        [TestMethod]
        public Task Closing_the_window_during_a_scan_cancels_the_scan()
        {
            return _session!.Dispatch(() =>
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

        [TestMethod]
        public Task Uninstall_buttons_are_disabled_and_explain_why()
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
    }
}
