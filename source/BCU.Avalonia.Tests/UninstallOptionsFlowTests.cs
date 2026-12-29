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
    ///     The options of an uninstall in the flow, with the fake service. No uninstaller and no command starts,
    ///     no restore point is made and no process list is read.
    /// </summary>
    [TestClass]
    public class UninstallOptionsFlowTests
    {
        private static void Finish(Task task)
        {
            Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(10)), "the step did not end");
        }

        private static UninstallFlowViewModel Opened(IUninstallService service, params ApplicationInfo[] applications)
        {
            var flow = new UninstallFlowViewModel(service);
            flow.Open(applications.Length == 0 ? new[] { TestData.App("Git") } : applications, false);
            return flow;
        }

        private static ApplicationInfo StoreApp(string name) => TestData.App(name, CertificateState.StoreApp, kind: FakeUninstallService.StoreKind);

        private static RunningProcessInfo Process(string name = "git-gui", int id = 4120)
        {
            return new RunningProcessInfo(id, name, @"C:\Program Files\Git\" + name + ".exe");
        }

        [TestMethod]
        public void Advanced_preferences_survive_json_and_do_not_apply_to_easy_mode()
        {
            var flow = Opened(new FakeUninstallService());
            flow.Concurrent = true;
            flow.LimitIndex = 3;
            flow.CreateRestorePoint = true;
            flow.SelectionIndex = 2;
            flow.StopStuck = false;
            flow.IntelligentSort = true;
            var settings = new AppSettings { Uninstall = flow.CurrentOptions().Preferences };
            var json = System.Text.Json.JsonSerializer.Serialize(settings);
            Assert.AreEqual(settings.Uninstall,
                System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json)!.Sanitized().Uninstall);
            Assert.AreEqual(5, settings.Uninstall.Maximum);
            Assert.AreEqual(LeftoverSelection.None, settings.Uninstall.Selection);
            var invalid = new UninstallPreferences { Maximum = 100, Selection = (LeftoverSelection)99 }.Sanitized();
            Assert.AreEqual(2, invalid.Maximum);
            Assert.AreEqual(LeftoverSelection.None, invalid.Selection);
            flow.Cancel();
            flow.Open(new[] { TestData.App("Git") }, false, true);
            Assert.AreEqual(new UninstallPreferences(), flow.CurrentOptions().Preferences);
            Assert.IsFalse(flow.CreateRestorePoint);
        }

        [TestMethod]
        public void Automatic_close_requires_a_successful_real_run()
        {
            var flow = Opened(new FakeUninstallService());
            flow.AutoClose = true;
            flow.Simulate = true;
            Finish(flow.StartAsync());
            Assert.IsTrue(flow.IsResults);
            flow.Close();
            flow.Open(new[] { TestData.App("Git") }, false);
            Finish(flow.StartAsync());
            Assert.IsFalse(flow.IsOpen);
        }

        // ---- Defaults ----

        [TestMethod]
        public void The_options_start_at_their_defaults()
        {
            var flow = Opened(new FakeUninstallService());

            Assert.IsFalse(flow.Simulate);
            Assert.IsTrue(flow.CanChangeSimulate);
            Assert.IsFalse(flow.IsSimulationOnly);
            Assert.AreEqual(string.Empty, flow.SimulationOnlyText);
            Assert.IsFalse(flow.CreateRestorePoint);
            Assert.IsTrue(flow.CheckRunningProcesses);
            Assert.IsFalse(flow.StoreAllUsers);
            Assert.IsTrue(flow.StoreCurrentUser);
            Assert.IsFalse(flow.StoreDeprovision);
            Assert.IsFalse(flow.RunCommands);
            Assert.AreEqual(new UninstallOptions().PreferQuiet, flow.CurrentOptions().PreferQuiet);
            Assert.AreEqual(0, flow.CurrentOptions().PreCommands.Count);
            Assert.AreEqual(string.Format(Strings.Confirm_Start, 1), flow.StartText);
        }

        [TestMethod]
        public void Only_saved_preferences_stay_for_the_next_run()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service, StoreApp("Notes"));
            flow.Simulate = true;
            flow.CreateRestorePoint = true;
            flow.CheckRunningProcesses = false;
            flow.StoreAllUsers = true;
            flow.StoreDeprovision = true;
            flow.RunCommands = true;
            flow.PreCommandsText = "one.exe";
            flow.PostCommandsText = "two.exe";
            flow.Cancel();

            flow.Open(new[] { StoreApp("Notes") }, false);

            Assert.AreEqual(new UninstallOptions().Simulate, flow.Simulate);
            Assert.IsTrue(flow.CreateRestorePoint);
            Assert.IsTrue(flow.CheckRunningProcesses);
            Assert.IsFalse(flow.StoreAllUsers);
            Assert.IsFalse(flow.StoreDeprovision);
            Assert.IsFalse(flow.RunCommands);
            Assert.AreEqual(string.Empty, flow.PreCommandsText);
            Assert.AreEqual(string.Empty, flow.PostCommandsText);
            Assert.AreEqual(StoreRemovalScope.CurrentUser, service.CreatePlan(new[] { StoreApp("Notes") }, flow.CurrentOptions()).Options.StoreScope);
        }

        [TestMethod]
        public void The_run_gets_the_options_of_the_confirmation()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service, StoreApp("Notes"));
            flow.PreferQuiet = true;
            flow.CreateRestorePoint = true;
            flow.StoreAllUsers = true;
            flow.StoreDeprovision = true;
            flow.RunCommands = true;
            flow.PreCommandsText = "  net stop example  \r\n\r\n\"C:\\Tools\\prepare.cmd\" /quick\n";
            flow.PostCommandsText = "cleanup.exe";

            Finish(flow.StartAsync());

            var options = service.Runs.Single().Options;
            Assert.IsTrue(options.PreferQuiet);
            Assert.IsFalse(options.Simulate);
            Assert.IsTrue(options.CreateRestorePoint);
            Assert.AreEqual(StoreRemovalScope.AllUsers, options.StoreScope);
            Assert.IsTrue(options.StoreDeprovision);
            CollectionAssert.AreEqual(new[] { "net stop example", "\"C:\\Tools\\prepare.cmd\" /quick" }, options.PreCommands.ToArray());
            CollectionAssert.AreEqual(new[] { "cleanup.exe" }, options.PostCommands.ToArray());
        }

        [TestMethod]
        public void The_run_gets_the_rows_that_the_confirmation_showed()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service, TestData.App("Git"), TestData.App("Edge", isProtected: true));
            var shown = flow.PlanRows.Select(x => x.Item).ToList();
            flow.RunCommands = true;
            flow.PreCommandsText = "one.exe";

            Finish(flow.StartAsync());

            CollectionAssert.AreEqual(shown, service.Runs.Single().Items.ToList());
        }

        // ---- Commands ----

        [TestMethod]
        public void Commands_are_given_to_the_run_only_when_the_choice_is_on()
        {
            var flow = Opened(new FakeUninstallService());
            flow.PreCommandsText = "one.exe";
            flow.PostCommandsText = "two.exe";

            Assert.AreEqual(0, flow.CurrentOptions().PreCommands.Count);
            Assert.AreEqual(0, flow.CurrentOptions().PostCommands.Count);

            flow.RunCommands = true;

            Assert.AreEqual(1, flow.CurrentOptions().PreCommands.Count);
            Assert.AreEqual(1, flow.CurrentOptions().PostCommands.Count);
        }

        [TestMethod]
        public void Command_text_is_one_command_for_each_line_that_is_not_blank()
        {
            CollectionAssert.AreEqual(new[] { "a", "b c", "d" },
                UninstallFlowViewModel.CommandLines("a\r\n  \r\n b c \n\n\rd\r\n").ToArray());
            Assert.AreEqual(0, UninstallFlowViewModel.CommandLines("  \r\n\t\n").Count);
            Assert.AreEqual(0, UninstallFlowViewModel.CommandLines(null!).Count);
        }

        [TestMethod]
        public void Typing_a_command_does_not_build_the_list_again()
        {
            var flow = Opened(new FakeUninstallService());
            var rows = flow.PlanRows;

            flow.RunCommands = true;
            flow.PreCommandsText = "one.exe";
            flow.CreateRestorePoint = true;
            flow.Simulate = true;

            Assert.AreSame(rows, flow.PlanRows);
        }

        // ---- Simulation ----

        [TestMethod]
        public void A_simulation_names_itself_on_the_start_button_and_in_the_titles()
        {
            var service = new FakeUninstallService { RunGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service);

            flow.Simulate = true;
            Assert.AreEqual(string.Format(Strings.Confirm_StartSimulation, 1), flow.StartText);

            var run = flow.StartAsync();
            Assert.AreEqual(FlowStep.Running, flow.Step);
            Assert.IsTrue(flow.IsSimulatedRun);
            Assert.AreEqual(Strings.Flow_SimulationRunningTitle, flow.Title);

            service.RunGate.SetResult(true);
            Finish(run);

            Assert.AreEqual(Strings.Flow_SimulationResultsTitle, flow.Title);
            Assert.IsTrue(service.Runs.Single().Options.Simulate);
        }

        [TestMethod]
        public void A_simulation_says_that_nothing_changed_and_does_not_read_the_list_again()
        {
            var service = new FakeUninstallService();
            var viewModel = TestData.Loaded(service, TestData.App("Git"));
            viewModel.SelectAllCommand.Execute(null);
            viewModel.UninstallCommand.Execute(null);
            bool? changed = null;
            viewModel.Flow.Closed += x => changed = x;
            viewModel.Flow.Simulate = true;

            Finish(viewModel.Flow.StartAsync());

            CollectionAssert.Contains(viewModel.Flow.RunNotes.ToList(), Strings.Note_Simulated);
            Assert.IsTrue(viewModel.Flow.ShowsRunNotes);

            viewModel.Flow.Close();

            Assert.AreEqual(false, changed);
        }

        [TestMethod]
        public void A_real_run_reads_the_list_again_and_has_no_simulation_note()
        {
            var flow = Opened(new FakeUninstallService());
            bool? changed = null;
            flow.Closed += x => changed = x;

            Finish(flow.StartAsync());

            Assert.IsFalse(flow.IsSimulatedRun);
            Assert.AreEqual(Strings.Flow_ResultsTitle, flow.Title);
            Assert.AreEqual(0, flow.RunNotes.Count);
            Assert.IsFalse(flow.ShowsRunNotes);

            flow.Close();
            Assert.AreEqual(true, changed);
        }

        [TestMethod]
        public void The_notes_of_the_service_are_shown_with_the_results()
        {
            var service = new FakeUninstallService();
            service.RunNotes.Add("A system restore point was made.");
            service.RunNotes.Add("Command failed: one.exe");
            var flow = Opened(service);

            Assert.IsFalse(flow.ShowsRunNotes);
            Finish(flow.StartAsync());

            CollectionAssert.AreEqual(service.RunNotes, flow.RunNotes.ToList());
            Assert.IsTrue(flow.ShowsRunNotes);

            flow.Close();
            Assert.AreEqual(0, flow.RunNotes.Count);
        }

        [TestMethod]
        public void Without_the_rights_for_a_real_run_the_flow_opens_for_a_simulation_only()
        {
            var service = new FakeUninstallService { UnavailableReason = "needs administrator rights" };
            var viewModel = TestData.Loaded(service, TestData.App("Git"));
            viewModel.SelectAllCommand.Execute(null);

            viewModel.UninstallCommand.Execute(null);

            var flow = viewModel.Flow;
            Assert.IsTrue(flow.IsOpen);
            Assert.IsTrue(flow.Simulate);
            Assert.IsFalse(flow.CanChangeSimulate);
            Assert.IsTrue(flow.IsSimulationOnly);
            Assert.AreEqual(string.Format(Strings.Confirm_SimulationOnly, "needs administrator rights"), flow.SimulationOnlyText);
            Assert.AreEqual(string.Format(Strings.Confirm_StartSimulation, 1), flow.StartText);

            flow.Simulate = false;
            Assert.IsTrue(flow.Simulate, "a real run must not be selectable");

            Finish(flow.StartAsync());

            Assert.IsTrue(service.Runs.Single().Options.Simulate);
        }

        [TestMethod]
        public void The_limit_to_a_simulation_ends_when_the_service_can_run_again()
        {
            var service = new FakeUninstallService { UnavailableReason = "needs administrator rights" };
            var flow = Opened(service);
            flow.Cancel();
            service.UnavailableReason = null;

            flow.Open(new[] { TestData.App("Git") }, false);

            Assert.IsFalse(flow.Simulate);
            Assert.IsTrue(flow.CanChangeSimulate);
        }

        // ---- Leftovers after a simulation ----

        [TestMethod]
        public void Leftovers_after_a_simulation_are_a_preview_that_selects_and_deletes_nothing()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service);
            flow.Simulate = true;
            Finish(flow.StartAsync());

            Assert.IsTrue(flow.CanFindLeftovers);
            Finish(flow.FindLeftoversAsync());

            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            Assert.IsTrue(flow.IsLeftoverPreview);
            Assert.AreEqual(Strings.Flow_LeftoverPreviewTitle, flow.Title);
            Assert.AreEqual(Strings.Leftovers_PreviewNote, flow.Message);
            Assert.AreEqual(Strings.Flow_Close, flow.CancelText);
            Assert.IsTrue(flow.LeftoverItems.Count > 0);
            Assert.AreEqual(0, flow.SelectedLeftoverCount);
            Assert.IsFalse(flow.CanSelectLeftovers);
            Assert.IsFalse(flow.ShowsLeftoverSelection);
            Assert.IsFalse(flow.CanRemoveLeftovers);
            Assert.IsFalse(flow.RemoveLeftoversCommand.CanExecute(null));
            Assert.IsFalse(flow.SelectGoodCommand.CanExecute(null));

            foreach (var item in flow.LeftoverItems)
            {
                Assert.IsFalse(item.CanSelect);
                item.IsChecked = true;
                Assert.IsFalse(item.IsChecked);
            }

            Finish(flow.RemoveLeftoversAsync());

            Assert.AreEqual(FlowStep.Leftovers, flow.Step);
            Assert.AreEqual(0, service.Removals.Count);
        }

        [TestMethod]
        public void A_preview_marks_only_the_items_that_the_guards_keep_as_blocked()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service);
            flow.Simulate = true;
            Finish(flow.StartAsync());
            Finish(flow.FindLeftoversAsync());

            var plain = flow.LeftoverItems.First(x => x.Confidence == LeftoverConfidence.VeryGood && !x.IsProtected);
            var guarded = flow.LeftoverItems.First(x => x.IsProtected);

            Assert.IsFalse(plain.IsBlocked);
            Assert.AreEqual(string.Empty, plain.ProtectedText);
            Assert.IsTrue(guarded.IsBlocked);
        }

        [TestMethod]
        public void Closing_a_preview_reports_no_change()
        {
            var flow = Opened(new FakeUninstallService());
            bool? changed = null;
            flow.Closed += x => changed = x;
            flow.Simulate = true;
            Finish(flow.StartAsync());
            Finish(flow.FindLeftoversAsync());

            flow.Cancel();

            Assert.IsFalse(flow.IsOpen);
            Assert.AreEqual(false, changed);
        }

        [TestMethod]
        public void The_fake_service_refuses_the_removal_of_a_preview()
        {
            var service = new FakeUninstallService();
            var plan = service.CreatePlan(new[] { TestData.App("Git") }, new UninstallOptions { Simulate = true });
            var run = service.RunAsync(plan, null, CancellationToken.None).Result;
            var scan = service.FindLeftoversAsync(run, null, CancellationToken.None).Result;

            Assert.IsTrue(run.Simulated);
            Assert.IsTrue(scan.IsPreview);
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                service.RemoveLeftoversAsync(scan, scan.Items, CancellationToken.None));
            Assert.AreEqual(0, service.Removals.Count);
        }

        [TestMethod]
        public void Leftovers_after_a_real_run_are_no_preview()
        {
            var flow = Opened(new FakeUninstallService());
            Finish(flow.StartAsync());
            Finish(flow.FindLeftoversAsync());

            Assert.IsFalse(flow.IsLeftoverPreview);
            Assert.IsTrue(flow.CanSelectLeftovers);
            Assert.IsTrue(flow.ShowsLeftoverSelection);
            Assert.IsTrue(flow.SelectedLeftoverCount > 0);
            Assert.AreEqual(Strings.Leftovers_KeepAll, flow.CancelText);
        }

        // ---- Store removal scope ----

        [TestMethod]
        public void The_scope_is_a_choice_only_when_a_Store_app_is_selected()
        {
            Assert.IsFalse(Opened(new FakeUninstallService(), TestData.App("Git")).HasStoreApps);
            Assert.IsTrue(Opened(new FakeUninstallService(), TestData.App("Git"), StoreApp("Notes")).HasStoreApps);
        }

        [TestMethod]
        public void A_Store_app_of_other_users_is_skipped_for_this_user_and_runs_for_all_users()
        {
            var service = new FakeUninstallService();
            service.StoreAppsOfOtherUsers.Add("Notes");
            var flow = Opened(service, StoreApp("Notes"), StoreApp("Photos"));

            var notes = flow.PlanRows.Single(x => x.Name == "Notes");
            Assert.IsFalse(notes.WillRun);
            Assert.AreEqual(Strings.Reason_StoreNotForThisUser, notes.ReasonText);
            Assert.IsTrue(flow.PlanRows.Single(x => x.Name == "Photos").WillRun);
            Assert.AreEqual(1, flow.RunnableCount);
            Assert.IsTrue(flow.HasStoreApps, "the choice stays when the only Store app is skipped");

            flow.StoreAllUsers = true;

            Assert.IsFalse(flow.StoreCurrentUser);
            Assert.AreEqual(2, flow.RunnableCount);
            Assert.AreEqual(string.Format(Strings.Confirm_Start, 2), flow.StartText);

            flow.StoreCurrentUser = true;

            Assert.IsFalse(flow.StoreAllUsers);
            Assert.AreEqual(1, flow.RunnableCount);
        }

        [TestMethod]
        public void Deprovisioning_is_only_kept_with_the_scope_of_all_users()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service, StoreApp("Notes"));

            flow.StoreDeprovision = true;
            Assert.IsFalse(flow.StoreDeprovision);
            Assert.IsFalse(flow.CurrentOptions().StoreDeprovision);

            flow.StoreAllUsers = true;
            flow.StoreDeprovision = true;
            Assert.IsTrue(flow.CurrentOptions().StoreDeprovision);

            flow.StoreAllUsers = false;
            Assert.IsFalse(flow.StoreDeprovision);
            Assert.IsFalse(flow.CurrentOptions().StoreDeprovision);
            Assert.AreEqual(StoreRemovalScope.CurrentUser, flow.CurrentOptions().StoreScope);
        }

        [TestMethod]
        public void A_radio_button_that_is_cleared_does_not_change_the_scope()
        {
            var flow = Opened(new FakeUninstallService(), StoreApp("Notes"));

            flow.StoreCurrentUser = false;

            Assert.IsFalse(flow.StoreAllUsers);
            Assert.IsTrue(flow.StoreCurrentUser);
        }

        // ---- Running programs ----

        [TestMethod]
        public void The_run_starts_at_once_when_no_program_runs()
        {
            var service = new FakeUninstallService();
            var flow = Opened(service);

            Finish(flow.StartAsync());

            Assert.AreEqual(1, service.ProcessChecks);
            Assert.AreEqual(1, service.Runs.Count);
            Assert.IsFalse(flow.HasRunningProcessWarning);
        }

        [TestMethod]
        public void A_running_program_stops_the_start_and_is_listed()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process("git-gui", 4120));
            service.RunningProcesses.Add(Process("ssh-agent", 77));
            var flow = Opened(service);

            Finish(flow.StartAsync());

            Assert.AreEqual(FlowStep.Confirm, flow.Step);
            Assert.AreEqual(0, service.Runs.Count);
            Assert.IsTrue(flow.HasRunningProcessWarning);
            Assert.AreEqual(string.Format(Strings.Confirm_ProcessesFound, 2), flow.RunningProcessText);
            CollectionAssert.AreEqual(new[] { "git-gui", "ssh-agent" }, flow.RunningProcesses.Select(x => x.Name).ToArray());

            var row = flow.RunningProcesses[0];
            Assert.AreEqual(string.Format(Strings.Process_Id, 4120), row.IdText);
            Assert.AreEqual(@"C:\Program Files\Git\git-gui.exe", row.Path);
            Assert.AreEqual(string.Join(", ", row.Name, row.IdText, row.Path), row.AccessibleName);
            Assert.IsFalse(flow.RunningProcessesAcknowledged);
            Assert.IsTrue(flow.StartCommand.CanExecute(null), "a new start checks again");
        }

        [TestMethod]
        public void The_run_starts_after_the_user_confirms_the_running_programs()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Opened(service);
            Finish(flow.StartAsync());

            flow.RunningProcessesAcknowledged = true;
            Finish(flow.StartAsync());

            Assert.AreEqual(FlowStep.Results, flow.Step);
            Assert.AreEqual(1, service.Runs.Count);
            Assert.AreEqual(1, service.ProcessChecks, "a confirmed warning is not checked again");
        }

        [TestMethod]
        public void A_new_start_checks_again_and_runs_when_the_programs_were_closed()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Opened(service);
            Finish(flow.StartAsync());

            service.RunningProcesses.Clear();
            Finish(flow.StartAsync());

            Assert.AreEqual(2, service.ProcessChecks);
            Assert.AreEqual(1, service.Runs.Count);
            Assert.AreEqual(FlowStep.Results, flow.Step);
        }

        [TestMethod]
        public void A_new_start_keeps_the_warning_while_the_programs_still_run()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Opened(service);

            Finish(flow.StartAsync());
            Finish(flow.StartAsync());
            Finish(flow.StartAsync());

            Assert.AreEqual(3, service.ProcessChecks);
            Assert.AreEqual(0, service.Runs.Count);
            Assert.IsTrue(flow.HasRunningProcessWarning);
        }

        [TestMethod]
        public void The_confirmation_can_not_be_set_before_a_warning_is_shown()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Opened(service);

            flow.RunningProcessesAcknowledged = true;
            Assert.IsFalse(flow.RunningProcessesAcknowledged);

            Finish(flow.StartAsync());

            Assert.AreEqual(0, service.Runs.Count);
        }

        [TestMethod]
        public void No_check_runs_when_the_choice_is_off()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Opened(service);
            flow.CheckRunningProcesses = false;

            Finish(flow.StartAsync());

            Assert.AreEqual(0, service.ProcessChecks);
            Assert.AreEqual(1, service.Runs.Count);
        }

        [TestMethod]
        public void A_check_that_fails_stops_the_start_and_gives_the_error()
        {
            var service = new FakeUninstallService { ProcessCheckError = "access denied" };
            var flow = Opened(service);

            Finish(flow.StartAsync());

            Assert.AreEqual(FlowStep.Confirm, flow.Step);
            Assert.AreEqual(0, service.Runs.Count);
            Assert.IsTrue(flow.HasRunningProcessWarning);
            Assert.AreEqual(string.Format(Strings.Confirm_ProcessCheckFailed, "access denied"), flow.RunningProcessText);
            Assert.AreEqual(0, flow.RunningProcesses.Count);

            flow.RunningProcessesAcknowledged = true;
            Finish(flow.StartAsync());

            Assert.AreEqual(1, service.Runs.Count);
        }

        [TestMethod]
        public void A_change_of_the_list_clears_the_warning_and_the_confirmation()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Opened(service, TestData.App("Git", quiet: true));
            Finish(flow.StartAsync());
            flow.RunningProcessesAcknowledged = true;

            flow.PreferQuiet = true;

            Assert.IsFalse(flow.HasRunningProcessWarning);
            Assert.IsFalse(flow.RunningProcessesAcknowledged);
            Assert.AreEqual(0, flow.RunningProcesses.Count);

            Finish(flow.StartAsync());

            Assert.AreEqual(0, service.Runs.Count, "the confirmation of the old list does not count for the new one");
            Assert.IsTrue(flow.HasRunningProcessWarning);
        }

        [TestMethod]
        public void Turning_the_check_off_clears_the_warning()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Opened(service);
            Finish(flow.StartAsync());

            flow.CheckRunningProcesses = false;

            Assert.IsFalse(flow.HasRunningProcessWarning);
            Assert.AreEqual(string.Empty, flow.RunningProcessText);
        }

        [TestMethod]
        public void A_flow_that_closes_while_the_check_runs_starts_nothing()
        {
            var service = new SlowProcessCheckService();
            var flow = Opened(service);

            var start = flow.StartAsync();
            Assert.IsTrue(flow.IsCheckingProcesses);
            Assert.IsFalse(flow.StartCommand.CanExecute(null), "a second start while the check runs");

            flow.Cancel();
            Assert.IsFalse(flow.IsOpen);

            service.Complete();
            Finish(start);

            Assert.IsFalse(flow.IsCheckingProcesses);
            Assert.IsFalse(flow.IsOpen);
            Assert.AreEqual(0, service.Inner.Runs.Count);
        }

        [TestMethod]
        public void A_check_of_an_earlier_list_does_not_start_the_new_list()
        {
            var service = new SlowProcessCheckService();
            var flow = Opened(service, TestData.App("Git", quiet: true));

            var start = flow.StartAsync();
            flow.PreferQuiet = true;
            service.Complete();
            Finish(start);

            Assert.AreEqual(FlowStep.Confirm, flow.Step);
            Assert.AreEqual(0, service.Inner.Runs.Count);
            Assert.IsFalse(flow.HasRunningProcessWarning);
        }

        [TestMethod]
        public void A_simulation_also_checks_for_running_programs()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(Process());
            var flow = Opened(service);
            flow.Simulate = true;

            Finish(flow.StartAsync());

            Assert.AreEqual(1, service.ProcessChecks);
            Assert.IsTrue(flow.HasRunningProcessWarning);
        }

        // ---- Options that change while the check for running programs runs ----

        private static void StartsNothingWhenChangedDuringCheck(Action<UninstallFlowViewModel> change)
        {
            var service = new FakeUninstallService { ProcessCheckGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service);
            flow.RunCommands = false;
            var start = flow.StartAsync();
            Assert.IsTrue(flow.IsCheckingProcesses);
            Assert.IsFalse(flow.CanEditOptions, "the options are fixed while the check runs");

            change(flow);
            service.ProcessCheckGate.SetResult(true);
            Finish(start);

            Assert.AreEqual(0, service.Runs.Count, "a run started with options that the window did not show");
            Assert.AreEqual(FlowStep.Confirm, flow.Step);
            Assert.AreEqual(Strings.Confirm_OptionsChanged, flow.Message);
            Assert.IsTrue(flow.CanEditOptions);

            // The user starts again with the options as the window shows them
            service.ProcessCheckGate = null;
            Finish(flow.StartAsync());
            Assert.AreEqual(1, service.Runs.Count);
        }

        [TestMethod]
        public void A_simulation_ticked_during_the_check_starts_no_real_uninstall()
        {
            StartsNothingWhenChangedDuringCheck(flow =>
            {
                flow.Simulate = true;
                Assert.AreEqual(string.Format(Strings.Confirm_StartSimulation, 1), flow.StartText);
            });
        }

        [TestMethod]
        public void A_restore_point_ticked_during_the_check_starts_nothing()
        {
            StartsNothingWhenChangedDuringCheck(flow => flow.CreateRestorePoint = true);
        }

        [TestMethod]
        public void Commands_changed_during_the_check_start_nothing()
        {
            StartsNothingWhenChangedDuringCheck(flow =>
            {
                flow.RunCommands = true;
                flow.PreCommandsText = "calc";
            });
        }

        [TestMethod]
        public void A_post_command_edited_during_the_check_starts_nothing()
        {
            var service = new FakeUninstallService { ProcessCheckGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service);
            flow.RunCommands = true;
            flow.PostCommandsText = "one";
            var start = flow.StartAsync();
            flow.PostCommandsText = "one\r\ntwo";
            service.ProcessCheckGate.SetResult(true);
            Finish(start);

            Assert.AreEqual(0, service.Runs.Count);
            Assert.AreEqual(Strings.Confirm_OptionsChanged, flow.Message);
        }

        [TestMethod]
        public void The_message_about_changed_options_does_not_stay_after_the_next_start()
        {
            var service = new FakeUninstallService { ProcessCheckGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service);
            flow.RunCommands = false;
            var start = flow.StartAsync();
            flow.Simulate = true;
            service.ProcessCheckGate.SetResult(true);
            Finish(start);
            Assert.AreEqual(Strings.Confirm_OptionsChanged, flow.Message);

            // The next start finds a running program and stops at the warning. The old message is gone.
            service.ProcessCheckGate = null;
            service.RunningProcesses.Add(Process());
            Finish(flow.StartAsync());

            Assert.IsTrue(flow.HasRunningProcessWarning);
            Assert.AreEqual(string.Empty, flow.Message);
            Assert.AreEqual(0, service.Runs.Count);
        }

        [TestMethod]
        public void The_store_choices_changed_during_the_check_start_nothing()
        {
            var service = new FakeUninstallService { ProcessCheckGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service, StoreApp("Notes"));
            var start = flow.StartAsync();
            flow.StoreAllUsers = true;
            flow.StoreDeprovision = true;
            service.ProcessCheckGate.SetResult(true);
            Finish(start);

            Assert.AreEqual(0, service.Runs.Count);
            Assert.AreEqual(Strings.Confirm_OptionsChanged, flow.Message);
        }

        [TestMethod]
        public void Options_that_stay_as_they_are_during_the_check_start_the_run()
        {
            var service = new FakeUninstallService { ProcessCheckGate = new TaskCompletionSource<bool>() };
            var flow = Opened(service);
            flow.Simulate = true;
            var start = flow.StartAsync();
            service.ProcessCheckGate.SetResult(true);
            Finish(start);

            Assert.AreEqual(1, service.Runs.Count);
            Assert.IsTrue(service.Runs[0].Options.Simulate);
        }
    }

    /// <summary>A check for running programs that ends when the test completes it.</summary>
    internal sealed class SlowProcessCheckService : IUninstallService
    {
        private readonly TaskCompletionSource<IReadOnlyList<RunningProcessInfo>> _check = new();

        public FakeUninstallService Inner { get; } = new();

        public void Complete() => _check.SetResult(Array.Empty<RunningProcessInfo>());

        public string? GetUnavailableReason() => null;

        public Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan,
            IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken) =>
            Inner.FindLeftoverProcessesAsync(scan, selected, cancellationToken);

        public Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes,
            CancellationToken cancellationToken) => Inner.StopProcessesAsync(processes, cancellationToken);

        public bool CanRestartElevated() => Inner.CanRestartElevated();

        public ElevationRestartResult RestartElevated() => Inner.RestartElevated();

        public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options) =>
            Inner.CreatePlan(applications, options);

        public Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan, CancellationToken cancellationToken) =>
            _check.Task;

        public Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken) => Inner.RunAsync(plan, progress, cancellationToken);

        public Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            CancellationToken cancellationToken) => Inner.FindLeftoversAsync(run, progress, cancellationToken);

        public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken) => Inner.RemoveLeftoversAsync(scan, selected, cancellationToken);
    }
}
