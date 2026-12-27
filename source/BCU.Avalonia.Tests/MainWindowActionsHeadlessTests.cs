using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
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
    ///     The menu of the less used commands and the dialog of a command, in the real XAML on the headless
    ///     platform. The services are the sample services: no program starts.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static Task RunWithActions(Action<MainWindow, MainWindowViewModel, FakeApplicationActions, FakeUninstallService> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var data = FakeApplicationSource.CreateSampleData();
                var actions = new FakeApplicationActions { Known = data };
                var service = new FakeUninstallService();
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(data), service, null, new FakeApplicationTools(),
                    actions, new FakeWindowPicker());
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    test(window, viewModel, actions, service);
                }
                finally
                {
                    window.Close();
                    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
                }
            }, CancellationToken.None);
        }

        private static ApplicationRowViewModel MsiRow(MainWindowViewModel viewModel)
        {
            return viewModel.VisibleRows.First(x => x.Info.ProductCode.Length > 0 && !x.Info.IsProtected);
        }

        /// <summary>The buttons of the dialog that show, in display order.</summary>
        private static List<Button> DialogButtons(MainWindow window)
        {
            return window.FindControl<Border>("ToolDialog")!.GetVisualDescendants().OfType<Button>()
                .Where(x => x.Classes.Contains("dialogAction") && x.IsEffectivelyVisible).ToList();
        }

        /// <summary>One accent button at most, first in the row, and every button has a name and the height of a control.</summary>
        private static void AssertDialogButtons(MainWindow window, string state, int accentCount)
        {
            var buttons = DialogButtons(window);
            Assert.IsTrue(buttons.Count > 0, state);
            var accents = buttons.Where(x => x.Classes.Contains("accent")).ToList();
            Assert.AreEqual(accentCount, accents.Count, state + ": accent buttons");
            if (accentCount == 1) Assert.AreSame(buttons[0], accents[0], state + ": the accent button comes first");
            foreach (var button in buttons)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(button.Content as string), state + ": " + button.Name);
                Assert.AreEqual(32d, button.Bounds.Height, 0.5, state + ": " + button.Name);
            }

            // The button that changes nothing is the last one
            StringAssert.Matches(buttons[^1].Name!, new System.Text.RegularExpressions.Regex("^Tool(Cancel|Close)Button$"), state);
        }

        [TestMethod]
        public Task The_command_bar_has_a_menu_with_the_less_used_commands()
        {
            return RunWithActions((window, viewModel, _, _) =>
            {
                var more = window.FindControl<Button>("MoreButton")!;
                Assert.IsTrue(more.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Command_More, NameOf(more));
                Assert.AreEqual(Strings.Command_More, ToolTip.GetTip(more));
                Assert.IsTrue(more.Classes.Contains("subtle") && more.Classes.Contains("icon"));
                Assert.AreEqual(32d, more.Bounds.Height, 0.5);

                var flyout = (MenuFlyout)more.Flyout!;
                var items = flyout.Items.OfType<MenuItem>().ToList();
                CollectionAssert.AreEqual(
                    new object[]
                    {
                        Strings.Command_Properties, Strings.Command_Modify, Strings.Command_Msi, Strings.Command_ManualUninstall,
                        Strings.Command_FindByWindow, Strings.Command_FindByFolder, Strings.Command_FindByFile,
                        Strings.Command_StartupManager, Strings.Command_ExportBatchScript, Strings.Command_ExportStoreScript,
                        Strings.Command_Help, Strings.Command_About
                    },
                    items.Select(x => x.Header).ToArray());
                CollectionAssert.AreEqual(
                    new object[] { Strings.Command_MsiInstall, Strings.Command_MsiUninstall, Strings.Command_MsiQuietUninstall },
                    items[2].Items.OfType<MenuItem>().Select(x => x.Header).ToArray());

                more.Focus();
                flyout.ShowAt(more);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(flyout.IsOpen);
                Assert.AreSame(viewModel.PropertiesCommand, items[0].Command);
                Assert.IsFalse(items[0].IsEffectivelyEnabled, "no application is selected");
                Assert.IsFalse(items[2].IsEffectivelyEnabled, "no application is selected");
                Assert.IsTrue(items[4].IsEffectivelyEnabled);
                // The startup manager is on only in a window that has a startup system
                Assert.IsFalse(items[7].IsEffectivelyEnabled);
                Assert.IsTrue(items[10].IsEffectivelyEnabled);
                flyout.Hide();

                viewModel.SelectedEntry = MsiRow(viewModel);
                flyout.ShowAt(more);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(items[0].IsEffectivelyEnabled);
                Assert.IsTrue(items[1].IsEffectivelyEnabled);
                Assert.IsTrue(items[2].IsEffectivelyEnabled);
                Assert.IsTrue(items[3].IsEffectivelyEnabled);
                flyout.Hide();
            });
        }

        [TestMethod]
        public Task Every_command_of_the_list_menu_is_in_the_command_bar_or_the_details_too()
        {
            return RunWithActions((window, viewModel, _, _) =>
            {
                static IEnumerable<MenuItem> Leaves(IEnumerable<MenuItem> items)
                {
                    foreach (var item in items)
                    {
                        var children = item.Items.OfType<MenuItem>().ToList();
                        if (children.Count == 0) yield return item;
                        else
                            foreach (var child in Leaves(children))
                                yield return child;
                    }
                }

                var programList = window.FindControl<ListBox>("ProgramList")!;
                var menu = programList.ContextMenu!;
                // The menu gets the data of the list when it opens
                menu.Open(programList);
                Dispatcher.UIThread.RunJobs();
                var moreButton = window.FindControl<Button>("MoreButton")!;
                var more = (MenuFlyout)moreButton.Flyout!;
                // The command bar and the details pane have these as buttons
                var elsewhere = new HashSet<object>
                {
                    viewModel.CopyDetailsCommand, viewModel.OpenInstallFolderCommand, viewModel.OpenRegistryKeyCommand, viewModel.ExportCommand,
                    viewModel.OpenWebsiteCommand, viewModel.ReloadCommand, viewModel.SelectAllCommand, viewModel.SelectNoneCommand,
                    viewModel.InvertSelectionCommand, viewModel.UninstallCommand, viewModel.UninstallQuietlyCommand
                };
                foreach (var command in elsewhere)
                {
                    Assert.IsTrue(Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(window).OfType<Button>().Any(x => ReferenceEquals(x.Command, command)),
                        "a button of the window has each of these commands");
                }
                var listCommands = Leaves(menu.Items.OfType<MenuItem>()).Select(x => (x.Header, x.Command)).ToList();
                menu.Close();

                // The menu of the command bar gets its data when it opens
                more.ShowAt(moreButton);
                Dispatcher.UIThread.RunJobs();
                foreach (var item in Leaves(more.Items.OfType<MenuItem>()))
                {
                    Assert.IsNotNull(item.Command, item.Header?.ToString());
                    elsewhere.Add(item.Command!);
                }

                more.Hide();

                // The four link commands act on a column that is hidden by default. Their place is the menu of the row (and the
                // keys of the menu), so the details pane and the command bar do not repeat them (request 323).
                foreach (var command in new object[]
                {
                    viewModel.OpenSupportLinkCommand, viewModel.CopySupportLinkCommand, viewModel.OpenUpdateLinkCommand, viewModel.CopyUpdateLinkCommand
                })
                    elsewhere.Add(command);

                foreach (var (header, command) in listCommands)
                {
                    Assert.IsNotNull(command, header?.ToString());
                    Assert.IsTrue(elsewhere.Contains(command!), header + " is only in the menu of the list");
                }
            });
        }

        [TestMethod]
        public Task The_confirmation_of_modify_has_one_accent_button_and_the_focus_on_cancel()
        {
            return RunWithActions((window, viewModel, actions, _) =>
            {
                var overlay = window.FindControl<Panel>("ToolOverlay")!;
                var dialog = window.FindControl<Border>("ToolDialog")!;
                var content = window.FindControl<Grid>("MainContent")!;
                Assert.IsFalse(overlay.IsVisible);

                var row = MsiRow(viewModel);
                viewModel.SelectedEntry = row;
                viewModel.ModifyCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(overlay.IsVisible);
                Assert.IsFalse(content.IsEnabled, "the window behind the dialog takes no input");
                Assert.AreEqual(window.FindControl<TextBlock>("ToolTitle")!.Text, NameOf(window.FindControl<DialogRegion>("ToolRegion")!));
                Assert.AreEqual(KeyboardNavigationMode.Cycle, KeyboardNavigation.GetTabNavigation(dialog));
                Assert.AreEqual(string.Format(Strings.Modify_Title, row.Name), window.FindControl<TextBlock>("ToolTitle")!.Text);
                Assert.AreEqual(row.Info.ModifyCommand, window.FindControl<TextBlock>("ActionCommandLine")!.Text);
                Assert.IsTrue(dialog.Bounds.Width <= 548.5, "a confirmation has the width of a dialog");
                Assert.AreEqual(8d, dialog.CornerRadius.TopLeft);
                AssertDialogButtons(window, "confirm", 1);
                var start = window.FindControl<Button>("ToolStartButton")!;
                var cancel = window.FindControl<Button>("ToolCancelButton")!;
                Assert.AreEqual(Strings.Modify_Start, start.Content);
                Assert.IsTrue(cancel.IsFocused, "the button that changes nothing has the focus");
                Assert.IsFalse(window.FindControl<TextBlock>("ActionProblem")!.IsVisible);

                // Escape cancels: nothing started
                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(overlay.IsVisible);
                Assert.IsTrue(content.IsEnabled);
                Assert.AreEqual(0, actions.Modified.Count);
                Assert.IsTrue(window.FindControl<ListBox>("ProgramList")!.IsKeyboardFocusWithin, "the focus returns to the list");
            });
        }

        [TestMethod]
        public Task A_started_action_shows_its_progress_then_its_result_and_no_accent_button()
        {
            return RunWithActions((window, viewModel, actions, _) =>
            {
                actions.ActionGate = new TaskCompletionSource<bool>();
                viewModel.SelectedEntry = MsiRow(viewModel);
                viewModel.MsiQuietUninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                AssertDialogButtons(window, "confirm", 1);
                Assert.AreEqual(Strings.Msi_Start, window.FindControl<Button>("ToolStartButton")!.Content);

                var run = viewModel.Dialog.StartActionAsync();
                Dispatcher.UIThread.RunJobs();

                var progress = window.FindControl<ProgressBar>("ActionProgress")!;
                Assert.IsTrue(progress.IsVisible);
                Assert.AreEqual(Strings.Action_Running, NameOf(progress));
                AssertDialogButtons(window, "running", 0);
                var cancel = window.FindControl<Button>("ToolCancelButton")!;
                Assert.AreEqual(Strings.Action_StopWaiting, cancel.Content);
                Assert.IsTrue(cancel.IsFocused);

                // Escape does not end the wait for a program that runs
                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.Dialog.IsActionRunning);

                actions.ActionGate.SetResult(true);
                WaitFor(run);
                Dispatcher.UIThread.RunJobs();

                Assert.IsFalse(progress.IsVisible);
                Assert.AreEqual(Strings.Action_SampleNote, window.FindControl<TextBlock>("ActionStatus")!.Text);
                AssertDialogButtons(window, "done", 0);
                Assert.IsTrue(window.FindControl<Button>("ToolCloseButton")!.IsFocused);
                Assert.AreEqual(MsiMode.QuietUninstall, actions.MsiRuns.Single().Mode);
            });
        }

        [TestMethod]
        public Task A_window_does_not_close_while_it_waits_for_a_program()
        {
            return RunWithActions((window, viewModel, actions, _) =>
            {
                actions.ActionGate = new TaskCompletionSource<bool>();
                viewModel.SelectedEntry = MsiRow(viewModel);
                viewModel.ModifyCommand.Execute(null);
                var run = viewModel.Dialog.StartActionAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.Dialog.IsBusy);

                window.Close();
                WaitFor(run);
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(window.IsVisible, "the first request only ends the wait");
                Assert.IsTrue(viewModel.Dialog.IsActionDone);
                Assert.AreEqual(Strings.Action_StillRuns, viewModel.Dialog.ActionStatus);
                Assert.IsTrue(run.IsCompleted);
            });
        }

        [TestMethod]
        public Task Properties_show_named_page_chips_and_rows_with_a_name()
        {
            return RunWithActions((window, viewModel, _, _) =>
            {
                var row = MsiRow(viewModel);
                viewModel.SelectedEntry = row;
                window.FindControl<ListBox>("ProgramList")!.Focus();

                // Alt+Enter is the key of the command
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.Alt);
                Dispatcher.UIThread.RunJobs();

                var dialog = window.FindControl<Border>("ToolDialog")!;
                Assert.IsTrue(viewModel.Dialog.IsProperties);
                Assert.IsTrue(dialog.Classes.Contains("wide"));
                Assert.IsTrue(dialog.Bounds.Width > 548, "a dialog with a list is wide");
                Assert.AreEqual(Strings.Properties_Pages, NameOf(window.FindControl<ItemsControl>("PropertyPageList")!));
                var chips = window.FindControl<ItemsControl>("PropertyPageList")!.GetVisualDescendants().OfType<ToggleButton>().ToList();
                Assert.AreEqual(4, chips.Count);
                Assert.IsTrue(chips.All(x => x.Classes.Contains("chip")));
                CollectionAssert.AreEqual(new bool?[] { true, false, false, false }, chips.Select(x => x.IsChecked).ToArray());
                Assert.AreEqual(string.Format(Strings.Properties_PageShown, Strings.Properties_PageOverview), NameOf(chips[0]));

                var list = window.FindControl<ListBox>("PropertyList")!;
                Assert.AreEqual(Strings.Properties_List, NameOf(list));
                var items = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();
                Assert.IsTrue(items.Count > 3);
                foreach (var item in items)
                    Assert.AreEqual(((PropertyRow)item.DataContext!).AccessibleName, NameOf(item));
                AssertDialogButtons(window, "properties", 0);
                Assert.IsTrue(window.FindControl<Button>("ToolCloseButton")!.IsFocused);
                Assert.AreEqual(Strings.Properties_CopyTooltip, ToolTip.GetTip(window.FindControl<Button>("ToolCopyButton")!));

                // A click on another chip shows its page, and one chip is on
                chips[3].Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                CollectionAssert.AreEqual(new bool?[] { false, false, false, true }, chips.Select(x => x.IsChecked).ToArray());
                Assert.AreEqual(string.Format(Strings.Properties_PageShown, Strings.Properties_PageRegistry), NameOf(chips[3]));

                // A click on the chip that is on leaves it on
                chips[3].IsChecked = false;
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(true, chips[3].IsChecked);

                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(viewModel.Dialog.IsOpen);
            });
        }

        [TestMethod]
        public Task The_list_of_windows_has_named_rows_and_one_accent_button()
        {
            return RunWithActions((window, viewModel, actions, service) =>
            {
                viewModel.FindByWindowCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                var list = window.FindControl<ListBox>("WindowList")!;
                Assert.AreEqual(Strings.Picker_List, NameOf(list));
                var items = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();
                Assert.AreEqual(viewModel.Dialog.Windows.Count, items.Count);
                foreach (var item in items)
                {
                    Assert.AreEqual(((WindowRowViewModel)item.DataContext!).AccessibleName, NameOf(item));
                    Assert.IsTrue(item.Bounds.Height >= 32, "a row has the height of a control at least");
                }

                AssertDialogButtons(window, "picker", 1);
                var find = window.FindControl<Button>("ToolPickButton")!;
                Assert.AreEqual(Strings.Picker_Find, find.Content);
                Assert.IsFalse(find.IsEffectivelyEnabled, "no window is selected");
                Assert.IsTrue(window.FindControl<Button>("ToolCancelButton")!.IsFocused);
                Assert.AreEqual(Strings.Picker_Refresh, window.FindControl<Button>("PickerRefreshButton")!.Content);

                list.SelectedIndex = 0;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(find.IsEffectivelyEnabled);
                find.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();

                // The dialog closed. The uninstall flow shows its confirmation, or the status line says that nothing was found.
                Assert.IsFalse(viewModel.Dialog.IsOpen);
                Assert.AreEqual(1, actions.Lookups.Count);
                Assert.AreEqual(0, service.Runs.Count);
            });
        }

        [TestMethod]
        public Task A_search_for_an_application_shows_a_button_that_stops_it_and_Escape_stops_it_too()
        {
            return RunWithActions((window, viewModel, actions, _) =>
            {
                var button = window.FindControl<Button>("CancelLookupButton")!;
                Assert.IsFalse(button.IsVisible);

                foreach (var useKey in new[] { false, true })
                {
                    actions.LookupGate = new TaskCompletionSource<bool>();
                    var lookup = viewModel.FindAndOpenAsync(new[] { @"C:\Program Files\Git\bin\git.exe" });
                    Dispatcher.UIThread.RunJobs();

                    Assert.IsTrue(button.IsEffectivelyVisible);
                    Assert.IsTrue(button.IsEffectivelyEnabled);
                    Assert.AreEqual(Strings.Lookup_Cancel, button.Content);
                    Assert.AreEqual(Strings.Lookup_CancelTooltip, ToolTip.GetTip(button));
                    Assert.IsTrue(button.Classes.Contains("subtle"));
                    Assert.AreEqual(Strings.Lookup_Searching, window.FindControl<TextBlock>("StatusLabel")!.Text);
                    Assert.IsTrue(window.FindControl<Grid>("MainContent")!.IsEnabled, "the window is not locked while the search runs");

                    if (useKey)
                    {
                        window.FindControl<ListBox>("ProgramList")!.Focus();
                        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                    }
                    else
                    {
                        button.Command!.Execute(null);
                    }
                    WaitFor(lookup);

                    Assert.IsFalse(button.IsVisible);
                    Assert.AreEqual(Strings.Lookup_Cancelled, window.FindControl<TextBlock>("StatusLabel")!.Text);
                    Assert.IsFalse(viewModel.Flow.IsOpen);
                }
            });
        }

        [TestMethod]
        public Task A_window_closes_at_once_while_a_search_for_an_application_runs()
        {
            return RunWithActions((window, viewModel, actions, _) =>
            {
                actions.LookupGate = new TaskCompletionSource<bool>();
                var lookup = viewModel.FindAndOpenAsync(new[] { @"C:\Program Files\Git\bin\git.exe" });
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.IsLookingUp);

                window.Close();

                Assert.IsFalse(window.IsVisible, "the window waited for the search");
                WaitFor(lookup);
                Assert.IsFalse(viewModel.IsLookingUp);
            });
        }

        [TestMethod]
        public Task Help_opens_with_F1_and_lists_its_groups_as_headers()
        {
            return RunWithActions((window, viewModel, actions, _) =>
            {
                window.FindControl<ListBox>("ProgramList")!.Focus();
                window.KeyPressQwerty(PhysicalKey.F1, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(viewModel.Dialog.IsHelp);
                var list = window.FindControl<ListBox>("HelpList")!;
                Assert.AreEqual(Strings.Help_List, NameOf(list));
                var items = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();
                // The list makes the rows that are in view. It has each item, and the user scrolls to the others.
                Assert.AreEqual(viewModel.Dialog.HelpItems.Count, list.ItemCount);
                Assert.IsTrue(items.Count > 0 && items.Count <= list.ItemCount);
                CollectionAssert.IsSubsetOf(new[] { "F1", "Alt+Enter", "F5", "Ctrl+A", "Ctrl+Shift+A", "Ctrl+I" },
                    viewModel.Dialog.HelpItems.OfType<HelpRow>().Select(x => x.Subject).ToArray(), "each key of the window is on the help page");
                foreach (var item in items)
                    Assert.AreEqual(item.DataContext is HelpHeader, item.Classes.Contains("header"));
                AssertDialogButtons(window, "help", 0);
                Assert.IsTrue(window.FindControl<Button>("ToolCloseButton")!.IsFocused);

                var manual = window.FindControl<Button>("ToolManualButton")!;
                Assert.IsTrue(manual.IsEffectivelyVisible);
                manual.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(1, actions.ManualOpened);
                Assert.AreEqual(Strings.Help_ManualOpened, window.FindControl<TextBlock>("ToolMessage")!.Text);

                // F6 does not move the focus out of the dialog
                window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(window.FindControl<Border>("ToolDialog")!.IsKeyboardFocusWithin);

                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(window.FindControl<Panel>("ToolOverlay")!.IsVisible);
            });
        }

        [TestMethod]
        public Task About_shows_enclosed_rows_with_a_name_in_a_dialog_of_normal_width()
        {
            return RunWithActions((window, viewModel, _, _) =>
            {
                viewModel.AboutCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                var dialog = window.FindControl<Border>("ToolDialog")!;
                Assert.IsFalse(dialog.Classes.Contains("wide"));
                Assert.IsTrue(dialog.Bounds.Width <= 548.5);
                var list = window.FindControl<ItemsControl>("AboutList")!;
                Assert.AreEqual(Strings.About_List, NameOf(list));
                var rows = list.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("row")).ToList();
                Assert.AreEqual(viewModel.Dialog.AboutRows.Count, rows.Count);
                foreach (var row in rows)
                {
                    Assert.IsTrue(row.Classes.Contains("static"));
                    Assert.AreEqual(4d, row.CornerRadius.TopLeft);
                    Assert.AreEqual(row.BorderThickness.Left, row.BorderThickness.Right, "a row at rest has a closed outline; only a selected row shows the indicator");
                    Assert.AreEqual(((PropertyRow)row.DataContext!).AccessibleName, NameOf(row));
                }

                AssertDialogButtons(window, "about", 0);
                Assert.IsFalse(window.FindControl<Button>("ToolManualButton")!.IsVisible);
            });
        }

        [TestMethod]
        public Task Uninstall_manually_from_the_menu_opens_the_flow_with_the_warning()
        {
            return RunWithActions((window, viewModel, _, service) =>
            {
                viewModel.SelectedEntry = MsiRow(viewModel);
                viewModel.ManualUninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(window.FindControl<Panel>("FlowOverlay")!.IsVisible);
                Assert.IsFalse(window.FindControl<Panel>("ToolOverlay")!.IsVisible);
                Assert.IsTrue(viewModel.Flow.IsManual);
                Assert.IsTrue(viewModel.Flow.IsLeftovers);
                Assert.AreEqual(Strings.Manual_Title, viewModel.Flow.Title);
                Assert.AreEqual(0, service.Runs.Count);
                Assert.AreEqual(0, service.Removals.Count);

                // No item is checked, so the line that names the application does not show and nothing can be deleted
                var confirm = window.FindControl<CheckBox>("InstalledConfirm")!;
                var delete = window.FindControl<Button>("FlowRemoveLeftoversButton")!;
                Assert.AreEqual(Strings.Manual_Intro, window.FindControl<TextBlock>("LeftoversIntro")!.Text);
                Assert.IsFalse(confirm.IsVisible);
                Assert.IsFalse(delete.IsEffectivelyEnabled);

                viewModel.Flow.LeftoverItems.First(x => x.CanSelect).IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                var expected = string.Format(Strings.Manual_ConfirmInstalled, ((ApplicationRowViewModel)viewModel.SelectedEntry!).Name);
                Assert.IsTrue(confirm.IsEffectivelyVisible);
                Assert.AreEqual(expected, confirm.Content);
                Assert.AreEqual(expected, NameOf(confirm));
                Assert.IsFalse(delete.IsEffectivelyEnabled, "the removal waits for the confirmation");

                confirm.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(delete.IsEffectivelyEnabled);
                Assert.AreEqual(0, service.Removals.Count);
                var flow = window.FindControl<Border>("FlowDialog")!;
                var accents = flow.GetVisualDescendants().OfType<Button>()
                    .Where(x => x.Classes.Contains("accent") && x.IsEffectivelyVisible).ToList();
                Assert.AreEqual(1, accents.Count);
            });
        }
    }
}
