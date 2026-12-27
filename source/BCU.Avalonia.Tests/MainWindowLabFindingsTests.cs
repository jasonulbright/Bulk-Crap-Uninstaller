using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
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
    public partial class MainWindowHeadlessTests
    {
        [TestMethod]
        public Task The_first_close_request_starts_the_shutdown_guard()
        {
            return Run((window, viewModel) =>
            {
                Func<bool>? busy = null;
                window.ClosingGuardFactory = isBusy =>
                {
                    busy = isBusy;
                    // A long time: the test process must not end
                    return new ShutdownGuard(TimeSpan.FromMinutes(5), () => { }, () => { }, isBusy);
                };
                Assert.IsNull(window.ClosingGuard);

                window.Close();

                Assert.IsNotNull(window.ClosingGuard);
                Assert.IsTrue(window.ClosingGuard!.IsStarted);
                Assert.IsNotNull(busy);
                Assert.IsFalse(busy!(), "no work runs");
            });
        }

        [TestMethod]
        public Task A_cancelled_close_request_resets_the_shutdown_and_starts_no_guard()
        {
            return Run((window, viewModel) =>
            {
                window.ClosingGuardFactory = isBusy => new ShutdownGuard(TimeSpan.FromMinutes(5), () => { }, () => { }, isBusy);
                EventHandler<WindowClosingEventArgs> cancel = (_, e) => e.Cancel = true;
                window.Closing += cancel;

                window.Close();

                Assert.IsFalse(viewModel.Flow.IsShuttingDown, "the user cancelled the close");
                Assert.IsNull(window.ClosingGuard);

                window.Closing -= cancel;
                window.Close();

                Assert.IsTrue(viewModel.Flow.IsShuttingDown);
                Assert.IsNotNull(window.ClosingGuard);
            });
        }

        [TestMethod]
        public Task Two_close_requests_during_the_stop_of_programs_do_not_let_the_process_exit_until_the_stop_ends()
        {
            var service = new FakeUninstallService { StopGate = new TaskCompletionSource<bool>() };
            service.RunningProcesses.Add(new RunningProcessInfo(4120, "git-gui", @"C:\Program Files\Git\git-gui.exe"));
            return RunWithService(service, (window, viewModel) =>
            {
                Func<bool>? busy = null;
                window.ClosingGuardFactory = isBusy =>
                {
                    busy = isBusy;
                    return new ShutdownGuard(TimeSpan.FromMinutes(5), () => { }, () => { }, isBusy);
                };
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                WaitFor(viewModel.Flow.StartAsync());
                Assert.IsTrue(viewModel.Flow.HasRunningProcessWarning);
                viewModel.Flow.RequestStopProcessesCommand.Execute(null);
                var stop = viewModel.Flow.StopProcessesAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.Flow.IsStoppingProcesses);

                window.Close();
                Assert.IsFalse(viewModel.Flow.IsOpen, "the first request closes the flow");
                window.Close();

                Assert.IsNotNull(busy, "the second request starts the guard");
                Assert.IsTrue(busy!(), "the programs are still being stopped: the process must not exit");

                service.StopGate.SetResult(true);
                WaitFor(stop);
                Assert.IsFalse(busy!(), "the stop ended: the process may exit");
            });
        }

        [TestMethod]
        public Task A_window_without_a_guard_factory_closes_without_a_guard()
        {
            return Run((window, viewModel) =>
            {
                window.Close();

                Assert.IsNull(window.ClosingGuard);
            });
        }

        [TestMethod]
        public Task A_close_request_during_an_uninstall_starts_no_guard_and_the_guard_test_sees_the_work()
        {
            var service = new FakeUninstallService { RunGate = new TaskCompletionSource<bool>() };
            return RunWithService(service, (window, viewModel) =>
            {
                var started = 0;
                window.ClosingGuardFactory = isBusy =>
                {
                    started++;
                    return new ShutdownGuard(TimeSpan.FromMinutes(5), () => { }, () => { }, isBusy);
                };
                Assert.IsFalse(window.IsWorkRunning);
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                var run = viewModel.Flow.StartAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(window.IsWorkRunning, "the guard test must see a running uninstall");

                window.Close();

                Assert.AreEqual(0, started, "the first request only asks the uninstall to stop");
                Assert.IsNull(window.ClosingGuard);
                WaitFor(run);
                Assert.IsFalse(window.IsWorkRunning);

                // The next request closes the window and starts the guard
                viewModel.Flow.Close();
                window.Close();
                Assert.AreEqual(1, started);
                Assert.IsNotNull(window.ClosingGuard);
            });
        }

        [TestMethod]
        public Task The_check_boxes_of_the_rows_have_the_name_of_their_application()
        {
            return Run((window, viewModel) =>
            {
                var boxes = window.FindControl<ListBox>("ProgramList")!.GetVisualDescendants().OfType<CheckBox>().ToList();
                Assert.IsTrue(boxes.Count > 5);
                foreach (var box in boxes)
                {
                    var row = (ApplicationRowViewModel)box.DataContext!;
                    Assert.AreEqual(string.Format(Strings.List_SelectRowNamed, row.Name), AutomationProperties.GetName(box));
                }
                Assert.AreEqual(boxes.Count, boxes.Select(x => AutomationProperties.GetName(x)).Distinct().Count());
            });
        }

        [TestMethod]
        public Task The_progress_bar_of_a_scan_keeps_its_name_while_the_status_changes()
        {
            return _session!.DispatchSafe(() =>
            {
                var source = new PendingSource();
                var viewModel = new MainWindowViewModel(source);
                _ = viewModel.ReloadAsync();
                var window = new MainWindow { DataContext = viewModel };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    var bar = window.GetVisualDescendants().OfType<ProgressBar>().First(x => x.IsEffectivelyVisible);
                    Assert.AreEqual(Strings.Status_Loading, AutomationProperties.GetName(bar));

                    viewModel.ProgressInterval = TimeSpan.Zero;
                    source.Progress!.Report("Scanning the registry");
                    Thread.Sleep(100);
                    Dispatcher.UIThread.RunJobs();

                    Assert.AreEqual("Scanning the registry", viewModel.StatusText);
                    Assert.AreEqual(Strings.Status_Loading, AutomationProperties.GetName(bar));
                }
                finally
                {
                    window.Close();
                }
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task The_option_controls_are_disabled_while_the_check_for_running_programs_runs()
        {
            var service = new FakeUninstallService { ProcessCheckGate = new TaskCompletionSource<bool>() };
            return RunWithService(service, (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                var names = new[] { "QuietSwitch", "SimulateSwitch", "RestorePointCheck", "RunCommandsCheck", "PreCommandsBox", "PostCommandsBox" };
                foreach (var name in names)
                    Assert.IsNotNull(window.FindControl<Control>(name), name + " exists");

                viewModel.Flow.RunCommands = true;
                foreach (var name in names)
                    Assert.IsTrue(window.FindControl<Control>(name)!.IsEffectivelyEnabled, name + " before the check");

                var start = viewModel.Flow.StartAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.Flow.IsCheckingProcesses);
                foreach (var name in names)
                    Assert.IsFalse(window.FindControl<Control>(name)!.IsEffectivelyEnabled, name + " during the check");

                // The flow closes first, so that no run starts when the check returns
                viewModel.Flow.Cancel();
                service.ProcessCheckGate!.SetResult(true);
                WaitFor(start);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(0, service.Runs.Count);
            });
        }

        [TestMethod]
        public Task A_close_during_the_check_for_running_programs_starts_no_uninstall_when_the_check_returns_empty()
        {
            var service = new FakeUninstallService { ProcessCheckGate = new TaskCompletionSource<bool>() };
            return RunWithService(service, (window, viewModel) =>
            {
                var guards = 0;
                window.ClosingGuardFactory = isBusy =>
                {
                    guards++;
                    return new ShutdownGuard(TimeSpan.FromMinutes(5), () => { }, () => { }, isBusy);
                };
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(FlowStep.Confirm, viewModel.Flow.Step);
                var start = viewModel.Flow.StartAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.Flow.IsCheckingProcesses, "the check waits at its gate");
                Assert.AreEqual(1, service.ProcessChecks);

                // The first request does not close the window and closes the flow
                window.Close();
                Assert.IsTrue(window.IsVisible, "the window closed during the check");
                Assert.AreEqual(0, guards);
                Assert.AreEqual(FlowStep.Closed, viewModel.Flow.Step);

                // The check returns with no program found
                service.ProcessCheckGate!.SetResult(true);
                WaitFor(start);
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(0, service.Runs.Count, "an uninstall started after the close request");
                Assert.AreEqual(FlowStep.Closed, viewModel.Flow.Step);
                Assert.IsFalse(window.IsWorkRunning);

                // The next request closes the window
                window.Close();
                Assert.AreEqual(1, guards);
            });
        }

        [TestMethod]
        public Task A_flow_that_got_a_shutdown_starts_no_uninstall_even_when_the_check_returns_in_the_same_step()
        {
            var service = new FakeUninstallService { ProcessCheckGate = new TaskCompletionSource<bool>() };
            return RunWithService(service, (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                var start = viewModel.Flow.StartAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.Flow.IsCheckingProcesses);

                // The step and the version of the plan are the same as when the check began
                viewModel.Flow.BeginShutdown();
                service.ProcessCheckGate!.SetResult(true);
                WaitFor(start);

                Assert.AreEqual(0, service.Runs.Count);
                Assert.AreEqual(FlowStep.Confirm, viewModel.Flow.Step);
            });
        }

        [TestMethod]
        public Task A_close_during_a_running_uninstall_still_only_asks_it_to_stop()
        {
            var service = new FakeUninstallService { RunGate = new TaskCompletionSource<bool>() };
            return RunWithService(service, (window, viewModel) =>
            {
                var guards = 0;
                window.ClosingGuardFactory = isBusy =>
                {
                    guards++;
                    return new ShutdownGuard(TimeSpan.FromMinutes(5), () => { }, () => { }, isBusy);
                };
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                var run = viewModel.Flow.StartAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(FlowStep.Running, viewModel.Flow.Step);

                window.Close();
                WaitFor(run);

                Assert.IsTrue(window.IsVisible);
                Assert.AreEqual(0, guards);
                Assert.AreEqual(Strings.Results_Cancelled, viewModel.Flow.Message);
                Assert.AreEqual(1, service.Runs.Count);
            });
        }
    }
}
