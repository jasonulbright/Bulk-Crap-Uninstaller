using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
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
    /// <summary>
    ///     The controls of the export, the details commands, the column names, the stop of programs and the
    ///     restart, in the real XAML on the headless platform. The services are the sample services.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static Task RunWithTools(FakeUninstallService? service, FakeApplicationTools tools,
            Action<MainWindow, MainWindowViewModel> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(), service, null, tools);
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
        public Task Column_names_are_buttons_that_sort_and_say_their_state()
        {
            return RunWithTools(null, new FakeApplicationTools(), (window, viewModel) =>
            {
                var names = new[] { "NameHeader", "PublisherHeader", "CertificateHeader", "VersionHeader", "InstalledHeader", "SizeHeader" };
                for (var i = 0; i < names.Length; i++)
                {
                    var header = window.FindControl<Button>(names[i])!;
                    var column = viewModel.Columns[i];
                    Assert.IsTrue(header.IsEffectivelyVisible, names[i]);
                    Assert.AreEqual(column.AccessibleName, NameOf(header), names[i]);
                    Assert.AreEqual(column.AccessibleName, ToolTip.GetTip(header), names[i]);
                    var texts = header.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text ?? string.Empty).ToList();
                    CollectionAssert.Contains(texts, column.Label);
                    CollectionAssert.Contains(texts, column.DirectionMark);
                }

                var size = window.FindControl<Button>("SizeHeader")!;
                size.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(SortOrder.Size, viewModel.SelectedSort.Value);
                Assert.AreEqual(string.Format(Strings.Column_SortedDescending, Strings.Column_Size), NameOf(size));
                Assert.IsTrue(size.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == Strings.Column_MarkDescending));
                Assert.AreEqual(string.Format(Strings.Column_NotSorted, Strings.Column_Name),
                    NameOf(window.FindControl<Button>("NameHeader")!));

                size.Command.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.ReverseSort);
                Assert.AreEqual(string.Format(Strings.Column_SortedAscending, Strings.Column_Size), NameOf(size));
            });
        }

        [TestMethod]
        public Task The_reverse_switch_is_in_the_options_and_follows_the_view_model()
        {
            return RunWithTools(null, new FakeApplicationTools(), (window, viewModel) =>
            {
                var reverse = window.FindControl<ToggleSwitch>("ReverseSortSwitch")!;
                Assert.AreEqual(Strings.Sort_Reverse, NameOf(reverse));
                Assert.AreEqual(false, reverse.IsChecked);

                reverse.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.ReverseSort);

                viewModel.ReverseSort = false;
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(false, reverse.IsChecked);
            });
        }

        [TestMethod]
        public Task Export_button_has_a_name_and_a_tooltip_and_asks_for_a_file()
        {
            var tools = new FakeApplicationTools();
            return RunWithTools(null, tools, (window, viewModel) =>
            {
                var export = window.FindControl<Button>("ExportButton")!;
                Assert.IsTrue(export.IsEffectivelyVisible && export.IsEffectivelyEnabled);
                CollectionAssert.Contains(export.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text).ToList(), Strings.Command_Export);
                Assert.AreEqual(Strings.Command_ExportAccessibleName, NameOf(export));
                Assert.AreEqual(viewModel.ExportTooltip, ToolTip.GetTip(export));

                // The window gives the view model its file dialog. The test replaces it: no dialog opens.
                Assert.IsNotNull(viewModel.PickExportFile);
                Assert.IsNotNull(viewModel.CopyText);
                viewModel.PickExportFile = () => Task.FromResult<string?>(@"C:\out\list.csv");
                WaitFor(viewModel.ExportAsync());
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(ExportFormat.Csv, tools.Exports.Single().Format);
                var status = window.FindControl<TextBlock>("StatusLabel")!;
                Assert.AreEqual(viewModel.StatusText, status.Text);
                Assert.AreEqual(viewModel.StatusText, ToolTip.GetTip(status));
                Assert.AreEqual(Avalonia.Automation.AutomationLiveSetting.Polite, Avalonia.Automation.AutomationProperties.GetLiveSetting(status));

                viewModel.VisibleRows[0].IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(string.Format(Strings.Export_TooltipChecked, 1), ToolTip.GetTip(export));
            });
        }

        [TestMethod]
        public Task Export_button_is_disabled_and_says_why_without_tools()
        {
            return Run((window, viewModel) =>
            {
                var export = window.FindControl<Button>("ExportButton")!;
                Assert.IsFalse(export.IsEffectivelyEnabled);
                Assert.AreEqual(Strings.Command_NotAvailableTooltip, ToolTip.GetTip(export));
            });
        }

        [TestMethod]
        public Task Details_pane_has_the_registry_key_and_the_three_commands()
        {
            var tools = new FakeApplicationTools();
            return RunWithTools(null, tools, (window, viewModel) =>
            {
                var row = viewModel.VisibleRows.First(x => !string.IsNullOrEmpty(x.Info.RegistryPath) && !string.IsNullOrEmpty(x.Info.InstallLocation));
                viewModel.SelectedEntry = row;
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(row.RegistryPath, window.FindControl<TextBlock>("DetailsRegistryKey")!.Text);
                var copy = window.FindControl<Button>("CopyDetailsButton")!;
                var folder = window.FindControl<Button>("OpenFolderButton")!;
                var key = window.FindControl<Button>("OpenRegistryKeyButton")!;
                foreach (var button in new[] { copy, folder, key })
                {
                    Assert.IsTrue(button.IsEffectivelyVisible, button.Name);
                    Assert.IsTrue(button.IsEffectivelyEnabled, button.Name);
                    Assert.IsFalse(string.IsNullOrEmpty(ToolTip.GetTip(button) as string), button.Name);
                }
                Assert.AreEqual(Strings.Details_Copy, copy.Content);
                Assert.AreEqual(Strings.Details_OpenFolder, folder.Content);
                Assert.AreEqual(Strings.Details_OpenRegistryKey, key.Content);

                folder.Command!.Execute(null);
                key.Command!.Execute(null);
                Assert.AreEqual(row.Name, tools.OpenedFolders.Single().Name);
                Assert.AreEqual(row.Name, tools.OpenedRegistryKeys.Single().Name);

                string? copied = null;
                viewModel.CopyText = text =>
                {
                    copied = text;
                    return Task.CompletedTask;
                };
                copy.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(row.DetailsText(), copied);

                var bare = viewModel.VisibleRows.FirstOrDefault(x => string.IsNullOrEmpty(x.Info.RegistryPath));
                if (bare != null)
                {
                    viewModel.SelectedEntry = bare;
                    Dispatcher.UIThread.RunJobs();
                    Assert.IsFalse(key.IsEffectivelyEnabled);
                }
            });
        }

        [TestMethod]
        public Task The_list_has_a_menu_with_the_commands_of_the_selected_application()
        {
            return RunWithTools(null, new FakeApplicationTools(), (window, viewModel) =>
            {
                var list = window.FindControl<ListBox>("ProgramList")!;
                var menu = list.ContextMenu;
                Assert.IsNotNull(menu);

                // The menu gets the data of the list when it opens
                menu!.Open(list);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(menu.IsOpen);

                var items = menu!.Items.OfType<MenuItem>().ToList();
                CollectionAssert.AreEqual(
                    new object[]
                    {
                        Strings.Details_Copy, Strings.Details_OpenFolder, Strings.Details_OpenRegistryKey, Strings.Details_OpenWebsite,
                        Strings.Command_OpenSupportLink, Strings.Command_CopySupportLink, Strings.Command_OpenUpdateLink, Strings.Command_CopyUpdateLink,
                        Strings.Command_Properties,
                        Strings.Command_Modify, Strings.Command_Msi, Strings.Command_ManualUninstall,
                        Strings.Command_ExportAccessibleName, Strings.Command_ExportBatchScript, Strings.Command_ExportStoreScript,
                        Strings.Command_SelectAll, Strings.Command_SelectNone, Strings.Command_InvertSelection, Strings.Command_Reload,
                        Strings.Command_Uninstall, Strings.Command_UninstallQuietly,
                        Strings.Command_FindByWindow, Strings.Command_FindByFolder, Strings.Command_FindByFile,
                        Strings.Command_Help, Strings.Command_About
                    },
                    items.Select(x => x.Header).ToArray());
                Assert.AreSame(viewModel.CopyDetailsCommand, items[0].Command);
                Assert.AreSame(viewModel.OpenInstallFolderCommand, items[1].Command);
                Assert.AreSame(viewModel.OpenRegistryKeyCommand, items[2].Command);
                Assert.AreSame(viewModel.OpenWebsiteCommand, items[3].Command);
                Assert.AreSame(viewModel.OpenSupportLinkCommand, items[4].Command);
                Assert.AreSame(viewModel.CopySupportLinkCommand, items[5].Command);
                Assert.AreSame(viewModel.OpenUpdateLinkCommand, items[6].Command);
                Assert.AreSame(viewModel.CopyUpdateLinkCommand, items[7].Command);
                Assert.AreSame(viewModel.PropertiesCommand, items[8].Command);
                Assert.AreSame(viewModel.ModifyCommand, items[9].Command);
                Assert.AreSame(viewModel.ManualUninstallCommand, items[11].Command);
                Assert.AreSame(viewModel.ExportCommand, items[12].Command);
                Assert.AreSame(viewModel.ExportBatchScriptCommand, items[13].Command);
                Assert.AreSame(viewModel.ExportStoreScriptCommand, items[14].Command);
                Assert.IsTrue(items[12].IsEffectivelyEnabled);
                Assert.IsFalse(items[0].IsEffectivelyEnabled, "no application is selected");

                menu.Close();
                viewModel.SelectedEntry = viewModel.VisibleRows.First(x => !string.IsNullOrEmpty(x.Info.RegistryPath));
                menu.Open(list);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(items[0].IsEffectivelyEnabled);
                Assert.IsTrue(items[2].IsEffectivelyEnabled);
                menu.Close();
            });
        }

        [TestMethod]
        public Task Stop_of_programs_asks_in_the_window_before_it_stops()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(new RunningProcessInfo(4120, "git-gui", @"C:\Program Files\Git\git-gui.exe"));
            return RunWithTools(service, new FakeApplicationTools(), (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                WaitFor(viewModel.Flow.StartAsync());
                Dispatcher.UIThread.RunJobs();

                var warning = window.FindControl<Border>("RunningProcessWarning")!;
                Assert.IsTrue(warning.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Confirm_ProcessList, NameOf(warning));
                Assert.AreEqual(Strings.Confirm_ProcessHintStop, window.FindControl<TextBlock>("RunningProcessHint")!.Text);
                var offer = window.FindControl<Button>("StopProcessesButton")!;
                var yes = window.FindControl<Button>("StopConfirmButton")!;
                var no = window.FindControl<Button>("StopCancelButton")!;
                Assert.IsTrue(offer.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Stop_Offer, offer.Content);
                Assert.IsFalse(yes.IsEffectivelyVisible);

                offer.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.IsFalse(offer.IsEffectivelyVisible);
                Assert.IsTrue(yes.IsEffectivelyVisible && no.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Stop_Yes, yes.Content);
                Assert.AreEqual(Strings.Stop_No, no.Content);
                Assert.AreEqual(string.Format(Strings.Stop_Confirm, 1), window.FindControl<TextBlock>("StopQuestion")!.Text);
                Assert.IsTrue(window.FindControl<ItemsControl>("RunningProcessList")!.IsEffectivelyVisible, "the programs are listed with the question");
                Assert.AreEqual(0, service.StopRequests.Count);

                no.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(offer.IsEffectivelyVisible);
                Assert.AreEqual(0, service.StopRequests.Count);

                offer.Command.Execute(null);
                WaitFor(viewModel.Flow.StopProcessesAsync());
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(1, service.StopRequests.Count);
                Assert.IsFalse(warning.IsVisible);
                var done = window.FindControl<TextBlock>("ProcessStopText")!;
                Assert.IsTrue(done.IsEffectivelyVisible);
                Assert.AreEqual(string.Format(Strings.Stop_AllStopped, 1), done.Text);
                Assert.AreEqual(0, service.Runs.Count);
            });
        }

        [TestMethod]
        public Task A_program_that_is_never_stopped_is_listed_with_a_note_and_without_a_stop_button()
        {
            var service = new FakeUninstallService();
            service.RunningProcesses.Add(new RunningProcessInfo(900, "explorer", @"C:\Windows\explorer.exe") { IsModuleOnly = true, CanStop = false });
            return RunWithTools(service, new FakeApplicationTools(), (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                WaitFor(viewModel.Flow.StartAsync());
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(window.FindControl<Border>("RunningProcessWarning")!.IsEffectivelyVisible);
                var list = window.FindControl<ItemsControl>("RunningProcessList")!;
                var line = list.GetVisualDescendants().OfType<TextBlock>().Single();
                StringAssert.Contains(line.Inlines!.Text, Strings.Process_NoteModuleOnly);
                Assert.AreEqual(viewModel.Flow.RunningProcesses.Single().AccessibleName, NameOf(line));
                Assert.IsFalse(window.FindControl<Button>("StopProcessesButton")!.IsVisible);
                Assert.AreEqual(Strings.Confirm_ProcessHint, window.FindControl<TextBlock>("RunningProcessHint")!.Text);
                Assert.IsTrue(window.FindControl<CheckBox>("RunningProcessAcknowledge")!.IsEffectivelyVisible);
            });
        }

        [TestMethod]
        public Task Programs_in_the_leftovers_are_listed_in_the_leftover_step()
        {
            var service = new FakeUninstallService();
            return RunWithTools(service, new FakeApplicationTools(), (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                WaitFor(viewModel.Flow.StartAsync());
                WaitFor(viewModel.Flow.FindLeftoversAsync());
                Dispatcher.UIThread.RunJobs();
                var warning = window.FindControl<Border>("RunningProcessWarning")!;
                Assert.IsFalse(warning.IsVisible);

                service.LeftoverProcesses.Add(new RunningProcessInfo(31, "updater", @"C:\ProgramData\Git\updater.exe"));
                WaitFor(viewModel.Flow.RemoveLeftoversAsync());
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(FlowStep.Leftovers, viewModel.Flow.Step);
                Assert.IsTrue(warning.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Leftovers_ProcessList, NameOf(warning));
                Assert.AreEqual(string.Format(Strings.Leftovers_ProcessesFound, 1), window.FindControl<TextBlock>("RunningProcessText")!.Text);
                Assert.IsTrue(window.FindControl<Button>("StopProcessesButton")!.IsEffectivelyVisible);
                Assert.IsTrue(window.FindControl<CheckBox>("RunningProcessAcknowledge")!.IsEffectivelyVisible);
                Assert.AreEqual(0, service.Removals.Count);
            });
        }

        [TestMethod]
        public Task A_program_that_is_not_stopped_is_shown_with_its_reason()
        {
            var service = new FakeUninstallService();
            var process = new RunningProcessInfo(4120, "git-gui", @"C:\Program Files\Git\git-gui.exe");
            service.RunningProcesses.Add(process);
            service.StopOutcomes[4120] = new ProcessStopResult(process, ProcessStopOutcome.Refused, Strings.Stop_OtherProgram);
            return RunWithTools(service, new FakeApplicationTools(), (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                WaitFor(viewModel.Flow.StartAsync());
                viewModel.Flow.RequestStopProcessesCommand.Execute(null);
                WaitFor(viewModel.Flow.StopProcessesAsync());
                Dispatcher.UIThread.RunJobs();

                var notes = window.FindControl<ItemsControl>("ProcessStopNoteList")!;
                Assert.IsTrue(notes.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Stop_NotesName, NameOf(notes));
                Assert.IsTrue(notes.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == viewModel.Flow.ProcessStopNotes.Single()));
                Assert.IsTrue(window.FindControl<Border>("RunningProcessWarning")!.IsEffectivelyVisible);
            });
        }

        [TestMethod]
        public Task Restart_as_administrator_asks_first_and_closes_the_window_after_the_start()
        {
            var service = new FakeUninstallService { UnavailableReason = Strings.Uninstall_NeedsAdministrator, RestartPossible = true };
            return RunWithTools(service, new FakeApplicationTools(), (window, viewModel) =>
            {
                var closed = false;
                window.Closed += (_, _) => closed = true;
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                var group = window.FindControl<Border>("RestartGroup")!;
                var offer = window.FindControl<Button>("RestartButton")!;
                var yes = window.FindControl<Button>("RestartConfirmButton")!;
                var no = window.FindControl<Button>("RestartCancelButton")!;
                Assert.IsTrue(group.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Restart_Offer, NameOf(group));
                Assert.IsTrue(offer.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Restart_Offer, offer.Content);
                Assert.IsFalse(yes.IsEffectivelyVisible);

                offer.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(yes.IsEffectivelyVisible && no.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Restart_Question, window.FindControl<TextBlock>("RestartQuestion")!.Text);
                Assert.AreEqual(0, service.RestartRequests);

                no.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(offer.IsEffectivelyVisible);
                Assert.IsFalse(closed);

                offer.Command.Execute(null);
                yes.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(1, service.RestartRequests);
                Assert.IsTrue(closed);
            });
        }

        [TestMethod]
        public Task A_restart_that_fails_shows_the_reason_and_keeps_the_window()
        {
            var service = new FakeUninstallService
            {
                UnavailableReason = Strings.Uninstall_NeedsAdministrator, RestartPossible = true, RestartProblem = Strings.Restart_Cancelled
            };
            return RunWithTools(service, new FakeApplicationTools(), (window, viewModel) =>
            {
                var closed = false;
                window.Closed += (_, _) => closed = true;
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                viewModel.Flow.RequestRestartCommand.Execute(null);
                viewModel.Flow.ConfirmRestartCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.IsFalse(closed);
                var message = window.FindControl<TextBlock>("RestartMessage")!;
                Assert.IsTrue(message.IsEffectivelyVisible);
                Assert.AreEqual(string.Format(Strings.Restart_Failed, Strings.Restart_Cancelled), message.Text);
                Assert.IsTrue(window.FindControl<Button>("RestartButton")!.IsEffectivelyVisible);
            });
        }

        [TestMethod]
        public Task No_restart_is_offered_when_a_real_run_is_possible()
        {
            return RunWithTools(new FakeUninstallService { RestartPossible = true }, new FakeApplicationTools(), (window, viewModel) =>
            {
                viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.IsFalse(window.FindControl<Border>("RestartGroup")!.IsVisible);
                Assert.IsFalse(window.FindControl<TextBlock>("RestartMessage")!.IsVisible);
            });
        }
    }
}
