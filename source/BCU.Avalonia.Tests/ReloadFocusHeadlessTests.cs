using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>O1: a reload keeps the keyboard focus in the list, on the row of the same application.</summary>
    public partial class MainWindowHeadlessTests
    {
        private static void PressKey(MainWindow window, PhysicalKey key)
        {
            window.KeyPressQwerty(key, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }

        [TestMethod]
        public Task F5_with_a_row_focused_keeps_the_focus_on_the_same_row()
        {
            return RunList(1440, 900, (window, viewModel, rig) =>
            {
                var row = viewModel.VisibleRows.First(x => x.Name == "Beacon Mail");
                ContainerOf(window, row).Focus();
                Dispatcher.UIThread.RunJobs();
                var scans = rig.Source.CallCount;

                PressKey(window, PhysicalKey.F5);
                WaitFor(viewModel.FilterTask);
                for (var i = 0; i < 50 && viewModel.IsLoading; i++) Dispatcher.UIThread.RunJobs();
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(scans + 1, rig.Source.CallCount);

                // The focus is on the row of the same application again, in the new list
                var focused = FocusedIn(window);
                Assert.IsInstanceOfType<ListBoxItem>(focused);
                var focusedRow = (ApplicationRowViewModel)focused!.DataContext!;
                Assert.AreEqual("Beacon Mail", focusedRow.Name);
                Assert.AreNotSame(row, focusedRow, "the row is a row of the new scan");
                Assert.IsTrue(viewModel.VisibleRows.Contains(focusedRow));
            });
        }

        private sealed class ChangingSource : BCU.AvaloniaUI.Services.IApplicationSource
        {
            public System.Collections.Generic.IReadOnlyList<BCU.AvaloniaUI.Models.ApplicationInfo> Applications { get; set; } =
                BCU.AvaloniaUI.Services.FakeApplicationSource.CreateDemoData();

            /// <summary>When set, the scan waits for it.</summary>
            public TaskCompletionSource<bool>? Gate { get; set; }

            public async Task<BCU.AvaloniaUI.Services.ApplicationScanResult> GetApplicationsAsync(System.IProgress<string>? progress,
                System.Threading.CancellationToken cancellationToken)
            {
                if (Gate != null) await Gate.Task;
                return new BCU.AvaloniaUI.Services.ApplicationScanResult(Applications, System.Array.Empty<string>());
            }
        }

        [TestMethod]
        public Task F5_keeps_the_focus_in_the_list_when_the_application_is_gone()
        {
            return _session!.DispatchSafe(() =>
            {
                var source = new ChangingSource();
                var viewModel = new MainWindowViewModel(source, new BCU.AvaloniaUI.Services.FakeUninstallService());
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel, Width = 1440, Height = 900 };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    var row = viewModel.VisibleRows.First(x => x.Name == "Beacon Mail");
                    ContainerOf(window, row).Focus();
                    Dispatcher.UIThread.RunJobs();

                    // The next scan does not find the application
                    source.Applications = source.Applications.Where(x => x.Name != "Beacon Mail").ToList();
                    PressKey(window, PhysicalKey.F5);
                    WaitFor(viewModel.FilterTask);
                    for (var i = 0; i < 50 && viewModel.IsLoading; i++) Dispatcher.UIThread.RunJobs();
                    Dispatcher.UIThread.RunJobs();

                    Assert.IsInstanceOfType<ListBoxItem>(FocusedIn(window), "the focus is not on a row of the list");
                }
                finally
                {
                    window.Close();
                }
            }, System.Threading.CancellationToken.None);
        }

        [TestMethod]
        public Task A_place_that_the_user_chooses_while_the_reload_runs_keeps_the_focus()
        {
            return _session!.DispatchSafe(() =>
            {
                var source = new ChangingSource();
                var viewModel = new MainWindowViewModel(source, new BCU.AvaloniaUI.Services.FakeUninstallService());
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel, Width = 1440, Height = 900 };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    ContainerOf(window, viewModel.VisibleRows.First(x => x.Name == "Beacon Mail")).Focus();
                    Dispatcher.UIThread.RunJobs();
                    source.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    var reload = viewModel.ReloadAsync();
                    Assert.IsTrue(viewModel.IsLoading);

                    // The user goes to the search box while the scan runs
                    var search = window.FindControl<TextBox>("SearchBox")!;
                    search.Focus();
                    Dispatcher.UIThread.RunJobs();
                    source.Gate.SetResult(true);
                    WaitFor(reload);
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreSame(search, FocusedIn(window), "the end of the scan took the focus from the search box");
                }
                finally
                {
                    window.Close();
                }
            }, System.Threading.CancellationToken.None);
        }

        [TestMethod]
        public Task F5_does_not_take_the_focus_from_the_search_box()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                var search = window.FindControl<TextBox>("SearchBox")!;
                search.Focus();
                Dispatcher.UIThread.RunJobs();
                PressKey(window, PhysicalKey.F5);
                WaitFor(viewModel.FilterTask);
                Dispatcher.UIThread.RunJobs();
                Assert.AreSame(search, FocusedIn(window));
            });
        }
    }
}
