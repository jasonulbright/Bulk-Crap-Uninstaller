using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The startup manager in the real XAML on the headless platform: the two menus that open it, the list with
    ///     the state as text, the search and the type box, the actions, the question before a delete, the cancel
    ///     path, the entries that refuse, the keyboard (F6 and Escape), the names for a screen reader and the live
    ///     region. The startup system is the fake: no registry, task, service or startup folder is touched.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static Task RunStartup(double width, double height, Action<MainWindow, MainWindowViewModel, FakeStartupSystem> test,
            Action<FakeStartupSystem>? prepare = null)
        {
            return _session!.DispatchSafe(() =>
            {
                var system = new FakeStartupSystem();
                prepare?.Invoke(system);
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(FakeApplicationSource.CreateDemoData()), new FakeUninstallService(),
                    startupSystem: system);
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel, Width = width, Height = height };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    test(window, viewModel, system);
                }
                finally
                {
                    window.Close();
                    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
                }
            }, CancellationToken.None);
        }

        /// <summary>Opens the startup manager with its command and waits for the list.</summary>
        private static StartupManagerView OpenStartup(MainWindow window, MainWindowViewModel viewModel)
        {
            Assert.IsTrue(viewModel.OpenStartupManagerCommand.CanExecute(null));
            viewModel.OpenStartupManagerCommand.Execute(null);
            var manager = (StartupManagerViewModel)viewModel.ActiveDialog!;
            WaitFor(manager.LoadTask);
            Settle(3);
            window.UpdateLayout();
            return window.GetVisualDescendants().OfType<StartupManagerView>().Single();
        }

        private static StartupManagerViewModel Manager(MainWindowViewModel viewModel) => (StartupManagerViewModel)viewModel.ActiveDialog!;

        private static Control StartupControl(StartupManagerView view, string name) => view.GetVisualDescendants().OfType<Control>().First(x => x.Name == name);

        private static Control? FocusOf(MainWindow window) => window.FocusManager?.GetFocusedElement() as Control;

        [TestMethod]
        public Task Both_menus_have_the_startup_manager_and_the_command_opens_the_dialog()
        {
            return RunStartup(1440, 900, (window, viewModel, _) =>
            {
                // A menu has its data only while it is open
                var more = window.FindControl<Button>("MoreButton")!;
                var moreFlyout = (MenuFlyout)more.Flyout!;
                moreFlyout.ShowAt(more);
                Dispatcher.UIThread.RunJobs();
                var moreItem = moreFlyout.Items.OfType<MenuItem>().Single(x => x.Name == "StartupManagerMenuItem");
                Assert.AreEqual(Strings.Command_StartupManager, moreItem.Header);
                Assert.AreSame(viewModel.OpenStartupManagerCommand, moreItem.Command);
                Assert.IsTrue(moreItem.IsEffectivelyEnabled);
                moreFlyout.Hide();

                var view = window.FindControl<Button>("ViewOptionsButton")!;
                var viewFlyout = (MenuFlyout)view.Flyout!;
                viewFlyout.ShowAt(view);
                Dispatcher.UIThread.RunJobs();
                var submenu = viewFlyout.Items.OfType<MenuItem>().Single(x => x.Name == "ViewMoreCommandsMenuItem");
                var viewItem = submenu.Items.OfType<MenuItem>().Single(x => x.Name == "ViewStartupManagerMenuItem");
                Assert.AreEqual(Strings.Command_StartupManager, viewItem.Header);
                Assert.AreSame(viewModel.OpenStartupManagerCommand, viewItem.Command);
                viewFlyout.Hide();

                // The menu command opens the dialog in the overlay and the content behind it takes no input
                viewModel.OpenStartupManagerCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsInstanceOfType(viewModel.ActiveDialog, typeof(StartupManagerViewModel));
                Assert.IsTrue(window.FindControl<Control>("DialogOverlay")!.IsEffectivelyVisible);
                Assert.IsFalse(window.FindControl<Control>("MainContent")!.IsEnabled);
                Assert.IsFalse(viewModel.OpenStartupManagerCommand.CanExecute(null), "no dialog opens over a dialog");
            });
        }

        [TestMethod]
        public Task The_command_is_off_in_a_window_without_a_startup_system()
        {
            return Run((window, viewModel) =>
            {
                Assert.IsFalse(viewModel.OpenStartupManagerCommand.CanExecute(null));
                viewModel.OpenStartupManagerCommand.Execute(null);
                Assert.IsNull(viewModel.ActiveDialog);
            });
        }

        [TestMethod]
        public Task The_list_shows_name_type_command_location_and_the_state_as_text_with_names_for_a_screen_reader()
        {
            return RunStartup(1440, 900, (window, viewModel, system) =>
            {
                var view = OpenStartup(window, viewModel);
                var manager = Manager(viewModel);
                var list = (ListBox)StartupControl(view, "StartupList");
                Assert.AreEqual(5, list.ItemCount);
                Assert.AreEqual(Strings.Startup_List, PeerName(list));

                var items = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();
                Assert.AreEqual(5, items.Count);
                foreach (var item in items)
                {
                    var row = (StartupRowViewModel)item.DataContext!;
                    // The peer of the row says the name, the type, the state and the command
                    Assert.AreEqual(row.AccessibleName, PeerName(item));
                    var texts = item.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text).ToList();
                    CollectionAssert.Contains(texts, row.Name);
                    CollectionAssert.Contains(texts, row.Command);
                    CollectionAssert.Contains(texts, row.Location);
                    CollectionAssert.Contains(texts, row.TypeText);
                    // The state is a word in a badge, not a color alone
                    var badge = item.GetVisualDescendants().OfType<Border>().Single(x => x.Classes.Contains("badge"));
                    Assert.AreEqual(row.StateText, ((TextBlock)badge.Child!).Text);
                    Assert.AreEqual(row.IsDisabled, badge.Classes.Contains("caution"));
                    Assert.AreEqual(!row.IsDisabled, badge.Classes.Contains("success"));
                }

                // The dialog is a window for UI Automation with the title as its name
                var region = view.GetVisualDescendants().OfType<DialogRegion>().Single();
                Assert.AreEqual(Strings.Startup_Title, PeerName(region));
                Assert.AreEqual(AutomationControlType.Window, ControlAutomationPeer.CreatePeerForElement(region).GetAutomationControlType());
                // Every control that takes input has a name that is not the name of a type
                AssertAccessibleNames(view, "startup manager");
                Assert.AreEqual(Strings.Startup_Search, PeerName(StartupControl(view, "StartupSearchBox")));
                Assert.AreEqual(Strings.Startup_TypeLabel, PeerName(StartupControl(view, "StartupTypeBox")));
                Assert.AreEqual(string.Format(Strings.Startup_Count, 5, 5), ((TextBlock)StartupControl(view, "StartupStatus")).Text);
                Assert.AreEqual(0, system.Changes.Count);
            });
        }

        [TestMethod]
        public Task The_status_is_a_live_region_and_the_dialog_has_one_heading()
        {
            return RunStartup(1440, 900, (window, viewModel, _) =>
            {
                var view = OpenStartup(window, viewModel);
                var status = (TextBlock)StartupControl(view, "StartupStatus");
                Assert.AreEqual(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(status));
                var title = (TextBlock)StartupControl(view, "StartupTitle");
                Assert.AreEqual(Strings.Startup_Title, title.Text);
                Assert.AreEqual("1", AutomationProperties.GetHeadingLevel(title).ToString().Replace("Level", ""));
                // The icon of the bar is decoration and has no place in the tree of a screen reader
                var bar = (Border)StartupControl(view, "StartupStatusBar");
                foreach (var icon in bar.GetVisualDescendants().OfType<TextBlock>().Where(x => x.Classes.Contains("icon")))
                    Assert.AreEqual(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(icon));
            });
        }

        [TestMethod]
        public Task The_focus_starts_on_the_button_that_changes_nothing_and_every_action_is_a_tab_stop()
        {
            return RunStartup(1440, 900, (window, viewModel, _) =>
            {
                var view = OpenStartup(window, viewModel);
                Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
                Settle(2);
                var close = StartupControl(view, "DialogCancelButton");
                Assert.AreSame(close, FocusOf(window), "the focus is on " + FocusOf(window));
                Assert.AreEqual(Strings.Flow_Close, ((Button)close).Content);
                var dialog = window.FindControl<Control>("StartupDialog") ?? view.GetVisualDescendants().OfType<Border>().First(x => x.Name == "StartupDialog");
                Assert.AreEqual(KeyboardNavigationMode.Cycle, KeyboardNavigation.GetTabNavigation(dialog));
                foreach (var name in new[] { "StartupSearchBox", "StartupTypeBox", "StartupReloadButton", "StartupToggleButton", "StartupOpenLocationButton",
                             "StartupOpenFolderButton", "StartupDeleteButton", "DialogCancelButton" })
                    Assert.IsTrue(StartupControl(view, name).Focusable, name);
            });
        }

        [TestMethod]
        public Task Search_and_type_filter_the_list_of_the_window()
        {
            return RunStartup(1440, 900, (window, viewModel, _) =>
            {
                var view = OpenStartup(window, viewModel);
                var list = (ListBox)StartupControl(view, "StartupList");

                var search = (TextBox)StartupControl(view, "StartupSearchBox");
                search.Text = "northwind";
                Settle(2);
                Assert.AreEqual(1, list.ItemCount);
                Assert.AreEqual(string.Format(Strings.Startup_Count, 1, 5), ((TextBlock)StartupControl(view, "StartupStatus")).Text);

                search.Text = "nothing like it";
                Settle(2);
                var empty = (TextBlock)StartupControl(view, "StartupEmpty");
                Assert.IsTrue(empty.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Startup_NoMatch, empty.Text);

                search.Text = string.Empty;
                var type = (ComboBox)StartupControl(view, "StartupTypeBox");
                Assert.AreEqual(5, type.ItemCount);
                type.SelectedIndex = 1;
                Settle(2);
                Assert.AreEqual(2, list.ItemCount, "the type 'startup entry'");
                Assert.IsFalse(empty.IsEffectivelyVisible);
            });
        }

        [TestMethod]
        public Task The_toggle_button_changes_its_name_with_the_entry_and_disables_it()
        {
            return RunStartup(1440, 900, (window, viewModel, system) =>
            {
                var view = OpenStartup(window, viewModel);
                var manager = Manager(viewModel);
                var toggle = (Button)StartupControl(view, "StartupToggleButton");
                Assert.IsFalse(toggle.IsEffectivelyEnabled, "no entry is selected");

                manager.SelectedRow = manager.Rows.Single(x => x.Name == "Contoso Sync");
                Settle(2);
                Assert.IsTrue(toggle.IsEffectivelyEnabled);
                Assert.AreEqual(Strings.Startup_Disable, toggle.Content);
                Assert.AreEqual(Strings.Startup_Disable, PeerName(toggle));

                toggle.Command!.Execute(null);
                WaitFor(Manager(viewModel).ActionTask);
                Settle(2);
                Assert.AreEqual(("s1", false), system.Changes.Single());
                Assert.AreEqual(Strings.Startup_Enable, toggle.Content);
                Assert.AreEqual(Strings.Startup_Enable, PeerName(toggle));
                var item = view.GetVisualDescendants().OfType<ListBoxItem>().Single(x => ((StartupRowViewModel)x.DataContext!).Name == "Contoso Sync");
                var badge = item.GetVisualDescendants().OfType<Border>().Single(x => x.Classes.Contains("badge"));
                Assert.AreEqual(Strings.Startup_StateDisabled, ((TextBlock)badge.Child!).Text);
                Assert.IsTrue(badge.Classes.Contains("caution"));
                Assert.IsTrue(PeerName(item)!.Contains(Strings.Startup_StateDisabled));
                Assert.AreEqual(string.Format(Strings.Startup_StatusDisabled, "Contoso Sync"), ((TextBlock)StartupControl(view, "StartupStatus")).Text);
            });
        }

        [TestMethod]
        public Task A_service_is_shown_and_its_actions_are_off_with_a_note()
        {
            return RunStartup(1440, 900, (window, viewModel, _) =>
            {
                var view = OpenStartup(window, viewModel);
                var manager = Manager(viewModel);
                manager.SelectedRow = manager.Rows.Single(x => x.Name == "Tailspin Agent");
                Settle(2);
                Assert.IsFalse(StartupControl(view, "StartupToggleButton").IsEffectivelyEnabled);
                Assert.IsFalse(StartupControl(view, "StartupDeleteButton").IsEffectivelyEnabled);
                Assert.IsFalse(StartupControl(view, "StartupOpenLocationButton").IsEffectivelyEnabled);
                Assert.IsTrue(StartupControl(view, "StartupOpenFolderButton").IsEffectivelyEnabled);
                var note = (TextBlock)StartupControl(view, "StartupActionNote");
                Assert.IsTrue(note.IsEffectivelyVisible);
                Assert.AreEqual(Strings.Startup_ServiceReadOnly, note.Text);
            });
        }

        [TestMethod]
        public Task Delete_asks_first_with_the_verb_and_the_focus_on_cancel_then_deletes()
        {
            return RunStartup(1440, 900, (window, viewModel, system) =>
            {
                var view = OpenStartup(window, viewModel);
                var manager = Manager(viewModel);
                manager.SelectedRow = manager.Rows.Single(x => x.Name == "Contoso Sync");
                Settle(2);

                ((Button)StartupControl(view, "StartupDeleteButton")).Command!.Execute(null);
                Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
                Settle(3);

                // The question has the place of the list. Nothing is deleted yet.
                Assert.IsTrue(StartupControl(view, "StartupConfirm").IsEffectivelyVisible);
                Assert.IsFalse(StartupControl(view, "StartupMain").IsEffectivelyVisible);
                Assert.AreEqual(0, system.Deleted.Count);
                var body = (TextBlock)StartupControl(view, "StartupConfirmText");
                StringAssert.Contains(body.Text, "Contoso Sync");
                Assert.AreEqual(Strings.Startup_ConfirmTitle, ((TextBlock)StartupControl(view, "StartupConfirmTitle")).Text);

                // The destructive button has the verb as its text and is the only accent button. The focus is on Cancel.
                var confirm = (Button)StartupControl(view, "StartupConfirmDeleteButton");
                var cancel = (Button)StartupControl(view, "StartupConfirmCancelButton");
                Assert.AreEqual(Strings.Startup_Delete, confirm.Content);
                Assert.AreEqual(Strings.Dialog_Cancel, cancel.Content);
                CollectionAssert.AreEqual(new[] { confirm }, AccentButtons(view));
                Assert.AreSame(cancel, FocusOf(window), "the focus is on " + FocusOf(window));
                AssertAccessibleNames(view, "startup question");

                confirm.Command!.Execute(null);
                WaitFor(Manager(viewModel).ActionTask);
                Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
                Settle(3);
                CollectionAssert.AreEqual(new[] { "s1" }, system.Deleted);
                Assert.IsTrue(StartupControl(view, "StartupMain").IsEffectivelyVisible);
                Assert.AreEqual(4, ((ListBox)StartupControl(view, "StartupList")).ItemCount);
                Assert.AreEqual(string.Format(Strings.Startup_StatusDeleted, "Contoso Sync"), ((TextBlock)StartupControl(view, "StartupStatus")).Text);
                // The focus is back in the list, on the next entry
                var focused = FocusOf(window);
                Assert.IsInstanceOfType(focused, typeof(ListBoxItem), "the focus is on " + focused);
                Assert.AreEqual("Fabrikam Updater", ((StartupRowViewModel)focused!.DataContext!).Name);
            });
        }

        [TestMethod]
        public Task Cancel_and_Escape_end_the_question_without_a_delete_and_the_second_Escape_closes_the_dialog()
        {
            return RunStartup(1440, 900, (window, viewModel, system) =>
            {
                var view = OpenStartup(window, viewModel);
                var manager = Manager(viewModel);
                manager.SelectedRow = manager.Rows.Single(x => x.Name == "Northwind Backup");
                var delete = (Button)StartupControl(view, "StartupDeleteButton");

                // The Cancel button
                delete.Command!.Execute(null);
                Settle(3);
                ((Button)StartupControl(view, "StartupConfirmCancelButton")).Command!.Execute(null);
                Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
                Settle(3);
                Assert.IsTrue(StartupControl(view, "StartupMain").IsEffectivelyVisible);
                Assert.AreEqual(0, system.Deleted.Count);
                Assert.AreSame(delete, FocusOf(window), "the focus returns to the delete button, it is on " + FocusOf(window));

                // The Escape key ends the question first
                delete.Command!.Execute(null);
                Settle(3);
                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Settle(3);
                Assert.IsInstanceOfType(viewModel.ActiveDialog, typeof(StartupManagerViewModel), "the first Escape does not close the dialog");
                Assert.IsFalse(manager.IsConfirmingDelete);
                Assert.AreEqual(0, system.Deleted.Count);

                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Settle(3);
                Assert.IsNull(viewModel.ActiveDialog);
                Assert.IsFalse(window.FindControl<Control>("DialogOverlay")!.IsEffectivelyVisible);
                Assert.AreEqual(0, system.Deleted.Count);
            });
        }

        [TestMethod]
        public Task An_entry_that_refuses_shows_a_problem_with_an_icon_and_text_in_the_live_region()
        {
            return RunStartup(1440, 900, (window, viewModel, system) =>
            {
                var view = OpenStartup(window, viewModel);
                var manager = Manager(viewModel);
                system.Refusals["s1"] = "access denied";
                manager.SelectedRow = manager.Rows.Single(x => x.Name == "Contoso Sync");

                ((Button)StartupControl(view, "StartupToggleButton")).Command!.Execute(null);
                WaitFor(Manager(viewModel).ActionTask);
                WaitFor(Manager(viewModel).LoadTask);
                Settle(3);
                var bar = (Border)StartupControl(view, "StartupStatusBar");
                var status = (TextBlock)StartupControl(view, "StartupStatus");
                Assert.IsTrue(bar.Classes.Contains("critical"));
                Assert.AreEqual(string.Format(Strings.Startup_ChangeFailed, "Contoso Sync", "access denied"), status.Text);
                Assert.AreEqual(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(status));
                var icons = bar.GetVisualDescendants().OfType<TextBlock>().Where(x => x.Classes.Contains("icon") && x.IsEffectivelyVisible).ToList();
                Assert.AreEqual(1, icons.Count);
                Assert.AreEqual("\uEA39", icons[0].Text);
                // The row keeps its state
                Assert.AreEqual(Strings.Startup_StateEnabled, manager.SelectedRow!.StateText);

                // A refused delete leaves the entry in the list
                system.Refusals["s1"] = "in use";
                ((Button)StartupControl(view, "StartupDeleteButton")).Command!.Execute(null);
                Settle(3);
                ((Button)StartupControl(view, "StartupConfirmDeleteButton")).Command!.Execute(null);
                WaitFor(Manager(viewModel).ActionTask);
                WaitFor(Manager(viewModel).LoadTask);
                Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
                Settle(3);
                Assert.AreEqual(5, ((ListBox)StartupControl(view, "StartupList")).ItemCount);
                Assert.AreEqual(string.Format(Strings.Startup_DeleteFailed, "Contoso Sync", "in use"), status.Text);
                Assert.IsTrue(bar.Classes.Contains("critical"));
            });
        }

        [TestMethod]
        public Task A_failed_read_shows_its_reason()
        {
            return RunStartup(1440, 900, (window, viewModel, _) =>
            {
                var view = OpenStartup(window, viewModel);
                Assert.IsTrue(((Border)StartupControl(view, "StartupStatusBar")).Classes.Contains("critical"));
                StringAssert.Contains(((TextBlock)StartupControl(view, "StartupStatus")).Text, "registry unreadable");
                Assert.AreEqual(0, ((ListBox)StartupControl(view, "StartupList")).ItemCount);
            }, system => system.LoadFailure = new InvalidOperationException("registry unreadable"));
        }

        [TestMethod]
        public Task F6_goes_through_the_regions_of_the_dialog_and_Shift_F6_goes_back()
        {
            return RunStartup(1440, 900, (window, viewModel, _) =>
            {
                var view = OpenStartup(window, viewModel);
                var manager = Manager(viewModel);
                manager.SelectedRow = manager.Rows.First();
                Settle(2);
                var regions = new[] { "StartupFilterRegion", "StartupListRegion", "StartupActionRegion" };
                var containers = regions.Select(x => StartupControl(view, x)).ToList();
                string? RegionOf(Control? focused) => focused == null ? null
                    : regions.Where((_, i) => ReferenceEquals(containers[i], focused) || containers[i].IsVisualAncestorOf(focused)).FirstOrDefault();

                StartupControl(view, "StartupSearchBox").Focus(NavigationMethod.Tab);
                Settle(2);
                Assert.AreEqual("StartupFilterRegion", RegionOf(FocusOf(window)));
                var order = new List<string?>();
                for (var i = 0; i < 4; i++)
                {
                    window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
                    Settle(2);
                    order.Add(RegionOf(FocusOf(window)));
                }

                CollectionAssert.AreEqual(new[] { "StartupListRegion", "StartupActionRegion", "StartupFilterRegion", "StartupListRegion" }, order);
                Assert.IsInstanceOfType(FocusOf(window), typeof(ListBoxItem), "F6 puts the focus on a row of the list");

                window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.Shift);
                Settle(2);
                Assert.AreEqual("StartupFilterRegion", RegionOf(FocusOf(window)));
                // F6 never takes the focus out of the dialog
                Assert.IsTrue(window.FindControl<Control>("DialogHost")!.IsVisualAncestorOf(FocusOf(window)!));
            });
        }

        [TestMethod]
        public Task The_dialog_closes_with_its_button_and_the_focus_returns_to_the_window()
        {
            return RunStartup(1440, 900, (window, viewModel, _) =>
            {
                var view = OpenStartup(window, viewModel);
                var close = (Button)StartupControl(view, "DialogCancelButton");
                close.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
                Settle(3);
                Assert.IsNull(viewModel.ActiveDialog);
                Assert.IsTrue(viewModel.OpenStartupManagerCommand.CanExecute(null));
                Assert.IsTrue(window.FindControl<Control>("MainContent")!.IsEnabled);
                Assert.IsNotNull(FocusOf(window));
            });
        }

        [TestMethod]
        [DataRow(1040, 560)]
        [DataRow(1440, 900)]
        public Task The_dialog_and_its_rows_stay_inside_the_window_at_both_sizes(int width, int height)
        {
            return RunStartup(width, height, (window, viewModel, _) =>
            {
                var view = OpenStartup(window, viewModel);
                var dialog = view.GetVisualDescendants().OfType<Border>().First(x => x.Name == "StartupDialog");
                var inside = new Rect(window.Bounds.Size);
                var rect = RectIn(window, dialog);
                Assert.IsTrue(inside.Contains(rect.TopLeft) && inside.Contains(rect.BottomRight), "the dialog " + rect + " in the window " + window.Bounds.Size);
                // The actions are visible at the least height, and the list keeps a usable height
                foreach (var name in new[] { "StartupToggleButton", "StartupDeleteButton", "DialogCancelButton", "StartupSearchBox" })
                {
                    var control = StartupControl(view, name);
                    Assert.IsTrue(control.IsEffectivelyVisible, name);
                    var box = RectIn(dialog, control);
                    Assert.IsTrue(box.Right <= dialog.Bounds.Width + 0.5 && box.Bottom <= dialog.Bounds.Height + 0.5, name + " " + box + " in the dialog " + dialog.Bounds.Size);
                }

                Assert.IsTrue(StartupControl(view, "StartupListRegion").Bounds.Height >= 72, "the list is " + StartupControl(view, "StartupListRegion").Bounds.Height + " high");
            });
        }

        [TestMethod]
        public Task In_a_right_to_left_language_the_dialog_is_mirrored_and_uses_the_language()
        {
            return InCulture("ar", () => RunStartup(1440, 900, (window, viewModel, _) =>
            {
                Assert.AreEqual(FlowDirection.RightToLeft, window.FlowDirection);
                var view = OpenStartup(window, viewModel);
                var dialog = view.GetVisualDescendants().OfType<Border>().First(x => x.Name == "StartupDialog");
                Assert.AreEqual(FlowDirection.RightToLeft, dialog.FlowDirection);
                Assert.AreEqual(Strings.Startup_Title, ((TextBlock)StartupControl(view, "StartupTitle")).Text);
                Assert.AreEqual(Strings.ResourceManager.GetString("Startup_Title", new CultureInfo("ar")), Strings.Startup_Title);
                Assert.AreNotEqual(Strings.ResourceManager.GetString("Startup_Title", CultureInfo.InvariantCulture), Strings.Startup_Title);

                // The search is the first control at the start side (the right), and the type box and the reload follow to the left
                var search = RectIn(window, StartupControl(view, "StartupSearchBox"));
                var type = RectIn(window, StartupControl(view, "StartupTypeBox"));
                var reload = RectIn(window, StartupControl(view, "StartupReloadButton"));
                Assert.IsTrue(type.Right <= search.Left + 1 && reload.Right <= type.Left + 1, "search " + search + " type " + type + " reload " + reload );
                // The state badge of a row is at the end side (the left) of its row
                var item = view.GetVisualDescendants().OfType<ListBoxItem>().First();
                var badge = RectIn(window, item.GetVisualDescendants().OfType<Border>().First(x => x.Classes.Contains("badge")));
                var row = RectIn(window, item);
                Assert.IsTrue(badge.Center.X < row.Center.X, "the badge is at " + badge + " in the row " + row);
                AssertAccessibleNames(view, "startup manager ar");
            }));
        }
    }
}
