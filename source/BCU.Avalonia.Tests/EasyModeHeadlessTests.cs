using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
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
    ///     Easy mode in the real window (upstream request 183): the same window with a second state of what shows.
    ///     The toggle is live, the selection and the search stay, the advanced parts are hidden, the flow reaches the
    ///     same engine, and each control has a name for a screen reader.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static ToggleButton EasyToggle(MainWindow window) => window.FindControl<ToggleButton>("EasyModeButton")!;

        private static bool Shows(MainWindow window, string name) => window.FindControl<Control>(name)!.IsEffectivelyVisible;

        [TestMethod]
        public Task The_toggle_of_the_command_bar_turns_Easy_mode_on_and_off_in_the_open_window()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var toggle = EasyToggle(window);
                Assert.IsTrue(toggle.IsEffectivelyVisible);
                Assert.AreEqual(false, toggle.IsChecked);
                Assert.AreEqual(Strings.Command_EasyMode, ControlAutomationPeer.CreatePeerForElement(toggle).GetName());
                foreach (var name in new[] { "FilterPane", "DetailsPane", "ChipList", "ViewBar", "MoreButton", "ExportButton", "UninstallQuietlyButton", "CertificateHeader", "VersionHeader" })
                    Assert.IsTrue(Shows(window, name), name + " shows in the full window");

                toggle.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.IsTrue(viewModel.IsEasyMode);
                foreach (var name in new[] { "FilterPane", "DetailsPane", "ChipList", "ViewBar", "MoreButton", "ExportButton", "UninstallQuietlyButton", "CertificateHeader", "VersionHeader", "SupportLinkHeader" })
                    Assert.IsFalse(Shows(window, name), name + " is hidden in Easy mode");
                foreach (var name in new[] { "SearchBox", "ProgramList", "ReloadButton", "UninstallButton", "EasyModeButton", "NameHeader", "PublisherHeader", "InstalledHeader", "SizeHeader" })
                    Assert.IsTrue(Shows(window, name), name + " shows in Easy mode");
                Assert.AreEqual(true, toggle.IsChecked);

                toggle.IsChecked = false;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.IsFalse(viewModel.IsEasyMode);
                foreach (var name in new[] { "FilterPane", "DetailsPane", "ChipList", "ViewBar", "MoreButton", "ExportButton", "UninstallQuietlyButton", "CertificateHeader" })
                    Assert.IsTrue(Shows(window, name), name + " is back");
            });
        }

        [TestMethod]
        public Task Easy_mode_keeps_the_selected_row_the_search_text_and_the_checks_when_it_is_switched()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var search = window.FindControl<TextBox>("SearchBox")!;
                search.Text = "Cedar";
                Dispatcher.UIThread.RunJobs();
                var row = viewModel.VisibleRows.First();
                row.IsChecked = true;
                viewModel.SelectedEntry = row;
                Dispatcher.UIThread.RunJobs();
                var list = window.FindControl<ListBox>("ProgramList")!;
                Assert.AreSame(row, list.SelectedItem);

                EasyToggle(window).IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual("Cedar", search.Text);
                Assert.AreSame(row, list.SelectedItem, "the same row is selected");
                Assert.IsTrue(row.IsChecked);
                Assert.AreEqual(viewModel.Entries.Count, list.ItemCount);

                EasyToggle(window).IsChecked = false;
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual("Cedar", search.Text);
                Assert.AreSame(row, list.SelectedItem);
                Assert.IsTrue(row.IsChecked);
            });
        }

        [TestMethod]
        public Task The_menu_item_of_the_view_options_and_the_command_bar_toggle_are_one_value_and_the_value_is_saved()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var button = window.FindControl<Button>("ViewOptionsButton")!;
                var flyout = (MenuFlyout)button.Flyout!;
                flyout.ShowAt(button);
                Dispatcher.UIThread.RunJobs();
                var item = flyout.Items.OfType<MenuItem>().Single(x => x.Name == "EasyModeMenuItem");
                Assert.AreEqual(Strings.Command_EasyMode, item.Header);
                Assert.AreEqual(Strings.Easy_SettingHint, AutomationProperties.GetHelpText(item));
                Assert.AreEqual(MenuItemToggleType.CheckBox, item.ToggleType);
                Assert.AreNotEqual(true, item.IsChecked);

                item.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.IsEasyMode);
                Assert.AreEqual(true, EasyToggle(window).IsChecked);
                Assert.IsTrue(viewModel.CurrentSettings().EasyMode, "the choice is kept for the next start");
                Assert.IsFalse(Shows(window, "FilterPane"), "the pane is hidden");
                flyout.Hide();
                Dispatcher.UIThread.RunJobs();

                EasyToggle(window).IsChecked = false;
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(viewModel.CurrentSettings().EasyMode);
                flyout.ShowAt(button);
                Dispatcher.UIThread.RunJobs();
                Assert.AreNotEqual(true, flyout.Items.OfType<MenuItem>().Single(x => x.Name == "EasyModeMenuItem").IsChecked, "the item follows the toggle");
                flyout.Hide();
            });
        }

        [TestMethod]
        public Task The_focus_goes_to_the_toggle_of_the_command_bar_when_the_menu_turns_Easy_mode_on_and_hides_the_button_that_opened_it()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var button = window.FindControl<Button>("ViewOptionsButton")!;
                button.Focus(NavigationMethod.Tab);
                Dispatcher.UIThread.RunJobs();
                var flyout = (MenuFlyout)button.Flyout!;
                flyout.ShowAt(button);
                Dispatcher.UIThread.RunJobs();
                flyout.Items.OfType<MenuItem>().Single(x => x.Name == "EasyModeMenuItem").IsChecked = true;
                flyout.Hide();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(button.IsEffectivelyVisible, "the view bar is hidden");
                Assert.AreSame(EasyToggle(window), window.FocusManager!.GetFocusedElement(), "the focus is not lost with the bar");

                // A focus that is on a control that still shows stays where it is
                EasyToggle(window).IsChecked = false;
                Dispatcher.UIThread.RunJobs();
                var reload = window.FindControl<Button>("ReloadButton")!;
                reload.Focus(NavigationMethod.Tab);
                Dispatcher.UIThread.RunJobs();
                viewModel.IsEasyMode = true;
                Dispatcher.UIThread.RunJobs();
                Assert.AreSame(reload, window.FocusManager!.GetFocusedElement());
            });
        }

        [TestMethod]
        public Task The_keys_of_the_hidden_commands_do_nothing_in_Easy_mode_and_work_again_in_the_full_window()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                void Press(PhysicalKey key, RawInputModifiers modifiers)
                {
                    window.KeyPressQwerty(key, modifiers);
                    Dispatcher.UIThread.RunJobs();
                }

                var count = viewModel.VisibleRows.Count;
                ContainerOf(window, viewModel.VisibleRows[0]).Focus();
                Dispatcher.UIThread.RunJobs();
                Press(PhysicalKey.A, RawInputModifiers.Control);
                Assert.AreEqual(count, viewModel.CheckedCount, "Ctrl+A marks all in the full window");
                Press(PhysicalKey.A, RawInputModifiers.Control | RawInputModifiers.Shift);
                Assert.AreEqual(0, viewModel.CheckedCount);

                viewModel.IsEasyMode = true;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var easyCount = viewModel.VisibleRows.Count;
                Assert.IsTrue(easyCount > 0);
                ContainerOf(window, viewModel.VisibleRows[0]).Focus();
                Dispatcher.UIThread.RunJobs();

                Press(PhysicalKey.A, RawInputModifiers.Control);
                Assert.AreEqual(0, viewModel.CheckedCount, "Ctrl+A marks nothing in Easy mode");
                viewModel.VisibleRows[0].IsChecked = true;
                Press(PhysicalKey.A, RawInputModifiers.Control | RawInputModifiers.Shift);
                Assert.AreEqual(1, viewModel.CheckedCount, "Ctrl+Shift+A clears nothing in Easy mode");
                Press(PhysicalKey.I, RawInputModifiers.Control);
                Assert.AreEqual(1, viewModel.CheckedCount, "Ctrl+I inverts nothing in Easy mode");
                Assert.IsTrue(viewModel.VisibleRows[0].IsChecked);

                Press(PhysicalKey.F1, RawInputModifiers.None);
                Assert.IsFalse(viewModel.Dialog.IsOpen, "F1 opens no help in Easy mode");
                Press(PhysicalKey.Enter, RawInputModifiers.Alt);
                Assert.IsFalse(viewModel.Dialog.IsOpen, "Alt+Enter opens no properties in Easy mode");

                viewModel.IsEasyMode = false;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                ContainerOf(window, viewModel.VisibleRows[0]).Focus();
                Dispatcher.UIThread.RunJobs();
                Press(PhysicalKey.A, RawInputModifiers.Control);
                Assert.AreEqual(viewModel.VisibleRows.Count, viewModel.CheckedCount, "the key works again in the full window");
            });
        }

        [TestMethod]
        public Task Alt_Enter_and_F1_open_their_dialogs_in_the_full_window_and_not_in_Easy_mode()
        {
            // The window has the real actions here, so the keys have a command that can run in the full window
            return RunWithActions((window, viewModel, _, _) =>
            {
                void Press(PhysicalKey key, RawInputModifiers modifiers)
                {
                    window.KeyPressQwerty(key, modifiers);
                    Dispatcher.UIThread.RunJobs();
                }

                viewModel.SelectedEntry = viewModel.VisibleRows.First(x => !x.Info.IsSystemComponent && !x.Info.IsProtected && !x.Info.IsTweak);
                window.FindControl<ListBox>("ProgramList")!.Focus();
                Press(PhysicalKey.Enter, RawInputModifiers.Alt);
                Assert.IsTrue(viewModel.Dialog.IsProperties, "Alt+Enter opens the properties in the full window");
                viewModel.Dialog.CloseCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Press(PhysicalKey.F1, RawInputModifiers.None);
                Assert.IsTrue(viewModel.Dialog.IsHelp, "F1 opens the help in the full window");
                viewModel.Dialog.CloseCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(viewModel.Dialog.IsOpen);

                viewModel.IsEasyMode = true;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                viewModel.SelectedEntry = viewModel.VisibleRows.First();
                ContainerOf(window, viewModel.VisibleRows.First()).Focus();
                Dispatcher.UIThread.RunJobs();
                Press(PhysicalKey.Enter, RawInputModifiers.Alt);
                Assert.IsTrue(viewModel.IsEasyMode, "the key does not turn the mode off");
                Assert.IsFalse(viewModel.Dialog.IsOpen, "Alt+Enter does nothing in Easy mode");
                Press(PhysicalKey.F1, RawInputModifiers.None);
                Assert.IsFalse(viewModel.Dialog.IsOpen, "F1 does nothing in Easy mode");
            });
        }

        [TestMethod]
        public Task The_toggle_is_reached_with_the_arrow_keys_of_the_command_bar_and_the_enter_key_turns_it()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                var toggle = EasyToggle(window);
                var buttons = window.CommandBarButtons();
                Assert.IsTrue(buttons.Contains(toggle), "the toggle is one of the stops of the bar");

                var reload = window.FindControl<Button>("ReloadButton")!;
                reload.Focus(NavigationMethod.Tab);
                Dispatcher.UIThread.RunJobs();
                window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.AreSame(toggle, window.FocusManager!.GetFocusedElement(), "Right goes from Reload to the toggle");

                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(toggle.IsFocused, "focus " + window.FocusManager!.GetFocusedElement());
                Assert.AreEqual(true, toggle.IsChecked, "toggle; vm " + viewModel.IsEasyMode);
                Assert.IsTrue(viewModel.IsEasyMode, "Enter turned Easy mode on");
                var peer = ControlAutomationPeer.CreatePeerForElement(toggle);
                Assert.AreEqual(Avalonia.Automation.Provider.ToggleState.On, ((IToggleProvider)peer).ToggleState);

                // In Easy mode the bar has the stops Reload, the toggle and Uninstall (Uninstall is off until a program is checked)
                var names = window.CommandBarButtons().Select(x => ControlAutomationPeer.CreatePeerForElement(x).GetName()).ToList();
                CollectionAssert.AreEqual(new[] { Strings.Command_Reload, Strings.Command_EasyMode }, names);
            });
        }

        [TestMethod]
        public Task The_menu_of_a_row_with_the_commands_of_the_full_window_does_not_open_in_Easy_mode()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                viewModel.IsEasyMode = true;
                Dispatcher.UIThread.RunJobs();
                var list = window.FindControl<ListBox>("ProgramList")!;
                var menu = list.ContextMenu!;
                RightClickFirstRow(window, list);
                Assert.IsFalse(menu.IsOpen, "the menu of the full window does not open in Easy mode");

                viewModel.IsEasyMode = false;
                Dispatcher.UIThread.RunJobs();
                RightClickFirstRow(window, list);
                Assert.IsTrue(menu.IsOpen, "the menu opens in the full window");
                menu.Close();
            });
        }

        private static void RightClickFirstRow(MainWindow window, ListBox list)
        {
            window.UpdateLayout();
            var item = list.GetVisualDescendants().OfType<ListBoxItem>().First(x => x.IsEffectivelyVisible && x.Focusable);
            var point = item.TranslatePoint(new Point(item.Bounds.Width / 2, item.Bounds.Height / 2), window)!.Value;
            window.MouseDown(point, MouseButton.Right);
            window.MouseUp(point, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
        }

        [TestMethod]
        public Task The_offer_of_Easy_mode_shows_on_the_first_run_and_its_buttons_answer_it()
        {
            return _session!.DispatchSafe(() =>
            {
                var store = new InMemorySettingsStore { IsFirstRun = true };
                var viewModel = new MainViewModelForOffer(store).ViewModel;
                var window = new MainWindow { DataContext = viewModel, Width = 1440, Height = 900 };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    var bar = window.FindControl<Control>("EasyModeSuggestion")!;
                    Assert.IsTrue(bar.IsEffectivelyVisible);
                    Assert.AreEqual(Strings.Easy_SuggestionName, ControlAutomationPeer.CreatePeerForElement(bar).GetName());
                    var accept = window.FindControl<Button>("AcceptEasyModeButton")!;
                    var decline = window.FindControl<Button>("DeclineEasyModeButton")!;
                    Assert.AreEqual(Strings.Easy_SuggestionAccept, ControlAutomationPeer.CreatePeerForElement(accept).GetName());
                    Assert.AreEqual(Strings.Easy_SuggestionDecline, ControlAutomationPeer.CreatePeerForElement(decline).GetName());
                    Assert.IsFalse(viewModel.IsEasyMode, "the window is the full window until the user answers");

                    viewModel.AcceptEasyModeSuggestionCommand.Execute(null);
                    Dispatcher.UIThread.RunJobs();
                    Assert.IsFalse(bar.IsEffectivelyVisible);
                    Assert.IsTrue(viewModel.IsEasyMode);
                    Assert.IsFalse(Shows(window, "FilterPane"));
                }
                finally
                {
                    window.Close();
                }
            }, System.Threading.CancellationToken.None);
        }

        private sealed class MainViewModelForOffer
        {
            public MainViewModelForOffer(ISettingsStore store)
            {
                ViewModel = new MainWindowViewModel(new FakeApplicationSource(FakeApplicationSource.CreateDemoData()), new FakeUninstallService(), store);
                ViewModel.ReloadAsync().GetAwaiter().GetResult();
            }

            public MainWindowViewModel ViewModel { get; }
        }

        [TestMethod]
        public Task The_confirmation_of_Easy_mode_hides_the_choices_of_the_engine_and_offers_the_leftover_files_as_one_box()
        {
            return RunDemo(1440, 900, (window, viewModel, service) =>
            {
                viewModel.IsEasyMode = true;
                viewModel.VisibleRows.First(x => x.Name == "Cedar Code Editor").IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                window.FindControl<Button>("UninstallButton")!.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.IsTrue(Shows(window, "FlowDialog"));
                Assert.IsTrue(Shows(window, "CleanUpCheck"));
                Assert.AreEqual(Strings.Easy_CleanUp, ControlAutomationPeer.CreatePeerForElement(window.FindControl<CheckBox>("CleanUpCheck")!).GetName());
                Assert.IsTrue(Shows(window, "EasyConfirmIntro"));
                foreach (var name in new[] { "QuietSwitch", "SimulateSwitch", "OptionsExpander" })
                    Assert.IsFalse(Shows(window, name), name + " is not offered in Easy mode");
                // The start button names the action, and Cancel is the last button, as in the other mode
                Assert.IsTrue(Shows(window, "FlowStartButton"));
                Assert.IsTrue(Shows(window, "FlowCancelButton"));
                var titles = window.GetVisualDescendants().OfType<TextBlock>().Where(x => x.IsEffectivelyVisible).Select(x => x.Text).ToList();
                Assert.IsTrue(titles.Contains(Strings.Easy_ConfirmTitle), "the title of the confirmation is the plain question");
                var badges = window.FindControl<ItemsControl>("PlanList")!.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("badge") && x.IsEffectivelyVisible).ToList();
                Assert.AreEqual(1, badges.Count, "one badge per row: the state; the method is not shown");

                viewModel.Flow.Cancel();
                Dispatcher.UIThread.RunJobs();
                viewModel.IsEasyMode = false;
                viewModel.VisibleRows.First(x => x.Name == "Cedar Code Editor").IsChecked = true;
                viewModel.UninstallCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                foreach (var name in new[] { "QuietSwitch", "SimulateSwitch", "OptionsExpander" })
                    Assert.IsTrue(Shows(window, name), name + " is offered in the full window");
                Assert.IsFalse(Shows(window, "CleanUpCheck"));
            });
        }

        [TestMethod]
        public Task The_uninstall_button_of_Easy_mode_opens_the_flow_for_the_checked_programs_and_the_leftover_step_has_no_choice_of_the_level()
        {
            return RunDemo(1440, 900, (window, viewModel, service) =>
            {
                viewModel.IsEasyMode = true;
                var row = viewModel.VisibleRows.First(x => x.Name == "Cedar Code Editor");
                row.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                var uninstall = window.FindControl<Button>("UninstallButton")!;
                Assert.IsTrue(uninstall.IsEffectivelyEnabled);
                uninstall.Command!.Execute(null);
                Assert.AreEqual(1, viewModel.Flow.PlanRows.Count);
                Assert.AreEqual("Cedar Code Editor", viewModel.Flow.PlanRows[0].Name);

                WaitFor(viewModel.Flow.StartAsync());
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.AreEqual(FlowStep.Leftovers, viewModel.Flow.Step);
                Assert.IsTrue(Shows(window, "LeftoverList"));
                Assert.IsTrue(Shows(window, "LeftoversIntro"));
                Assert.AreEqual(Strings.Easy_LeftoversIntro, window.FindControl<TextBlock>("LeftoversIntro")!.Text);
                Assert.IsTrue(Shows(window, "EasyRunSummary"), "the leftover step has one line about the uninstall before it");
                Assert.AreEqual(string.Format(Strings.Easy_RunSummary, 1, 0), window.FindControl<TextBlock>("EasyRunSummary")!.Text);
                var buttons = window.FindControl<Control>("LeftoverSelectionBar")!.GetVisualDescendants().OfType<Button>().Where(x => x.IsEffectivelyVisible).ToList();
                Assert.AreEqual(0, buttons.Count, "the buttons that choose a level are not shown");
                Assert.AreEqual(1, service.Runs.Count);
                Assert.AreEqual(0, service.Removals.Count);
            });
        }

        [TestMethod]
        public Task Each_control_of_the_window_in_Easy_mode_has_a_name_for_a_screen_reader()
        {
            return RunDemo(1440, 900, (window, viewModel, service) =>
            {
                var typeName = new System.Text.RegularExpressions.Regex(@"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_`]*)+$");
                var problems = new List<string>();
                var seen = 0;

                void Check(string step)
                {
                    Dispatcher.UIThread.RunJobs();
                    var controls = window.GetVisualDescendants().OfType<Control>()
                        .Where(x => x is Button or ToggleSwitch or CheckBox or RadioButton or ComboBox or TextBox or Expander || x is ListBoxItem { Focusable: true })
                        .Where(x => x.IsEffectivelyVisible && (x.TemplatedParent == null || x is ListBoxItem))
                        .ToList();
                    foreach (var control in controls)
                    {
                        var name = ControlAutomationPeer.CreatePeerForElement(control).GetName();
                        var what = step + ": " + control.GetType().Name + " " + control.Name;
                        if (string.IsNullOrWhiteSpace(name)) problems.Add(what + " has no accessible name");
                        else if (typeName.IsMatch(name) || name.StartsWith("Avalonia", StringComparison.Ordinal)) problems.Add(what + " has the name " + name);
                        seen++;
                    }
                }

                viewModel.IsEasyMode = true;
                viewModel.VisibleRows.First(x => x.Name == "Cedar Code Editor").IsChecked = true;
                Check("easy window");
                viewModel.UninstallCommand.Execute(null);
                Check("easy confirmation");
                WaitFor(viewModel.Flow.StartAsync());
                Check("easy leftovers");
                Assert.AreEqual(0, problems.Count, string.Join("\n", problems.Distinct()));
                Assert.IsTrue(seen > 20, "only " + seen + " controls were checked");
            });
        }

        [TestMethod]
        public Task A_long_name_ends_with_an_ellipsis_before_the_publisher_when_the_list_is_wide()
        {
            // Easy mode has no panes, so the list card is wide and the name column reaches its largest width
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                viewModel.IsEasyMode = true;
                SelectLongRow(viewModel);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                var item = window.FindControl<ListBox>("ProgramList")!.GetVisualDescendants().OfType<ListBoxItem>()
                    .First(x => x.DataContext is ApplicationRowViewModel row && row.Name.StartsWith("Flint", StringComparison.Ordinal));
                var row = (ApplicationRowViewModel)item.DataContext!;
                var texts = item.GetVisualDescendants().OfType<TextBlock>().ToList();
                var name = texts.First(x => x.Text == row.Name);
                var publisher = texts.First(x => x.Text == row.Publisher);
                var nameRight = name.TranslatePoint(new Point(name.Bounds.Width, 0), window)!.Value.X;
                var publisherLeft = publisher.TranslatePoint(new Point(0, 0), window)!.Value.X;
                Assert.IsTrue(nameRight <= publisherLeft + 0.5, "the name ends at " + nameRight + " and the publisher starts at " + publisherLeft);
            });
        }

        [TestMethod]
        public Task Easy_mode_keeps_the_names_of_the_regions_for_the_F6_key()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                viewModel.IsEasyMode = true;
                Dispatcher.UIThread.RunJobs();
                window.FindControl<TextBox>("SearchBox")!.Focus(NavigationMethod.Tab);
                var seen = new List<string>();
                for (var i = 0; i < 4; i++)
                {
                    window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    var focused = window.FocusManager!.GetFocusedElement() as Control;
                    Assert.IsNotNull(focused);
                    Assert.IsTrue(focused!.IsEffectivelyVisible, "F6 does not go to a hidden pane: " + focused.Name);
                    seen.Add(focused.Name ?? focused.GetType().Name);
                }
                Assert.IsFalse(seen.Any(x => x is "CopyDetailsButton"), string.Join(",", seen));
            });
        }
    }
}
