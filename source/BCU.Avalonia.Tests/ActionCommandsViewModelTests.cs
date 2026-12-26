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
    ///     The commands for modify, MsiExec, properties, the uninstall by hand, the lookup by window, folder
    ///     and file, the scripts, help and about. Every service is a fake: nothing starts and nothing is written.
    /// </summary>
    [TestClass]
    public class ActionCommandsViewModelTests
    {
        private const string Code = "{11111111-2222-3333-4444-555555555555}";

        private sealed class Rig
        {
            public FakeApplicationSource Source { get; }
            public FakeUninstallService Service { get; } = new();
            public FakeApplicationActions Actions { get; } = new();
            public FakeWindowPicker Picker { get; } = new();
            public MainWindowViewModel ViewModel { get; }

            public Rig(params ApplicationInfo[] applications)
            {
                Source = new FakeApplicationSource(applications);
                Actions.Known = applications;
                ViewModel = new MainWindowViewModel(Source, Service, null, new FakeApplicationTools(), Actions, Picker);
                ViewModel.ReloadAsync().GetAwaiter().GetResult();
            }

            public void Select(string name)
            {
                ViewModel.SelectedEntry = ViewModel.VisibleRows.Single(x => x.Name == name);
            }

            public void Check(params string[] names)
            {
                foreach (var row in ViewModel.VisibleRows.Where(x => names.Contains(x.Name))) row.IsChecked = true;
            }
        }

        private static ApplicationInfo Msi(string name, bool isProtected = false)
        {
            return TestData.App(name, kind: FakeApplicationSource.MsiKind, isProtected: isProtected) with
            {
                ProductCode = Code,
                ModifyCommand = "MsiExec.exe /I" + Code,
                UninstallCommand = "MsiExec.exe /X" + Code,
                InstallLocation = @"C:\Program Files\" + name
            };
        }

        private static ApplicationInfo Plain(string name, string? folder = null)
        {
            return TestData.App(name) with
            {
                UninstallCommand = "\"C:\\Program Files\\" + name + "\\uninstall.exe\"",
                InstallLocation = folder ?? @"C:\Program Files\" + name
            };
        }

        private static ApplicationInfo Store(string name)
        {
            return TestData.App(name, CertificateState.StoreApp, kind: FakeUninstallService.StoreKind);
        }

        // ---- Modify ----

        [TestMethod]
        public void Modify_needs_a_selected_application_with_a_modify_command()
        {
            var rig = new Rig(Msi("Msi app"), Plain("Plain app"));

            Assert.IsFalse(rig.ViewModel.ModifyCommand.CanExecute(null), "no application is selected");
            rig.Select("Plain app");
            Assert.IsFalse(rig.ViewModel.ModifyCommand.CanExecute(null), "the application has no modify command");
            rig.Select("Msi app");
            Assert.IsTrue(rig.ViewModel.ModifyCommand.CanExecute(null));
        }

        [TestMethod]
        public async Task Modify_shows_the_command_line_and_starts_only_after_the_confirmation()
        {
            var rig = new Rig(Msi("Msi app"));
            rig.Select("Msi app");
            var scans = rig.Source.CallCount;

            rig.ViewModel.ModifyCommand.Execute(null);
            var dialog = rig.ViewModel.Dialog;

            Assert.IsTrue(dialog.IsOpen);
            Assert.IsTrue(rig.ViewModel.IsOverlayOpen);
            Assert.AreEqual(ToolDialogKind.Action, dialog.Kind);
            Assert.IsTrue(dialog.IsActionConfirm);
            Assert.IsFalse(dialog.IsWide);
            Assert.AreEqual(string.Format(Strings.Modify_Title, "Msi app"), dialog.Title);
            Assert.AreEqual("MsiExec.exe /I" + Code, dialog.ActionCommandLine);
            Assert.AreEqual(Strings.Modify_Start, dialog.ActionStartText);
            Assert.IsFalse(dialog.CanClose, "a confirmation has Cancel, not Close");
            Assert.AreEqual(Strings.Flow_Cancel, dialog.CancelText);
            Assert.AreEqual(0, rig.Actions.Modified.Count, "nothing starts before the confirmation");

            await dialog.StartActionAsync();

            Assert.AreEqual("Msi app", rig.Actions.Modified.Single().Name);
            Assert.IsTrue(dialog.IsActionDone);
            Assert.IsTrue(dialog.CanClose);
            Assert.AreEqual(Strings.Action_SampleNote, dialog.ActionStatus);

            // The program can change the application, so the list is read again when the dialog closes
            dialog.CloseCommand.Execute(null);
            Assert.IsFalse(dialog.IsOpen);
            Assert.IsFalse(rig.ViewModel.IsOverlayOpen);
            Assert.AreEqual(scans + 1, rig.Source.CallCount);
        }

        [TestMethod]
        public void A_cancelled_confirmation_starts_nothing_and_reads_no_list()
        {
            var rig = new Rig(Msi("Msi app"));
            rig.Select("Msi app");
            var scans = rig.Source.CallCount;

            rig.ViewModel.ModifyCommand.Execute(null);
            rig.ViewModel.Dialog.CancelCommand.Execute(null);

            Assert.IsFalse(rig.ViewModel.Dialog.IsOpen);
            Assert.AreEqual(0, rig.Actions.Modified.Count);
            Assert.AreEqual(scans, rig.Source.CallCount);
        }

        [TestMethod]
        public async Task An_action_that_is_not_allowed_shows_the_reason_and_cannot_start()
        {
            var rig = new Rig(Msi("Protected app", isProtected: true), Msi("Msi app"));
            rig.ViewModel.ShowProtected = true;
            rig.Select("Protected app");

            rig.ViewModel.ModifyCommand.Execute(null);
            var dialog = rig.ViewModel.Dialog;
            Assert.AreEqual(Strings.Action_Protected, dialog.ActionProblem);
            Assert.IsTrue(dialog.ShowsStartAction);
            Assert.IsFalse(dialog.StartActionCommand.CanExecute(null));
            await dialog.StartActionAsync();
            Assert.IsTrue(dialog.IsActionConfirm);
            dialog.Cancel();

            rig.Actions.ActionProblem = Strings.Action_NeedsAdministrator;
            rig.Select("Msi app");
            rig.ViewModel.MsiUninstallCommand.Execute(null);
            Assert.AreEqual(Strings.Action_NeedsAdministrator, dialog.ActionProblem);
            Assert.AreEqual("MsiExec.exe /X" + Code, dialog.ActionCommandLine, "the command line shows with the reason");
            Assert.IsFalse(dialog.StartActionCommand.CanExecute(null));

            Assert.AreEqual(0, rig.Actions.Modified.Count);
            Assert.AreEqual(0, rig.Actions.MsiRuns.Count);
        }

        [TestMethod]
        public async Task The_wait_for_a_program_can_stop_and_the_window_is_busy_while_it_waits()
        {
            var rig = new Rig(Msi("Msi app"));
            rig.Actions.ActionGate = new TaskCompletionSource<bool>();
            rig.Select("Msi app");
            rig.ViewModel.ModifyCommand.Execute(null);
            var dialog = rig.ViewModel.Dialog;

            var run = dialog.StartActionAsync();

            Assert.IsTrue(dialog.IsActionRunning);
            Assert.IsTrue(dialog.IsBusy);
            Assert.AreEqual(Strings.Action_Running, dialog.ActionStatus);
            Assert.AreEqual(Strings.Action_StopWaiting, dialog.CancelText);
            dialog.Close();
            Assert.IsTrue(dialog.IsOpen, "the dialog does not close while it waits");

            dialog.CancelCommand.Execute(null);
            await run;

            Assert.IsTrue(dialog.IsActionDone);
            Assert.IsFalse(dialog.IsBusy);
            Assert.AreEqual(Strings.Action_StillRuns, dialog.ActionStatus);
        }

        // ---- MsiExec ----

        [TestMethod]
        public async Task Each_MsiExec_command_shows_its_command_line_and_runs_its_mode()
        {
            var rig = new Rig(Msi("Msi app"), Plain("Plain app"));
            rig.Select("Plain app");
            Assert.IsFalse(rig.ViewModel.CanUseMsi);
            Assert.IsFalse(rig.ViewModel.MsiInstallCommand.CanExecute(null));

            rig.Select("Msi app");
            Assert.IsTrue(rig.ViewModel.CanUseMsi);
            var dialog = rig.ViewModel.Dialog;
            var cases = new (System.Windows.Input.ICommand Command, MsiMode Mode, string Title, string CommandLine)[]
            {
                (rig.ViewModel.MsiInstallCommand, MsiMode.InstallOrConfigure, Strings.Msi_TitleInstall, "MsiExec.exe /I" + Code),
                (rig.ViewModel.MsiUninstallCommand, MsiMode.Uninstall, Strings.Msi_TitleUninstall, "MsiExec.exe /X" + Code),
                (rig.ViewModel.MsiQuietUninstallCommand, MsiMode.QuietUninstall, Strings.Msi_TitleQuiet,
                    "MsiExec.exe /qb /X" + Code + " REBOOT=ReallySuppress /norestart")
            };

            foreach (var item in cases)
            {
                rig.Select("Msi app");
                item.Command.Execute(null);

                Assert.AreEqual(string.Format(item.Title, "Msi app"), dialog.Title);
                Assert.AreEqual(item.CommandLine, dialog.ActionCommandLine);
                Assert.AreEqual(Strings.Msi_Start, dialog.ActionStartText);
                await dialog.StartActionAsync();
                Assert.AreEqual(item.Mode, rig.Actions.MsiRuns.Last().Mode);
                dialog.Close();
                // The close reads the list again. The fake source completes at once.
            }

            Assert.AreEqual(3, rig.Actions.MsiRuns.Count);
        }

        // ---- Properties ----

        [TestMethod]
        public async Task Properties_show_one_page_at_a_time_and_copy_the_rows_as_text()
        {
            var rig = new Rig(Msi("Msi app"));
            rig.Select("Msi app");
            string? copied = null;
            rig.ViewModel.Dialog.CopyText = text =>
            {
                copied = text;
                return Task.CompletedTask;
            };

            rig.ViewModel.PropertiesCommand.Execute(null);
            var dialog = rig.ViewModel.Dialog;

            Assert.IsTrue(dialog.IsProperties);
            Assert.IsTrue(dialog.IsWide);
            Assert.IsTrue(dialog.CanClose);
            Assert.AreEqual(string.Format(Strings.Properties_Title, "Msi app"), dialog.Title);
            CollectionAssert.AreEqual(
                new[] { Strings.Properties_PageOverview, Strings.Properties_PageFile, Strings.Properties_PageCertificate, Strings.Properties_PageRegistry },
                dialog.PropertyPages.Select(x => x.Label).ToArray());
            Assert.AreEqual(PropertyPage.Overview, dialog.PropertyPages.Single(x => x.IsActive).Page);
            Assert.AreEqual(string.Format(Strings.Properties_PageShown, Strings.Properties_PageOverview), dialog.PropertyPages[0].AccessibleName);
            Assert.AreEqual(string.Format(Strings.Properties_PageNotShown, Strings.Properties_PageRegistry), dialog.PropertyPages[3].AccessibleName);
            Assert.IsTrue(dialog.PropertyRows.Any(x => x.Value == Code));
            Assert.IsFalse(dialog.HasNoPropertyRows);

            dialog.PropertyPages[2].SelectCommand.Execute(null);
            Assert.AreEqual(PropertyPage.Certificate, dialog.PropertyPages.Single(x => x.IsActive).Page);
            Assert.IsTrue(dialog.PropertyRows.Any(x => x.Name == Strings.Certificate_Thumbprint));

            await dialog.CopyPropertiesAsync();
            Assert.IsNotNull(copied);
            Assert.AreEqual(dialog.PropertyRows.Count, copied!.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Length);
            StringAssert.Contains(copied, Strings.Certificate_Thumbprint + "\t");
            Assert.AreEqual(string.Format(Strings.Properties_Copied, dialog.PropertyRows.Count), dialog.Message);

            dialog.Close();
            Assert.AreEqual(0, dialog.PropertyRows.Count);
        }

        [TestMethod]
        public async Task A_slow_page_of_the_properties_does_not_replace_the_page_that_was_asked_for_later()
        {
            var slow = new TaskCompletionSource<IReadOnlyList<PropertyRow>>();
            var actions = new SlowProperties(slow);
            var dialog = new ToolDialogViewModel(actions, null);

            var first = dialog.OpenPropertiesAsync(Msi("Msi app"));
            Assert.IsTrue(dialog.IsLoadingProperties);
            Assert.IsFalse(dialog.HasNoPropertyRows, "a page that loads is not an empty page");
            var second = dialog.LoadPageAsync(PropertyPage.Registry);
            await second;
            Assert.AreEqual("registry", dialog.PropertyRows.Single().Name);

            slow.SetResult(new[] { new PropertyRow("overview", "late") });
            await first;

            Assert.AreEqual("registry", dialog.PropertyRows.Single().Name);
            Assert.IsFalse(dialog.IsLoadingProperties);
        }

        [TestMethod]
        public async Task A_page_of_the_properties_that_fails_shows_the_reason_as_a_row()
        {
            var actions = new FakeApplicationActions { Properties = (_, _) => throw new InvalidOperationException("no access") };
            var dialog = new ToolDialogViewModel(actions, null);

            await dialog.OpenPropertiesAsync(Msi("Msi app"));

            Assert.AreEqual(Strings.Properties_Error, dialog.PropertyRows.Single().Name);
            Assert.AreEqual("no access", dialog.PropertyRows.Single().Value);
        }

        private sealed class SlowProperties : IApplicationActions
        {
            private readonly TaskCompletionSource<IReadOnlyList<PropertyRow>> _overview;

            public SlowProperties(TaskCompletionSource<IReadOnlyList<PropertyRow>> overview)
            {
                _overview = overview;
            }

            public Task<IReadOnlyList<PropertyRow>> GetPropertiesAsync(ApplicationInfo application, PropertyPage page, CancellationToken cancellationToken)
            {
                return page == PropertyPage.Overview
                    ? _overview.Task
                    : Task.FromResult<IReadOnlyList<PropertyRow>>(new[] { new PropertyRow("registry", "now") });
            }

            public ActionCheck CheckModify(ApplicationInfo application) => throw new NotSupportedException();
            public Task<ActionResult> ModifyAsync(ApplicationInfo application, CancellationToken cancellationToken) => throw new NotSupportedException();
            public ActionCheck CheckMsi(ApplicationInfo application, MsiMode mode) => throw new NotSupportedException();
            public Task<ActionResult> RunMsiAsync(ApplicationInfo application, MsiMode mode, CancellationToken cancellationToken) => throw new NotSupportedException();
            public ScriptCheck CheckScript(IReadOnlyList<ApplicationInfo> applications, ScriptKind kind) => throw new NotSupportedException();
            public ExportResult ExportScript(IReadOnlyList<ApplicationInfo> applications, string file, ScriptKind kind) => throw new NotSupportedException();
            public Task<LookupResult> FindApplicationsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken) => throw new NotSupportedException();
            public bool CanOpenManual => false;
            public string? OpenManual() => throw new NotSupportedException();
        }

        // ---- Uninstall by window, folder and file ----

        [TestMethod]
        public void Uninstall_by_window_lists_the_windows_and_opens_the_confirmation_for_the_application_of_the_picked_one()
        {
            var rig = new Rig(Plain("Git", @"C:\Program Files\Git"), Plain("Other"));
            rig.ViewModel.FindByWindowCommand.Execute(null);
            var dialog = rig.ViewModel.Dialog;

            Assert.IsTrue(dialog.IsWindowPicker);
            Assert.IsTrue(dialog.IsWide);
            Assert.IsFalse(dialog.CanClose);
            Assert.AreEqual(rig.Picker.Windows.Count, dialog.Windows.Count);
            Assert.IsFalse(dialog.PickWindowCommand.CanExecute(null), "no window is selected");
            var row = dialog.Windows.Single(x => x.Title == "Git Bash");
            Assert.AreEqual(string.Format(Strings.Picker_RowName, "Git Bash", @"C:\Program Files\Git\usr\bin\mintty.exe"), row.AccessibleName);

            dialog.SelectedWindow = row;
            Assert.IsTrue(dialog.PickWindowCommand.CanExecute(null));
            dialog.PickWindowCommand.Execute(null);

            Assert.IsFalse(dialog.IsOpen);
            CollectionAssert.AreEqual(new[] { @"C:\Program Files\Git\usr\bin\mintty.exe" }, rig.Actions.Lookups.Single().ToArray());
            // The confirmation of the uninstall flow lists the application. Nothing ran.
            Assert.IsTrue(rig.ViewModel.Flow.IsConfirm);
            CollectionAssert.AreEqual(new[] { "Git" }, rig.ViewModel.Flow.PlanRows.Select(x => x.Name).ToArray());
            Assert.AreEqual(0, rig.Service.Runs.Count);
            Assert.AreEqual(string.Format(Strings.Lookup_Found, 1), rig.ViewModel.StatusText);
        }

        [TestMethod]
        public void The_list_of_windows_can_be_read_again_and_a_cancel_changes_nothing()
        {
            var rig = new Rig(Plain("Git"));
            rig.ViewModel.FindByWindowCommand.Execute(null);
            var dialog = rig.ViewModel.Dialog;
            dialog.SelectedWindow = dialog.Windows[0];

            rig.Picker.Windows = Array.Empty<OpenWindowInfo>();
            dialog.RefreshWindowsCommand.Execute(null);

            Assert.AreEqual(2, rig.Picker.ListCount);
            Assert.IsTrue(dialog.HasNoWindows);
            Assert.IsNull(dialog.SelectedWindow);

            dialog.CancelCommand.Execute(null);
            Assert.IsFalse(dialog.IsOpen);
            Assert.AreEqual(0, rig.Actions.Lookups.Count);
            Assert.IsFalse(rig.ViewModel.Flow.IsOpen);
        }

        [TestMethod]
        public async Task A_window_of_no_listed_application_opens_no_confirmation_and_says_why()
        {
            var rig = new Rig(Plain("Git"));

            await rig.ViewModel.FindAndOpenAsync(new[] { @"D:\Portable\Tool\tool.exe" });

            Assert.IsFalse(rig.ViewModel.Flow.IsOpen);
            Assert.AreEqual(string.Format(Strings.Lookup_NothingIn, @"D:\Portable\Tool\tool.exe"), rig.ViewModel.StatusText);
        }

        [TestMethod]
        public async Task Uninstall_by_folder_and_by_file_ask_for_the_path_and_open_the_confirmation()
        {
            var rig = new Rig(Plain("Git", @"C:\Program Files\Git"), Plain("Zeta", @"C:\Tools\Zeta"));

            // Without the dialogs of the window the commands do nothing
            await rig.ViewModel.FindByFolderAsync();
            await rig.ViewModel.FindByFileAsync();
            Assert.AreEqual(0, rig.Actions.Lookups.Count);

            rig.ViewModel.PickFolders = () => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            await rig.ViewModel.FindByFolderAsync();
            Assert.AreEqual(0, rig.Actions.Lookups.Count, "the user cancelled");

            rig.ViewModel.PickFolders = () => Task.FromResult<IReadOnlyList<string>>(new[] { @"C:\Program Files\Git", @"C:\Tools\Zeta", @"C:\Nothing" });
            await rig.ViewModel.FindByFolderAsync();
            CollectionAssert.AreEquivalent(new[] { "Git", "Zeta" }, rig.ViewModel.Flow.PlanRows.Select(x => x.Name).ToArray());
            StringAssert.Contains(rig.ViewModel.StatusText, string.Format(Strings.Lookup_Found, 2));
            StringAssert.Contains(rig.ViewModel.StatusText, string.Format(Strings.Lookup_NothingIn, @"C:\Nothing"));
            rig.ViewModel.Flow.Cancel();

            rig.ViewModel.PickProgramFile = () => Task.FromResult<string?>(null);
            await rig.ViewModel.FindByFileAsync();
            Assert.IsFalse(rig.ViewModel.Flow.IsOpen, "the user cancelled");

            rig.ViewModel.PickProgramFile = () => Task.FromResult<string?>(@"C:\Tools\Zeta\zeta.exe");
            await rig.ViewModel.FindByFileAsync();
            CollectionAssert.AreEqual(new[] { "Zeta" }, rig.ViewModel.Flow.PlanRows.Select(x => x.Name).ToArray());
            Assert.AreEqual(0, rig.Service.Runs.Count);
        }

        [TestMethod]
        public async Task A_lookup_that_fails_says_why()
        {
            var rig = new Rig(Plain("Git"));
            rig.ViewModel.PickFolders = () => throw new InvalidOperationException("no dialog");

            await rig.ViewModel.FindByFolderAsync();

            Assert.AreEqual(string.Format(Strings.Lookup_Failed, "no dialog"), rig.ViewModel.StatusText);
            Assert.IsFalse(rig.ViewModel.Flow.IsOpen);
        }

        [TestMethod]
        public async Task A_lookup_that_does_not_end_can_be_cancelled_and_the_commands_work_again()
        {
            var rig = new Rig(Plain("Git", @"C:\Program Files\Git"));
            // The search blocks until it is cancelled
            rig.Actions.LookupGate = new TaskCompletionSource<bool>();
            rig.Select("Git");
            Assert.IsFalse(rig.ViewModel.CancelLookupCommand.CanExecute(null));

            var lookup = rig.ViewModel.FindAndOpenAsync(new[] { @"C:\Program Files\Git\bin\git.exe" });

            Assert.IsFalse(lookup.IsCompleted);
            Assert.IsTrue(rig.ViewModel.IsLookingUp);
            Assert.AreEqual(Strings.Lookup_Searching, rig.ViewModel.StatusText);
            Assert.IsTrue(rig.ViewModel.CancelLookupCommand.CanExecute(null));
            Assert.IsFalse(rig.ViewModel.PropertiesCommand.CanExecute(null), "the commands wait for the search");
            Assert.IsFalse(rig.ViewModel.FindByFolderCommand.CanExecute(null));
            rig.Check("Git");
            Assert.IsFalse(rig.ViewModel.HelpCommand.CanExecute(null));
            Assert.IsFalse(rig.ViewModel.AboutCommand.CanExecute(null));
            Assert.IsFalse(rig.ViewModel.ReloadCommand.CanExecute(null));
            Assert.IsFalse(rig.ViewModel.UninstallCommand.CanExecute(null));
            Assert.IsFalse(rig.ViewModel.UninstallQuietlyCommand.CanExecute(null));

            rig.ViewModel.CancelLookupCommand.Execute(null);
            await lookup;

            Assert.IsFalse(rig.ViewModel.IsLookingUp);
            Assert.AreEqual(Strings.Lookup_Cancelled, rig.ViewModel.StatusText);
            Assert.IsFalse(rig.ViewModel.Flow.IsOpen, "a cancelled search opens no confirmation");
            Assert.IsTrue(rig.ViewModel.PropertiesCommand.CanExecute(null));
            Assert.IsTrue(rig.ViewModel.FindByFolderCommand.CanExecute(null));
            Assert.IsFalse(rig.ViewModel.CancelLookupCommand.CanExecute(null));
            Assert.IsTrue(rig.ViewModel.HelpCommand.CanExecute(null));
            Assert.IsTrue(rig.ViewModel.ReloadCommand.CanExecute(null));
            Assert.IsTrue(rig.ViewModel.UninstallCommand.CanExecute(null));

            // The next search works
            rig.Actions.LookupGate = null;
            await rig.ViewModel.FindAndOpenAsync(new[] { @"C:\Program Files\Git\bin\git.exe" });
            Assert.IsTrue(rig.ViewModel.Flow.IsConfirm);
        }

        [TestMethod]
        public async Task A_cancel_ends_the_wait_for_a_lookup_service_that_does_not_end_at_a_cancel()
        {
            var never = new TaskCompletionSource<LookupResult>();
            var actions = new StuckLookup(never);
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(new[] { Plain("Git") }), new FakeUninstallService(), null,
                new FakeApplicationTools(), actions, null);
            await viewModel.ReloadAsync();

            var lookup = viewModel.FindAndOpenAsync(new[] { @"C:\Program Files\Git" });
            Assert.IsTrue(viewModel.IsLookingUp);
            viewModel.CancelLookup();
            await lookup;

            Assert.IsFalse(viewModel.IsLookingUp);
            Assert.AreEqual(Strings.Lookup_Cancelled, viewModel.StatusText);

            // The result of the search that was left arrives later. It is dropped.
            never.SetResult(new LookupResult(new[] { Plain("Git") }, Array.Empty<string>()));
            await Task.Yield();
            Assert.IsFalse(viewModel.Flow.IsOpen);
            Assert.AreEqual(Strings.Lookup_Cancelled, viewModel.StatusText);
        }

        [TestMethod]
        public async Task A_lookup_that_ends_while_a_dialog_is_open_is_dropped_and_the_status_line_says_so()
        {
            var later = new TaskCompletionSource<LookupResult>();
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(new[] { Plain("Git") }), new FakeUninstallService(), null,
                new FakeApplicationTools(), new StuckLookup(later), null);
            await viewModel.ReloadAsync();

            var lookup = viewModel.FindAndOpenAsync(new[] { @"C:\Program Files\Git" });
            Assert.AreEqual(Strings.Lookup_Searching, viewModel.StatusText);
            // No command opens a dialog while the search runs. This stands for a dialog that opened in another way.
            viewModel.Dialog.OpenAbout();
            later.SetResult(new LookupResult(new[] { Plain("Git") }, Array.Empty<string>()));
            await lookup;

            Assert.IsFalse(viewModel.IsLookingUp);
            Assert.AreEqual(Strings.Lookup_Dropped, viewModel.StatusText);
            Assert.IsFalse(viewModel.Flow.IsOpen);
            Assert.IsTrue(viewModel.Dialog.IsAbout);
        }

        private sealed class StuckLookup : IApplicationActions
        {
            private readonly TaskCompletionSource<LookupResult> _result;

            public StuckLookup(TaskCompletionSource<LookupResult> result)
            {
                _result = result;
            }

            // The token is not used: this stands for a scan of the engine that reads one large directory
            public Task<LookupResult> FindApplicationsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken) => _result.Task;

            public ActionCheck CheckModify(ApplicationInfo application) => throw new NotSupportedException();
            public Task<ActionResult> ModifyAsync(ApplicationInfo application, CancellationToken cancellationToken) => throw new NotSupportedException();
            public ActionCheck CheckMsi(ApplicationInfo application, MsiMode mode) => throw new NotSupportedException();
            public Task<ActionResult> RunMsiAsync(ApplicationInfo application, MsiMode mode, CancellationToken cancellationToken) => throw new NotSupportedException();
            public Task<IReadOnlyList<PropertyRow>> GetPropertiesAsync(ApplicationInfo application, PropertyPage page, CancellationToken cancellationToken) => throw new NotSupportedException();
            public ScriptCheck CheckScript(IReadOnlyList<ApplicationInfo> applications, ScriptKind kind) => throw new NotSupportedException();
            public ExportResult ExportScript(IReadOnlyList<ApplicationInfo> applications, string file, ScriptKind kind) => throw new NotSupportedException();
            public bool CanOpenManual => false;
            public string? OpenManual() => throw new NotSupportedException();
        }

        // ---- Scripts ----

        [TestMethod]
        public async Task Scripts_take_the_checked_applications_or_the_selected_one()
        {
            var rig = new Rig(Plain("Alpha"), Plain("Beta"), Store("Calculator"));
            var files = new List<ScriptKind>();
            var counts = new List<int>();
            var statusAtPick = new List<string>();
            rig.ViewModel.PickScriptFile = (kind, count) =>
            {
                files.Add(kind);
                counts.Add(count);
                statusAtPick.Add(rig.ViewModel.StatusText);
                return Task.FromResult<string?>(kind == ScriptKind.StoreAppRemove ? @"C:\out\remove.ps1" : @"C:\out\uninstall.bat");
            };

            Assert.IsFalse(rig.ViewModel.ExportBatchScriptCommand.CanExecute(null), "nothing is checked or selected");
            rig.Select("Beta");
            Assert.IsTrue(rig.ViewModel.ExportBatchScriptCommand.CanExecute(null));
            Assert.IsFalse(rig.ViewModel.ExportStoreScriptCommand.CanExecute(null), "the selected application is no Store app");

            await rig.ViewModel.ExportScriptAsync(ScriptKind.BatchUninstall);
            CollectionAssert.AreEqual(new[] { "Beta" }, rig.Actions.Scripts.Last().Applications.Select(x => x.Name).ToArray());
            Assert.AreEqual(@"C:\out\uninstall.bat", rig.Actions.Scripts.Last().File);
            StringAssert.StartsWith(rig.ViewModel.StatusText, string.Format(Strings.Script_Done, 1, @"C:\out\uninstall.bat"));

            rig.Check("Alpha", "Calculator");
            Assert.IsTrue(rig.ViewModel.ExportStoreScriptCommand.CanExecute(null));
            await rig.ViewModel.ExportScriptAsync(ScriptKind.StoreAppRemove);
            CollectionAssert.AreEqual(new[] { "Alpha", "Calculator" }, rig.Actions.Scripts.Last().Applications.Select(x => x.Name).ToArray());
            Assert.AreEqual(ScriptKind.StoreAppRemove, rig.Actions.Scripts.Last().Kind);
            StringAssert.StartsWith(rig.ViewModel.StatusText, string.Format(Strings.Script_Done, 1, @"C:\out\remove.ps1"));
            CollectionAssert.AreEqual(new[] { ScriptKind.BatchUninstall, ScriptKind.StoreAppRemove }, files);

            // Before the save dialog the status line says what the script will have and that it is only written
            CollectionAssert.AreEqual(new[] { 1, 1 }, counts);
            CollectionAssert.AreEqual(
                new[] { string.Format(Strings.Script_AboutBatch, 1), string.Format(Strings.Script_AboutStore, 1) }, statusAtPick);
            StringAssert.Contains(Strings.Script_AboutBatch, "does not run it");
            StringAssert.Contains(Strings.Script_AboutStore, "does not run it");
        }

        [TestMethod]
        public async Task A_script_that_is_not_possible_asks_for_no_file_and_says_why()
        {
            var noCommand = TestData.App("No command") with { UninstallCommand = string.Empty };
            var rig = new Rig(noCommand, Plain("Alpha"));
            var asked = 0;
            rig.ViewModel.PickScriptFile = (_, _) =>
            {
                asked++;
                return Task.FromResult<string?>(@"C:\out\x.bat");
            };

            rig.Select("No command");
            await rig.ViewModel.ExportScriptAsync(ScriptKind.BatchUninstall);
            Assert.AreEqual(string.Format(Strings.Export_Failed, Strings.Script_NoCommands), rig.ViewModel.StatusText);

            rig.Select("Alpha");
            await rig.ViewModel.ExportScriptAsync(ScriptKind.StoreAppRemove);
            Assert.AreEqual(string.Format(Strings.Export_Failed, Strings.Script_NoStoreApps), rig.ViewModel.StatusText);

            Assert.AreEqual(0, asked, "the file dialog did not open");
            Assert.AreEqual(0, rig.Actions.Scripts.Count);
        }

        [TestMethod]
        public async Task A_script_that_is_cancelled_writes_nothing_and_one_that_fails_says_why()
        {
            var rig = new Rig(Plain("Alpha"));
            rig.Select("Alpha");

            rig.ViewModel.PickScriptFile = (_, _) => Task.FromResult<string?>(null);
            await rig.ViewModel.ExportScriptAsync(ScriptKind.BatchUninstall);
            Assert.AreEqual(0, rig.Actions.Scripts.Count);
            Assert.AreEqual(Strings.Script_Cancelled, rig.ViewModel.StatusText);

            rig.ViewModel.PickScriptFile = (_, _) => Task.FromResult<string?>(@"C:\out\uninstall.bat");
            rig.Actions.ScriptProblem = "the disk is full";
            await rig.ViewModel.ExportScriptAsync(ScriptKind.BatchUninstall);
            Assert.AreEqual(string.Format(Strings.Export_Failed, "the disk is full"), rig.ViewModel.StatusText);
        }

        // ---- Uninstall by hand ----

        [TestMethod]
        public async Task Uninstall_manually_lists_the_items_and_runs_no_uninstaller()
        {
            var rig = new Rig(Plain("Alpha"), Plain("Beta"));
            Assert.IsFalse(rig.ViewModel.ManualUninstallCommand.CanExecute(null));
            rig.Check("Alpha", "Beta");
            Assert.IsTrue(rig.ViewModel.ManualUninstallCommand.CanExecute(null));

            await rig.ViewModel.Flow.OpenManualAsync(rig.ViewModel.ActionTargets());
            var flow = rig.ViewModel.Flow;

            CollectionAssert.AreEqual(new[] { "Alpha", "Beta" }, rig.Service.ManualScans.Single().Select(x => x.Name).ToArray());
            Assert.AreEqual(0, rig.Service.Runs.Count, "no uninstaller runs");
            Assert.IsTrue(flow.IsManual);
            Assert.IsTrue(flow.IsLeftovers);
            Assert.AreEqual(Strings.Manual_Title, flow.Title);
            Assert.AreEqual(Strings.Manual_Warning, flow.Message);
            Assert.AreEqual(Strings.Manual_Intro, flow.LeftoversIntro);
            Assert.IsFalse(flow.IsLeftoverPreview);
            Assert.IsTrue(flow.LeftoverItems.Count > 0);
            Assert.AreEqual(0, rig.Service.Removals.Count, "nothing is deleted before the user confirms");

            // The applications are still installed: no item is checked at the start
            Assert.AreEqual(0, flow.SelectedLeftoverCount);
            Assert.IsTrue(flow.LeftoverItems.All(x => !x.IsChecked));
            Assert.IsFalse(flow.NeedsInstalledConfirmation);
            Assert.IsFalse(flow.CanRemoveLeftovers);

            // One checked item asks for the confirmation that names its application
            var first = flow.LeftoverItems.First(x => x.CanSelect && x.Item.Application == "Alpha" && x.Confidence == LeftoverConfidence.VeryGood);
            first.IsChecked = true;
            Assert.IsTrue(flow.NeedsInstalledConfirmation);
            Assert.AreEqual(string.Format(Strings.Manual_ConfirmInstalled, "Alpha"), flow.InstalledConfirmText);
            Assert.IsFalse(flow.CanRemoveLeftovers);
            await flow.RemoveLeftoversAsync();
            Assert.AreEqual(0, rig.Service.Removals.Count, "nothing is deleted without the confirmation");
            Assert.IsTrue(flow.IsLeftovers);

            flow.InstalledConfirmed = true;
            Assert.IsTrue(flow.CanRemoveLeftovers);

            // An item of another application changes the names, so the confirmation is asked again
            flow.SelectLeftovers(LeftoverConfidence.VeryGood);
            Assert.AreEqual(string.Format(Strings.Manual_ConfirmInstalled, "Alpha, Beta"), flow.InstalledConfirmText);
            Assert.IsFalse(flow.InstalledConfirmed);
            Assert.IsFalse(flow.CanRemoveLeftovers);

            // The removal is the one of the leftovers: the selected items, with the same guards
            flow.InstalledConfirmed = true;
            await flow.RemoveLeftoversAsync();
            Assert.AreEqual(1, rig.Service.Removals.Count);
            Assert.IsTrue(rig.Service.Removals[0].All(x => x.Confidence == LeftoverConfidence.VeryGood));
            Assert.IsTrue(flow.IsLeftoverResults);

            var scans = rig.Source.CallCount;
            flow.Close();
            Assert.IsFalse(flow.IsManual);
            Assert.AreEqual(Strings.Leftovers_Intro, flow.LeftoversIntro);
            Assert.AreEqual(scans + 1, rig.Source.CallCount, "the list is read again after a removal");
        }

        [TestMethod]
        public async Task The_confirmation_of_an_uninstall_by_hand_does_not_carry_over_to_the_next_flow()
        {
            // The second item has no application name
            var items = new[]
            {
                new LeftoverItem { Path = @"C:\Program Files\Alpha", Application = "Alpha", Kind = "Program folder", Confidence = LeftoverConfidence.VeryGood },
                new LeftoverItem { Path = @"C:\ProgramData\Shared", Application = string.Empty, Kind = "Program data", Confidence = LeftoverConfidence.VeryGood }
            };
            var rig = new Rig(Plain("Alpha"));
            rig.Service.Leftovers = new LeftoverScanResult(items);
            rig.Select("Alpha");
            var flow = rig.ViewModel.Flow;

            await flow.OpenManualAsync(rig.ViewModel.ActionTargets());
            flow.LeftoverItems.Single(x => x.Item.Application == "Alpha").IsChecked = true;
            flow.InstalledConfirmed = true;
            Assert.IsTrue(flow.CanRemoveLeftovers);

            // The flow closes with no removal. The next flow has the same item, and it is not confirmed.
            flow.Cancel();
            Assert.IsFalse(flow.IsOpen);
            Assert.IsFalse(flow.InstalledConfirmed);
            Assert.IsFalse(flow.NeedsInstalledConfirmation);

            await flow.OpenManualAsync(rig.ViewModel.ActionTargets());
            Assert.IsFalse(flow.InstalledConfirmed);
            flow.LeftoverItems.Single(x => x.Item.Application == "Alpha").IsChecked = true;
            Assert.IsTrue(flow.NeedsInstalledConfirmation);
            Assert.IsFalse(flow.InstalledConfirmed, "the confirmation of the flow before must not count");
            Assert.IsFalse(flow.CanRemoveLeftovers);
            await flow.RemoveLeftoversAsync();
            Assert.AreEqual(0, rig.Service.Removals.Count);

            // A cleared selection clears the confirmation, also when the same item is checked again
            flow.InstalledConfirmed = true;
            flow.SelectLeftovers(null);
            Assert.IsFalse(flow.InstalledConfirmed);
            flow.LeftoverItems.Single(x => x.Item.Application == "Alpha").IsChecked = true;
            Assert.IsFalse(flow.InstalledConfirmed);
            flow.SelectLeftovers(null);

            // An item with no application name needs the confirmation too, and it is named with a fixed text
            flow.LeftoverItems.Single(x => x.Item.Application.Length == 0).IsChecked = true;
            Assert.IsTrue(flow.NeedsInstalledConfirmation);
            Assert.AreEqual(string.Format(Strings.Manual_ConfirmInstalled, Strings.Manual_NoName), flow.InstalledConfirmText);
            Assert.IsFalse(flow.CanRemoveLeftovers);
            flow.InstalledConfirmed = true;

            // One more application in the selection asks again
            flow.LeftoverItems.Single(x => x.Item.Application == "Alpha").IsChecked = true;
            Assert.IsFalse(flow.InstalledConfirmed);
            Assert.AreEqual(string.Format(Strings.Manual_ConfirmInstalled, "Alpha, " + Strings.Manual_NoName), flow.InstalledConfirmText);
        }

        [TestMethod]
        public void The_command_for_an_uninstall_by_hand_takes_the_selected_application_when_none_is_checked()
        {
            var rig = new Rig(Plain("Alpha"), Plain("Beta"));
            rig.Select("Beta");

            rig.ViewModel.ManualUninstallCommand.Execute(null);

            CollectionAssert.AreEqual(new[] { "Beta" }, rig.Service.ManualScans.Single().Select(x => x.Name).ToArray());
            Assert.IsTrue(rig.ViewModel.Flow.IsOpen);
            Assert.IsTrue(rig.ViewModel.IsOverlayOpen);
        }

        [TestMethod]
        public async Task Uninstall_manually_without_the_rights_for_a_removal_is_a_preview()
        {
            var rig = new Rig(Plain("Alpha"), Msi("Protected app", isProtected: true));
            rig.ViewModel.ShowProtected = true;
            rig.Service.UnavailableReason = Strings.Uninstall_NeedsAdministrator;
            rig.Check("Alpha", "Protected app");

            await rig.ViewModel.Flow.OpenManualAsync(rig.ViewModel.ActionTargets());
            var flow = rig.ViewModel.Flow;

            Assert.IsTrue(flow.IsLeftoverPreview);
            Assert.AreEqual(Strings.Manual_PreviewTitle, flow.Title);
            Assert.AreEqual(Strings.Manual_PreviewNote, flow.Message);
            Assert.IsFalse(flow.CanSelectLeftovers);
            CollectionAssert.AreEqual(new[] { string.Format(Strings.Manual_NoteProtected, "Protected app") }, flow.LeftoverNotes.ToArray());
            Assert.IsTrue(flow.LeftoverItems.All(x => x.Item.Application == "Alpha"));

            await flow.RemoveLeftoversAsync();
            Assert.AreEqual(0, rig.Service.Removals.Count);
        }

        [TestMethod]
        public async Task A_scan_for_an_uninstall_by_hand_that_is_cancelled_or_fails_shows_the_reason_and_offers_nothing()
        {
            var rig = new Rig(Plain("Alpha"));
            rig.Select("Alpha");
            rig.Service.ScanGate = new TaskCompletionSource<bool>();
            var flow = rig.ViewModel.Flow;

            var open = flow.OpenManualAsync(rig.ViewModel.ActionTargets());
            Assert.IsTrue(flow.IsLeftoverScan);
            Assert.AreEqual(Strings.Manual_ScanTitle, flow.Title);
            Assert.AreEqual(Strings.Manual_Scanning, flow.ProgressText);
            flow.Cancel();
            await open;

            Assert.IsTrue(flow.IsLeftovers);
            Assert.AreEqual(Strings.Leftovers_ScanCancelled, flow.Message);
            Assert.IsTrue(flow.HasNoLeftovers);
            flow.Cancel();
            Assert.IsFalse(flow.IsOpen);

            var failing = new MainWindowViewModel(new FakeApplicationSource(new[] { Plain("Alpha") }), new NoManualService());
            await failing.ReloadAsync();
            await failing.Flow.OpenManualAsync(new[] { Plain("Alpha") });
            Assert.IsTrue(failing.Flow.IsLeftovers);
            Assert.IsTrue(failing.Flow.HasNoLeftovers);
            StringAssert.StartsWith(failing.Flow.Message, Strings.Leftovers_ScanFailed.Replace("{0}", string.Empty));
        }

        /// <summary>A service that does not have the scan for an uninstall by hand: the default of the interface answers.</summary>
        private sealed class NoManualService : IUninstallService
        {
            private readonly FakeUninstallService _inner = new();

            public string? GetUnavailableReason() => null;
            public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options) => _inner.CreatePlan(applications, options);
            public Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan, CancellationToken cancellationToken) => _inner.FindRunningProcessesAsync(plan, cancellationToken);
            public Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress, CancellationToken cancellationToken) => throw new NotSupportedException();
            public Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress, CancellationToken cancellationToken) => throw new NotSupportedException();
            public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken) => throw new NotSupportedException();
            public Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken) => throw new NotSupportedException();
            public Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes, CancellationToken cancellationToken) => throw new NotSupportedException();
            public bool CanRestartElevated() => false;
            public ElevationRestartResult RestartElevated() => throw new NotSupportedException();
        }

        // ---- Help and about ----

        [TestMethod]
        public void Help_lists_the_keys_and_the_commands_and_opens_the_manual()
        {
            var rig = new Rig(Plain("Alpha"));

            rig.ViewModel.HelpCommand.Execute(null);
            var dialog = rig.ViewModel.Dialog;

            Assert.IsTrue(dialog.IsHelp);
            Assert.IsTrue(dialog.CanClose);
            Assert.AreEqual(Strings.Help_Title, dialog.Title);
            CollectionAssert.AreEqual(new[] { Strings.Help_KeysTitle, Strings.Help_CommandsTitle },
                dialog.HelpItems.OfType<HelpHeader>().Select(x => x.Title).ToArray());
            CollectionAssert.IsSubsetOf(new[] { "F1", "Alt+Enter", "F6, Shift+F6", "Esc" },
                dialog.HelpItems.OfType<HelpRow>().Select(x => x.Subject).ToArray());
            Assert.IsFalse(rig.ViewModel.HelpCommand.CanExecute(null), "one dialog at a time");
            Assert.IsFalse(rig.ViewModel.AboutCommand.CanExecute(null));

            Assert.IsTrue(dialog.ShowsOpenManual);
            dialog.OpenManualCommand.Execute(null);
            Assert.AreEqual(1, rig.Actions.ManualOpened);
            Assert.AreEqual(Strings.Help_ManualOpened, dialog.Message);

            dialog.Close();
            Assert.IsFalse(dialog.IsOpen);
            Assert.AreEqual(1, rig.Source.CallCount, "help changes nothing, so the list is not read again");
        }

        [TestMethod]
        public void Help_without_the_manual_has_no_button_for_it()
        {
            var rig = new Rig(Plain("Alpha"));
            rig.Actions.HasManual = false;

            rig.ViewModel.HelpCommand.Execute(null);

            Assert.IsFalse(rig.ViewModel.Dialog.ShowsOpenManual);
            Assert.IsFalse(rig.ViewModel.Dialog.OpenManualCommand.CanExecute(null));
        }

        [TestMethod]
        public void About_shows_the_program_the_version_and_the_licence()
        {
            var rig = new Rig(Plain("Alpha"));

            rig.ViewModel.AboutCommand.Execute(null);
            var dialog = rig.ViewModel.Dialog;

            Assert.IsTrue(dialog.IsAbout);
            Assert.IsFalse(dialog.IsWide);
            Assert.IsTrue(dialog.CanClose);
            CollectionAssert.AreEqual(
                new[] { Strings.About_Program, Strings.About_Version, Strings.About_Runtime, Strings.About_Licence, Strings.About_Authors },
                dialog.AboutRows.Select(x => x.Name).ToArray());
            Assert.IsFalse(dialog.AboutRows.Any(x => string.IsNullOrWhiteSpace(x.Value)));
            Assert.IsFalse(dialog.AboutRows.Single(x => x.Name == Strings.About_Version).Value.Contains('+'), "no commit in the version");
            Assert.IsFalse(dialog.ShowsOpenManual);
        }

        [TestMethod]
        public void Help_and_about_work_in_a_window_with_no_services()
        {
            var viewModel = TestData.Loaded(Plain("Alpha"));
            viewModel.SelectedEntry = viewModel.VisibleRows[0];

            Assert.IsTrue(viewModel.HelpCommand.CanExecute(null));
            Assert.IsTrue(viewModel.AboutCommand.CanExecute(null));
            foreach (var command in new[]
                     {
                         viewModel.ModifyCommand, viewModel.PropertiesCommand, viewModel.ManualUninstallCommand, viewModel.MsiInstallCommand,
                         viewModel.MsiUninstallCommand, viewModel.MsiQuietUninstallCommand, viewModel.FindByWindowCommand,
                         viewModel.FindByFolderCommand, viewModel.FindByFileCommand, viewModel.ExportBatchScriptCommand,
                         viewModel.ExportStoreScriptCommand
                     })
                Assert.IsFalse(command.CanExecute(null));

            viewModel.HelpCommand.Execute(null);
            Assert.IsFalse(viewModel.Dialog.ShowsOpenManual);
        }

        // ---- State ----

        [TestMethod]
        public void No_command_starts_while_the_uninstall_flow_is_open_or_the_list_loads()
        {
            var rig = new Rig(Msi("Msi app"));
            rig.Select("Msi app");
            rig.Check("Msi app");
            var commands = new[]
            {
                rig.ViewModel.ModifyCommand, rig.ViewModel.PropertiesCommand, rig.ViewModel.ManualUninstallCommand,
                rig.ViewModel.MsiUninstallCommand, rig.ViewModel.FindByWindowCommand, rig.ViewModel.FindByFolderCommand,
                rig.ViewModel.ExportBatchScriptCommand, rig.ViewModel.HelpCommand, rig.ViewModel.AboutCommand
            };
            Assert.IsTrue(commands.All(x => x.CanExecute(null)));

            rig.ViewModel.UninstallCommand.Execute(null);
            Assert.IsTrue(rig.ViewModel.Flow.IsOpen);
            Assert.IsTrue(commands.All(x => !x.CanExecute(null)));

            rig.ViewModel.Flow.Cancel();
            Assert.IsTrue(commands.All(x => x.CanExecute(null)));

            rig.ViewModel.AboutCommand.Execute(null);
            Assert.IsTrue(commands.All(x => !x.CanExecute(null)));
        }

        [TestMethod]
        public void The_sample_data_gives_each_Windows_Installer_application_a_product_code_and_a_modify_command()
        {
            foreach (var data in new[] { FakeApplicationSource.CreateSampleData(), FakeApplicationSource.CreateDemoData() })
            {
                var msi = data.Where(x => x.UninstallerKind == FakeApplicationSource.MsiKind).ToList();
                Assert.IsTrue(msi.Count > 0);
                Assert.IsTrue(msi.All(x => Guid.TryParse(x.ProductCode, out _) && x.ModifyCommand == "MsiExec.exe /I" + x.ProductCode));
                Assert.IsTrue(data.Where(x => x.UninstallerKind != FakeApplicationSource.MsiKind).All(x => x.ProductCode.Length == 0));
            }
        }
    }
}
