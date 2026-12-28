using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     Easy mode (upstream request 183) in the view models: what the list holds, what stays when the mode changes,
    ///     the saved value, the offer on the first run, and that an uninstall in Easy mode reaches the same engine calls.
    /// </summary>
    [TestClass]
    public class EasyModeTests
    {
        private static ApplicationInfo[] Programs() => new[]
        {
            TestData.App("Alpha Editor", publisher: "Alpha Works"),
            TestData.App("Beta Player", publisher: "Beta Media"),
            TestData.App("Gamma Browser", publisher: "Gamma Inc"),
            TestData.App("Windows Core Pack", isSystemComponent: true),
            TestData.App("Vendor Driver", isProtected: true),
            TestData.App("Registry Tweak", isTweak: true)
        };

        private static MainWindowViewModel Create(InMemorySettingsStore? store = null, FakeUninstallService? service = null)
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(Programs()), service ?? new FakeUninstallService(), store ?? new InMemorySettingsStore());
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            return viewModel;
        }

        private static void Finish(Task task) => Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(10)), "the step did not end");

        [TestMethod]
        public void Easy_mode_is_off_at_the_start_and_lists_the_programs_of_a_person_only_while_it_is_on()
        {
            var viewModel = Create();
            Assert.IsFalse(viewModel.IsEasyMode);
            CollectionAssert.AreEquivalent(new[] { "Alpha Editor", "Beta Player", "Gamma Browser", "Registry Tweak" }, viewModel.Names());

            viewModel.IsEasyMode = true;
            CollectionAssert.AreEquivalent(new[] { "Alpha Editor", "Beta Player", "Gamma Browser" }, viewModel.Names());
            Assert.IsFalse(viewModel.Names().Contains("Windows Core Pack"));
            Assert.IsFalse(viewModel.Names().Contains("Vendor Driver"));

            viewModel.IsEasyMode = false;
            Assert.IsTrue(viewModel.Names().Contains("Registry Tweak"), "the list of the other mode is back");
        }

        [TestMethod]
        public void Easy_mode_ignores_the_switches_the_quick_filter_and_the_advanced_filter_and_gives_them_back_when_it_ends()
        {
            var viewModel = Create();
            viewModel.ShowSystemComponents = true;
            viewModel.ShowProtected = true;
            viewModel.HideMicrosoft = true;
            viewModel.Chip(CertificateState.Unverified).SelectCommand.Execute(null);
            Assert.AreEqual(0, viewModel.Names().Length, "the filter of the user shows no program of the state Unverified here");

            viewModel.IsEasyMode = true;
            Assert.AreEqual(3, viewModel.Names().Length, "Easy mode shows its own list");
            Assert.IsFalse(viewModel.ShowAdvancedFilterBar);

            viewModel.IsEasyMode = false;
            Assert.IsTrue(viewModel.ShowSystemComponents && viewModel.ShowProtected && viewModel.HideMicrosoft, "the switches are as the user set them");
            Assert.AreEqual(0, viewModel.Names().Length, "the filter of the user is back");
        }

        [TestMethod]
        public void The_selection_the_search_text_and_the_checks_of_the_shown_programs_stay_when_the_mode_changes()
        {
            var viewModel = Create();
            viewModel.SearchText = "a";
            var beta = viewModel.VisibleRows.Single(x => x.Name == "Beta Player");
            viewModel.SelectedEntry = beta;
            beta.IsChecked = true;

            viewModel.IsEasyMode = true;
            Assert.AreEqual("a", viewModel.SearchText);
            Assert.AreSame(beta, viewModel.Current);
            Assert.AreSame(beta, viewModel.SelectedEntry);
            Assert.IsTrue(beta.IsChecked);
            Assert.AreEqual(1, viewModel.CheckedCount);

            viewModel.IsEasyMode = false;
            Assert.AreEqual("a", viewModel.SearchText);
            Assert.AreSame(beta, viewModel.SelectedEntry);
            Assert.IsTrue(beta.IsChecked);
        }

        [TestMethod]
        public void A_program_that_Easy_mode_does_not_list_loses_its_check_so_the_button_never_acts_on_a_program_out_of_sight()
        {
            var viewModel = Create();
            viewModel.ShowSystemComponents = true;
            var system = viewModel.VisibleRows.Single(x => x.Name == "Windows Core Pack");
            var alpha = viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor");
            system.IsChecked = true;
            alpha.IsChecked = true;
            Assert.AreEqual(2, viewModel.CheckedCount);

            viewModel.IsEasyMode = true;
            Assert.IsFalse(system.IsChecked);
            Assert.IsTrue(alpha.IsChecked);
            Assert.AreEqual(1, viewModel.CheckedCount);
            CollectionAssert.AreEqual(new[] { "Alpha Editor" }, viewModel.ActionTargets().Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void The_status_total_counts_the_list_of_Easy_mode()
        {
            var viewModel = Create();
            var other = viewModel.TotalText;
            viewModel.IsEasyMode = true;
            Assert.AreNotEqual(other, viewModel.TotalText);
            StringAssert.Contains(viewModel.TotalText, "3");
        }

        [TestMethod]
        public void Easy_mode_lists_the_name_the_publisher_the_install_date_and_the_size_and_keeps_the_columns_of_the_user()
        {
            var viewModel = Create();
            var own = viewModel.ColumnStates.ToList();
            Assert.IsTrue(own.Single(x => x.Column == ListColumn.Certificate).IsVisible, "the certificate column is on by default");

            viewModel.IsEasyMode = true;
            var shown = viewModel.LayoutColumns.Where(x => x.IsVisible).Select(x => x.Column).ToArray();
            CollectionAssert.AreEquivalent(new[] { ListColumn.Name, ListColumn.Publisher, ListColumn.Installed, ListColumn.Size }, shown);
            CollectionAssert.AreEqual(own, viewModel.ColumnStates.ToList(), "the columns of the user are not changed");

            viewModel.IsEasyMode = false;
            CollectionAssert.AreEqual(own, viewModel.LayoutColumns.ToList());
        }

        [TestMethod]
        public void The_regions_of_the_full_window_do_not_show_in_Easy_mode_and_the_command_bar_always_shows()
        {
            var viewModel = Create();
            viewModel.ShowToolbar = false;
            viewModel.ShowSizeMap = true;
            Assert.IsTrue(viewModel.ShowFilterPane && viewModel.ShowDetailsPane && !viewModel.ShowCommandBar && viewModel.ShowSizeMapView);
            Assert.IsFalse(viewModel.ShowList);

            viewModel.IsEasyMode = true;
            Assert.IsFalse(viewModel.ShowFilterPane || viewModel.ShowDetailsPane || viewModel.ShowSizeMapView);
            Assert.IsTrue(viewModel.ShowCommandBar, "the Uninstall button is in the bar");
            Assert.IsTrue(viewModel.ShowList, "the size map is not part of Easy mode");
            Assert.AreEqual(0, viewModel.SizeBars.Count);
        }

        [TestMethod]
        public void A_double_click_does_not_ask_for_the_details_pane_in_Easy_mode()
        {
            var viewModel = Create();
            var requested = 0;
            viewModel.DetailsRequested += () => requested++;
            var row = viewModel.VisibleRows.First();

            viewModel.ActivateRow(row);
            Assert.AreEqual(1, requested);

            viewModel.IsEasyMode = true;
            viewModel.ActivateRow(row);
            Assert.AreEqual(1, requested, "there is no details pane to take the focus");
        }

        // ---- Saved value ----

        [TestMethod]
        public void The_mode_is_saved_and_the_next_start_has_it()
        {
            var store = new InMemorySettingsStore();
            var viewModel = Create(store);
            Assert.IsFalse(store.Settings.EasyMode);

            viewModel.IsEasyMode = true;
            Assert.IsTrue(store.Settings.EasyMode);
            Assert.IsTrue(Create(store).IsEasyMode);

            viewModel.IsEasyMode = false;
            Assert.IsFalse(store.Settings.EasyMode);
            Assert.IsFalse(Create(store).IsEasyMode);
        }

        [TestMethod]
        public void The_mode_survives_the_settings_file()
        {
            var path = Path.Combine(Path.GetTempPath(), "bcu-easy-" + Guid.NewGuid().ToString("N"), "settings.json");
            try
            {
                var store = new JsonSettingsStore(path);
                Assert.IsTrue(store.IsFirstRun, "no file yet");
                Assert.IsTrue(store.Save(new AppSettings { EasyMode = true, SuggestEasyMode = true }));
                Assert.IsFalse(store.IsFirstRun);

                var loaded = new JsonSettingsStore(path).Load();
                Assert.IsTrue(loaded.EasyMode);
                Assert.IsTrue(loaded.SuggestEasyMode);
                StringAssert.Contains(File.ReadAllText(path), "\"EasyMode\": true");
            }
            finally
            {
                var folder = Path.GetDirectoryName(path)!;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [TestMethod]
        public void A_settings_file_of_an_earlier_version_has_Easy_mode_off_and_makes_no_offer()
        {
            var path = Path.Combine(Path.GetTempPath(), "bcu-easy-" + Guid.NewGuid().ToString("N"), "settings.json");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, "{ \"Theme\": \"Dark\" }");
                var store = new JsonSettingsStore(path);
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(Programs()), new FakeUninstallService(), store);
                Assert.IsFalse(viewModel.IsEasyMode);
                Assert.IsFalse(viewModel.ShowEasyModeSuggestion);
            }
            finally
            {
                var folder = Path.GetDirectoryName(path)!;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        // ---- The offer on the first run ----

        [TestMethod]
        public void The_first_run_offers_Easy_mode_and_the_offer_stays_until_it_is_answered()
        {
            var store = new InMemorySettingsStore { IsFirstRun = true };
            var viewModel = Create(store);
            Assert.IsTrue(viewModel.ShowEasyModeSuggestion);
            Assert.IsFalse(viewModel.IsEasyMode, "the window is not changed before the user answers");

            // The file exists now, and the offer is still open: it shows at the next start
            viewModel.SearchText = "x";
            viewModel.SaveSettings();
            store.IsFirstRun = false;
            Assert.IsTrue(store.Settings.SuggestEasyMode);
            Assert.IsTrue(Create(store).ShowEasyModeSuggestion);
        }

        [TestMethod]
        public void Accepting_the_offer_turns_Easy_mode_on_and_the_offer_is_not_made_again()
        {
            var store = new InMemorySettingsStore { IsFirstRun = true };
            var viewModel = Create(store);

            viewModel.AcceptEasyModeSuggestionCommand.Execute(null);
            Assert.IsTrue(viewModel.IsEasyMode);
            Assert.IsFalse(viewModel.ShowEasyModeSuggestion);
            store.IsFirstRun = false;
            var next = Create(store);
            Assert.IsTrue(next.IsEasyMode);
            Assert.IsFalse(next.ShowEasyModeSuggestion);
        }

        [TestMethod]
        public void Declining_the_offer_keeps_the_full_window_and_the_offer_is_not_made_again()
        {
            var store = new InMemorySettingsStore { IsFirstRun = true };
            var viewModel = Create(store);

            viewModel.DeclineEasyModeSuggestionCommand.Execute(null);
            Assert.IsFalse(viewModel.IsEasyMode);
            Assert.IsFalse(viewModel.ShowEasyModeSuggestion);
            Assert.IsFalse(store.Settings.SuggestEasyMode);
            store.IsFirstRun = false;
            Assert.IsFalse(Create(store).ShowEasyModeSuggestion);
        }

        [TestMethod]
        public void Turning_the_mode_on_by_hand_answers_the_offer()
        {
            var store = new InMemorySettingsStore { IsFirstRun = true };
            var viewModel = Create(store);
            viewModel.IsEasyMode = true;
            viewModel.IsEasyMode = false;
            Assert.IsFalse(viewModel.ShowEasyModeSuggestion);
        }

        // ---- The uninstall in Easy mode reaches the engine as in the other mode ----

        private static (UninstallPlan Plan, FakeUninstallService Service) RunCompleteFlow(bool easy)
        {
            var service = new FakeUninstallService();
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = easy;
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.VisibleRows.Single(x => x.Name == "Beta Player").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            Assert.AreEqual(FlowStep.Confirm, viewModel.Flow.Step);
            Assert.AreEqual(easy, viewModel.Flow.IsEasy);
            viewModel.Flow.CleanUpLeftovers = false;
            Finish(viewModel.Flow.StartAsync());
            Assert.AreEqual(1, service.Runs.Count);
            return (service.Runs[0], service);
        }

        [TestMethod]
        public void The_uninstall_of_Easy_mode_runs_the_same_plan_with_the_same_options_as_the_other_mode()
        {
            var easy = RunCompleteFlow(true).Plan;
            var normal = RunCompleteFlow(false).Plan;

            CollectionAssert.AreEqual(normal.Items.Select(x => x.Application.Id).ToArray(), easy.Items.Select(x => x.Application.Id).ToArray());
            CollectionAssert.AreEqual(normal.Items.Select(x => (x.Method, x.State)).ToArray(), easy.Items.Select(x => (x.Method, x.State)).ToArray());
            Assert.AreEqual(normal.Options, easy.Options, "the options of the engine are the defaults in both modes");
            Assert.IsFalse(easy.Options.PreferQuiet, "no quiet uninstall is chosen for the user");
            Assert.IsFalse(easy.Options.Simulate);
        }

        [TestMethod]
        public void The_confirmation_of_Easy_mode_has_plain_texts_no_method_and_the_same_running_program_check()
        {
            var service = new FakeUninstallService();
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = true;
            viewModel.VisibleRows.First().IsChecked = true;
            viewModel.UninstallCommand.Execute(null);

            var flow = viewModel.Flow;
            Assert.AreEqual(BCU.AvaloniaUI.Properties.Strings.Easy_ConfirmTitle, flow.Title);
            StringAssert.Contains(flow.ConfirmSummary, "1");
            Assert.IsTrue(flow.PlanRows.All(x => !x.ShowsMethod));
            Assert.IsFalse(flow.PlanRows[0].AccessibleName.Contains(flow.PlanRows[0].MethodText));
            Assert.IsTrue(flow.CleanUpLeftovers, "the leftover files are offered, and the box is on at the start");
            Assert.IsTrue(flow.CheckRunningProcesses, "the check for running programs stays on");
        }

        [TestMethod]
        public void A_program_that_is_still_running_stops_the_uninstall_of_Easy_mode_until_the_user_answers()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(new RunningProcessInfo(41, "alpha", @"C:\Program Files\Alpha\alpha.exe"));
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = true;
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);

            Finish(viewModel.Flow.StartAsync());
            Assert.AreEqual(FlowStep.Confirm, viewModel.Flow.Step, "the guard of the other mode holds");
            Assert.IsTrue(viewModel.Flow.ShowsRunningProcessWarning);
            Assert.AreEqual(0, service.Runs.Count);
        }

        [TestMethod]
        public void The_Easy_list_holds_no_protected_program_so_the_plan_of_the_Uninstall_button_has_none()
        {
            var service = new FakeUninstallService();
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = true;
            Assert.IsFalse(viewModel.Names().Contains("Vendor Driver"), "it is not in the list");
            viewModel.SelectAllCommand.Execute(null);
            viewModel.UninstallCommand.Execute(null);
            Assert.IsTrue(viewModel.Flow.PlanRows.All(x => x.Name != "Vendor Driver"));
        }

        [TestMethod]
        public void The_guard_of_the_plan_stops_a_protected_program_that_reaches_the_Easy_flow_by_another_way()
        {
            // The list does not hold the program (the test above). This test opens the flow with it all the same, as a bug in the list would,
            // and checks that the plan and the run keep the program out, through the same check that the other mode uses.
            var service = new FakeUninstallService();
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = true;
            var protectedInfo = Programs().Single(x => x.Name == "Vendor Driver");
            var alpha = Programs().Single(x => x.Name == "Alpha Editor");
            viewModel.Flow.Open(new[] { alpha, protectedInfo }, false, true);
            var row = viewModel.Flow.PlanRows.Single(x => x.Name == "Vendor Driver");
            Assert.AreEqual(PlanState.Protected, row.Item.State);
            Assert.IsFalse(row.WillRun);
            viewModel.Flow.CleanUpLeftovers = false;
            Finish(viewModel.Flow.StartAsync());
            Assert.AreEqual(UninstallOutcome.Protected, viewModel.Flow.StatusRows.Single(x => x.Name == "Vendor Driver").Outcome);
            Assert.AreEqual(UninstallOutcome.Completed, viewModel.Flow.StatusRows.Single(x => x.Name == "Alpha Editor").Outcome);
        }

        [TestMethod]
        public void The_flow_of_Easy_mode_does_not_stay_in_Easy_mode_for_the_next_flow()
        {
            var service = new FakeUninstallService();
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = true;
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            Assert.IsTrue(viewModel.Flow.IsEasy);
            Assert.IsFalse(viewModel.Flow.IsAdvanced);
            viewModel.Flow.CancelCommand.Execute(null);
            Assert.IsFalse(viewModel.Flow.IsOpen);

            // The mode is off: the next flow is the full one
            viewModel.IsEasyMode = false;
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            Assert.IsFalse(viewModel.Flow.IsEasy);
            Assert.IsTrue(viewModel.Flow.IsAdvanced);
            viewModel.Flow.CancelCommand.Execute(null);

            // A flow that opens for a program that a lookup found (it opens without the mode) is full too, also while Easy mode is on
            viewModel.IsEasyMode = true;
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            Assert.IsTrue(viewModel.Flow.IsEasy);
            viewModel.Flow.CancelCommand.Execute(null);
            viewModel.Flow.Open(new[] { Programs()[0] }, false);
            Assert.IsTrue(viewModel.Flow.IsAdvanced, "a flow opened without the mode is not Easy");
            viewModel.Flow.CancelCommand.Execute(null);

            // An uninstall by hand is full too
            viewModel.Flow.IsEasy = true;
            Finish(viewModel.Flow.OpenManualAsync(new[] { Programs()[0] }));
            Assert.IsTrue(viewModel.Flow.IsAdvanced, "an uninstall by hand is not Easy");
        }

        [TestMethod]
        public void The_keys_of_the_commands_that_Easy_mode_hides_do_nothing_while_Easy_mode_is_on()
        {
            var viewModel = Create();
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            Assert.IsTrue(viewModel.SelectAllCommand.CanExecute(null));
            Assert.IsTrue(viewModel.SelectNoneCommand.CanExecute(null));
            Assert.IsTrue(viewModel.InvertSelectionCommand.CanExecute(null));
            Assert.IsTrue(viewModel.HelpCommand.CanExecute(null));

            viewModel.IsEasyMode = true;
            Assert.IsFalse(viewModel.SelectAllCommand.CanExecute(null), "Ctrl+A");
            Assert.IsFalse(viewModel.SelectNoneCommand.CanExecute(null), "Ctrl+Shift+A");
            Assert.IsFalse(viewModel.InvertSelectionCommand.CanExecute(null), "Ctrl+I");
            Assert.IsFalse(viewModel.HelpCommand.CanExecute(null), "F1: the Help command is in the menu that Easy mode hides");
            Assert.IsFalse(viewModel.PropertiesCommand.CanExecute(null), "Alt+Enter");
            Assert.IsTrue(viewModel.ReloadCommand.CanExecute(null), "F5: the Reload button shows in Easy mode");

            viewModel.IsEasyMode = false;
            Assert.IsTrue(viewModel.SelectAllCommand.CanExecute(null), "the keys work again in the other mode");
            Assert.IsTrue(viewModel.HelpCommand.CanExecute(null));
        }

        [TestMethod]
        public void A_run_with_a_failed_program_stays_on_the_results_and_a_clean_run_shows_one_line_on_the_leftover_step()
        {
            // A failed program: the results stay in view, the search for files does not start by itself
            var failing = new FakeUninstallService();
            failing.Outcomes["Beta Player"] = new UninstallItemStatus { Outcome = UninstallOutcome.Failed, Message = "The uninstaller ended with exit code 1603." };
            var viewModel = Create(service: failing);
            viewModel.IsEasyMode = true;
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.VisibleRows.Single(x => x.Name == "Beta Player").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            Finish(viewModel.Flow.StartAsync());
            Assert.AreEqual(FlowStep.Results, viewModel.Flow.Step, "the failure is shown first");
            Assert.AreEqual(UninstallOutcome.Failed, viewModel.Flow.StatusRows.Single(x => x.Name == "Beta Player").Outcome);
            Assert.AreEqual(0, failing.LeftoverScans.Count, "no search started by itself");
            Assert.IsTrue(viewModel.Flow.FindLeftoversCommand.CanExecute(null), "the search is one button away");

            // A clean run: the leftover step says how many programs the run removed
            var clean = new FakeUninstallService();
            var second = Create(service: clean);
            second.IsEasyMode = true;
            second.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            second.VisibleRows.Single(x => x.Name == "Beta Player").IsChecked = true;
            second.UninstallCommand.Execute(null);
            Finish(second.Flow.StartAsync());
            Assert.AreEqual(FlowStep.Leftovers, second.Flow.Step);
            Assert.IsTrue(second.Flow.HasEasyRunSummary);
            Assert.AreEqual(string.Format(BCU.AvaloniaUI.Properties.Strings.Easy_RunSummary, 2, 0), second.Flow.EasyRunSummary);
        }

        [TestMethod]
        public void After_the_uninstall_Easy_mode_looks_for_leftovers_lists_only_the_verified_files_and_removes_nothing_before_the_user_confirms()
        {
            var service = new FakeUninstallService();
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = true;
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            Finish(viewModel.Flow.StartAsync());

            var flow = viewModel.Flow;
            Assert.AreEqual(FlowStep.Leftovers, flow.Step, "the scan started by itself");
            Assert.AreEqual(BCU.AvaloniaUI.Properties.Strings.Easy_LeftoversTitle, flow.Title);
            Assert.AreEqual(1, flow.LeftoverItems.Count, "only the verified item is listed");
            Assert.AreEqual(LeftoverConfidence.VeryGood, flow.LeftoverItems[0].Confidence);
            Assert.IsTrue(flow.LeftoverItems[0].IsChecked);
            Assert.IsTrue(flow.LeftoverNotes.Any(x => x.Contains("4")), "the note counts the files that are not shown: " + string.Join("|", flow.LeftoverNotes));
            Assert.AreEqual(0, service.Removals.Count, "nothing is deleted before the user confirms");

            Finish(flow.RemoveLeftoversAsync());
            Assert.AreEqual(1, service.Removals.Count);
            CollectionAssert.AreEqual(new[] { @"C:\Program Files\Alpha Editor" }, service.Removals[0].Select(x => x.Path).ToArray());
        }

        [TestMethod]
        public void With_the_box_off_Easy_mode_does_not_look_for_leftovers()
        {
            var service = new FakeUninstallService();
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = true;
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            viewModel.Flow.CleanUpLeftovers = false;
            Finish(viewModel.Flow.StartAsync());

            Assert.AreEqual(FlowStep.Results, viewModel.Flow.Step);
            Assert.AreEqual(0, service.LeftoverScans.Count);
        }

        [TestMethod]
        public void The_other_mode_does_not_look_for_leftovers_by_itself_and_shows_every_confidence()
        {
            var service = new FakeUninstallService();
            var viewModel = Create(service: service);
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            Finish(viewModel.Flow.StartAsync());
            Assert.AreEqual(FlowStep.Results, viewModel.Flow.Step);
            Finish(viewModel.Flow.FindLeftoversAsync());
            Assert.IsTrue(viewModel.Flow.LeftoverItems.Count > 1);
        }

        [TestMethod]
        public void A_simulated_run_of_Easy_mode_offers_no_automatic_leftover_scan()
        {
            var service = new FakeUninstallService { UnavailableReason = "Not elevated" };
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = true;
            viewModel.VisibleRows.Single(x => x.Name == "Alpha Editor").IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            Assert.IsTrue(viewModel.Flow.IsSimulationOnly);
            Finish(viewModel.Flow.StartAsync());
            Assert.AreEqual(FlowStep.Results, viewModel.Flow.Step);
            Assert.AreEqual(0, service.LeftoverScans.Count);
        }

        [TestMethod]
        public void The_flow_starts_each_time_with_the_leftover_box_on()
        {
            var service = new FakeUninstallService();
            var viewModel = Create(service: service);
            viewModel.IsEasyMode = true;
            viewModel.VisibleRows.First().IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
            viewModel.Flow.CleanUpLeftovers = false;
            viewModel.Flow.Cancel();
            viewModel.UninstallCommand.Execute(null);
            Assert.IsTrue(viewModel.Flow.CleanUpLeftovers);
        }
    }
}
