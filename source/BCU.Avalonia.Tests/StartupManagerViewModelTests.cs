using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The logic of the startup manager with the fake startup system: the list, the search and the type, the
    ///     enable and disable, the delete with its question, the cancel path and the entries that refuse. The fake
    ///     system touches no registry, no task, no service and no startup folder.
    /// </summary>
    [TestClass]
    public class StartupManagerViewModelTests
    {
        private sealed class Rig
        {
            public Rig(FakeStartupSystem? system = null)
            {
                System = system ?? new FakeStartupSystem();
                ViewModel = new StartupManagerViewModel(System, () => Closed++);
            }

            public FakeStartupSystem System { get; }
            public StartupManagerViewModel ViewModel { get; }
            public int Closed { get; private set; }

            public async Task<Rig> LoadedAsync()
            {
                await ViewModel.LoadAsync();
                return this;
            }

            public StartupRowViewModel Row(string name) => ViewModel.Rows.Single(x => x.Name == name);

            public void Select(string name) => ViewModel.SelectedRow = Row(name);
        }

        [TestMethod]
        public async Task The_list_shows_each_entry_ordered_by_name_with_the_state_as_text()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;

            CollectionAssert.AreEqual(new[] { "Adatum Toolbar", "Contoso Sync", "Fabrikam Updater", "Northwind Backup", "Tailspin Agent" },
                vm.Rows.Select(x => x.Name).ToList());
            Assert.IsFalse(vm.IsLoading);
            Assert.IsFalse(vm.HasEmptyText);
            Assert.AreEqual(string.Format(Strings.Startup_Count, 5, 5), vm.StatusText);
            Assert.IsFalse(vm.HasProblem);

            var enabled = rig.Row("Contoso Sync");
            Assert.AreEqual(Strings.Startup_StateEnabled, enabled.StateText);
            Assert.AreEqual(Strings.Startup_TypeStartup, enabled.TypeText);
            Assert.AreEqual(string.Format(Strings.Startup_RowName, "Contoso Sync", Strings.Startup_TypeStartup, Strings.Startup_StateEnabled, enabled.Command),
                enabled.AccessibleName);
            var disabled = rig.Row("Fabrikam Updater");
            Assert.AreEqual(Strings.Startup_StateDisabled, disabled.StateText);
            StringAssert.Contains(disabled.AccessibleName, Strings.Startup_StateDisabled);
            Assert.AreEqual(Strings.Startup_TypeTask, rig.Row("Northwind Backup").TypeText);
            Assert.AreEqual(Strings.Startup_TypeBrowser, rig.Row("Adatum Toolbar").TypeText);
            Assert.AreEqual(Strings.Startup_TypeService, rig.Row("Tailspin Agent").TypeText);
        }

        [TestMethod]
        public async Task The_list_is_empty_while_it_loads_and_says_so()
        {
            // The read waits for the test. Without the gate the read of the fake can end on another thread between two
            // assertions (the test has no synchronization context), as it did on the ARM64 runner.
            var system = new GatedSystem(new FakeStartupSystem()) { HoldLoad = true };
            var vm = new StartupManagerViewModel(system);
            var load = vm.LoadAsync();
            Assert.IsTrue(vm.IsLoading);
            Assert.AreEqual(Strings.Startup_Loading, vm.EmptyText);
            Assert.IsFalse(vm.ReloadCommand.CanExecute(null));
            system.LoadRelease.Set();
            await load;
            Assert.IsFalse(vm.IsLoading);
            Assert.AreEqual(string.Empty, vm.EmptyText);
            Assert.IsTrue(vm.ReloadCommand.CanExecute(null));
        }

        [TestMethod]
        public async Task An_empty_computer_and_a_search_without_a_match_have_their_own_text()
        {
            var empty = await new Rig(new FakeStartupSystem(Array.Empty<StartupItem>())).LoadedAsync();
            Assert.AreEqual(Strings.Startup_Empty, empty.ViewModel.EmptyText);
            Assert.IsTrue(empty.ViewModel.HasEmptyText);

            var rig = await new Rig().LoadedAsync();
            rig.ViewModel.SearchText = "no such entry";
            Assert.AreEqual(0, rig.ViewModel.Rows.Count);
            Assert.AreEqual(Strings.Startup_NoMatch, rig.ViewModel.EmptyText);
            Assert.AreEqual(string.Format(Strings.Startup_Count, 0, 5), rig.ViewModel.StatusText);
        }

        [TestMethod]
        public async Task The_search_matches_name_command_location_and_type()
        {
            var vm = (await new Rig().LoadedAsync()).ViewModel;

            vm.SearchText = "contoso";
            CollectionAssert.AreEqual(new[] { "Contoso Sync" }, vm.Rows.Select(x => x.Name).ToList());

            vm.SearchText = "update.exe";
            CollectionAssert.AreEqual(new[] { "Fabrikam Updater" }, vm.Rows.Select(x => x.Name).ToList());

            vm.SearchText = "Task Scheduler";
            CollectionAssert.AreEqual(new[] { "Northwind Backup" }, vm.Rows.Select(x => x.Name).ToList());

            vm.SearchText = Strings.Startup_TypeBrowser;
            CollectionAssert.AreEqual(new[] { "Adatum Toolbar" }, vm.Rows.Select(x => x.Name).ToList());

            vm.SearchText = "  ";
            Assert.AreEqual(5, vm.Rows.Count);
        }

        [TestMethod]
        public async Task The_type_box_filters_by_kind_and_works_with_the_search()
        {
            var vm = (await new Rig().LoadedAsync()).ViewModel;
            Assert.AreEqual(5, vm.TypeOptions.Count);
            Assert.IsNull(vm.SelectedType.Kind);

            vm.SelectedType = vm.TypeOptions.Single(x => x.Kind == StartupKind.Startup);
            CollectionAssert.AreEqual(new[] { "Contoso Sync", "Fabrikam Updater" }, vm.Rows.Select(x => x.Name).ToList());

            vm.SearchText = "fabrikam";
            CollectionAssert.AreEqual(new[] { "Fabrikam Updater" }, vm.Rows.Select(x => x.Name).ToList());

            vm.SelectedType = vm.TypeOptions.Single(x => x.Kind == StartupKind.Service);
            Assert.AreEqual(0, vm.Rows.Count);
            vm.SearchText = string.Empty;
            CollectionAssert.AreEqual(new[] { "Tailspin Agent" }, vm.Rows.Select(x => x.Name).ToList());
        }

        [TestMethod]
        public async Task A_filter_that_hides_the_selected_entry_clears_the_selection()
        {
            var rig = await new Rig().LoadedAsync();
            rig.Select("Contoso Sync");
            Assert.IsTrue(rig.ViewModel.ToggleCommand.CanExecute(null));
            rig.ViewModel.SearchText = "fabrikam";
            Assert.IsNull(rig.ViewModel.SelectedRow);
            Assert.IsFalse(rig.ViewModel.ToggleCommand.CanExecute(null));
            Assert.IsFalse(rig.ViewModel.DeleteCommand.CanExecute(null));
        }

        [TestMethod]
        public async Task Disable_and_enable_change_the_entry_and_say_so()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            Assert.IsFalse(vm.ToggleCommand.CanExecute(null), "no entry is selected");

            rig.Select("Contoso Sync");
            Assert.AreEqual(Strings.Startup_Disable, vm.ToggleText);
            vm.ToggleCommand.Execute(null);
            await vm.ActionTask;
            CollectionAssert.AreEqual(new[] { ("s1", false) }, rig.System.Changes);
            Assert.AreEqual(Strings.Startup_StateDisabled, rig.Row("Contoso Sync").StateText);
            Assert.AreEqual(Strings.Startup_Enable, vm.ToggleText);
            Assert.AreEqual(string.Format(Strings.Startup_StatusDisabled, "Contoso Sync"), vm.StatusText);
            Assert.IsFalse(vm.HasProblem);

            vm.ToggleCommand.Execute(null);
            await vm.ActionTask;
            Assert.AreEqual(("s1", true), rig.System.Changes.Last());
            Assert.AreEqual(Strings.Startup_StateEnabled, rig.Row("Contoso Sync").StateText);
            Assert.AreEqual(string.Format(Strings.Startup_StatusEnabled, "Contoso Sync"), vm.StatusText);

            // The row says the new state in its name too
            rig.Select("Fabrikam Updater");
            Assert.AreEqual(Strings.Startup_Enable, vm.ToggleText);
            vm.ToggleCommand.Execute(null);
            await vm.ActionTask;
            StringAssert.Contains(rig.Row("Fabrikam Updater").AccessibleName, Strings.Startup_StateEnabled);
        }

        [TestMethod]
        public async Task An_entry_that_refuses_a_change_keeps_its_state_and_the_reason_shows_as_a_problem()
        {
            var rig = await new Rig().LoadedAsync();
            rig.System.Refusals["s1"] = "access denied";
            rig.Select("Contoso Sync");
            rig.ViewModel.ToggleCommand.Execute(null);
            await rig.ViewModel.ActionTask;
            await rig.ViewModel.LoadTask;

            Assert.AreEqual(Strings.Startup_StateEnabled, rig.Row("Contoso Sync").StateText);
            Assert.IsTrue(rig.ViewModel.HasProblem);
            Assert.AreEqual(string.Format(Strings.Startup_ChangeFailed, "Contoso Sync", "access denied"), rig.ViewModel.StatusText);
            Assert.AreEqual(Strings.Startup_Disable, rig.ViewModel.ToggleText);

            // The next good action clears the problem
            rig.System.Refusals.Clear();
            rig.ViewModel.ToggleCommand.Execute(null);
            await rig.ViewModel.ActionTask;
            Assert.IsFalse(rig.ViewModel.HasProblem);
        }

        [TestMethod]
        public async Task A_service_is_listed_only()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.Select("Tailspin Agent");

            Assert.IsFalse(vm.ToggleCommand.CanExecute(null));
            Assert.IsFalse(vm.DeleteCommand.CanExecute(null));
            Assert.IsFalse(vm.OpenLocationCommand.CanExecute(null));
            Assert.IsTrue(vm.OpenFolderCommand.CanExecute(null));
            Assert.IsTrue(vm.HasActionNote);
            Assert.AreEqual(Strings.Startup_ServiceReadOnly, vm.ActionNote);

            vm.ToggleCommand.Execute(null);
            await vm.ActionTask;
            vm.DeleteCommand.Execute(null);
            Assert.AreEqual(0, rig.System.Changes.Count);
            Assert.IsFalse(vm.IsConfirmingDelete);

            rig.Select("Contoso Sync");
            Assert.IsFalse(vm.HasActionNote);
        }

        [TestMethod]
        public async Task Delete_asks_first_and_deletes_only_after_the_answer()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.Select("Contoso Sync");

            vm.DeleteCommand.Execute(null);
            Assert.IsTrue(vm.IsConfirmingDelete);
            Assert.IsTrue(vm.IsBusy);
            Assert.AreEqual(0, rig.System.Deleted.Count, "nothing is deleted before the answer");
            StringAssert.Contains(vm.ConfirmText, "Contoso Sync");
            StringAssert.Contains(vm.ConfirmText, rig.Row("Contoso Sync").Location);
            // While the question is open the actions on the entry are off
            Assert.IsFalse(vm.ToggleCommand.CanExecute(null));
            Assert.IsFalse(vm.DeleteCommand.CanExecute(null));
            Assert.IsFalse(vm.ReloadCommand.CanExecute(null));

            vm.ConfirmDeleteCommand.Execute(null);
            await vm.ActionTask;
            CollectionAssert.AreEqual(new[] { "s1" }, rig.System.Deleted);
            Assert.IsFalse(vm.IsConfirmingDelete);
            Assert.AreEqual(4, vm.Rows.Count);
            Assert.IsFalse(vm.Rows.Any(x => x.Name == "Contoso Sync"));
            Assert.AreEqual(string.Format(Strings.Startup_StatusDeleted, "Contoso Sync"), vm.StatusText);
            // The next entry has the selection, so the keyboard stays in the list
            Assert.AreEqual("Fabrikam Updater", vm.SelectedRow?.Name);
        }

        [TestMethod]
        public async Task Cancel_of_the_question_deletes_nothing_and_keeps_the_selection()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.Select("Northwind Backup");
            var cancelled = 0;
            vm.ConfirmCancelled += () => cancelled++;

            vm.DeleteCommand.Execute(null);
            vm.CancelDeleteCommand.Execute(null);

            Assert.IsFalse(vm.IsConfirmingDelete);
            Assert.AreEqual(1, cancelled);
            Assert.AreEqual(0, rig.System.Deleted.Count);
            Assert.AreEqual(5, vm.Rows.Count);
            Assert.AreEqual("Northwind Backup", vm.SelectedRow?.Name);
            Assert.IsTrue(vm.DeleteCommand.CanExecute(null));
        }

        [TestMethod]
        public async Task Escape_ends_the_question_first_and_closes_the_dialog_the_second_time()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.Select("Contoso Sync");
            vm.DeleteCommand.Execute(null);

            vm.CancelCommand.Execute(null);
            Assert.IsFalse(vm.IsConfirmingDelete);
            Assert.AreEqual(0, rig.Closed, "the first Escape only ends the question");
            Assert.AreEqual(0, rig.System.Deleted.Count);

            vm.CancelCommand.Execute(null);
            Assert.AreEqual(1, rig.Closed);
        }

        [TestMethod]
        public async Task An_entry_that_refuses_the_delete_stays_in_the_list_and_the_reason_shows()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.System.Refusals["s3"] = "in use";
            rig.Select("Northwind Backup");
            vm.DeleteCommand.Execute(null);
            vm.ConfirmDeleteCommand.Execute(null);
            await vm.ActionTask;

            Assert.AreEqual(0, rig.System.Deleted.Count);
            Assert.IsTrue(vm.Rows.Any(x => x.Name == "Northwind Backup"));
            Assert.IsTrue(vm.HasProblem);
            Assert.AreEqual(string.Format(Strings.Startup_DeleteFailed, "Northwind Backup", "in use"), vm.StatusText);
            Assert.IsFalse(vm.IsConfirmingDelete);
        }

        [TestMethod]
        public async Task The_last_entry_that_is_deleted_leaves_an_empty_list_and_no_selection()
        {
            var rig = await new Rig(new FakeStartupSystem(new[] { FakeStartupSystem.CreateSampleItems()[0] })).LoadedAsync();
            rig.Select("Contoso Sync");
            rig.ViewModel.DeleteCommand.Execute(null);
            rig.ViewModel.ConfirmDeleteCommand.Execute(null);
            await rig.ViewModel.ActionTask;
            Assert.AreEqual(0, rig.ViewModel.Rows.Count);
            Assert.IsNull(rig.ViewModel.SelectedRow);
            Assert.AreEqual(Strings.Startup_Empty, rig.ViewModel.EmptyText);
        }

        [TestMethod]
        public async Task The_places_open_through_the_system_and_a_refusal_shows_as_a_problem()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.Select("Contoso Sync");

            vm.OpenLocationCommand.Execute(null);
            await vm.ActionTask;
            vm.OpenFolderCommand.Execute(null);
            await vm.ActionTask;
            CollectionAssert.AreEqual(new[] { "s1" }, rig.System.OpenedLocations);
            CollectionAssert.AreEqual(new[] { "s1" }, rig.System.OpenedFolders);
            Assert.IsFalse(vm.HasProblem);

            rig.System.Refusals["s1"] = "no explorer";
            vm.OpenFolderCommand.Execute(null);
            await vm.ActionTask;
            Assert.IsTrue(vm.HasProblem);
            Assert.AreEqual(string.Format(Strings.Startup_OpenFailed, "Contoso Sync", "no explorer"), vm.StatusText);
        }

        [TestMethod]
        public async Task A_failed_read_shows_the_reason_and_a_reload_recovers()
        {
            var system = new FakeStartupSystem { LoadFailure = new InvalidOperationException("registry unreadable") };
            var rig = await new Rig(system).LoadedAsync();
            Assert.IsTrue(rig.ViewModel.HasProblem);
            Assert.AreEqual(string.Format(Strings.Startup_LoadFailed, "registry unreadable"), rig.ViewModel.StatusText);
            Assert.AreEqual(0, rig.ViewModel.Rows.Count);
            Assert.IsFalse(rig.ViewModel.IsLoading);

            system.LoadFailure = null;
            rig.ViewModel.ReloadCommand.Execute(null);
            await rig.ViewModel.LoadTask;
            Assert.IsFalse(rig.ViewModel.HasProblem);
            Assert.AreEqual(5, rig.ViewModel.Rows.Count);
        }

        [TestMethod]
        public async Task A_reload_keeps_the_selected_entry()
        {
            var rig = await new Rig().LoadedAsync();
            rig.Select("Northwind Backup");
            rig.ViewModel.ReloadCommand.Execute(null);
            await rig.ViewModel.LoadTask;
            Assert.AreEqual("Northwind Backup", rig.ViewModel.SelectedRow?.Name);
            Assert.AreEqual(2, rig.System.Loads);
        }

        [TestMethod]
        public async Task An_answer_that_comes_after_the_dialog_closed_changes_nothing()
        {
            // The read is held while the dialog closes, so the answer always comes after the close. Without the gate the
            // read could end before the Cancel (the test has no synchronization context), and the rows would be filled.
            var system = new GatedSystem(new FakeStartupSystem()) { HoldLoad = true };
            var closed = 0;
            var vm = new StartupManagerViewModel(system, () => closed++);
            var load = vm.LoadAsync();
            vm.CancelCommand.Execute(null);
            system.LoadRelease.Set();
            await load;
            Assert.AreEqual(1, closed);
            Assert.AreEqual(0, vm.Rows.Count);
        }

        /// <summary>A startup system whose actions wait for the test, so the test sees the state while an action runs.</summary>
        private sealed class GatedSystem : IStartupSystem
        {
            private readonly FakeStartupSystem _inner;
            public GatedSystem(FakeStartupSystem inner) => _inner = inner;
            public System.Threading.ManualResetEventSlim Entered { get; } = new(false);
            public System.Threading.ManualResetEventSlim Release { get; } = new(false);
            public int ActionThread { get; private set; }
            public int Reloads => _inner.Loads;

            /// <summary>True: Load waits for LoadRelease (at most 10 seconds).</summary>
            public bool HoldLoad { get; init; }
            public System.Threading.ManualResetEventSlim LoadRelease { get; } = new(false);

            public IReadOnlyList<StartupItem> Load()
            {
                if (HoldLoad && !LoadRelease.Wait(TimeSpan.FromSeconds(10)))
                    throw new TimeoutException("The test did not release the read of the startup system within 10 seconds.");
                return _inner.Load();
            }

            private string? Gate(Func<string?> call)
            {
                ActionThread = Environment.CurrentManagedThreadId;
                Entered.Set();
                Release.Wait(TimeSpan.FromSeconds(10));
                return call();
            }

            public string? SetEnabled(string id, bool enabled) => Gate(() => _inner.SetEnabled(id, enabled));
            public string? Delete(string id) => Gate(() => _inner.Delete(id));
            public string? OpenLocation(string id) => Gate(() => _inner.OpenLocation(id));
            public string? OpenFolder(string id) => Gate(() => _inner.OpenFolder(id));
        }

        private sealed class ThrowingSystem : IStartupSystem
        {
            private readonly FakeStartupSystem _inner = new();
            public IReadOnlyList<StartupItem> Load() => _inner.Load();
            public string? SetEnabled(string id, bool enabled) => throw new InvalidOperationException("the system threw");
            public string? Delete(string id) => throw new InvalidOperationException("the system threw");
            public string? OpenLocation(string id) => throw new InvalidOperationException("the system threw");
            public string? OpenFolder(string id) => throw new InvalidOperationException("the system threw");
        }

        [TestMethod]
        public async Task A_change_runs_off_the_calling_thread_and_the_actions_are_off_while_it_runs()
        {
            var gated = new GatedSystem(new FakeStartupSystem());
            var vm = new StartupManagerViewModel(gated);
            await vm.LoadAsync();
            vm.SelectedRow = vm.Rows.Single(x => x.Name == "Contoso Sync");

            vm.ToggleCommand.Execute(null);
            Assert.IsTrue(await Task.Run(() => gated.Entered.Wait(TimeSpan.FromSeconds(10))));
            Assert.AreNotEqual(Environment.CurrentManagedThreadId, gated.ActionThread);
            Assert.IsTrue(vm.IsBusy);
            Assert.IsFalse(vm.ToggleCommand.CanExecute(null));
            Assert.IsFalse(vm.DeleteCommand.CanExecute(null));
            Assert.IsFalse(vm.OpenFolderCommand.CanExecute(null));
            Assert.IsFalse(vm.ReloadCommand.CanExecute(null));

            gated.Release.Set();
            await vm.ActionTask;
            Assert.IsFalse(vm.IsBusy);
            Assert.IsTrue(vm.SelectedRow!.IsDisabled);
        }

        [TestMethod]
        public async Task A_dialog_that_closed_during_an_action_takes_no_answer()
        {
            var system = new FakeStartupSystem();
            var gated = new GatedSystem(system);
            var vm = new StartupManagerViewModel(gated);
            await vm.LoadAsync();
            vm.SelectedRow = vm.Rows.Single(x => x.Name == "Contoso Sync");
            var row = vm.SelectedRow;

            vm.ToggleCommand.Execute(null);
            Assert.IsTrue(await Task.Run(() => gated.Entered.Wait(TimeSpan.FromSeconds(10))));
            vm.CloseCommand.Execute(null);
            gated.Release.Set();
            await vm.ActionTask;

            Assert.IsFalse(row!.IsDisabled, "the row of a closed dialog is not changed by a late answer");
        }

        [TestMethod]
        public async Task A_delete_that_ends_with_a_cancel_never_runs_and_the_question_blocks_the_other_actions()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.Select("Contoso Sync");

            vm.DeleteCommand.Execute(null);
            Assert.IsTrue(vm.IsBusy);
            Assert.IsFalse(vm.ToggleCommand.CanExecute(null));
            vm.CancelDeleteCommand.Execute(null);
            await vm.ActionTask;

            Assert.AreEqual(0, rig.System.Deleted.Count);
            Assert.IsFalse(vm.IsBusy);
        }

        [TestMethod]
        public async Task An_exception_of_the_system_shows_in_the_status_line_and_does_not_leave_the_view_model()
        {
            var vm = new StartupManagerViewModel(new ThrowingSystem());
            await vm.LoadAsync();
            vm.SelectedRow = vm.Rows.First(x => x.CanChange);

            vm.ToggleCommand.Execute(null);
            await vm.ActionTask;
            Assert.IsTrue(vm.HasProblem);
            StringAssert.Contains(vm.StatusText, "the system threw");

            await vm.LoadTask;
            Assert.IsFalse(vm.IsBusy);
            vm.SelectedRow = vm.Rows.First(x => x.CanOpenFolder);
            vm.OpenFolderCommand.Execute(null);
            await vm.ActionTask;
            StringAssert.Contains(vm.StatusText, "the system threw");
        }

        [TestMethod]
        public async Task A_failed_change_reads_the_list_again_and_keeps_the_message()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.System.Refusals["s1"] = "access denied";
            rig.Select("Contoso Sync");
            var loads = rig.System.Loads;

            vm.ToggleCommand.Execute(null);
            await vm.ActionTask;
            await vm.LoadTask;

            Assert.AreEqual(loads + 1, rig.System.Loads);
            Assert.IsTrue(vm.HasProblem);
            Assert.AreEqual(string.Format(Strings.Startup_ChangeFailed, "Contoso Sync", "access denied"), vm.StatusText);
            Assert.AreEqual("Contoso Sync", vm.SelectedRow?.Name, "the selection stays on the entry");
        }

        [TestMethod]
        public async Task A_failed_delete_reads_the_list_again_and_keeps_the_message()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.System.Refusals["s1"] = Strings.Startup_NotDeleted;
            rig.Select("Contoso Sync");
            var loads = rig.System.Loads;

            vm.DeleteCommand.Execute(null);
            vm.ConfirmDeleteCommand.Execute(null);
            await vm.ActionTask;
            await vm.LoadTask;

            Assert.AreEqual(loads + 1, rig.System.Loads);
            Assert.AreEqual(5, vm.Rows.Count);
            Assert.AreEqual(string.Format(Strings.Startup_DeleteFailed, "Contoso Sync", Strings.Startup_NotDeleted), vm.StatusText);
            Assert.IsTrue(vm.HasProblem);
        }

        [TestMethod]
        public async Task A_key_in_the_search_box_does_not_replace_a_message_about_a_failure()
        {
            var rig = await new Rig().LoadedAsync();
            var vm = rig.ViewModel;
            rig.System.Refusals["s1"] = "access denied";
            rig.Select("Contoso Sync");
            vm.ToggleCommand.Execute(null);
            await vm.ActionTask;
            await vm.LoadTask;
            var message = vm.StatusText;

            vm.SearchText = "con";
            vm.SearchText = "cont";
            vm.SelectedType = vm.TypeOptions[1];

            Assert.AreEqual(message, vm.StatusText);
            Assert.IsTrue(vm.HasProblem);

            // The next action that works clears the message
            rig.System.Refusals.Clear();
            vm.SearchText = string.Empty;
            vm.SelectedType = vm.TypeOptions[0];
            rig.Select("Contoso Sync");
            vm.ToggleCommand.Execute(null);
            await vm.ActionTask;
            Assert.IsFalse(vm.HasProblem);
        }

        [TestMethod]
        public async Task The_status_line_says_that_the_list_loads()
        {
            // The read is held: an ungated read could end on another thread before the first assertion
            var system = new GatedSystem(new FakeStartupSystem()) { HoldLoad = true };
            var vm = new StartupManagerViewModel(system);
            var load = vm.LoadAsync();
            Assert.AreEqual(Strings.Startup_Loading, vm.StatusText);
            Assert.IsFalse(vm.HasProblem);
            system.LoadRelease.Set();
            await load;
            Assert.AreEqual(string.Format(Strings.Startup_Count, 5, 5), vm.StatusText);
        }

        [TestMethod]
        public async Task A_reload_selects_the_same_entry_when_two_entries_share_name_and_kind()
        {
            var items = new List<StartupItem>
            {
                new("a1", "Contoso Sync", StartupKind.Startup, "sync.exe", @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run", false, true, true, true, true),
                new("a2", "Contoso Sync", StartupKind.Startup, "sync.exe", @"HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Run", false, true, true, true, true)
            };
            var vm = new StartupManagerViewModel(new FakeStartupSystem(items));
            await vm.LoadAsync();
            vm.SelectedRow = vm.Rows.Single(x => x.Location.StartsWith("HKEY_LOCAL_MACHINE", StringComparison.Ordinal));

            await vm.LoadAsync();

            Assert.IsNotNull(vm.SelectedRow);
            StringAssert.StartsWith(vm.SelectedRow!.Location, "HKEY_LOCAL_MACHINE");

            // The command text tells two entries apart as well
            var more = new List<StartupItem>
            {
                new("b1", "Fabrikam", StartupKind.Startup, "one.exe", "Run", false, true, true, true, true),
                new("b2", "Fabrikam", StartupKind.Startup, "two.exe", "Run", false, true, true, true, true)
            };
            var second = new StartupManagerViewModel(new FakeStartupSystem(more));
            await second.LoadAsync();
            second.SelectedRow = second.Rows.Single(x => x.Command == "two.exe");
            await second.LoadAsync();
            Assert.AreEqual("two.exe", second.SelectedRow!.Command);
        }

        [TestMethod]
        public async Task An_entry_with_an_unknown_state_says_unknown_and_not_enabled()
        {
            var items = new List<StartupItem>
            {
                new("t1", "Northwind Backup", StartupKind.Task, "backup.exe", @"\Northwind", false, true, true, true, true, StateUnknown: true)
            };
            var vm = new StartupManagerViewModel(new FakeStartupSystem(items));
            await vm.LoadAsync();

            var row = vm.Rows.Single();
            Assert.AreEqual(Strings.Startup_StateUnknown, row.StateText);
            Assert.AreNotEqual(Strings.Startup_StateEnabled, row.StateText);
            StringAssert.Contains(row.AccessibleName, Strings.Startup_StateUnknown);
            Assert.IsTrue(row.NeedsAttention);
            Assert.IsFalse(row.IsHealthy);

            // A change that works gives the row a known state
            vm.SelectedRow = row;
            vm.ToggleCommand.Execute(null);
            await vm.ActionTask;
            Assert.AreEqual(Strings.Startup_StateDisabled, row.StateText);
        }

        private sealed class FailingAfterLoadSystem : IStartupSystem
        {
            public IReadOnlyList<StartupItem> Load() => throw new InvalidOperationException("the registry is not readable");
            public string? SetEnabled(string id, bool enabled) => null;
            public string? Delete(string id) => null;
            public string? OpenLocation(string id) => null;
            public string? OpenFolder(string id) => null;
        }

        [TestMethod]
        public async Task The_task_of_the_read_never_faults_and_the_failure_shows_in_the_status_line()
        {
            var vm = new StartupManagerViewModel(new FailingAfterLoadSystem());
            await vm.LoadAsync();
            Assert.IsTrue(vm.HasProblem);
            StringAssert.Contains(vm.StatusText, "the registry is not readable");
        }
    }
}

