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
            var system = new FakeStartupSystem();
            var vm = new StartupManagerViewModel(system);
            var load = vm.LoadAsync();
            Assert.IsTrue(vm.IsLoading);
            Assert.AreEqual(Strings.Startup_Loading, vm.EmptyText);
            Assert.IsFalse(vm.ReloadCommand.CanExecute(null));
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
            CollectionAssert.AreEqual(new[] { ("s1", false) }, rig.System.Changes);
            Assert.AreEqual(Strings.Startup_StateDisabled, rig.Row("Contoso Sync").StateText);
            Assert.AreEqual(Strings.Startup_Enable, vm.ToggleText);
            Assert.AreEqual(string.Format(Strings.Startup_StatusDisabled, "Contoso Sync"), vm.StatusText);
            Assert.IsFalse(vm.HasProblem);

            vm.ToggleCommand.Execute(null);
            Assert.AreEqual(("s1", true), rig.System.Changes.Last());
            Assert.AreEqual(Strings.Startup_StateEnabled, rig.Row("Contoso Sync").StateText);
            Assert.AreEqual(string.Format(Strings.Startup_StatusEnabled, "Contoso Sync"), vm.StatusText);

            // The row says the new state in its name too
            rig.Select("Fabrikam Updater");
            Assert.AreEqual(Strings.Startup_Enable, vm.ToggleText);
            vm.ToggleCommand.Execute(null);
            StringAssert.Contains(rig.Row("Fabrikam Updater").AccessibleName, Strings.Startup_StateEnabled);
        }

        [TestMethod]
        public async Task An_entry_that_refuses_a_change_keeps_its_state_and_the_reason_shows_as_a_problem()
        {
            var rig = await new Rig().LoadedAsync();
            rig.System.Refusals["s1"] = "access denied";
            rig.Select("Contoso Sync");
            rig.ViewModel.ToggleCommand.Execute(null);

            Assert.AreEqual(Strings.Startup_StateEnabled, rig.Row("Contoso Sync").StateText);
            Assert.IsTrue(rig.ViewModel.HasProblem);
            Assert.AreEqual(string.Format(Strings.Startup_ChangeFailed, "Contoso Sync", "access denied"), rig.ViewModel.StatusText);
            Assert.AreEqual(Strings.Startup_Disable, rig.ViewModel.ToggleText);

            // The next good action clears the problem
            rig.System.Refusals.Clear();
            rig.ViewModel.ToggleCommand.Execute(null);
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
            vm.OpenFolderCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "s1" }, rig.System.OpenedLocations);
            CollectionAssert.AreEqual(new[] { "s1" }, rig.System.OpenedFolders);
            Assert.IsFalse(vm.HasProblem);

            rig.System.Refusals["s1"] = "no explorer";
            vm.OpenFolderCommand.Execute(null);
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
            var rig = new Rig();
            var load = rig.ViewModel.LoadAsync();
            rig.ViewModel.CancelCommand.Execute(null);
            await load;
            Assert.AreEqual(1, rig.Closed);
            Assert.AreEqual(0, rig.ViewModel.Rows.Count);
        }
    }
}
