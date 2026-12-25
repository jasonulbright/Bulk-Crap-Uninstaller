using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The flow with the fake service: the question before programs are stopped, the check before
    ///     leftovers are deleted and the restart with administrator rights. The fake service stops and starts
    ///     nothing.
    /// </summary>
    [TestClass]
    public class StopAndRestartFlowTests
    {
        private static void Finish(Task task)
        {
            Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(10)), "the step did not end");
        }

        private static RunningProcessInfo Process(string name = "git-gui", int id = 4120)
        {
            return new RunningProcessInfo(id, name, @"C:\Program Files\Git\" + name + ".exe");
        }

        private static UninstallFlowViewModel Opened(FakeUninstallService service)
        {
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git") }, false);
            return flow;
        }

        /// <summary>A flow with a warning in the confirmation: one start found the programs of the service.</summary>
        private static UninstallFlowViewModel Warned(FakeUninstallService service)
        {
            var flow = Opened(service);
            Finish(flow.StartAsync());
            Assert.IsTrue(flow.HasRunningProcessWarning);
            return flow;
        }

        /// <summary>A flow at the leftovers of a real run, with the items that are selected at the start.</summary>
        private static UninstallFlowViewModel AtLeftovers(FakeUninstallService service)
        {
            var flow = Opened(service);
            Finish(flow.StartAsync());
            Finish(flow.FindLeftoversAsync());
            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            Assert.IsTrue(flow.SelectedLeftoverCount > 0);
            return flow;
        }

        // ---- Stop, in the confirmation ----

        [TestMethod]
        public void A_warning_offers_the_stop_and_stops_nothing()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Warned(service);

            Assert.IsTrue(flow.CanOfferStop);
            Assert.IsTrue(flow.ShowsStopOffer);
            Assert.IsFalse(flow.IsStopConfirmVisible);
            Assert.IsTrue(flow.ShowsRunningProcessWarning);
            Assert.AreEqual(Strings.Confirm_ProcessHintStop, flow.RunningProcessHint);
            Assert.AreEqual(Strings.Confirm_ProcessList, flow.RunningProcessListName);
            Assert.IsTrue(flow.RequestStopProcessesCommand.CanExecute(null));
            Assert.IsFalse(flow.ConfirmStopProcessesCommand.CanExecute(null), "there is no question yet");
            Assert.AreEqual(0, service.StopRequests.Count);
        }

        [TestMethod]
        public void The_stop_asks_first_and_names_the_count()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process("git-gui", 4120));
            service.RunningProcesses.Add(Process("ssh-agent", 77));
            var flow = Warned(service);

            flow.RequestStopProcessesCommand.Execute(null);

            Assert.IsTrue(flow.IsStopConfirmVisible);
            Assert.IsFalse(flow.ShowsStopOffer);
            Assert.AreEqual(string.Format(Strings.Stop_Confirm, 2), flow.StopConfirmText);
            Assert.AreEqual(2, flow.RunningProcesses.Count, "the programs stay listed below the question");
            Assert.IsTrue(flow.ConfirmStopProcessesCommand.CanExecute(null));
            Assert.AreEqual(0, service.StopRequests.Count);
        }

        [TestMethod]
        public void The_answer_no_stops_nothing_and_keeps_the_warning()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Warned(service);
            flow.RequestStopProcessesCommand.Execute(null);

            flow.CancelStopProcessesCommand.Execute(null);

            Assert.IsFalse(flow.IsStopConfirmVisible);
            Assert.IsTrue(flow.ShowsStopOffer);
            Assert.IsTrue(flow.HasRunningProcessWarning);
            Assert.AreEqual(0, service.StopRequests.Count);
        }

        [TestMethod]
        public void A_stop_without_the_question_does_nothing()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Warned(service);

            Finish(flow.StopProcessesAsync());
            flow.ConfirmStopProcessesCommand.Execute(null);

            Assert.AreEqual(0, service.StopRequests.Count);
            Assert.AreEqual(1, service.RunningProcesses.Count);
        }

        [TestMethod]
        public void The_answer_yes_stops_the_listed_programs_and_does_not_start_the_run()
        {
            var service = new FakeUninstallService();
            var first = Process("git-gui", 4120);
            var second = Process("ssh-agent", 77);
            service.RunningProcesses.Add(first);
            service.RunningProcesses.Add(second);
            var flow = Warned(service);
            flow.RequestStopProcessesCommand.Execute(null);

            Finish(flow.StopProcessesAsync());

            CollectionAssert.AreEqual(new[] { first, second }, service.StopRequests.Single().ToArray());
            Assert.IsFalse(flow.HasRunningProcessWarning);
            Assert.IsFalse(flow.ShowsRunningProcessWarning);
            Assert.AreEqual(string.Format(Strings.Stop_AllStopped, 2), flow.ProcessStopText);
            Assert.IsTrue(flow.HasProcessStopText);
            Assert.AreEqual(FlowStep.Confirm, flow.Step, "the user starts the run");
            Assert.AreEqual(0, service.Runs.Count);
            Assert.IsFalse(flow.RunningProcessesAcknowledged);

            Finish(flow.StartAsync());
            Assert.AreEqual(1, service.Runs.Count);
            Assert.AreEqual(string.Empty, flow.ProcessStopText);
        }

        [TestMethod]
        public void A_program_that_is_not_stopped_stays_listed_with_the_reason()
        {
            var service = new FakeUninstallService();
            var first = Process("git-gui", 4120);
            var second = Process("ssh-agent", 77);
            service.RunningProcesses.Add(first);
            service.RunningProcesses.Add(second);
            service.StopOutcomes[77] = new ProcessStopResult(second, ProcessStopOutcome.Refused, Strings.Stop_SystemProgram);
            var flow = Warned(service);
            flow.RequestStopProcessesCommand.Execute(null);

            Finish(flow.StopProcessesAsync());

            Assert.IsTrue(flow.HasRunningProcessWarning);
            CollectionAssert.AreEqual(new[] { "ssh-agent" }, flow.RunningProcesses.Select(x => x.Name).ToArray());
            Assert.AreEqual(string.Format(Strings.Stop_SomeRemain, 1, 1), flow.RunningProcessText);
            Assert.IsTrue(flow.HasProcessStopNotes);
            Assert.AreEqual(string.Format(Strings.Stop_ResultLine, "ssh-agent", 77, Strings.StopOutcome_Refused, Strings.Stop_SystemProgram),
                flow.ProcessStopNotes.Single());
            Assert.AreEqual(string.Empty, flow.ProcessStopText);
            Assert.IsFalse(flow.RunningProcessesAcknowledged);
            Assert.IsTrue(flow.ShowsStopOffer, "the user can ask again");
            Assert.AreEqual(0, service.Runs.Count);
        }

        [TestMethod]
        public void A_stop_that_throws_keeps_the_list_and_gives_the_error()
        {
            var service = new FailingStopService();
            service.Inner.RunningProcesses.Add(Process());
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git") }, false);
            Finish(flow.StartAsync());
            flow.RequestStopProcessesCommand.Execute(null);

            Finish(flow.StopProcessesAsync());

            Assert.IsTrue(flow.HasRunningProcessWarning);
            Assert.AreEqual(1, flow.RunningProcesses.Count);
            Assert.AreEqual(string.Format(Strings.Confirm_ProcessCheckFailed, "the stop failed"), flow.RunningProcessText);
            Assert.IsFalse(flow.IsStoppingProcesses);
        }

        [TestMethod]
        public void While_programs_are_stopped_no_run_starts_and_no_second_stop_starts()
        {
            var service = new FakeUninstallService { StopGate = new TaskCompletionSource<bool>() };
            service.RunningProcesses.Add(Process());
            var flow = Warned(service);
            flow.RequestStopProcessesCommand.Execute(null);

            var stop = flow.StopProcessesAsync();

            Assert.IsTrue(flow.IsStoppingProcesses);
            Assert.IsFalse(flow.CanOfferStop);
            Assert.IsFalse(flow.RequestStopProcessesCommand.CanExecute(null));
            Assert.IsFalse(flow.StartCommand.CanExecute(null));
            Finish(flow.StartAsync());
            Assert.AreEqual(0, service.Runs.Count);

            service.StopGate.SetResult(true);
            Finish(stop);
            Assert.IsFalse(flow.IsStoppingProcesses);
            Assert.AreEqual(1, service.StopRequests.Count);
        }

        [TestMethod]
        public void A_flow_that_closes_while_programs_are_stopped_shows_nothing_afterwards()
        {
            var service = new FakeUninstallService { StopGate = new TaskCompletionSource<bool>() };
            service.RunningProcesses.Add(Process());
            var flow = Warned(service);
            flow.RequestStopProcessesCommand.Execute(null);
            var stop = flow.StopProcessesAsync();

            flow.CancelCommand.Execute(null);
            service.StopGate.SetResult(true);
            Finish(stop);

            Assert.IsFalse(flow.IsOpen);
            Assert.AreEqual(string.Empty, flow.ProcessStopText);
            Assert.IsFalse(flow.HasRunningProcessWarning);
        }

        [TestMethod]
        public void A_program_that_is_never_stopped_is_shown_with_a_note_and_gets_no_stop_offer()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(new RunningProcessInfo(900, "explorer", @"C:\Windows\explorer.exe") { IsModuleOnly = true, CanStop = false });
            var flow = Warned(service);

            var row = flow.RunningProcesses.Single();
            Assert.IsFalse(row.CanStop);
            Assert.IsTrue(row.HasNote);
            Assert.AreEqual(Strings.Process_NoteModuleOnly, row.Note);
            StringAssert.EndsWith(row.AccessibleName, Strings.Process_NoteModuleOnly);
            Assert.IsFalse(flow.CanOfferStop);
            Assert.IsFalse(flow.ShowsStopOffer);
            Assert.AreEqual(Strings.Confirm_ProcessHint, flow.RunningProcessHint);
            flow.RequestStopProcessesCommand.Execute(null);
            Assert.IsFalse(flow.IsStopConfirmVisible);
            Finish(flow.StopProcessesAsync());
            Assert.AreEqual(0, service.StopRequests.Count);

            flow.RunningProcessesAcknowledged = true;
            Finish(flow.StartAsync());
            Assert.AreEqual(1, service.Runs.Count, "the user can still confirm and continue");
        }

        [TestMethod]
        public void Only_the_programs_that_can_be_stopped_are_counted_and_sent_to_the_stop()
        {
            var service = new FakeUninstallService();
            var git = Process("git-gui", 4120);
            var shell = new RunningProcessInfo(900, "explorer", @"C:\Windows\explorer.exe") { IsModuleOnly = true, CanStop = false };
            var system = new RunningProcessInfo(901, "tool", @"C:\Windows\Vendor\tool.exe") { CanStop = false };
            service.RunningProcesses.Add(git);
            service.RunningProcesses.Add(shell);
            service.RunningProcesses.Add(system);
            var flow = Warned(service);
            Assert.AreEqual(Strings.Process_NoteNotStopped, flow.RunningProcesses[2].Note);
            Assert.AreEqual(string.Empty, flow.RunningProcesses[0].Note);
            Assert.IsFalse(flow.RunningProcesses[0].HasNote);

            flow.RequestStopProcessesCommand.Execute(null);
            Assert.AreEqual(string.Format(Strings.Stop_Confirm, 1), flow.StopConfirmText);
            Finish(flow.StopProcessesAsync());

            CollectionAssert.AreEqual(new[] { git }, service.StopRequests.Single().ToArray());
            Assert.IsTrue(flow.HasRunningProcessWarning);
            CollectionAssert.AreEqual(new[] { "explorer", "tool" }, flow.RunningProcesses.Select(x => x.Name).ToArray());
            Assert.AreEqual(string.Format(Strings.Stop_SomeRemain, 1, 2), flow.RunningProcessText);
            Assert.IsFalse(flow.CanOfferStop, "nothing that is left can be stopped");
        }

        [TestMethod]
        public void The_sample_service_refuses_a_program_that_is_never_stopped()
        {
            var service = new FakeUninstallService();
            var shell = new RunningProcessInfo(900, "explorer", @"C:\Windows\explorer.exe") { IsModuleOnly = true, CanStop = false };
            service.RunningProcesses.Add(shell);

            var task = service.StopProcessesAsync(new[] { shell }, System.Threading.CancellationToken.None);
            Finish(task);

            Assert.AreEqual(ProcessStopOutcome.Refused, task.Result.Single().Outcome);
            Assert.AreEqual(Strings.Stop_LoadsFileOnly, task.Result.Single().Message);
            Assert.AreEqual(1, service.RunningProcesses.Count);
        }

        [TestMethod]
        public void A_simulation_does_not_offer_the_stop()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Opened(service);
            flow.Simulate = true;

            Finish(flow.StartAsync());

            Assert.IsTrue(flow.HasRunningProcessWarning);
            Assert.IsFalse(flow.CanOfferStop);
            Assert.IsFalse(flow.ShowsStopOffer);
            Assert.AreEqual(Strings.Confirm_ProcessHint, flow.RunningProcessHint);
            flow.RequestStopProcessesCommand.Execute(null);
            Assert.IsFalse(flow.IsStopConfirmVisible);
        }

        [TestMethod]
        public void A_change_of_the_list_takes_the_question_away()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Warned(service);
            flow.RequestStopProcessesCommand.Execute(null);

            flow.PreferQuiet = true;

            Assert.IsFalse(flow.IsStopConfirmVisible);
            Assert.IsFalse(flow.HasRunningProcessWarning);
            Assert.IsFalse(flow.ConfirmStopProcessesCommand.CanExecute(null));
        }

        // ---- The check before leftovers are deleted ----

        [TestMethod]
        public void Leftovers_are_deleted_at_once_when_no_program_runs_from_them()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service);

            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(1, service.LeftoverProcessChecks);
            Assert.AreEqual(1, service.Removals.Count);
            Assert.AreEqual(FlowStep.LeftoverResults, flow.Step);
        }

        [TestMethod]
        public void A_program_in_the_selected_leftovers_stops_the_removal_and_is_listed()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service);
            service.LeftoverProcesses.Add(Process("updater", 31));

            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            Assert.AreEqual(0, service.Removals.Count);
            Assert.IsTrue(flow.HasRunningProcessWarning);
            Assert.IsTrue(flow.ShowsRunningProcessWarning);
            Assert.AreEqual(string.Format(Strings.Leftovers_ProcessesFound, 1), flow.RunningProcessText);
            Assert.AreEqual(Strings.Leftovers_ProcessList, flow.RunningProcessListName);
            Assert.AreEqual("updater", flow.RunningProcesses.Single().Name);
            Assert.IsTrue(flow.CanOfferStop);
        }

        [TestMethod]
        public void The_leftover_check_runs_also_when_the_check_before_the_uninstall_is_off()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service);
            flow.CheckRunningProcesses = false;
            Finish(flow.StartAsync());
            Finish(flow.FindLeftoversAsync());
            service.LeftoverProcesses.Add(Process("updater", 31));

            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(0, service.ProcessChecks);
            Assert.AreEqual(1, service.LeftoverProcessChecks);
            Assert.AreEqual(0, service.Removals.Count);
        }

        [TestMethod]
        public void The_removal_starts_after_the_user_confirms_the_running_programs()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service);
            service.LeftoverProcesses.Add(Process("updater", 31));
            Finish(flow.RemoveLeftoversAsync());

            flow.RunningProcessesAcknowledged = true;
            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(1, service.Removals.Count);
            Assert.AreEqual(0, service.StopRequests.Count);
            Assert.AreEqual(FlowStep.LeftoverResults, flow.Step);
            Assert.IsFalse(flow.ShowsRunningProcessWarning);
        }

        [TestMethod]
        public void Programs_in_the_leftovers_are_stopped_after_the_question_and_the_removal_waits_for_the_user()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service);
            var updater = Process("updater", 31);
            service.LeftoverProcesses.Add(updater);
            Finish(flow.RemoveLeftoversAsync());

            flow.RequestStopProcessesCommand.Execute(null);
            Finish(flow.StopProcessesAsync());

            CollectionAssert.AreEqual(new[] { updater }, service.StopRequests.Single().ToArray());
            Assert.IsFalse(flow.HasRunningProcessWarning);
            Assert.AreEqual(string.Format(Strings.Stop_AllStopped, 1), flow.ProcessStopText);
            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            Assert.AreEqual(0, service.Removals.Count);

            Finish(flow.RemoveLeftoversAsync());
            Assert.AreEqual(1, service.Removals.Count);
        }

        [TestMethod]
        public void A_change_of_the_selection_clears_the_warning_and_the_confirmation()
        {
            var service = new FakeUninstallService();
            var flow = AtLeftovers(service);
            service.LeftoverProcesses.Add(Process("updater", 31));
            Finish(flow.RemoveLeftoversAsync());
            flow.RunningProcessesAcknowledged = true;

            flow.LeftoverItems.First(x => x.IsChecked).IsChecked = false;

            Assert.IsFalse(flow.HasRunningProcessWarning);
            Assert.IsFalse(flow.RunningProcessesAcknowledged);
            Assert.AreEqual(0, service.Removals.Count);
        }

        [TestMethod]
        public void A_leftover_check_that_fails_stops_the_removal()
        {
            var service = new FailingStopService { LeftoverCheckThrows = true };
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git") }, false);
            Finish(flow.StartAsync());
            Finish(flow.FindLeftoversAsync());

            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            Assert.AreEqual(0, service.Inner.Removals.Count);
            Assert.IsTrue(flow.HasRunningProcessWarning);
            Assert.AreEqual(string.Format(Strings.Confirm_ProcessCheckFailed, "the check failed"), flow.RunningProcessText);
            Assert.IsFalse(flow.CanOfferStop, "no program is listed");
        }

        [TestMethod]
        public void A_preview_runs_no_leftover_check()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service);
            flow.Simulate = true;
            Finish(flow.StartAsync());
            Finish(flow.FindLeftoversAsync());

            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(0, service.LeftoverProcessChecks);
            Assert.AreEqual(0, service.Removals.Count);
        }

        // ---- Restart with administrator rights ----

        private static FakeUninstallService NotElevated(bool restartPossible = true)
        {
            return new FakeUninstallService { UnavailableReason = Strings.Uninstall_NeedsAdministrator, RestartPossible = restartPossible };
        }

        [TestMethod]
        public void The_restart_is_offered_only_when_a_real_run_is_blocked_and_the_service_can_restart()
        {
            Assert.IsTrue(Opened(NotElevated()).CanRestartElevated);
            Assert.IsTrue(Opened(NotElevated()).ShowsRestartOffer);
            Assert.IsFalse(Opened(NotElevated(false)).CanRestartElevated);
            Assert.IsFalse(Opened(new FakeUninstallService { RestartPossible = true }).CanRestartElevated,
                "a service that can run needs no restart");
        }

        [TestMethod]
        public void The_restart_asks_first()
        {
            var service = NotElevated();
            var flow = Opened(service);
            Assert.IsFalse(flow.ConfirmRestartCommand.CanExecute(null));

            flow.RequestRestartCommand.Execute(null);

            Assert.IsTrue(flow.IsRestartConfirmVisible);
            Assert.IsFalse(flow.ShowsRestartOffer);
            Assert.AreEqual(0, service.RestartRequests);

            flow.CancelRestartCommand.Execute(null);
            Assert.IsFalse(flow.IsRestartConfirmVisible);
            Assert.IsTrue(flow.ShowsRestartOffer);
            Assert.AreEqual(0, service.RestartRequests);
        }

        [TestMethod]
        public void The_answer_yes_restarts_once_and_reports_before_and_after()
        {
            var service = NotElevated();
            var flow = Opened(service);
            var events = new List<string>();
            flow.RestartStarting += () => events.Add("starting:" + service.RestartRequests);
            flow.RestartStarted += () => events.Add("started:" + service.RestartRequests);
            flow.RequestRestartCommand.Execute(null);

            flow.ConfirmRestartCommand.Execute(null);

            CollectionAssert.AreEqual(new[] { "starting:0", "started:1" }, events);
            Assert.AreEqual(Strings.Restart_Started, flow.RestartMessage);
            Assert.IsFalse(flow.CanRestartElevated, "a second program is not started");
            flow.RequestRestartCommand.Execute(null);
            flow.ConfirmRestartCommand.Execute(null);
            Assert.AreEqual(1, service.RestartRequests);
        }

        [TestMethod]
        public void A_restart_that_fails_gives_the_reason_and_keeps_the_window()
        {
            var service = NotElevated();
            service.RestartProblem = Strings.Restart_Cancelled;
            var flow = Opened(service);
            var started = 0;
            flow.RestartStarted += () => started++;
            flow.RequestRestartCommand.Execute(null);

            flow.ConfirmRestartCommand.Execute(null);

            Assert.AreEqual(0, started);
            Assert.AreEqual(string.Format(Strings.Restart_Failed, Strings.Restart_Cancelled), flow.RestartMessage);
            Assert.IsTrue(flow.HasRestartMessage);
            Assert.IsTrue(flow.IsOpen);
            Assert.IsTrue(flow.ShowsRestartOffer, "the user can ask again");
            Assert.IsTrue(flow.IsSimulationOnly);
        }

        [TestMethod]
        public void The_restart_is_not_offered_after_the_confirmation_step_and_a_new_flow_has_no_old_message()
        {
            var service = NotElevated();
            service.RestartProblem = "no";
            var flow = Opened(service);
            flow.RequestRestartCommand.Execute(null);
            flow.ConfirmRestartCommand.Execute(null);
            Assert.IsTrue(flow.HasRestartMessage);

            Finish(flow.StartAsync());
            Assert.AreEqual(FlowStep.Results, flow.Step);
            Assert.IsFalse(flow.CanRestartElevated);

            flow.CloseCommand.Execute(null);
            flow.Open(new[] { TestData.App("Git") }, false);
            Assert.IsFalse(flow.HasRestartMessage);
            Assert.IsTrue(flow.CanRestartElevated);
        }

        [TestMethod]
        public void The_window_saves_its_settings_before_the_restart_and_asks_to_close_after_it()
        {
            var service = NotElevated();
            var store = new InMemorySettingsStore();
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(new[] { TestData.App("Git") }), service, store);
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            var closes = 0;
            viewModel.CloseRequested += () => closes++;
            viewModel.VisibleRows.Single().IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            var saves = store.SaveCount;

            viewModel.Flow.RequestRestartCommand.Execute(null);
            Assert.AreEqual(0, closes);
            viewModel.Flow.ConfirmRestartCommand.Execute(null);

            Assert.AreEqual(1, service.RestartRequests);
            Assert.AreEqual(1, closes);
            Assert.AreEqual(saves + 1, store.SaveCount);
        }

        [TestMethod]
        public void A_restart_that_fails_does_not_close_the_window()
        {
            var service = NotElevated();
            service.RestartProblem = "no";
            var viewModel = TestData.Loaded(service, TestData.App("Git"));
            var closes = 0;
            viewModel.CloseRequested += () => closes++;
            viewModel.VisibleRows.Single().IsChecked = true;
            viewModel.UninstallCommand.Execute(null);

            viewModel.Flow.RequestRestartCommand.Execute(null);
            viewModel.Flow.ConfirmRestartCommand.Execute(null);

            Assert.AreEqual(0, closes);
        }

        [TestMethod]
        public void Each_stop_outcome_has_a_text()
        {
            Assert.AreEqual(Strings.StopOutcome_Stopped, UninstallText.StopOutcome(ProcessStopOutcome.Stopped));
            Assert.AreEqual(Strings.StopOutcome_AlreadyEnded, UninstallText.StopOutcome(ProcessStopOutcome.AlreadyEnded));
            Assert.AreEqual(Strings.StopOutcome_Refused, UninstallText.StopOutcome(ProcessStopOutcome.Refused));
            Assert.IsFalse(string.IsNullOrEmpty(UninstallText.StopOutcome(ProcessStopOutcome.Failed)));
        }
    }

    /// <summary>A service whose stop, or whose check of the leftovers, throws.</summary>
    internal sealed class FailingStopService : IUninstallService
    {
        public FakeUninstallService Inner { get; } = new();

        public bool LeftoverCheckThrows { get; set; }

        public string? GetUnavailableReason() => null;

        public Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan,
            IReadOnlyList<LeftoverItem> selected, System.Threading.CancellationToken cancellationToken)
        {
            if (LeftoverCheckThrows) throw new InvalidOperationException("the check failed");
            return Inner.FindLeftoverProcessesAsync(scan, selected, cancellationToken);
        }

        public Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes,
            System.Threading.CancellationToken cancellationToken) =>
            Task.FromException<IReadOnlyList<ProcessStopResult>>(new InvalidOperationException("the stop failed"));

        public bool CanRestartElevated() => false;

        public ElevationRestartResult RestartElevated() => Inner.RestartElevated();

        public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options) =>
            Inner.CreatePlan(applications, options);

        public Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan,
            System.Threading.CancellationToken cancellationToken) => Inner.FindRunningProcessesAsync(plan, cancellationToken);

        public Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            System.Threading.CancellationToken cancellationToken) => Inner.RunAsync(plan, progress, cancellationToken);

        public Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            System.Threading.CancellationToken cancellationToken) => Inner.FindLeftoversAsync(run, progress, cancellationToken);

        public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            System.Threading.CancellationToken cancellationToken) => Inner.RemoveLeftoversAsync(scan, selected, cancellationToken);
    }
}
