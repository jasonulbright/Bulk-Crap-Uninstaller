using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The uninstall flow with the fake service. No uninstaller starts and nothing is deleted.
    /// </summary>
    [TestClass]
    public class UninstallFlowViewModelTests
    {
        private static void Finish(Task task)
        {
            Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(10)), "the step did not end");
        }

        private static MainWindowViewModel WithChecked(FakeUninstallService service, params ApplicationInfo[] applications)
        {
            var viewModel = TestData.Loaded(service, applications);
            viewModel.SelectAllCommand.Execute(null);
            return viewModel;
        }

        private static UninstallFlowViewModel Opened(IUninstallService service, bool preferQuiet, params ApplicationInfo[] applications)
        {
            var flow = new UninstallFlowViewModel(service);
            flow.Open(applications, preferQuiet);
            return flow;
        }

        private static UninstallFlowViewModel AtLeftovers(FakeUninstallService service, params LeftoverItem[] items)
        {
            service.Leftovers ??= new LeftoverScanResult(items);
            return AtLeftovers((IUninstallService)service);
        }

        private static UninstallFlowViewModel AtLeftovers(IUninstallService service)
        {
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git") }, false);
            Finish(flow.StartAsync());
            Finish(flow.FindLeftoversAsync());
            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            return flow;
        }

        private static LeftoverItem Leftover(string path, LeftoverConfidence confidence, bool isProtected = false)
        {
            return new LeftoverItem
            {
                Path = path, Application = "Git", Kind = "Folder", Confidence = confidence, IsProtected = isProtected,
                ProtectedReason = isProtected ? "shared folder" : string.Empty
            };
        }

        // ---- Selection ----

        [TestMethod]
        public void Uninstall_commands_need_a_checked_application()
        {
            var viewModel = TestData.Loaded(new FakeUninstallService(), TestData.App("Git"), TestData.App("Editor"));

            Assert.IsFalse(viewModel.UninstallCommand.CanExecute(null));
            Assert.IsFalse(viewModel.UninstallQuietlyCommand.CanExecute(null));
            Assert.AreEqual(Strings.Command_SelectFirstTooltip, viewModel.UninstallTooltip);
            Assert.AreEqual(Strings.Status_NoneSelected, viewModel.SelectionText);

            viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;

            Assert.IsTrue(viewModel.UninstallCommand.CanExecute(null));
            Assert.IsTrue(viewModel.UninstallQuietlyCommand.CanExecute(null));
            Assert.AreEqual(Strings.Command_UninstallTooltip, viewModel.UninstallTooltip);
            Assert.AreEqual(Strings.Command_UninstallQuietlyTooltip, viewModel.UninstallQuietlyTooltip);
            Assert.AreEqual(1, viewModel.CheckedCount);
            Assert.AreEqual(string.Format(Strings.Details_UninstallCount, 1), viewModel.UninstallButtonText);
        }

        [TestMethod]
        public void Uninstall_commands_raise_a_change_when_the_selection_changes()
        {
            var viewModel = TestData.Loaded(new FakeUninstallService(), TestData.App("Git"));
            var raised = 0;
            viewModel.UninstallCommand.CanExecuteChanged += (_, _) => raised++;

            viewModel.VisibleRows[0].IsChecked = true;

            Assert.IsTrue(raised > 0);
        }

        [TestMethod]
        public void Uninstall_opens_the_confirmation_for_every_checked_application_and_runs_nothing()
        {
            var service = new FakeUninstallService();
            var viewModel = TestData.Loaded(service, TestData.App("Git"), TestData.App("Editor"), TestData.App("Zip"));
            viewModel.VisibleRows.Single(x => x.Name == "Zip").IsChecked = true;
            viewModel.VisibleRows.Single(x => x.Name == "Editor").IsChecked = true;

            viewModel.UninstallCommand.Execute(null);

            Assert.IsTrue(viewModel.Flow.IsOpen);
            Assert.AreEqual(FlowStep.Confirm, viewModel.Flow.Step);
            CollectionAssert.AreEqual(new[] { "Editor", "Zip" }, viewModel.Flow.PlanRows.Select(x => x.Name).ToArray());
            Assert.IsFalse(viewModel.Flow.PreferQuiet);
            Assert.AreEqual(0, service.Runs.Count);
        }

        [TestMethod]
        public void A_checked_application_that_a_filter_hides_is_listed_in_the_confirmation()
        {
            var viewModel = WithChecked(new FakeUninstallService(), TestData.App("Git"), TestData.App("Editor"));
            viewModel.SearchText = "Git";
            Assert.AreEqual(1, viewModel.VisibleRows.Count);

            viewModel.UninstallCommand.Execute(null);

            CollectionAssert.AreEqual(new[] { "Editor", "Git" }, viewModel.Flow.PlanRows.Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void Uninstall_quietly_opens_the_confirmation_with_the_quiet_choice()
        {
            var viewModel = WithChecked(new FakeUninstallService(), TestData.App("Git", quiet: true));

            viewModel.UninstallQuietlyCommand.Execute(null);

            Assert.IsTrue(viewModel.Flow.PreferQuiet);
            Assert.AreEqual(Strings.Method_Quiet, viewModel.Flow.PlanRows[0].MethodText);
        }

        [TestMethod]
        public void A_service_that_is_not_available_opens_the_flow_with_its_reason_and_starts_no_real_run()
        {
            var service = new FakeUninstallService { UnavailableReason = "needs administrator rights" };
            var viewModel = WithChecked(service, TestData.App("Git"));

            viewModel.UninstallCommand.Execute(null);

            Assert.IsTrue(viewModel.Flow.IsOpen);
            Assert.IsTrue(viewModel.Flow.IsSimulationOnly);
            StringAssert.Contains(viewModel.Flow.SimulationOnlyText, "needs administrator rights");
            Assert.IsTrue(viewModel.Flow.CurrentOptions().Simulate);
            Assert.AreEqual(0, service.Runs.Count);
        }

        [TestMethod]
        public void The_main_commands_are_disabled_while_the_flow_is_open()
        {
            var viewModel = WithChecked(new FakeUninstallService(), TestData.App("Git"));
            viewModel.UninstallCommand.Execute(null);

            Assert.IsFalse(viewModel.UninstallCommand.CanExecute(null));
            Assert.IsFalse(viewModel.UninstallQuietlyCommand.CanExecute(null));
            Assert.IsFalse(viewModel.ReloadCommand.CanExecute(null));

            viewModel.Flow.Cancel();

            Assert.IsFalse(viewModel.Flow.IsOpen);
            Assert.IsTrue(viewModel.UninstallCommand.CanExecute(null));
            Assert.IsTrue(viewModel.ReloadCommand.CanExecute(null));
        }

        [TestMethod]
        public void Uninstall_is_disabled_while_the_list_loads()
        {
            var source = new PendingSource();
            var viewModel = new MainWindowViewModel(source, new FakeUninstallService());
            var load = viewModel.ReloadAsync();

            Assert.IsTrue(viewModel.IsLoading);
            Assert.IsFalse(viewModel.UninstallCommand.CanExecute(null));

            source.Complete(TestData.App("Git"));
            Finish(load);
            viewModel.SelectAllCommand.Execute(null);

            Assert.IsTrue(viewModel.UninstallCommand.CanExecute(null));
        }

        [TestMethod]
        public void The_list_is_read_again_after_an_uninstall_and_not_after_a_cancelled_confirmation()
        {
            var source = new FakeApplicationSource(new[] { TestData.App("Git") });
            var viewModel = new MainWindowViewModel(source, new FakeUninstallService());
            Finish(viewModel.ReloadAsync());
            Assert.AreEqual(1, source.CallCount);

            viewModel.SelectAllCommand.Execute(null);
            viewModel.UninstallCommand.Execute(null);
            viewModel.Flow.Cancel();
            Assert.AreEqual(1, source.CallCount);

            viewModel.SelectAllCommand.Execute(null);
            viewModel.UninstallCommand.Execute(null);
            Finish(viewModel.Flow.StartAsync());
            viewModel.Flow.Close();

            Assert.AreEqual(2, source.CallCount);
            Assert.AreEqual(0, viewModel.CheckedCount);
        }

        [TestMethod]
        public void A_reload_does_not_start_while_the_flow_is_open()
        {
            var source = new FakeApplicationSource(new[] { TestData.App("Git") });
            var viewModel = new MainWindowViewModel(source, new FakeUninstallService());
            Finish(viewModel.ReloadAsync());
            viewModel.SelectAllCommand.Execute(null);
            viewModel.UninstallCommand.Execute(null);

            Finish(viewModel.ReloadAsync());

            Assert.AreEqual(1, source.CallCount);
            Assert.AreEqual(1, viewModel.Flow.PlanRows.Count);
        }

        // ---- Confirmation ----

        [TestMethod]
        public void Confirmation_names_the_method_of_each_application()
        {
            var flow = Opened(new FakeUninstallService(), false,
                TestData.App("Loud app", quiet: true),
                TestData.App("Store app", kind: FakeUninstallService.StoreKind),
                TestData.App("Folder app", kind: FakeUninstallService.FolderKind),
                TestData.App("Winget app", kind: FakeUninstallService.WingetKind));

            CollectionAssert.AreEqual(
                new[] { Strings.Method_Loud, Strings.Method_Store, Strings.Method_FolderDelete, Strings.Method_Winget },
                flow.PlanRows.Select(x => x.MethodText).ToArray());
            Assert.IsTrue(flow.PlanRows.All(x => x.WillRun));
            Assert.IsTrue(flow.PlanRows.All(x => x.StateText == Strings.Plan_WillRun));
            Assert.IsTrue(flow.PlanRows.All(x => x.ReasonText.Length == 0 && !x.HasReason));
        }

        [TestMethod]
        public void The_quiet_choice_changes_the_method_only_where_a_quiet_uninstaller_exists()
        {
            var flow = Opened(new FakeUninstallService(), false,
                TestData.App("With quiet", quiet: true), TestData.App("Without quiet"));
            CollectionAssert.AreEqual(new[] { Strings.Method_Loud, Strings.Method_Loud }, flow.PlanRows.Select(x => x.MethodText).ToArray());

            flow.PreferQuiet = true;

            CollectionAssert.AreEqual(new[] { Strings.Method_Quiet, Strings.Method_Loud }, flow.PlanRows.Select(x => x.MethodText).ToArray());

            flow.PreferQuiet = false;

            CollectionAssert.AreEqual(new[] { Strings.Method_Loud, Strings.Method_Loud }, flow.PlanRows.Select(x => x.MethodText).ToArray());
        }

        [TestMethod]
        public void The_run_uses_the_quiet_choice_of_the_confirmation()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service, false, TestData.App("Git", quiet: true));
            flow.PreferQuiet = true;

            Finish(flow.StartAsync());

            Assert.IsTrue(service.Runs.Single().PreferQuiet);
            Assert.AreEqual(UninstallMethod.Quiet, service.Runs.Single().Items.Single().Method);
        }

        [TestMethod]
        public void Confirmation_counts_the_applications_that_run_and_that_are_skipped()
        {
            var flow = Opened(new FakeUninstallService(), false,
                TestData.App("Git"), TestData.App("Editor"), TestData.App("Edge", isProtected: true));

            Assert.AreEqual(2, flow.RunnableCount);
            Assert.AreEqual(1, flow.SkippedCount);
            Assert.AreEqual(string.Format(Strings.Confirm_Summary, 2, 1), flow.ConfirmSummary);
            Assert.AreEqual(string.Format(Strings.Confirm_Start, 2), flow.StartText);
            Assert.AreEqual(Strings.Flow_ConfirmTitle, flow.Title);
            Assert.IsTrue(flow.StartCommand.CanExecute(null));
            Assert.IsTrue(flow.CancelCommand.CanExecute(null));
            Assert.IsFalse(flow.CloseCommand.CanExecute(null));
        }

        [TestMethod]
        public void Confirmation_row_has_an_accessible_name_with_method_state_and_reason()
        {
            var flow = Opened(new FakeUninstallService(), false, TestData.App("Edge", isProtected: true));
            var row = flow.PlanRows.Single();

            StringAssert.Contains(row.AccessibleName, "Edge");
            StringAssert.Contains(row.AccessibleName, row.MethodText);
            StringAssert.Contains(row.AccessibleName, Strings.Outcome_Skipped);
            StringAssert.Contains(row.AccessibleName, Strings.Reason_Protected);
        }

        [TestMethod]
        public void Open_refuses_an_empty_selection_and_a_second_open()
        {
            var flow = new UninstallFlowViewModel(new FakeUninstallService());
            Assert.ThrowsExactly<ArgumentException>(() => flow.Open(Array.Empty<ApplicationInfo>(), false));

            flow.Open(new[] { TestData.App("Git") }, false);
            Assert.ThrowsExactly<InvalidOperationException>(() => flow.Open(new[] { TestData.App("Git") }, false));
        }

        [TestMethod]
        public void A_flow_without_a_service_does_not_open()
        {
            var flow = new UninstallFlowViewModel(null);

            Assert.IsFalse(flow.IsAvailable);
            Assert.ThrowsExactly<InvalidOperationException>(() => flow.Open(new[] { TestData.App("Git") }, false));
        }

        // ---- Skipped, protected and invalid ----

        [TestMethod]
        public void Protected_and_invalid_applications_are_shown_as_skipped_with_the_reason()
        {
            var flow = Opened(new FakeUninstallService(), false,
                TestData.App("Edge", isProtected: true), TestData.App("Broken", validUninstaller: false));

            var edge = flow.PlanRows.Single(x => x.Name == "Edge");
            Assert.IsFalse(edge.WillRun);
            Assert.AreEqual(Strings.Outcome_Skipped, edge.StateText);
            Assert.AreEqual(string.Format(Strings.Reason_WithState, Strings.Outcome_Protected, Strings.Reason_Protected), edge.ReasonText);

            var broken = flow.PlanRows.Single(x => x.Name == "Broken");
            Assert.IsFalse(broken.WillRun);
            Assert.AreEqual(Strings.Outcome_Skipped, broken.StateText);
            Assert.AreEqual(string.Format(Strings.Reason_WithState, Strings.Outcome_Invalid, Strings.Reason_Invalid), broken.ReasonText);
        }

        [TestMethod]
        public void A_skipped_application_shows_the_reason_of_the_service()
        {
            var row = new PlanRowViewModel(new UninstallPlanItem
            {
                Application = TestData.App("Portable"), Method = UninstallMethod.FolderDelete, State = PlanState.Skipped,
                Reason = "The folder is a drive root."
            });

            Assert.IsFalse(row.WillRun);
            Assert.AreEqual(Strings.Outcome_Skipped, row.StateText);
            Assert.AreEqual("The folder is a drive root.", row.ReasonText);
        }

        [TestMethod]
        public void Nothing_starts_when_no_selected_application_can_run()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service, false, TestData.App("Edge", isProtected: true), TestData.App("Broken", validUninstaller: false));

            Assert.AreEqual(0, flow.RunnableCount);
            Assert.IsTrue(flow.HasNothingToRun);
            Assert.IsFalse(flow.StartCommand.CanExecute(null));

            flow.StartCommand.Execute(null);
            Finish(flow.StartAsync());

            Assert.AreEqual(FlowStep.Confirm, flow.Step);
            Assert.AreEqual(0, service.Runs.Count);
        }

        [TestMethod]
        public void A_protected_application_in_a_mixed_selection_is_never_run()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service, false, TestData.App("Edge", isProtected: true), TestData.App("Git"),
                TestData.App("Broken", validUninstaller: false));

            Finish(flow.StartAsync());

            Assert.AreEqual(FlowStep.Results, flow.Step);
            CollectionAssert.AreEqual(
                new[] { UninstallOutcome.Protected, UninstallOutcome.Completed, UninstallOutcome.Invalid },
                flow.StatusRows.Select(x => x.Outcome).ToArray());
            Assert.AreEqual(Strings.Reason_Protected, flow.StatusRows[0].Message);
            Assert.AreEqual(Strings.Reason_Invalid, flow.StatusRows[2].Message);
        }

        [TestMethod]
        public void The_toggle_of_the_quiet_choice_does_not_make_a_protected_application_runnable()
        {
            var flow = Opened(new FakeUninstallService(), false, TestData.App("Edge", isProtected: true, quiet: true));

            flow.PreferQuiet = true;

            Assert.IsFalse(flow.PlanRows.Single().WillRun);
            Assert.IsFalse(flow.StartCommand.CanExecute(null));
        }

        // ---- Progress ----

        [TestMethod]
        public void Progress_shows_the_status_of_each_application_while_the_run_waits()
        {
            var service = new FakeUninstallService { RunGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service, false, TestData.App("Git"), TestData.App("Edge", isProtected: true));

            var run = flow.StartAsync();

            Assert.AreEqual(FlowStep.Running, flow.Step);
            Assert.IsTrue(flow.IsBusy);
            Assert.AreEqual(Strings.Flow_RunningTitle, flow.Title);
            Assert.AreEqual(Strings.Run_Cancel, flow.CancelText);
            CollectionAssert.AreEqual(new[] { Strings.Outcome_Waiting, Strings.Outcome_Protected },
                flow.StatusRows.Select(x => x.StatusText).ToArray());
            Assert.AreEqual(string.Format(Strings.Run_Progress, 1, 2), flow.ProgressText);
            Assert.IsFalse(flow.CloseCommand.CanExecute(null));
            Assert.IsFalse(flow.StartCommand.CanExecute(null));

            service.RunGate.SetResult(true);
            Finish(run);

            Assert.AreEqual(FlowStep.Results, flow.Step);
            Assert.IsFalse(flow.IsBusy);
            Assert.AreEqual(Strings.Outcome_Completed, flow.StatusRows[0].StatusText);
        }

        [TestMethod]
        public void A_status_row_reports_its_change_to_the_bindings()
        {
            var row = new StatusRowViewModel(new UninstallItemStatus { Name = "Git", Outcome = UninstallOutcome.Waiting });
            var raised = 0;
            row.PropertyChanged += (_, _) => raised++;

            row.Update(new UninstallItemStatus { Name = "Git", Outcome = UninstallOutcome.Running });

            Assert.AreEqual(1, raised);
            Assert.IsTrue(row.IsRunning);
            Assert.AreEqual(Strings.Outcome_Running, row.StatusText);

            row.Update(new UninstallItemStatus { Name = "Git", Outcome = UninstallOutcome.Running });
            Assert.AreEqual(1, raised);
        }

        [TestMethod]
        public void The_flow_does_not_close_while_an_uninstall_runs()
        {
            var service = new FakeUninstallService { RunGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service, false, TestData.App("Git"));
            var closed = 0;
            flow.Closed += _ => closed++;
            var run = flow.StartAsync();

            flow.Close();
            flow.CloseCommand.Execute(null);

            Assert.AreEqual(FlowStep.Running, flow.Step);
            Assert.AreEqual(0, closed);

            service.RunGate.SetResult(true);
            Finish(run);
        }

        // ---- Results ----

        [TestMethod]
        public void Results_map_every_outcome_to_its_text()
        {
            var service = new FakeUninstallService();
            service.Outcomes["Failing"] = new UninstallItemStatus { Outcome = UninstallOutcome.Failed, Message = "exit code 3" };
            service.Outcomes["Skipping"] = new UninstallItemStatus { Outcome = UninstallOutcome.Skipped, Message = "refused" };
            service.Outcomes["Slow"] = new UninstallItemStatus { Outcome = UninstallOutcome.StillRunning, Message = "not stopped" };
            var flow = Opened(service, false,
                TestData.App("Good"), TestData.App("Failing"), TestData.App("Skipping"), TestData.App("Slow"),
                TestData.App("Edge", isProtected: true), TestData.App("Broken", validUninstaller: false));

            Finish(flow.StartAsync());

            Assert.AreEqual(FlowStep.Results, flow.Step);
            Assert.AreEqual(Strings.Flow_ResultsTitle, flow.Title);
            CollectionAssert.AreEqual(
                new[]
                {
                    Strings.Outcome_Completed, Strings.Outcome_Failed, Strings.Outcome_Skipped, Strings.Outcome_StillRunning,
                    Strings.Outcome_Protected, Strings.Outcome_Invalid
                },
                flow.StatusRows.Select(x => x.StatusText).ToArray());
            Assert.AreEqual("exit code 3", flow.StatusRows[1].Message);
            Assert.IsTrue(flow.StatusRows[1].IsFailed);
            Assert.IsTrue(flow.StatusRows[0].IsCompleted);
            Assert.IsFalse(flow.StatusRows[0].HasMessage);
            Assert.AreEqual(
                string.Format(Strings.Results_Summary, 1, 1, 1, 1, 1) + " " + string.Format(Strings.Results_StillRunning, 1),
                flow.ProgressText);
            Assert.IsFalse(flow.HasMessage);
            Assert.IsTrue(flow.CloseCommand.CanExecute(null));
            Assert.IsFalse(flow.CancelCommand.CanExecute(null));
        }

        [TestMethod]
        public void Results_list_the_items_that_a_folder_delete_left_behind()
        {
            var service = new FakeUninstallService();
            service.Outcomes["Portable"] = new UninstallItemStatus
            {
                Outcome = UninstallOutcome.Failed,
                Message = "2 items were not deleted",
                FailedItems = new[]
                {
                    new FailedItemInfo(@"C:\Tools\Portable\app.exe", "In use", "The process cannot access the file."),
                    new FailedItemInfo(@"C:\Tools\Portable\data", "Access denied", "Access to the path is denied.")
                }
            };
            var flow = Opened(service, false, TestData.App("Portable", kind: FakeUninstallService.FolderKind));

            Finish(flow.StartAsync());

            var row = flow.StatusRows.Single();
            Assert.AreEqual(Strings.Outcome_Failed, row.StatusText);
            Assert.IsTrue(row.HasFailedItems);
            Assert.AreEqual(2, row.FailedItems.Count);
            Assert.AreEqual(@"C:\Tools\Portable\app.exe", row.FailedItems[0].Path);
            Assert.AreEqual("In use", row.FailedItems[0].Reason);
            Assert.AreEqual("Access to the path is denied.", row.FailedItems[1].Message);
            StringAssert.Contains(row.AccessibleName, Strings.Outcome_Failed);
        }

        [TestMethod]
        public void Leftovers_are_offered_only_after_a_completed_uninstall()
        {
            var service = new FakeUninstallService();
            service.Outcomes["Git"] = new UninstallItemStatus { Outcome = UninstallOutcome.Failed, Message = "failed" };
            var flow = Opened(service, false, TestData.App("Git"));

            Finish(flow.StartAsync());

            Assert.IsFalse(flow.CanFindLeftovers);
            Assert.IsFalse(flow.FindLeftoversCommand.CanExecute(null));
            Finish(flow.FindLeftoversAsync());
            Assert.AreEqual(FlowStep.Results, flow.Step);
            Assert.AreEqual(0, service.LeftoverScans.Count);
        }

        [TestMethod]
        public void A_run_that_throws_shows_the_error_and_offers_no_leftovers()
        {
            var flow = new UninstallFlowViewModel(new ThrowingUninstallService());
            flow.Open(new[] { TestData.App("Git") }, false);
            var changed = false;
            flow.Closed += x => changed = x;

            Finish(flow.StartAsync());

            Assert.AreEqual(FlowStep.Results, flow.Step);
            Assert.AreEqual(string.Format(Strings.Run_Failed, "engine failed"), flow.Message);
            Assert.IsFalse(flow.CanFindLeftovers);

            flow.Close();
            Assert.IsTrue(changed, "the list is read again after a run that failed half way");
        }

        [TestMethod]
        public void Close_after_the_results_reports_a_change()
        {
            var flow = Opened(new FakeUninstallService(), false, TestData.App("Git"));
            bool? changed = null;
            flow.Closed += x => changed = x;
            Finish(flow.StartAsync());

            flow.CloseCommand.Execute(null);

            Assert.AreEqual(FlowStep.Closed, flow.Step);
            Assert.IsFalse(flow.IsOpen);
            Assert.AreEqual(true, changed);
            Assert.AreEqual(0, flow.StatusRows.Count);
        }

        // ---- Cancel ----

        [TestMethod]
        public void Cancel_in_the_confirmation_closes_the_flow_and_runs_nothing()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service, false, TestData.App("Git"));
            bool? changed = null;
            flow.Closed += x => changed = x;

            flow.CancelCommand.Execute(null);

            Assert.AreEqual(FlowStep.Closed, flow.Step);
            Assert.AreEqual(false, changed);
            Assert.AreEqual(0, service.Runs.Count);
            Assert.AreEqual(0, flow.PlanRows.Count);
        }

        [TestMethod]
        public void Cancel_of_a_run_skips_the_waiting_applications_and_shows_the_results()
        {
            var service = new FakeUninstallService { RunGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service, false, TestData.App("Git"), TestData.App("Editor"));
            var requested = new List<bool>();
            flow.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(UninstallFlowViewModel.IsCancelRequested)) requested.Add(flow.IsCancelRequested);
            };
            var run = flow.StartAsync();
            Assert.IsTrue(flow.CancelCommand.CanExecute(null));

            flow.CancelCommand.Execute(null);
            Finish(run);

            Assert.IsTrue(requested.Contains(true), "the cancel request was not shown");
            Assert.AreEqual(FlowStep.Results, flow.Step);
            CollectionAssert.AreEqual(new[] { UninstallOutcome.Skipped, UninstallOutcome.Skipped },
                flow.StatusRows.Select(x => x.Outcome).ToArray());
            Assert.AreEqual(Strings.Results_Cancelled, flow.Message);
            Assert.IsFalse(flow.IsCancelRequested);
            Assert.IsFalse(flow.CanFindLeftovers);
        }

        [TestMethod]
        public void Cancel_of_a_run_keeps_the_result_of_an_application_that_already_finished()
        {
            var gate = new TaskCompletionSource<bool>();
            var service = new GateAfterFirstService(gate);
            var flow = Opened(service, false, TestData.App("Git"), TestData.App("Editor"));
            var run = flow.StartAsync();
            Assert.AreEqual(UninstallOutcome.Completed, flow.StatusRows[0].Outcome);
            Assert.AreEqual(UninstallOutcome.Waiting, flow.StatusRows[1].Outcome);

            flow.Cancel();
            Finish(run);

            CollectionAssert.AreEqual(new[] { UninstallOutcome.Completed, UninstallOutcome.Skipped },
                flow.StatusRows.Select(x => x.Outcome).ToArray());
            Assert.IsTrue(flow.CanFindLeftovers);
        }

        [TestMethod]
        public void A_second_cancel_request_does_nothing()
        {
            var service = new HoldingUninstallService();
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git") }, false);
            var run = flow.StartAsync();

            flow.Cancel();

            Assert.IsTrue(flow.IsCancelRequested);
            Assert.AreEqual(Strings.Run_CancelRequested, flow.Message);
            Assert.IsFalse(flow.CancelCommand.CanExecute(null));
            Assert.IsTrue(service.Token.IsCancellationRequested);
            Assert.AreEqual(FlowStep.Running, flow.Step, "a running uninstaller is not stopped by the cancel");

            flow.Cancel();
            service.Complete(new UninstallRunResult(new[]
            {
                new UninstallItemStatus { Name = "Git", Outcome = UninstallOutcome.StillRunning, Message = "not stopped" }
            }, true));
            Finish(run);

            Assert.AreEqual(FlowStep.Results, flow.Step);
            Assert.AreEqual(Strings.Outcome_StillRunning, flow.StatusRows.Single().StatusText);
            Assert.AreEqual(Strings.Results_Cancelled, flow.Message);
        }

        [TestMethod]
        public void Automatic_review_respects_the_saved_selection_and_never_deletes()
        {
            var service = new FakeUninstallService
            {
                Leftovers = new LeftoverScanResult(new[]
                {
                    Leftover(@"C:\a", LeftoverConfidence.VeryGood),
                    Leftover(@"C:\b", LeftoverConfidence.Good)
                })
            };
            foreach (var selection in new[] { LeftoverSelection.VeryGood, LeftoverSelection.None })
            {
                var flow = Opened(service, false, TestData.App("Git"));
                flow.AutoClose = true;
                flow.ReviewLeftovers = true;
                flow.SelectionIndex = (int)selection;
                Finish(flow.StartAsync());
                Assert.IsTrue(flow.IsLeftovers);
                Assert.AreEqual(selection == LeftoverSelection.None ? 0 : 1, flow.SelectedLeftoverCount);
            }
        }

        // ---- Leftovers ----

        [TestMethod]
        public void Leftovers_select_only_Good_and_Very_good_at_the_start()
        {
            var flow = AtLeftovers(new FakeUninstallService(),
                Leftover(@"C:\a", LeftoverConfidence.VeryGood),
                Leftover(@"C:\b", LeftoverConfidence.Good),
                Leftover(@"C:\c", LeftoverConfidence.Questionable),
                Leftover(@"C:\d", LeftoverConfidence.Bad),
                Leftover(@"C:\e", LeftoverConfidence.Unknown));

            CollectionAssert.AreEqual(new[] { @"C:\a", @"C:\b" },
                flow.LeftoverItems.Where(x => x.IsChecked).Select(x => x.Path).ToArray());
            Assert.AreEqual(2, flow.SelectedLeftoverCount);
            Assert.AreEqual(string.Format(Strings.Leftovers_Selection, 2, 5), flow.LeftoverSelectionText);
            Assert.AreEqual(string.Format(Strings.Leftovers_Delete, 2), flow.RemoveLeftoversText);
            Assert.IsTrue(flow.RemoveLeftoversCommand.CanExecute(null));
        }

        [TestMethod]
        public void Leftovers_are_grouped_by_confidence_from_the_safest_group_down()
        {
            var flow = AtLeftovers(new FakeUninstallService(),
                Leftover(@"C:\e", LeftoverConfidence.Unknown),
                Leftover(@"C:\c", LeftoverConfidence.Questionable),
                Leftover(@"C:\b2", LeftoverConfidence.Good),
                Leftover(@"C:\a", LeftoverConfidence.VeryGood),
                Leftover(@"C:\b1", LeftoverConfidence.Good),
                Leftover(@"C:\d", LeftoverConfidence.Bad));

            CollectionAssert.AreEqual(
                new[]
                {
                    LeftoverConfidence.VeryGood, LeftoverConfidence.Good, LeftoverConfidence.Questionable,
                    LeftoverConfidence.Bad, LeftoverConfidence.Unknown
                },
                flow.LeftoverGroups.Select(x => x.Confidence).ToArray());
            Assert.AreEqual(Strings.Confidence_Good, flow.LeftoverGroups[1].Title);
            CollectionAssert.AreEqual(new[] { @"C:\b1", @"C:\b2" }, flow.LeftoverGroups[1].Items.Select(x => x.Path).ToArray());
            Assert.AreEqual(6, flow.LeftoverItems.Count);
        }

        [TestMethod]
        public void Each_leftover_shows_its_path_and_its_confidence_as_text()
        {
            var flow = AtLeftovers(new FakeUninstallService(),
                Leftover(@"C:\ProgramData\Git", LeftoverConfidence.Questionable),
                Leftover(@"C:\Program Files\Git", LeftoverConfidence.VeryGood));

            var questionable = flow.LeftoverItems.Single(x => x.Confidence == LeftoverConfidence.Questionable);
            Assert.AreEqual(@"C:\ProgramData\Git", questionable.Path);
            Assert.AreEqual(Strings.Confidence_Questionable, questionable.ConfidenceText);
            Assert.IsFalse(questionable.IsChecked);
            StringAssert.Contains(questionable.AccessibleName, @"C:\ProgramData\Git");
            StringAssert.Contains(questionable.AccessibleName, Strings.Confidence_Questionable);

            var veryGood = flow.LeftoverItems.Single(x => x.Confidence == LeftoverConfidence.VeryGood);
            Assert.AreEqual(Strings.Confidence_VeryGood, veryGood.ConfidenceText);
            Assert.AreEqual("Git", veryGood.Application);
            Assert.AreEqual("Folder", veryGood.Kind);
        }

        [TestMethod]
        public void Confidence_names_are_different_texts()
        {
            var names = Enum.GetValues<LeftoverConfidence>().Select(UninstallText.Confidence).ToList();

            Assert.AreEqual(5, names.Distinct().Count());
            Assert.IsTrue(names.All(x => !string.IsNullOrWhiteSpace(x)));
        }

        [TestMethod]
        public void Select_Very_good_only_clears_the_Good_items()
        {
            var flow = AtLeftovers(new FakeUninstallService(),
                Leftover(@"C:\a", LeftoverConfidence.VeryGood),
                Leftover(@"C:\b", LeftoverConfidence.Good),
                Leftover(@"C:\c", LeftoverConfidence.Questionable));

            flow.SelectVeryGoodCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { @"C:\a" }, flow.LeftoverItems.Where(x => x.IsChecked).Select(x => x.Path).ToArray());

            flow.SelectNoneCommand.Execute(null);
            Assert.AreEqual(0, flow.SelectedLeftoverCount);
            Assert.IsFalse(flow.RemoveLeftoversCommand.CanExecute(null));

            flow.SelectGoodCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { @"C:\a", @"C:\b" }, flow.LeftoverItems.Where(x => x.IsChecked).Select(x => x.Path).ToArray());
        }

        [TestMethod]
        public void No_command_selects_a_level_below_Good()
        {
            var flow = AtLeftovers(new FakeUninstallService(), Leftover(@"C:\c", LeftoverConfidence.Questionable));

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => flow.SelectLeftovers(LeftoverConfidence.Questionable));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => flow.SelectLeftovers(LeftoverConfidence.Bad));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => flow.SelectLeftovers(LeftoverConfidence.Unknown));
            Assert.AreEqual(0, flow.SelectedLeftoverCount);
        }

        [TestMethod]
        public void A_Questionable_item_is_selected_only_one_at_a_time_by_the_user()
        {
            var flow = AtLeftovers(new FakeUninstallService(),
                Leftover(@"C:\b", LeftoverConfidence.Good),
                Leftover(@"C:\c1", LeftoverConfidence.Questionable),
                Leftover(@"C:\c2", LeftoverConfidence.Questionable));

            flow.LeftoverItems.Single(x => x.Path == @"C:\c1").IsChecked = true;

            Assert.AreEqual(2, flow.SelectedLeftoverCount);
            Assert.IsFalse(flow.LeftoverItems.Single(x => x.Path == @"C:\c2").IsChecked);
            Assert.AreEqual(string.Format(Strings.Leftovers_Selection, 2, 3), flow.LeftoverSelectionText);

            // A level command clears the choice of the user again.
            flow.SelectGoodCommand.Execute(null);
            Assert.IsFalse(flow.LeftoverItems.Single(x => x.Path == @"C:\c1").IsChecked);
        }

        [TestMethod]
        public void A_protected_leftover_is_never_selected_and_never_sent_to_the_service()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service,
                Leftover(@"C:\Program Files\Common Files\Git", LeftoverConfidence.VeryGood, isProtected: true),
                Leftover(@"C:\Program Files\Git", LeftoverConfidence.VeryGood));
            var item = flow.LeftoverItems.Single(x => x.IsProtected);

            Assert.IsFalse(item.IsChecked);
            Assert.IsFalse(item.CanSelect);
            Assert.AreEqual(string.Format(Strings.Leftovers_ProtectedReason, "shared folder"), item.ProtectedText);
            StringAssert.Contains(item.AccessibleName, item.ProtectedText);

            item.IsChecked = true;
            Assert.IsFalse(item.IsChecked);
            flow.SelectGoodCommand.Execute(null);
            Assert.IsFalse(item.IsChecked);
            Assert.AreEqual(1, flow.SelectedLeftoverCount);

            Finish(flow.RemoveLeftoversAsync());

            CollectionAssert.AreEqual(new[] { @"C:\Program Files\Git" }, service.Removals.Single().Select(x => x.Path).ToArray());
        }

        [TestMethod]
        public void Removal_deletes_only_the_selected_items_and_shows_each_result()
        {
            var service = new FakeUninstallService();
            service.RemovalOutcomes[@"C:\b"] = new LeftoverItemResult(new LeftoverItem(), LeftoverOutcome.Failed, "in use");
            var flow = AtLeftovers(service,
                Leftover(@"C:\a", LeftoverConfidence.VeryGood),
                Leftover(@"C:\b", LeftoverConfidence.Good),
                Leftover(@"C:\c", LeftoverConfidence.Questionable));

            flow.RemoveLeftoversCommand.Execute(null);

            Assert.AreEqual(FlowStep.LeftoverResults, flow.Step);
            CollectionAssert.AreEqual(new[] { @"C:\a", @"C:\b" }, service.Removals.Single().Select(x => x.Path).ToArray());
            CollectionAssert.AreEqual(new[] { Strings.LeftoverOutcome_Deleted, Strings.Outcome_Failed },
                flow.LeftoverResults.Select(x => x.StatusText).ToArray());
            Assert.AreEqual("in use", flow.LeftoverResults[1].Message);
            Assert.IsTrue(flow.LeftoverResults[0].IsDeleted);
            Assert.IsTrue(flow.LeftoverResults[1].IsFailed);
            Assert.AreEqual(string.Format(Strings.LeftoverResults_Summary, 1, 1, 0, 0, 0), flow.ProgressText);
            Assert.IsTrue(flow.CloseCommand.CanExecute(null));
            Assert.IsFalse(flow.HasBackupText);
        }

        [TestMethod]
        public void Leftover_outcomes_have_their_own_texts()
        {
            var texts = Enum.GetValues<LeftoverOutcome>().Select(UninstallText.LeftoverOutcome).ToList();

            Assert.AreEqual(5, texts.Distinct().Count());
            Assert.AreEqual(Strings.LeftoverOutcome_AlreadyRemoved, UninstallText.LeftoverOutcome(LeftoverOutcome.AlreadyRemoved));
            Assert.AreEqual(Strings.LeftoverOutcome_NotReached, UninstallText.LeftoverOutcome(LeftoverOutcome.NotReached));
            Assert.AreEqual(Strings.Outcome_Protected, UninstallText.LeftoverOutcome(LeftoverOutcome.Protected));
        }

        [TestMethod]
        public void Nothing_is_removed_when_no_item_is_selected()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service, Leftover(@"C:\c", LeftoverConfidence.Questionable));

            Assert.IsFalse(flow.RemoveLeftoversCommand.CanExecute(null));
            flow.RemoveLeftoversCommand.Execute(null);
            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            Assert.AreEqual(0, service.Removals.Count);
        }

        [TestMethod]
        public void Keep_all_closes_the_leftovers_and_removes_nothing()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service, Leftover(@"C:\a", LeftoverConfidence.VeryGood));
            bool? changed = null;
            flow.Closed += x => changed = x;
            Assert.AreEqual(Strings.Leftovers_KeepAll, flow.CancelText);

            flow.CancelCommand.Execute(null);

            Assert.AreEqual(FlowStep.Closed, flow.Step);
            Assert.AreEqual(0, service.Removals.Count);
            Assert.AreEqual(true, changed, "the uninstall ran, so the list is read again");
        }

        [TestMethod]
        public void The_leftover_scan_gets_the_result_of_the_run()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service, false, TestData.App("Git"));
            Finish(flow.StartAsync());

            Finish(flow.FindLeftoversAsync());

            Assert.AreEqual(1, service.LeftoverScans.Count);
            Assert.AreEqual(UninstallOutcome.Completed, service.LeftoverScans[0].Items.Single().Outcome);
            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            Assert.AreEqual(Strings.Flow_LeftoversTitle, flow.Title);
            Assert.IsFalse(flow.HasNoLeftovers);
        }

        [TestMethod]
        public void A_scan_with_no_items_says_so()
        {
            var flow = AtLeftovers(new FakeUninstallService());

            Assert.IsTrue(flow.HasNoLeftovers);
            Assert.AreEqual(0, flow.LeftoverItems.Count);
            Assert.IsFalse(flow.RemoveLeftoversCommand.CanExecute(null));
        }

        [TestMethod]
        public void A_scan_with_a_problem_offers_no_items()
        {
            var service = new FakeUninstallService
            {
                Leftovers = new LeftoverScanResult(new[] { Leftover(@"C:\a", LeftoverConfidence.VeryGood) }, null,
                    "The list of installed applications is incomplete.")
            };
            var flow = AtLeftovers(service);

            Assert.AreEqual(0, flow.LeftoverItems.Count);
            Assert.IsTrue(flow.HasNoLeftovers);
            Assert.AreEqual("The list of installed applications is incomplete.", flow.Message);
            Assert.IsFalse(flow.RemoveLeftoversCommand.CanExecute(null));
        }

        [TestMethod]
        public void The_applications_whose_leftovers_are_not_offered_are_listed()
        {
            var service = new FakeUninstallService
            {
                Leftovers = new LeftoverScanResult(Array.Empty<LeftoverItem>(), new[] { "Git: its uninstall key still exists" })
            };
            var flow = AtLeftovers(service);

            Assert.IsTrue(flow.HasLeftoverNotes);
            CollectionAssert.AreEqual(new[] { "Git: its uninstall key still exists" }, flow.LeftoverNotes.ToArray());
        }

        [TestMethod]
        public void Cancel_of_the_leftover_scan_returns_to_the_results()
        {
            var service = new FakeUninstallService { ScanGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service, false, TestData.App("Git"));
            Finish(flow.StartAsync());
            var scan = flow.FindLeftoversAsync();
            Assert.AreEqual(FlowStep.LeftoverScan, flow.Step);
            Assert.IsTrue(flow.ShowsProgress);
            Assert.IsFalse(flow.CloseCommand.CanExecute(null));

            flow.CancelCommand.Execute(null);
            Finish(scan);

            Assert.AreEqual(FlowStep.Results, flow.Step);
            Assert.AreEqual(Strings.Leftovers_ScanCancelled, flow.Message);
            Assert.AreEqual(Strings.Outcome_Completed, flow.StatusRows.Single().StatusText);
            Assert.IsTrue(flow.CanFindLeftovers);
        }

        [TestMethod]
        public void A_leftover_scan_that_throws_returns_to_the_results_with_the_error()
        {
            var service = new ThrowingUninstallService { RunThrows = false };
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git") }, false);
            Finish(flow.StartAsync());

            Finish(flow.FindLeftoversAsync());

            Assert.AreEqual(FlowStep.Results, flow.Step);
            Assert.AreEqual(string.Format(Strings.Leftovers_ScanFailed, "engine failed"), flow.Message);
        }

        [TestMethod]
        public void A_cancelled_removal_shows_the_items_that_were_not_reached()
        {
            var service = new CancelledRemovalService
            {
                Leftovers = new LeftoverScanResult(new[]
                {
                    Leftover(@"C:\a", LeftoverConfidence.VeryGood), Leftover(@"C:\b", LeftoverConfidence.Good)
                })
            };
            var flow = AtLeftovers(service);

            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(FlowStep.LeftoverResults, flow.Step);
            CollectionAssert.AreEqual(new[] { Strings.LeftoverOutcome_Deleted, Strings.LeftoverOutcome_NotReached },
                flow.LeftoverResults.Select(x => x.StatusText).ToArray());
            Assert.AreEqual(Strings.LeftoverResults_Cancelled, flow.Message);
            Assert.AreEqual(string.Format(Strings.LeftoverResults_Backup, @"C:\Backup"), flow.BackupText);
        }

        [TestMethod]
        public void A_removal_that_throws_shows_the_error()
        {
            var service = new ThrowingUninstallService { RunThrows = false, ScanThrows = false };
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git") }, false);
            Finish(flow.StartAsync());
            Finish(flow.FindLeftoversAsync());

            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(FlowStep.LeftoverResults, flow.Step);
            Assert.AreEqual(string.Format(Strings.Leftovers_RemovalFailed, "engine failed"), flow.Message);
            Assert.AreEqual(0, flow.LeftoverResults.Count);
        }

        [TestMethod]
        public void A_new_flow_starts_clean_after_a_closed_one()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service, Leftover(@"C:\a", LeftoverConfidence.VeryGood));
            Finish(flow.RemoveLeftoversAsync());
            flow.Close();

            flow.Open(new[] { TestData.App("Editor") }, true);

            Assert.AreEqual(FlowStep.Confirm, flow.Step);
            Assert.IsTrue(flow.PreferQuiet);
            Assert.AreEqual("Editor", flow.PlanRows.Single().Name);
            Assert.AreEqual(0, flow.StatusRows.Count);
            Assert.AreEqual(0, flow.LeftoverItems.Count);
            Assert.AreEqual(0, flow.LeftoverResults.Count);
            Assert.IsFalse(flow.HasMessage);
        }

        [TestMethod]
        public void Bad_and_Unknown_items_are_never_selected_and_never_sent_to_the_service()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service,
                Leftover(@"C:\b", LeftoverConfidence.Good),
                Leftover(@"C:\d", LeftoverConfidence.Bad),
                Leftover(@"C:\e", LeftoverConfidence.Unknown));

            foreach (var item in flow.LeftoverItems.Where(x => x.Confidence < LeftoverConfidence.Questionable))
            {
                Assert.IsFalse(item.CanSelect);
                Assert.IsTrue(item.IsBlocked);
                Assert.AreEqual(Strings.Leftovers_TooUncertain, item.ProtectedText);
                StringAssert.Contains(item.AccessibleName, Strings.Leftovers_TooUncertain);

                item.IsChecked = true;
                Assert.IsFalse(item.IsChecked);
            }

            Finish(flow.RemoveLeftoversAsync());

            CollectionAssert.AreEqual(new[] { @"C:\b" }, service.Removals.Single().Select(x => x.Path).ToArray());
        }

        [TestMethod]
        public void The_removal_floor_is_Questionable_and_the_level_without_confirmation_is_Good()
        {
            Assert.IsTrue(Leftover(@"C:\d", LeftoverConfidence.Bad).IsBelowRemovalFloor);
            Assert.IsTrue(Leftover(@"C:\e", LeftoverConfidence.Unknown).IsBelowRemovalFloor);
            Assert.IsFalse(Leftover(@"C:\c", LeftoverConfidence.Questionable).IsBelowRemovalFloor);
            Assert.IsTrue(Leftover(@"C:\c", LeftoverConfidence.Questionable).NeedsConfirmation);
            Assert.IsFalse(Leftover(@"C:\b", LeftoverConfidence.Good).NeedsConfirmation);
            Assert.IsFalse(Leftover(@"C:\a", LeftoverConfidence.VeryGood).NeedsConfirmation);
            Assert.IsFalse(Leftover(@"C:\d", LeftoverConfidence.Bad).NeedsConfirmation);
        }

        [TestMethod]
        public void A_selected_Questionable_item_needs_one_more_confirmation_before_the_removal()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service,
                Leftover(@"C:\b", LeftoverConfidence.Good),
                Leftover(@"C:\c", LeftoverConfidence.Questionable));
            Assert.IsFalse(flow.NeedsLowConfidenceConfirmation);
            Assert.IsTrue(flow.RemoveLeftoversCommand.CanExecute(null));

            flow.LeftoverItems.Single(x => x.Path == @"C:\c").IsChecked = true;

            Assert.IsTrue(flow.NeedsLowConfidenceConfirmation);
            Assert.AreEqual(1, flow.LowConfidenceSelectedCount);
            Assert.AreEqual(string.Format(Strings.Leftovers_ConfirmLow, 1), flow.LowConfidenceConfirmText);
            Assert.IsFalse(flow.LowConfidenceConfirmed);
            Assert.IsFalse(flow.RemoveLeftoversCommand.CanExecute(null));

            flow.RemoveLeftoversCommand.Execute(null);
            Finish(flow.RemoveLeftoversAsync());
            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            Assert.AreEqual(0, service.Removals.Count);

            flow.LowConfidenceConfirmed = true;
            Assert.IsTrue(flow.RemoveLeftoversCommand.CanExecute(null));
            Finish(flow.RemoveLeftoversAsync());

            CollectionAssert.AreEqual(new[] { @"C:\b", @"C:\c" }, service.Removals.Single().Select(x => x.Path).ToArray());
        }

        [TestMethod]
        public void The_confirmation_is_cleared_when_the_count_of_Questionable_items_changes()
        {
            var flow = AtLeftovers(new FakeUninstallService(),
                Leftover(@"C:\c1", LeftoverConfidence.Questionable),
                Leftover(@"C:\c2", LeftoverConfidence.Questionable));
            flow.LeftoverItems[0].IsChecked = true;
            flow.LowConfidenceConfirmed = true;
            Assert.IsTrue(flow.RemoveLeftoversCommand.CanExecute(null));

            flow.LeftoverItems[1].IsChecked = true;

            Assert.IsFalse(flow.LowConfidenceConfirmed);
            Assert.AreEqual(string.Format(Strings.Leftovers_ConfirmLow, 2), flow.LowConfidenceConfirmText);
            Assert.IsFalse(flow.RemoveLeftoversCommand.CanExecute(null));

            flow.LowConfidenceConfirmed = true;
            flow.SelectNoneCommand.Execute(null);

            Assert.IsFalse(flow.NeedsLowConfidenceConfirmation);
            Assert.IsFalse(flow.LowConfidenceConfirmed);
        }

        [TestMethod]
        public void The_confirmation_can_not_be_set_when_no_Questionable_item_is_selected()
        {
            var flow = AtLeftovers(new FakeUninstallService(),
                Leftover(@"C:\b", LeftoverConfidence.Good), Leftover(@"C:\c", LeftoverConfidence.Questionable));

            flow.LowConfidenceConfirmed = true;
            Assert.IsFalse(flow.LowConfidenceConfirmed);

            // A confirmation that is given early does not cover an item that is selected later.
            flow.LeftoverItems.Single(x => x.Path == @"C:\c").IsChecked = true;
            Assert.IsFalse(flow.RemoveLeftoversCommand.CanExecute(null));
        }

        // ---- Status rows ----

        [TestMethod]
        public void Status_rows_keep_their_order_when_the_statuses_come_in_another_order()
        {
            var service = new HoldingUninstallService();
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git"), TestData.App("Editor"), TestData.App("Zip") }, false);
            var run = flow.StartAsync();

            service.Progress!.Report(new[]
            {
                new UninstallItemStatus { Id = "Zip", Name = "Zip", Outcome = UninstallOutcome.Running },
                new UninstallItemStatus { Id = "Git", Name = "Git", Outcome = UninstallOutcome.Completed }
            });

            CollectionAssert.AreEqual(new[] { "Git", "Editor", "Zip" }, flow.StatusRows.Select(x => x.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { UninstallOutcome.Completed, UninstallOutcome.Waiting, UninstallOutcome.Running },
                flow.StatusRows.Select(x => x.Outcome).ToArray());

            service.Complete(new UninstallRunResult(new[]
            {
                new UninstallItemStatus { Id = "Editor", Name = "Editor", Outcome = UninstallOutcome.Failed, Message = "exit code 3" },
                new UninstallItemStatus { Id = "Zip", Name = "Zip", Outcome = UninstallOutcome.Completed },
                new UninstallItemStatus { Id = "Git", Name = "Git", Outcome = UninstallOutcome.Completed }
            }, false));
            Finish(run);

            CollectionAssert.AreEqual(new[] { "Git", "Editor", "Zip" }, flow.StatusRows.Select(x => x.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { UninstallOutcome.Completed, UninstallOutcome.Failed, UninstallOutcome.Completed },
                flow.StatusRows.Select(x => x.Outcome).ToArray());
            Assert.AreEqual("exit code 3", flow.StatusRows[1].Message);
        }

        [TestMethod]
        public void A_status_with_an_unknown_id_is_added_at_the_end_and_changes_no_row()
        {
            var service = new HoldingUninstallService();
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git"), TestData.App("Editor") }, false);
            var run = flow.StartAsync();

            service.Complete(new UninstallRunResult(new[]
            {
                new UninstallItemStatus { Id = "stale", Name = "Git", Outcome = UninstallOutcome.Skipped, Message = "not in the list" },
                new UninstallItemStatus { Id = "Editor", Name = "Editor", Outcome = UninstallOutcome.Completed }
            }, false));
            Finish(run);

            CollectionAssert.AreEqual(new[] { "Git", "Editor", "Git" }, flow.StatusRows.Select(x => x.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { UninstallOutcome.Waiting, UninstallOutcome.Completed, UninstallOutcome.Skipped },
                flow.StatusRows.Select(x => x.Outcome).ToArray());
            Assert.AreEqual("Git", flow.StatusRows[0].Id);
        }

        [TestMethod]
        public void Two_applications_with_the_same_name_keep_their_own_rows()
        {
            var first = new ApplicationInfo { Id = "scan-0", Name = "Runtime" };
            var second = new ApplicationInfo { Id = "scan-1", Name = "Runtime" };
            var service = new HoldingUninstallService();
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { first, second }, false);
            var run = flow.StartAsync();

            service.Complete(new UninstallRunResult(new[]
            {
                new UninstallItemStatus { Id = "scan-1", Name = "Runtime", Outcome = UninstallOutcome.Failed },
                new UninstallItemStatus { Id = "scan-0", Name = "Runtime", Outcome = UninstallOutcome.Completed }
            }, false));
            Finish(run);

            CollectionAssert.AreEqual(new[] { "scan-0", "scan-1" }, flow.StatusRows.Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(new[] { UninstallOutcome.Completed, UninstallOutcome.Failed },
                flow.StatusRows.Select(x => x.Outcome).ToArray());
        }

        // ---- The fake service ----

        [TestMethod]
        public void The_sample_leftovers_have_an_item_of_a_low_confidence_and_a_protected_item()
        {
            var items = FakeUninstallService.SampleLeftovers("Git");

            Assert.IsTrue(items.Any(x => x.Confidence == LeftoverConfidence.Questionable));
            Assert.IsTrue(items.Any(x => x.IsProtected));
            Assert.IsTrue(items.All(x => x.Path.Length > 0));
        }

        [TestMethod]
        public void The_fake_service_does_not_delete_an_item_that_is_not_part_of_the_scan()
        {
            var service = new FakeUninstallService();
            var scan = new LeftoverScanResult(new[] { Leftover(@"C:\a", LeftoverConfidence.VeryGood) });
            var foreign = Leftover(@"C:\Windows", LeftoverConfidence.VeryGood);

            var result = service.RemoveLeftoversAsync(scan, new[] { foreign }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreEqual(LeftoverOutcome.Protected, result.Items.Single().Outcome);
        }
    }

    /// <summary>Completes the first application and then waits for the gate.</summary>
    internal sealed class GateAfterFirstService : IUninstallService
    {
        private readonly FakeUninstallService _inner = new();
        private readonly TaskCompletionSource<bool> _gate;

        public GateAfterFirstService(TaskCompletionSource<bool> gate)
        {
            _gate = gate;
        }

        public string? GetUnavailableReason() => null;

        public Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan,
            IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken) =>
            _inner.FindLeftoverProcessesAsync(scan, selected, cancellationToken);

        public Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes,
            CancellationToken cancellationToken) => _inner.StopProcessesAsync(processes, cancellationToken);

        public bool CanRestartElevated() => _inner.CanRestartElevated();

        public ElevationRestartResult RestartElevated() => _inner.RestartElevated();

        public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options) =>
            _inner.CreatePlan(applications, options);

        public Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan, CancellationToken cancellationToken) =>
            _inner.FindRunningProcessesAsync(plan, cancellationToken);

        public Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken)
        {
            var first = true;
            var gated = new Progress(progress, statuses =>
            {
                // The second application waits from the moment that the first one is completed.
                if (first && statuses[0].Outcome == UninstallOutcome.Completed)
                {
                    first = false;
                    _inner.RunGate = _gate;
                }
            });
            return _inner.RunAsync(plan, gated, cancellationToken);
        }

        public Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            CancellationToken cancellationToken) => _inner.FindLeftoversAsync(run, progress, cancellationToken);

        public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken) => _inner.RemoveLeftoversAsync(scan, selected, cancellationToken);

        private sealed class Progress : IProgress<IReadOnlyList<UninstallItemStatus>>
        {
            private readonly IProgress<IReadOnlyList<UninstallItemStatus>>? _next;
            private readonly Action<IReadOnlyList<UninstallItemStatus>> _before;

            public Progress(IProgress<IReadOnlyList<UninstallItemStatus>>? next, Action<IReadOnlyList<UninstallItemStatus>> before)
            {
                _next = next;
                _before = before;
            }

            public void Report(IReadOnlyList<UninstallItemStatus> value)
            {
                _before(value);
                _next?.Report(value);
            }
        }
    }

    /// <summary>A run that does not end at a cancel, as an uninstaller that still runs. The test completes it.</summary>
    internal sealed class HoldingUninstallService : IUninstallService
    {
        private readonly FakeUninstallService _inner = new();
        private readonly TaskCompletionSource<UninstallRunResult> _completion = new();

        public CancellationToken Token { get; private set; }
        public IProgress<IReadOnlyList<UninstallItemStatus>>? Progress { get; private set; }

        public string? GetUnavailableReason() => null;

        public Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan,
            IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken) =>
            _inner.FindLeftoverProcessesAsync(scan, selected, cancellationToken);

        public Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes,
            CancellationToken cancellationToken) => _inner.StopProcessesAsync(processes, cancellationToken);

        public bool CanRestartElevated() => _inner.CanRestartElevated();

        public ElevationRestartResult RestartElevated() => _inner.RestartElevated();

        public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options) =>
            _inner.CreatePlan(applications, options);

        public Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan, CancellationToken cancellationToken) =>
            _inner.FindRunningProcessesAsync(plan, cancellationToken);

        public Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            Progress = progress;
            return _completion.Task;
        }

        public void Complete(UninstallRunResult result) => _completion.SetResult(result);

        public Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            CancellationToken cancellationToken) => _inner.FindLeftoversAsync(run, progress, cancellationToken);

        public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken) => _inner.RemoveLeftoversAsync(scan, selected, cancellationToken);
    }

    internal sealed class ThrowingUninstallService : IUninstallService
    {
        private readonly FakeUninstallService _inner = new();

        public bool RunThrows { get; set; } = true;
        public bool ScanThrows { get; set; } = true;

        public string? GetUnavailableReason() => null;

        public Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan,
            IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken) =>
            _inner.FindLeftoverProcessesAsync(scan, selected, cancellationToken);

        public Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes,
            CancellationToken cancellationToken) => _inner.StopProcessesAsync(processes, cancellationToken);

        public bool CanRestartElevated() => _inner.CanRestartElevated();

        public ElevationRestartResult RestartElevated() => _inner.RestartElevated();

        public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options) =>
            _inner.CreatePlan(applications, options);

        public Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan, CancellationToken cancellationToken) =>
            _inner.FindRunningProcessesAsync(plan, cancellationToken);

        public Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken)
        {
            if (RunThrows) throw new InvalidOperationException("engine failed");
            return _inner.RunAsync(plan, progress, cancellationToken);
        }

        public Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            if (ScanThrows) return Task.FromException<LeftoverScanResult>(new InvalidOperationException("engine failed"));
            return _inner.FindLeftoversAsync(run, progress, cancellationToken);
        }

        public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("engine failed");
        }
    }

    /// <summary>A removal that deletes the first item and is then cancelled.</summary>
    internal sealed class CancelledRemovalService : IUninstallService
    {
        private readonly FakeUninstallService _inner = new();

        public LeftoverScanResult? Leftovers
        {
            get => _inner.Leftovers;
            set => _inner.Leftovers = value;
        }

        public string? GetUnavailableReason() => null;

        public Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan,
            IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken) =>
            _inner.FindLeftoverProcessesAsync(scan, selected, cancellationToken);

        public Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes,
            CancellationToken cancellationToken) => _inner.StopProcessesAsync(processes, cancellationToken);

        public bool CanRestartElevated() => _inner.CanRestartElevated();

        public ElevationRestartResult RestartElevated() => _inner.RestartElevated();

        public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options) =>
            _inner.CreatePlan(applications, options);

        public Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan, CancellationToken cancellationToken) =>
            _inner.FindRunningProcessesAsync(plan, cancellationToken);

        public Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken) => _inner.RunAsync(plan, progress, cancellationToken);

        public Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            CancellationToken cancellationToken) => _inner.FindLeftoversAsync(run, progress, cancellationToken);

        public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken)
        {
            var results = selected.Select((item, index) => new LeftoverItemResult(item,
                index == 0 ? LeftoverOutcome.Deleted : LeftoverOutcome.NotReached, string.Empty)).ToList();
            return Task.FromResult(new LeftoverRemovalResult(results, true, @"C:\Backup"));
        }
    }
}
