using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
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
using UninstallTools;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The view bar, the two dialogs of the list, the columns of the user, the list without check boxes, the
    ///     double click and the regions that can be hidden, in the real XAML on the headless platform with the demo
    ///     data. The services are the sample services: nothing is uninstalled and no program starts.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private sealed class ListRig
        {
            public FakeUninstallService Uninstall { get; } = new();
            public InMemorySettingsStore Settings { get; } = new();
            public FakeApplicationTools Tools { get; } = new();
            public FakeFilePicker Picker { get; } = new();
            public FakeApplicationSource Source { get; } = new(FakeApplicationSource.CreateDemoData());
        }

        private static Task RunList(double width, double height, Action<MainWindow, MainWindowViewModel, ListRig> test,
            AppSettings? settings = null)
        {
            return _session!.DispatchSafe(() =>
            {
                var rig = new ListRig();
                if (settings != null) rig.Settings.Save(settings);
                var viewModel = new MainWindowViewModel(rig.Source, rig.Uninstall,
                    rig.Settings, rig.Tools, new FakeApplicationActions { Known = FakeApplicationSource.CreateDemoData() }, new FakeWindowPicker(),
                    new UninstallListFilterService(), rig.Picker);
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel, Width = width, Height = height };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    test(window, viewModel, rig);
                }
                finally
                {
                    window.Close();
                    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
                }
            }, CancellationToken.None);
        }

        private static int IndexOfEntry(MainWindowViewModel viewModel, ListEntryViewModel entry)
        {
            for (var i = 0; i < viewModel.Entries.Count; i++)
            {
                if (ReferenceEquals(viewModel.Entries[i], entry)) return i;
            }
            return -1;
        }

        private static Control? FocusedIn(MainWindow window) => window.FocusManager?.GetFocusedElement() as Control;

        private static string? PeerName(Control control) =>
            Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(control).GetName();

        private static List<Button> AccentButtons(Control root) => root.GetVisualDescendants().OfType<Button>()
            .Where(x => x.Classes.Contains("accent") && x.IsEffectivelyVisible).ToList();

        /// <summary>Each control of the root that takes input has a name for a screen reader that is not the name of a type.</summary>
        private static int AssertAccessibleNames(Control root, string step)
        {
            var controls = root.GetVisualDescendants().OfType<Control>()
                .Where(x => x is Button or ToggleSwitch or CheckBox or RadioButton or ComboBox or TextBox)
                .Where(x => x.IsEffectivelyVisible && x.TemplatedParent == null)
                .ToList();
            var problems = new List<string>();
            foreach (var control in controls)
            {
                var name = PeerName(control);
                var what = step + ": " + control.GetType().Name + " " + control.Name;
                if (string.IsNullOrWhiteSpace(name)) problems.Add(what + " has no accessible name");
                else if (name.StartsWith("Avalonia", StringComparison.Ordinal) || name.StartsWith("BCU.", StringComparison.Ordinal))
                    problems.Add(what + " has the name " + name);
            }
            Assert.AreEqual(0, problems.Count, string.Join("\n", problems.Distinct()));
            return controls.Count;
        }

        private static void AssertInside(Control outer, Control inner, string what)
        {
            var topLeft = inner.TranslatePoint(new Point(0, 0), outer);
            Assert.IsNotNull(topLeft, what);
            Assert.IsTrue(topLeft.Value.X >= -0.5 && topLeft.Value.Y >= -0.5, what + " starts at " + topLeft.Value);
            Assert.IsTrue(topLeft.Value.X + inner.Bounds.Width <= outer.Bounds.Width + 0.5,
                what + " ends at " + (topLeft.Value.X + inner.Bounds.Width) + " of " + outer.Bounds.Width);
            Assert.IsTrue(topLeft.Value.Y + inner.Bounds.Height <= outer.Bounds.Height + 0.5,
                what + " ends at " + (topLeft.Value.Y + inner.Bounds.Height) + " of " + outer.Bounds.Height);
        }

        // ---- View bar ----

        [DataTestMethod]
        [DataRow(1440d, 900d)]
        [DataRow(1040d, 560d)]
        public Task View_bar_is_in_the_list_card_with_a_labeled_view_box_and_two_named_buttons(double width, double height)
        {
            return RunList(width, height, (window, viewModel, _) =>
            {
                var card = window.FindControl<Border>("ListCard")!;
                var bar = window.FindControl<Grid>("ViewBar")!;
                var box = window.FindControl<ComboBox>("QuickFilterBox")!;
                var filter = window.FindControl<Button>("AdvancedFilterButton")!;
                var options = window.FindControl<Button>("ViewOptionsButton")!;

                Assert.IsTrue(bar.IsEffectivelyVisible);
                AssertInside(card, bar, "view bar");
                foreach (var control in new Control[] { box, filter, options })
                {
                    AssertInside(bar, control, control.Name!);
                    Assert.IsTrue(control.Bounds.Width >= 24 && control.Bounds.Height >= 24, control.Name);
                }
                Assert.IsTrue(box.Bounds.Width >= 120 && box.Bounds.Width <= 240.5, "the view box has a width of " + box.Bounds.Width);
                // The box is next to its label, not in the middle of the bar
                var label = window.FindControl<TextBlock>("QuickFilterLabel")!;
                var gap = box.TranslatePoint(new Point(0, 0), bar)!.Value.X - (label.TranslatePoint(new Point(0, 0), bar)!.Value.X + label.Bounds.Width);
                Assert.IsTrue(gap >= 4 && gap <= 16, "the view box is " + gap + " from its label");

                Assert.AreEqual(Strings.View_Label, window.FindControl<TextBlock>("QuickFilterLabel")!.Text);
                Assert.AreEqual(Strings.View_Label, PeerName(box));
                Assert.AreEqual(Strings.View_AdvancedFilter, PeerName(filter));
                Assert.AreEqual(Strings.View_Options, PeerName(options));
                Assert.IsTrue(filter.Classes.Contains("subtle") && options.Classes.Contains("subtle"), "the buttons of the bar have no outline");
                Assert.AreEqual(0, AccentButtons(bar).Count);

                Assert.AreEqual(8, box.ItemCount);
                Assert.AreSame(viewModel.SelectedQuickFilter, box.SelectedItem);
                Assert.IsFalse(window.FindControl<Border>("AdvancedFilterBar")!.IsVisible);
            });
        }

        [TestMethod]
        public Task View_box_changes_the_list_and_follows_the_switches()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                var box = window.FindControl<ComboBox>("QuickFilterBox")!;
                var list = window.FindControl<ListBox>("ProgramList")!;

                box.SelectedItem = viewModel.QuickFilterOptions.Single(x => x.Value == QuickFilter.WebBrowsers);
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(viewModel.VisibleRows.Count >= 2);
                Assert.IsTrue(viewModel.VisibleRows.All(x => x.Info.IsWebBrowser));
                Assert.AreEqual(viewModel.Entries.Count, list.ItemCount);

                box.SelectedItem = viewModel.QuickFilterOptions.Single(x => x.Value == QuickFilter.Invalid);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.VisibleRows.Count > 0 && viewModel.VisibleRows.All(x => !x.Info.HasValidUninstaller));

                box.SelectedItem = viewModel.QuickFilterOptions.Single(x => x.Value == QuickFilter.Default);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(76, viewModel.VisibleRows.Count);

                // A switch of the settings pane gives the view "Custom", which the box shows
                window.FindControl<ToggleSwitch>("HideMicrosoftSwitch")!.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(Strings.View_Custom, ((QuickFilterOption)box.SelectedItem!).Label);
            });
        }

        [TestMethod]
        public Task View_options_menu_has_the_commands_the_four_switches_of_the_window_and_the_setting_of_Easy_mode()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                var button = window.FindControl<Button>("ViewOptionsButton")!;
                var flyout = (MenuFlyout)button.Flyout!;
                flyout.ShowAt(button);
                Dispatcher.UIThread.RunJobs();
                try
                {
                    var items = flyout.Items.OfType<MenuItem>().ToList();
                    CollectionAssert.AreEqual(
                        new object[]
                        {
                            Strings.View_OptionsColumns, Strings.View_OptionsAdvancedFilter, Strings.View_OptionsOpenList,
                            Strings.View_OptionsCheckBoxes, Strings.View_OptionsToolbar, Strings.View_OptionsSettingsPane, Strings.View_OptionsStatusBar,
                            Strings.Command_EasyMode, Strings.Command_More
                        },
                        items.Select(x => x.Header).ToArray());
                    Assert.AreSame(viewModel.OpenColumnsCommand, items[0].Command);
                    Assert.AreSame(viewModel.OpenAdvancedFilterCommand, items[1].Command);
                    Assert.AreSame(viewModel.OpenUninstallListCommand, items[2].Command);
                    foreach (var toggle in items.Skip(3).Take(4))
                    {
                        Assert.AreEqual(MenuItemToggleType.CheckBox, toggle.ToggleType, (string)toggle.Header!);
                        Assert.IsTrue(toggle.IsChecked, (string)toggle.Header!);
                    }

                    items[4].IsChecked = false;
                    Dispatcher.UIThread.RunJobs();
                    Assert.IsFalse(viewModel.ShowToolbar, "the switch of the menu did not reach the window");
                    viewModel.ShowStatusBar = false;
                    Dispatcher.UIThread.RunJobs();
                    Assert.IsFalse(items[6].IsChecked);
                }
                finally
                {
                    flyout.Hide();
                }
            });
        }

        // ---- Regions ----

        [TestMethod]
        public Task Hidden_regions_do_not_show_and_F6_goes_through_the_regions_that_show()
        {
            return RunList(1440, 900, (window, viewModel, rig) =>
            {
                var bar = window.FindControl<Border>("CommandBarRegion")!;
                var pane = window.FindControl<Border>("FilterPane")!;
                var status = window.FindControl<Border>("StatusBar")!;
                var card = window.FindControl<Border>("ListCard")!;
                Assert.IsTrue(bar.IsVisible && pane.IsVisible && status.IsVisible);
                var widthBefore = card.Bounds.Width;
                var heightBefore = card.Bounds.Height;

                viewModel.ShowToolbar = false;
                viewModel.ShowSettingsPane = false;
                viewModel.ShowStatusBar = false;
                Dispatcher.UIThread.RunJobs();

                Assert.IsFalse(bar.IsVisible || pane.IsVisible || status.IsVisible);
                Assert.IsTrue(card.Bounds.Width > widthBefore, "the list card takes the room of the settings pane");
                Assert.IsTrue(card.Bounds.Height > heightBefore, "the list card takes the room of the bars");
                Assert.IsTrue(window.FindControl<Grid>("ViewBar")!.IsEffectivelyVisible, "the menu that shows the regions again stays");

                string? Region() => window.Regions()
                    .Where(x => FocusedIn(window) is { } focused && (ReferenceEquals(x.Container, focused) || x.Container.IsVisualAncestorOf(focused)))
                    .Select(x => x.Container.Name).FirstOrDefault();
                var order = new List<string?>();
                for (var i = 0; i < 3; i++)
                {
                    window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    order.Add(Region());
                }
                CollectionAssert.AreEqual(new[] { "TitleBar", "ListCard", "TitleBar" }, order);

                Assert.IsFalse(rig.Settings.Settings.ShowToolbar || rig.Settings.Settings.ShowSettingsPane || rig.Settings.Settings.ShowStatusBar);
            });
        }

        private static void PressKey(MainWindow window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.KeyPressQwerty(key, modifiers);
            Dispatcher.UIThread.RunJobs();
        }

        [TestMethod]
        public Task Tab_goes_through_the_regions_in_visual_order_and_the_command_bar_is_one_stop()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                viewModel.SelectedEntry = viewModel.VisibleRows.First();
                Dispatcher.UIThread.RunJobs();
                var regions = new[] { "TitleBar", "CommandBarRegion", "FilterPane", "ListCard", "DetailsPane", "StatusBar" };
                var containers = regions.Select(x => window.FindControl<Control>(x)!).ToList();
                string? RegionOf(Control? focused) => focused == null ? null : regions.Where((_, i) => ReferenceEquals(containers[i], focused) || containers[i].IsVisualAncestorOf(focused)).FirstOrDefault();

                window.FindControl<TextBox>("SearchBox")!.Focus();
                Dispatcher.UIThread.RunJobs();
                var stops = new List<(string? Region, Control? Control)> { (RegionOf(FocusedIn(window)), FocusedIn(window)) };
                for (var i = 0; i < 120; i++)
                {
                    PressKey(window, PhysicalKey.Tab);
                    var focused = FocusedIn(window);
                    var region = RegionOf(focused);
                    stops.Add((region, focused));
                    // One round: the walk ends when the focus is back in the title bar
                    if (region == "TitleBar" || region == null) break;
                }

                // The regions in the order of first appearance
                stops.RemoveAt(stops.Count - 1);
                var order = stops.Select(x => x.Region).Where(x => x != null).Distinct().ToList();
                CollectionAssert.AreEqual(new[] { "TitleBar", "CommandBarRegion", "FilterPane", "ListCard", "DetailsPane" }, order.Take(5).ToArray(), string.Join(" > ", stops.Select(x => x.Region + ":" + x.Control?.Name)));
                // A region is one run of stops: after it left, it does not come back
                var collapsed = stops.Select(x => x.Region).Aggregate(new List<string?>(), (list, r) => { if (list.Count == 0 || list[^1] != r) list.Add(r); return list; });
                CollectionAssert.AreEqual(collapsed.Distinct().ToArray(), collapsed.ToArray(), "a region comes back: " + string.Join(" > ", collapsed));
                // The command bar with its buttons is one stop
                Assert.AreEqual(1, stops.Count(x => x.Region == "CommandBarRegion"), "the command bar has more than one tab stop");
            });
        }

        [TestMethod]
        public Task Tab_into_the_command_bar_lands_on_an_enabled_button_when_the_last_one_is_disabled()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                var bar = window.FindControl<Grid>("CommandBar")!;
                var remembered = window.FindControl<Button>("ExportButton")!;
                var search = window.FindControl<TextBox>("SearchBox")!;

                // A button of the bar has the focus last, then it becomes disabled (Uninstall after the selection clears)
                remembered.Focus();
                Dispatcher.UIThread.RunJobs();
                Assert.AreSame(remembered, FocusedIn(window));
                remembered.IsEnabled = false;
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(window.CommandBarButtons().Contains(remembered));

                // Tab from the search box goes into the bar, on an enabled button
                search.Focus();
                Dispatcher.UIThread.RunJobs();
                PressKey(window, PhysicalKey.Tab);
                var focused = FocusedIn(window);
                Assert.IsTrue(IsInside(bar, focused), "Tab does not reach the command bar: " + focused?.Name);
                Assert.IsTrue(focused!.IsEffectivelyEnabled, "the focus is on a disabled button");
                Assert.AreSame(window.CommandBarButtons().First(), focused, "the first enabled button takes the focus");

                // Shift+Tab from the filter pane comes back to an enabled button too
                window.FindControl<ToggleSwitch>("HideMicrosoftSwitch")!.Focus();
                Dispatcher.UIThread.RunJobs();
                PressKey(window, PhysicalKey.Tab, RawInputModifiers.Shift);
                focused = FocusedIn(window);
                Assert.IsTrue(IsInside(bar, focused), "Shift+Tab does not reach the command bar: " + focused?.Name);
                Assert.IsTrue(focused!.IsEffectivelyEnabled);
            });
        }

        private static bool IsInside(Control container, Control? focused) =>
            focused != null && (ReferenceEquals(container, focused) || container.IsVisualAncestorOf(focused));

        [TestMethod]
        public Task The_arrow_keys_move_in_the_command_bar_and_Tab_comes_back_to_the_last_button()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                var bar = window.FindControl<Grid>("CommandBar")!;
                var buttons = window.CommandBarButtons();
                Assert.IsTrue(buttons.Count >= 6, "the bar has more than five buttons");

                buttons[0].Focus();
                Dispatcher.UIThread.RunJobs();
                PressKey(window, PhysicalKey.ArrowRight);
                Assert.AreSame(buttons[1], FocusedIn(window));
                PressKey(window, PhysicalKey.ArrowLeft);
                Assert.AreSame(buttons[0], FocusedIn(window));
                PressKey(window, PhysicalKey.End);
                Assert.AreSame(buttons[^1], FocusedIn(window));
                PressKey(window, PhysicalKey.ArrowRight);
                Assert.AreSame(buttons[^1], FocusedIn(window), "the last button stays");
                PressKey(window, PhysicalKey.Home);
                Assert.AreSame(buttons[0], FocusedIn(window));

                // Tab leaves the bar, Shift+Tab comes back to the button that had the focus last
                PressKey(window, PhysicalKey.ArrowRight);
                PressKey(window, PhysicalKey.ArrowRight);
                var last = FocusedIn(window);
                PressKey(window, PhysicalKey.Tab);
                Assert.IsFalse(IsInside(bar, FocusedIn(window)), "Tab stays in the command bar");
                PressKey(window, PhysicalKey.Tab, RawInputModifiers.Shift);
                Assert.AreSame(last, FocusedIn(window));
            });
        }

        [TestMethod]
        public Task Window_opens_with_the_saved_regions_columns_and_list_options()
        {
            var settings = new AppSettings
            {
                ShowToolbar = false,
                ShowStatusBar = false,
                ShowCheckBoxes = false,
                DoubleClick = ListDoubleClickAction.DoNothing,
                Columns = new ColumnSettings
                {
                    Shown = new[] { new ColumnSetting(ListColumn.Name, 0), new ColumnSetting(ListColumn.Integrity, 144), new ColumnSetting(ListColumn.Size, 72) }
                }
            };
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                Assert.IsFalse(window.FindControl<Border>("CommandBarRegion")!.IsVisible);
                Assert.IsTrue(window.FindControl<Border>("FilterPane")!.IsVisible);
                Assert.IsFalse(window.FindControl<Border>("StatusBar")!.IsVisible);
                Assert.IsFalse(window.ShowsCheckBoxes);
                Assert.AreEqual(SelectionMode.Multiple, window.FindControl<ListBox>("ProgramList")!.SelectionMode);
                CollectionAssert.AreEqual(new[] { "Name", "Integrity", "Size" },
                    window.ListLayout!.Tracks.Where(x => x.IsVisible).Select(x => x.Key).Where(x => x != ColumnLayout.FillKey).ToArray());
                Assert.AreEqual(Strings.DoubleClick_DoNothing, ((DoubleClickOption)window.FindControl<ComboBox>("DoubleClickBox")!.SelectedItem!).Label);
            }, settings);
        }

        // ---- Columns ----

        [TestMethod]
        public Task Each_trimmed_cell_of_a_row_has_a_tooltip_with_its_full_text()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                var list = window.FindControl<ListBox>("ProgramList")!;
                var rows = list.GetVisualDescendants().OfType<ListBoxItem>().Where(x => x.DataContext is ApplicationRowViewModel).ToList();
                Assert.IsTrue(rows.Count > 0);
                var item = rows[0];
                var row = (ApplicationRowViewModel)item.DataContext!;
                var grid = item.GetVisualDescendants().OfType<ColumnGrid>().Single();
                var texts = grid.GetVisualDescendants().OfType<TextBlock>().Where(x => x.IsVisible && x.IsEffectivelyVisible && !string.IsNullOrEmpty(x.Text)).ToList();

                // Name, kind under the name, publisher and version can be cut
                foreach (var expected in new[] { row.Name, row.Kind, row.Publisher, row.Version })
                {
                    var cell = texts.FirstOrDefault(x => x.Text == expected && ToolTip.GetTip(x) is string);
                    Assert.IsNotNull(cell, "no cell with a tooltip for '" + expected + "'");
                    Assert.AreEqual(expected, ToolTip.GetTip(cell!), "tooltip of '" + expected + "'");
                }

                // A cell that is never cut has no tooltip: certificate badge, install date and size
                foreach (var expected in new[] { row.CertificateText, row.InstallDate, row.Size })
                    foreach (var cell in texts.Where(x => x.Text == expected && x.Text != row.Name && x.Text != row.Kind && x.Text != row.Publisher && x.Text != row.Version))
                        Assert.IsNull(ToolTip.GetTip(cell), "tooltip on '" + expected + "'");

                // A cell that shows text never has a tooltip of other text
                foreach (var text in texts.Where(x => ToolTip.GetTip(x) is string))
                    Assert.AreEqual(text.Text, ToolTip.GetTip(text));
            });
        }

        [TestMethod]
        public Task Columns_of_the_user_show_in_the_names_and_in_each_row_in_one_layout()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                viewModel.SetColumns(ListColumns.Normalize(new[]
                {
                    new ColumnState(ListColumn.Name, true, 0),
                    new ColumnState(ListColumn.Integrity, true, 144),
                    new ColumnState(ListColumn.Size, true, 72),
                    new ColumnState(ListColumn.Kind, true, 160)
                }));
                Dispatcher.UIThread.RunJobs();

                var headers = window.FindControl<ColumnGrid>("ColumnHeaders")!;
                var shown = headers.Children.Where(x => x.IsVisible).ToList();
                CollectionAssert.AreEquivalent(new[] { "Name", "Integrity", "Size", "Kind" }, shown.Select(ColumnGrid.GetKey).ToArray());
                Assert.IsFalse(window.FindControl<Button>("PublisherHeader")!.IsVisible);
                Assert.IsFalse(window.ShowPublisherColumn || window.ShowVersionColumn || window.ShowInstalledColumn);

                // The order on the screen is the order of the user
                var ordered = shown.OrderBy(x => x.Bounds.X).Select(ColumnGrid.GetKey).ToArray();
                CollectionAssert.AreEqual(new[] { "Name", "Integrity", "Size", "Kind" }, ordered);
                var integrityName = shown.Single(x => ColumnGrid.GetKey(x) == "Integrity");
                Assert.AreEqual(144, headers.ColumnDefinitions[headers.Layout!.IndexOf("Integrity")].ActualWidth, 0.5);
                Assert.AreEqual(Strings.Details_Integrity, ((TextBlock)integrityName).Text);

                var list = window.FindControl<ListBox>("ProgramList")!;
                var rows = list.GetVisualDescendants().OfType<ListBoxItem>().Where(x => x.DataContext is ApplicationRowViewModel).ToList();
                Assert.IsTrue(rows.Count > 0);
                foreach (var item in rows)
                {
                    var row = (ApplicationRowViewModel)item.DataContext!;
                    var grid = item.GetVisualDescendants().OfType<ColumnGrid>().Single();
                    Assert.AreEqual(headers.Layout, grid.Layout);
                    var cell = grid.Children.Single(x => ColumnGrid.GetKey(x) == "Integrity");
                    Assert.IsTrue(cell.IsEffectivelyVisible, row.Name);
                    Assert.AreEqual(row.Integrity, cell.GetVisualDescendants().OfType<TextBlock>().Concat(new[] { cell }.OfType<TextBlock>()).First().Text);
                    // The cell starts where the name of the column starts
                    var cellX = cell.TranslatePoint(new Point(0, 0), window)!.Value.X;
                    var nameX = integrityName.TranslatePoint(new Point(0, 0), window)!.Value.X;
                    Assert.AreEqual(nameX, cellX, 0.5, row.Name);
                    Assert.IsFalse(grid.Children.Single(x => ColumnGrid.GetKey(x) == "Publisher").IsVisible);
                }
            });
        }

        [TestMethod]
        public Task A_narrow_window_hides_the_last_columns_of_the_user_and_keeps_the_name()
        {
            return RunList(1040, 560, (window, viewModel, _) =>
            {
                viewModel.SetColumns(ListColumns.Normalize(new[]
                {
                    new ColumnState(ListColumn.Name, true, 0),
                    new ColumnState(ListColumn.Size, true, 72),
                    new ColumnState(ListColumn.ProductCode, true, 296),
                    new ColumnState(ListColumn.InstallLocation, true, 400),
                    new ColumnState(ListColumn.Website, true, 400)
                }));
                Dispatcher.UIThread.RunJobs();

                var layout = window.ListLayout!;
                Assert.IsTrue(layout.Shows("Name") && layout.Shows("Size"));
                Assert.IsFalse(layout.Shows("Website"), "the list card has no room for the last column");
                var name = window.FindControl<Button>("NameHeader")!;
                var headers = window.FindControl<ColumnGrid>("ColumnHeaders")!;
                AssertInside(window.FindControl<Border>("ListCard")!, headers, "column names");
                var nameTrack = headers.ColumnDefinitions[layout.IndexOf("Name")].ActualWidth;
                Assert.IsTrue(nameTrack >= ListColumnRules.NameMinWidth, "the name column has a width of " + nameTrack);
                Assert.IsTrue(name.IsEffectivelyVisible);
            });
        }

        [TestMethod]
        public Task Columns_dialog_opens_over_the_disabled_window_with_the_focus_on_Cancel_and_one_accent_button()
        {
            return RunList(1040, 560, (window, viewModel, rig) =>
            {
                var opener = window.FindControl<Button>("ViewOptionsButton")!;
                opener.Focus();
                Dispatcher.UIThread.RunJobs();

                viewModel.OpenColumnsCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                var overlay = window.FindControl<Panel>("DialogOverlay")!;
                Assert.IsTrue(overlay.IsVisible);
                Assert.IsFalse(window.FindControl<Grid>("MainContent")!.IsEffectivelyEnabled);
                var dialog = overlay.GetVisualDescendants().OfType<Border>().Single(x => x.Name == "ColumnsDialog");
                Assert.IsTrue(dialog.Classes.Contains("dialog"));
                Assert.AreEqual(new CornerRadius(8), dialog.CornerRadius);
                AssertInside(window, dialog, "columns dialog");
                Assert.AreEqual(KeyboardNavigationMode.Cycle, KeyboardNavigation.GetTabNavigation(dialog));

                Assert.AreEqual("DialogCancelButton", FocusedIn(window)?.Name);
                Assert.AreEqual("ColumnsApplyButton", AccentButtons(dialog).Single().Name);
                // Enter confirms the choice of the columns, which changes nothing that is lost; Cancel has the focus
                Assert.IsTrue(AccentButtons(dialog).Single().IsDefault, "Apply is the default button");
                Assert.IsFalse(dialog.GetVisualDescendants().OfType<Button>().Any(x => x.IsDefault && x.Name != "ColumnsApplyButton"));
                var buttons = dialog.GetVisualDescendants().OfType<Button>().Where(x => x.Classes.Contains("dialogAction") && x.IsEffectivelyVisible).ToList();
                Assert.AreEqual("DialogCancelButton", buttons.OrderBy(x => x.TranslatePoint(new Point(0, 0), dialog)!.Value.X).Last().Name, "Cancel is the last button");
                foreach (var button in buttons)
                    Assert.IsTrue(button.Bounds.Width >= 96, button.Name + " has a width of " + button.Bounds.Width);
                Assert.IsTrue(AssertAccessibleNames(dialog, "columns") >= 10);

                // Each row of the list is a closed round rectangle
                var rows = dialog.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("row")).ToList();
                Assert.IsTrue(rows.Count > 0);
                foreach (var row in rows)
                {
                    Assert.AreEqual(new Thickness(1), row.BorderThickness);
                    Assert.AreEqual(new CornerRadius(4), row.CornerRadius);
                }

                // F6 does not leave the dialog and Escape cancels it
                window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(dialog.IsVisualAncestorOf(FocusedIn(window)!));

                var choices = (ColumnChooserViewModel)viewModel.ActiveDialog!;
                choices.Items.Single(x => x.Column == ListColumn.Kind).IsVisible = true;
                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                Assert.IsNull(viewModel.ActiveDialog);
                Assert.IsFalse(overlay.IsVisible);
                Assert.IsTrue(window.FindControl<Grid>("MainContent")!.IsEffectivelyEnabled);
                Assert.IsFalse(viewModel.ColumnStates.Single(x => x.Column == ListColumn.Kind).IsVisible, "Escape changed the columns");
                Assert.AreSame(opener, FocusedIn(window), "the focus returns to the control that opened the dialog");
                Assert.IsNull(rig.Settings.Settings.Columns);
            });
        }

        [TestMethod]
        public Task Columns_dialog_applies_the_choice_and_marks_a_width_that_is_not_valid()
        {
            return RunList(1440, 900, (window, viewModel, rig) =>
            {
                viewModel.OpenColumnsCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                var overlay = window.FindControl<Panel>("DialogOverlay")!;
                var dialog = overlay.GetVisualDescendants().OfType<Border>().Single(x => x.Name == "ColumnsDialog");
                var choices = (ColumnChooserViewModel)viewModel.ActiveDialog!;
                var apply = dialog.GetVisualDescendants().OfType<Button>().Single(x => x.Name == "ColumnsApplyButton");

                var checks = dialog.GetVisualDescendants().OfType<CheckBox>().Where(x => x.Name == "ShowColumnCheck").ToList();
                Assert.IsTrue(checks.Count > 0);
                var nameCheck = checks.Single(x => ((ColumnChoiceViewModel)x.DataContext!).Column == ListColumn.Name);
                Assert.IsFalse(nameCheck.IsEffectivelyEnabled, "the name column cannot be hidden");

                var publisher = choices.Items.Single(x => x.Column == ListColumn.Publisher);
                var box = dialog.GetVisualDescendants().OfType<TextBox>().Single(x => x.Name == "ColumnWidthBox" && ReferenceEquals(x.DataContext, publisher));
                Assert.AreEqual("160", box.Text);
                box.Text = "wide";
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(box.Classes.Contains("error"));
                Assert.IsFalse(apply.IsEffectivelyEnabled);

                box.Text = "200";
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(box.Classes.Contains("error"));
                Assert.IsTrue(apply.IsEffectivelyEnabled);
                apply.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();

                Assert.IsNull(viewModel.ActiveDialog);
                Assert.AreEqual(200, viewModel.ColumnStates.Single(x => x.Column == ListColumn.Publisher).Width);
                var headers = window.FindControl<ColumnGrid>("ColumnHeaders")!;
                Assert.AreEqual(200, headers.ColumnDefinitions[window.ListLayout!.IndexOf("Publisher")].ActualWidth, 0.5);
                Assert.IsNotNull(rig.Settings.Settings.Columns);
            });
        }

        // ---- Advanced filter ----

        [DataTestMethod]
        [DataRow(1440d, 900d)]
        [DataRow(1040d, 560d)]
        public Task Advanced_filter_dialog_edits_filters_with_named_controls_and_one_accent_button(double width, double height)
        {
            return RunList(width, height, (window, viewModel, _) =>
            {
                window.FindControl<Button>("AdvancedFilterButton")!.Focus();
                viewModel.OpenAdvancedFilterCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                var overlay = window.FindControl<Panel>("DialogOverlay")!;
                var dialog = overlay.GetVisualDescendants().OfType<Border>().Single(x => x.Name == "FilterDialog");
                var filters = (AdvancedFilterViewModel)viewModel.ActiveDialog!;
                Assert.IsFalse(window.FindControl<Grid>("MainContent")!.IsEffectivelyEnabled);
                Assert.AreEqual("DialogCancelButton", FocusedIn(window)?.Name);
                Assert.AreEqual("FilterApplyButton", AccentButtons(dialog).Single().Name);
                Assert.IsTrue(dialog.GetVisualDescendants().OfType<Control>().Single(x => x.Name == "FilterEmpty").IsEffectivelyVisible);
                Assert.IsTrue(AccentButtons(dialog).Single().IsDefault, "Apply is the default button");

                var first = filters.AddRule();
                first.AddConditionCommand.Execute(null);
                filters.AddRule();
                first.Conditions[0].Property = first.Conditions[0].Properties.Single(x => x.Id == nameof(ApplicationUninstallerEntry.Publisher));
                first.Conditions[0].Text = "Contoso";
                Dispatcher.UIThread.RunJobs();

                AssertInside(window, dialog, "filter dialog");
                Assert.IsFalse(dialog.GetVisualDescendants().OfType<Control>().Single(x => x.Name == "FilterEmpty").IsEffectivelyVisible);
                Assert.AreEqual("FilterApplyButton", AccentButtons(dialog).Single().Name);
                Assert.IsTrue(AssertAccessibleNames(dialog, "filter") >= 12);

                // The name of the Not box starts with the visible text, so a voice control user can say it; the sentence is the help text
                var invert = dialog.GetVisualDescendants().OfType<CheckBox>().First(x => x.Name == "InvertCheck");
                var invertName = PeerName(invert);
                Assert.AreEqual(BCU.AvaloniaUI.Properties.Strings.Filter_Invert, invertName);
                Assert.IsTrue(invertName!.StartsWith((string)invert.Content!, StringComparison.Ordinal));
                Assert.AreEqual(BCU.AvaloniaUI.Properties.Strings.Filter_InvertTooltip, Avalonia.Automation.AutomationProperties.GetHelpText(invert));

                var cards = dialog.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("card") && x.Classes.Contains("inner")).ToList();
                Assert.AreEqual(2, cards.Count);
                foreach (var card in cards)
                    Assert.AreEqual(new Thickness(1), card.BorderThickness, "a filter is a closed rectangle");
                var conditionRows = dialog.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("row")).ToList();
                Assert.AreEqual(3, conditionRows.Count);
                foreach (var row in conditionRows)
                {
                    Assert.AreEqual(new Thickness(1), row.BorderThickness);
                    Assert.AreEqual(new CornerRadius(4), row.CornerRadius);
                }

                var valueBox = dialog.GetVisualDescendants().OfType<TextBox>().First(x => x.Name == "ValueBox");
                Assert.AreEqual("Contoso", valueBox.Text);
                var buttons = dialog.GetVisualDescendants().OfType<Button>().Where(x => x.IsEffectivelyVisible && x.TemplatedParent == null).ToList();
                foreach (var button in buttons)
                    Assert.IsTrue(button.Bounds.Width >= 24 && button.Bounds.Height >= 24, button.Name);

                dialog.GetVisualDescendants().OfType<Button>().Single(x => x.Name == "FilterApplyButton").Command!.Execute(null);
                WaitFor(viewModel.FilterTask);

                Assert.IsNull(viewModel.ActiveDialog);
                Assert.IsTrue(viewModel.IsAdvancedFilterActive);
                Assert.AreEqual("AdvancedFilterButton", FocusedIn(window)?.Name);
            });
        }

        [TestMethod]
        public Task An_active_advanced_filter_shows_a_bar_and_disables_the_view_and_the_switches()
        {
            return RunList(1040, 560, (window, viewModel, _) =>
            {
                WaitFor(viewModel.SetAdvancedFilterAsync(new FilterListModel
                {
                    Rules = new[]
                    {
                        new FilterRuleModel
                        {
                            Name = "Browsers",
                            Conditions = new[]
                            {
                                new FilterConditionModel
                                {
                                    Text = "True", Comparison = FilterComparison.Equals, Property = nameof(ApplicationUninstallerEntry.IsWebBrowser)
                                }
                            }
                        }
                    }
                }));
                Dispatcher.UIThread.RunJobs();

                var bar = window.FindControl<Border>("AdvancedFilterBar")!;
                Assert.IsTrue(bar.IsEffectivelyVisible);
                Assert.IsTrue(bar.Classes.Contains("infoBar"));
                Assert.IsFalse(bar.Classes.Contains("caution"), "no filter took too long");
                Assert.AreEqual(new Thickness(1), bar.BorderThickness, "the bar is closed on all four sides");
                AssertInside(window.FindControl<Border>("ListCard")!, bar, "advanced filter bar");
                Assert.AreEqual(viewModel.AdvancedFilterText, window.FindControl<TextBlock>("AdvancedFilterText")!.Text);
                var edit = window.FindControl<Button>("EditAdvancedFilterButton")!;
                var clear = window.FindControl<Button>("ClearAdvancedFilterButton")!;
                AssertInside(bar, edit, "edit button");
                AssertInside(bar, clear, "clear button");
                Assert.AreEqual(Strings.Filter_EditName, PeerName(edit));
                Assert.AreEqual(Strings.Filter_Clear, PeerName(clear));
                Assert.AreEqual(0, AccentButtons(bar).Count);

                Assert.IsFalse(window.FindControl<ComboBox>("QuickFilterBox")!.IsEffectivelyEnabled);
                Assert.IsFalse(window.FindControl<ToggleSwitch>("HideMicrosoftSwitch")!.IsEffectivelyEnabled);
                Assert.IsTrue(window.FindControl<TextBlock>("ShowInListReplaced")!.IsEffectivelyVisible);
                Assert.IsTrue(viewModel.VisibleRows.Count >= 2 && viewModel.VisibleRows.All(x => x.Info.IsWebBrowser));

                clear.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(bar.IsVisible);
                Assert.IsTrue(window.FindControl<ComboBox>("QuickFilterBox")!.IsEffectivelyEnabled);
                Assert.IsTrue(window.FindControl<ToggleSwitch>("HideMicrosoftSwitch")!.IsEffectivelyEnabled);
                Assert.IsFalse(window.FindControl<TextBlock>("ShowInListReplaced")!.IsVisible);
            });
        }

        [TestMethod]
        public Task A_filter_that_took_too_long_gives_the_bar_the_caution_look_and_names_the_filter()
        {
            return RunList(1040, 560, (window, viewModel, _) =>
            {
                // The lookahead makes the engine use backtracking. The nested quantifier then needs a time that doubles
                // with each character of a name, because no name ends with an exclamation mark.
                WaitFor(viewModel.SetAdvancedFilterAsync(new FilterListModel
                {
                    Rules = new[]
                    {
                        new FilterRuleModel
                        {
                            Name = "Slow rule",
                            Conditions = new[]
                            {
                                new FilterConditionModel
                                {
                                    Text = "^(?=.)(.+)+(?<=!!)!$", Comparison = FilterComparison.Regex,
                                    Property = nameof(ApplicationUninstallerEntry.DisplayName)
                                }
                            }
                        }
                    }
                }));
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(viewModel.HasAdvancedFilterProblem, "a name of 30 characters or more takes too long for this pattern");
                var bar = window.FindControl<Border>("AdvancedFilterBar")!;
                Assert.IsTrue(bar.IsEffectivelyVisible);
                Assert.IsTrue(bar.Classes.Contains("caution"));
                var text = window.FindControl<TextBlock>("AdvancedFilterText")!;
                StringAssert.Contains(text.Text, string.Format(Strings.Filter_TimedOut, "Slow rule"));
                Assert.AreEqual(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(text));
                Assert.AreEqual(string.Format(Strings.Filter_TimedOut, "Slow rule"), viewModel.StatusText);
            });
        }

        // ---- A failure while the status bar does not show ----

        private static List<AutomationPeer> PeersBelow(Control root)
        {
            var result = new List<AutomationPeer>();
            void Add(AutomationPeer peer)
            {
                result.Add(peer);
                foreach (var child in peer.GetChildren()) Add(child);
            }
            Add(ControlAutomationPeer.CreatePeerForElement(root));
            return result;
        }

        [TestMethod]
        public Task Without_the_status_bar_the_status_stays_a_live_region_and_a_failure_shows_in_a_message_bar()
        {
            return RunList(1040, 560, (window, viewModel, rig) =>
            {
                var announcer = window.FindControl<TextBlock>("StatusAnnouncer")!;
                var notice = window.FindControl<Border>("NoticeBar")!;
                var label = window.FindControl<TextBlock>("StatusLabel")!;
                Assert.IsFalse(announcer.IsVisible, "the status bar has the live text");
                Assert.IsFalse(notice.IsVisible);
                Assert.AreEqual(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(label));

                viewModel.ShowStatusBar = false;
                Dispatcher.UIThread.RunJobs();

                // The status text is in the accessible tree and is a live region, with nothing to see and no input
                Assert.IsFalse(label.IsEffectivelyVisible);
                Assert.IsTrue(announcer.IsEffectivelyVisible);
                Assert.AreEqual(0d, announcer.Opacity);
                Assert.IsFalse(announcer.IsHitTestVisible);
                Assert.AreEqual(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(announcer));
                var peer = PeersBelow(window).Single(x => x is ControlAutomationPeer control && ReferenceEquals(control.Owner, announcer));
                Assert.AreEqual(viewModel.StatusText, peer.GetName());
                Assert.AreEqual(AutomationLiveSetting.Polite, peer.GetLiveSetting());
                Assert.IsFalse(peer.IsOffscreen());
                Assert.IsFalse(notice.IsVisible, "a status text that is not a failure shows no message");

                // A list file that is not there
                rig.Picker.OpenPath = @"C:\Lists\not-there.bcul";
                WaitFor(viewModel.OpenUninstallListAsync());
                Dispatcher.UIThread.RunJobs();

                // The message bar announces the failure. The other live region is empty, so the text is announced one time.
                Assert.IsTrue(viewModel.HasNotice);
                Assert.AreEqual(string.Empty, announcer.Text);
                Assert.IsTrue(notice.IsEffectivelyVisible);
                Assert.IsTrue(notice.Classes.Contains("infoBar") && notice.Classes.Contains("critical"));
                Assert.AreEqual(new Thickness(1), notice.BorderThickness, "the bar is closed on all four sides");
                Assert.IsTrue(notice.Bounds.Height > 0 && notice.Bounds.Width > 0);
                var text = window.FindControl<TextBlock>("NoticeText")!;
                Assert.AreEqual(viewModel.StatusText, text.Text);
                Assert.AreEqual(AutomationLiveSetting.Assertive, AutomationProperties.GetLiveSetting(text));
                var close = window.FindControl<Button>("DismissNoticeButton")!;
                AssertInside(notice, close, "close button");
                Assert.AreEqual(Strings.Notice_Dismiss, PeerName(close));
                Assert.IsTrue(close.Bounds.Width >= 24 && close.Bounds.Height >= 24);
                Assert.AreEqual(0, AccentButtons(notice).Count);
                AssertAccessibleNames(notice, "message bar");

                // The key Enter on the button closes the message
                close.Focus(NavigationMethod.Tab);
                Dispatcher.UIThread.RunJobs();
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(notice.IsVisible);
                Assert.IsFalse(viewModel.HasNotice);
                Assert.AreEqual(viewModel.StatusText, announcer.Text, "with no message bar the live region has the status text again");

                // With the status bar the text of the failure is there, and there is no message
                WaitFor(viewModel.OpenUninstallListAsync());
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(notice.IsVisible);
                viewModel.ShowStatusBar = true;
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(notice.IsVisible);
                Assert.IsFalse(announcer.IsVisible);
                Assert.AreEqual(viewModel.StatusText, label.Text);
            });
        }

        // ---- Keys of the commands of the command bar ----

        [TestMethod]
        public Task Without_the_command_bar_the_keys_reload_and_mark_all_none_and_the_inverse()
        {
            return RunList(1440, 900, (window, viewModel, rig) =>
            {
                viewModel.ShowToolbar = false;
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(window.FindControl<Border>("CommandBarRegion")!.IsVisible);
                var count = viewModel.VisibleRows.Count;
                var first = viewModel.VisibleRows[0];
                ContainerOf(window, first).Focus();
                Dispatcher.UIThread.RunJobs();

                void Press(PhysicalKey key, RawInputModifiers modifiers)
                {
                    window.KeyPressQwerty(key, modifiers);
                    Dispatcher.UIThread.RunJobs();
                }

                Press(PhysicalKey.A, RawInputModifiers.Control);
                Assert.AreEqual(count, viewModel.CheckedCount, "Ctrl+A marks all");

                Press(PhysicalKey.A, RawInputModifiers.Control | RawInputModifiers.Shift);
                Assert.AreEqual(0, viewModel.CheckedCount, "Ctrl+Shift+A marks none");

                first.IsChecked = true;
                Press(PhysicalKey.I, RawInputModifiers.Control);
                Assert.AreEqual(count - 1, viewModel.CheckedCount, "Ctrl+I inverts");
                Assert.IsFalse(first.IsChecked);

                // In a text box Ctrl+A selects the text and the marks do not change
                var search = window.FindControl<TextBox>("SearchBox")!;
                search.Focus();
                search.Text = "e";
                Dispatcher.UIThread.RunJobs();
                var marks = viewModel.CheckedCount;
                var visible = viewModel.VisibleRows.Count;
                Assert.IsTrue(visible > 0 && visible < count);
                Press(PhysicalKey.A, RawInputModifiers.Control);
                Assert.AreEqual(marks, viewModel.CheckedCount);
                Assert.AreEqual("e", search.SelectedText);
                // The other two keys that change the marks do nothing in a text box
                Press(PhysicalKey.I, RawInputModifiers.Control);
                Assert.AreEqual(marks, viewModel.CheckedCount, "Ctrl+I in the search box");
                Press(PhysicalKey.A, RawInputModifiers.Control | RawInputModifiers.Shift);
                Assert.AreEqual(marks, viewModel.CheckedCount, "Ctrl+Shift+A in the search box");
                Assert.IsTrue(marks > 0);
                search.Text = string.Empty;
                Dispatcher.UIThread.RunJobs();
                ContainerOf(window, viewModel.VisibleRows[0]).Focus();
                Dispatcher.UIThread.RunJobs();
                Press(PhysicalKey.A, RawInputModifiers.Control | RawInputModifiers.Shift);
                Assert.AreEqual(0, viewModel.CheckedCount);
                // F5 reloads from a text box too
                search.Focus();
                Dispatcher.UIThread.RunJobs();

                // F5 scans again
                var scans = rig.Source.CallCount;
                Press(PhysicalKey.F5, RawInputModifiers.None);
                WaitFor(viewModel.FilterTask);
                Assert.AreEqual(scans + 1, rig.Source.CallCount);
                Assert.AreEqual(count, viewModel.VisibleRows.Count);

                // While a dialog is open the keys do nothing
                viewModel.OpenColumnsCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.IsDialogOpen);
                Press(PhysicalKey.F5, RawInputModifiers.None);
                Press(PhysicalKey.I, RawInputModifiers.Control);
                Assert.AreEqual(scans + 1, rig.Source.CallCount);
                Assert.AreEqual(0, viewModel.CheckedCount);
                Assert.IsTrue(viewModel.IsDialogOpen);
            });
        }

        [TestMethod]
        public Task The_row_menu_has_the_four_commands_of_the_command_bar_with_their_keys()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                viewModel.ShowToolbar = false;
                var list = window.FindControl<ListBox>("ProgramList")!;
                var menu = list.ContextMenu!;
                menu.Open(list);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(menu.IsOpen);

                var items = menu.Items.OfType<MenuItem>().ToList();
                var expected = new (string Header, System.Windows.Input.ICommand Command, string Key)[]
                {
                    (Strings.Command_SelectAll, viewModel.SelectAllCommand, "Ctrl+A"),
                    (Strings.Command_SelectNone, viewModel.SelectNoneCommand, "Ctrl+Shift+A"),
                    (Strings.Command_InvertSelection, viewModel.InvertSelectionCommand, "Ctrl+I"),
                    (Strings.Command_Reload, viewModel.ReloadCommand, "F5")
                };
                foreach (var (header, command, key) in expected)
                {
                    var item = items.Single(x => Equals(x.Header, header));
                    Assert.AreSame(command, item.Command, header);
                    Assert.AreEqual(KeyGesture.Parse(key), item.InputGesture, header);
                    Assert.IsTrue(item.IsEffectivelyEnabled, header);
                    // Each key of the menu is a key of the window
                    Assert.IsTrue(window.KeyBindings.Any(x => Equals(x.Gesture, item.InputGesture)), header);
                }
                // With F1 (Help), Alt+Enter (Properties) and Ctrl+F (search). No key is there two times.
                Assert.AreEqual(7, window.KeyBindings.Count);
                Assert.AreEqual(7, window.KeyBindings.Select(x => x.Gesture?.ToString()).Distinct().Count());

                // The menu item runs the command
                items.Single(x => Equals(x.Header, Strings.Command_SelectAll)).Command!.Execute(null);
                Assert.AreEqual(viewModel.VisibleRows.Count, viewModel.CheckedCount);
                menu.Close();
            });
        }

        [TestMethod]
        public Task With_the_command_bar_hidden_each_of_its_commands_is_in_the_row_menu_or_in_the_view_options()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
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

                // The commands of the command bar: its buttons and the menu of "More commands"
                var bar = window.FindControl<Border>("CommandBarRegion")!;
                var moreButton = window.FindControl<Button>("MoreButton")!;
                var more = (MenuFlyout)moreButton.Flyout!;
                more.ShowAt(moreButton);
                Dispatcher.UIThread.RunJobs();
                var barCommands = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(bar).OfType<Button>()
                    .Where(x => x.Command != null)
                    .Select(x => (Name: AutomationProperties.GetName(x) ?? x.Content?.ToString() ?? x.Name ?? string.Empty, Command: x.Command!))
                    .Concat(Leaves(more.Items.OfType<MenuItem>()).Select(x => (Name: x.Header?.ToString() ?? string.Empty, Command: x.Command!)))
                    // Escape stops a lookup. Its button shows only while the lookup runs.
                    .Where(x => !ReferenceEquals(x.Command, viewModel.CancelLookupCommand))
                    .ToList();
                more.Hide();
                Assert.IsTrue(barCommands.Count >= 20, "the command bar gave its commands");
                Assert.IsTrue(barCommands.All(x => x.Command != null));

                viewModel.ShowToolbar = false;
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(bar.IsVisible);

                var list = window.FindControl<ListBox>("ProgramList")!;
                var rowMenu = list.ContextMenu!;
                rowMenu.Open(list);
                Dispatcher.UIThread.RunJobs();
                // A menu has its data only while it is open, so the test reads the commands now
                var rowItems = Leaves(rowMenu.Items.OfType<MenuItem>()).Select(x => (x.Header, x.Command)).ToList();
                rowMenu.Close();

                var optionsButton = window.FindControl<Button>("ViewOptionsButton")!;
                Assert.IsTrue(optionsButton.IsEffectivelyVisible);
                var options = (MenuFlyout)optionsButton.Flyout!;
                options.ShowAt(optionsButton);
                Dispatcher.UIThread.RunJobs();
                var moreItem = options.Items.OfType<MenuItem>().Single(x => x.Name == "ViewMoreCommandsMenuItem");
                Assert.AreEqual(Strings.Command_More, moreItem.Header);
                Assert.AreSame(viewModel.OpenColumnsCommand, options.Items.OfType<MenuItem>().First().Command, "the menu is open and has its data");
                var optionItems = Leaves(options.Items.OfType<MenuItem>()).Select(x => (x.Header, x.Command)).ToList();
                var noRowItems = Leaves(new[] { moreItem }).Select(x => (x.Header, x.Command)).ToList();
                options.Hide();

                foreach (var item in rowItems.Concat(optionItems))
                    Assert.IsFalse(string.IsNullOrWhiteSpace(item.Header?.ToString()), "each menu item has a name");

                var reachable = new HashSet<object>(rowItems.Concat(optionItems).Where(x => x.Command != null).Select(x => (object)x.Command!));
                foreach (var (name, command) in barCommands)
                    Assert.IsTrue(reachable.Contains(command), name + " has no path while the command bar is hidden");

                // These need no row, so the menu of the view options has them
                Assert.AreEqual(11, noRowItems.Count);
                Assert.IsTrue(noRowItems.Any(x => ReferenceEquals(x.Command, viewModel.ToggleHunterCommand)), "the Hunter is in the menu");
                foreach (var item in noRowItems)
                    Assert.IsNotNull(item.Command, item.Header?.ToString());
                var noRow = new HashSet<object>(noRowItems.Select(x => (object)x.Command!));
                foreach (var command in new System.Windows.Input.ICommand[]
                         {
                             viewModel.FindByWindowCommand, viewModel.FindByFolderCommand, viewModel.FindByFileCommand,
                             viewModel.UninstallQuietlyCommand, viewModel.UninstallCommand, viewModel.AboutCommand, viewModel.HelpCommand
                         })
                {
                    Assert.IsTrue(noRow.Contains(command));
                    Assert.IsTrue(rowItems.Any(x => ReferenceEquals(x.Command, command)));
                }

                // An item of the menu runs its command
                noRowItems.Single(x => Equals(x.Header, Strings.Command_About)).Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(viewModel.Dialog.IsOpen);
            });
        }

        [TestMethod]
        public Task Without_check_boxes_a_bar_of_the_size_map_selects_its_row_in_the_list()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                viewModel.ShowCheckBoxes = false;
                viewModel.ShowSizeMap = true;
                Dispatcher.UIThread.RunJobs();
                var list = window.FindControl<ListBox>("ProgramList")!;
                var first = viewModel.VisibleRows[0];
                list.SelectedItem = first;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(first.IsChecked);

                var bar = viewModel.SizeBars.First(x => !ReferenceEquals(x.Row, first) && viewModel.VisibleRows.Contains(x.Row));
                viewModel.SelectedSizeBar = bar;
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(bar.Row.IsChecked);
                Assert.IsFalse(first.IsChecked);
                CollectionAssert.AreEqual(new[] { bar.Row }, list.SelectedItems!.OfType<ApplicationRowViewModel>().ToArray(),
                    "the list shows the row of the bar as the selection");

                // A selection in the list still gives the marks, and the list keeps that selection
                list.SelectedItem = first;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(first.IsChecked);
                Assert.IsFalse(bar.Row.IsChecked);
                CollectionAssert.AreEqual(new[] { first }, list.SelectedItems!.OfType<ApplicationRowViewModel>().ToArray());
            });
        }

        // ---- Check boxes ----

        [TestMethod]
        public Task Without_check_boxes_the_rows_have_none_and_the_selection_marks_the_applications()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                var list = window.FindControl<ListBox>("ProgramList")!;
                List<CheckBox> Boxes() => list.GetVisualDescendants().OfType<CheckBox>().Where(x => x.IsEffectivelyVisible).ToList();
                Assert.IsTrue(Boxes().Count > 0);
                Assert.AreEqual(SelectionMode.Single, list.SelectionMode);
                var nameBefore = window.FindControl<Button>("NameHeader")!.TranslatePoint(new Point(0, 0), window)!.Value.X;

                viewModel.ShowCheckBoxes = false;
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(0, Boxes().Count);
                Assert.AreEqual(SelectionMode.Multiple, list.SelectionMode);
                var nameAfter = window.FindControl<Button>("NameHeader")!.TranslatePoint(new Point(0, 0), window)!.Value.X;
                Assert.AreEqual(nameBefore - ListColumnRules.CheckWidth, nameAfter, 0.5, "the column of the check boxes takes no room");

                var first = viewModel.VisibleRows[0];
                var third = viewModel.VisibleRows[2];
                list.Selection.Select(IndexOfEntry(viewModel, first));
                list.Selection.Select(IndexOfEntry(viewModel, third));
                Dispatcher.UIThread.RunJobs();
                CollectionAssert.AreEquivalent(new[] { first, third }, viewModel.VisibleRows.Where(x => x.IsChecked).ToArray());
                Assert.IsTrue(viewModel.UninstallCommand.CanExecute(null));

                // A command of the window marks the rows, and the list selects them
                viewModel.SelectAllCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(viewModel.VisibleRows.Count, list.SelectedItems!.OfType<ApplicationRowViewModel>().Count());
                viewModel.SelectNoneCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(0, list.SelectedItems!.Count);
                Assert.AreEqual(0, viewModel.CheckedCount);

                // A filter keeps the mark of a row that still shows
                list.Selection.Select(IndexOfEntry(viewModel, first));
                Dispatcher.UIThread.RunJobs();
                viewModel.SearchText = first.Name;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(first.IsChecked);
                CollectionAssert.Contains(list.SelectedItems!.OfType<ApplicationRowViewModel>().ToList(), first);

                viewModel.SearchText = string.Empty;
                viewModel.ShowCheckBoxes = true;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(Boxes().Count > 0);
                Assert.AreEqual(SelectionMode.Single, list.SelectionMode);
                Assert.IsTrue(first.IsChecked, "the mark stays when the check boxes come back");
            });
        }

        // ---- Double click ----

        [TestMethod]
        public Task Enter_on_a_row_is_the_double_click_and_moves_the_focus_to_the_details()
        {
            return RunList(1440, 900, (window, viewModel, rig) =>
            {
                var row = viewModel.VisibleRows[1];
                var marked = viewModel.VisibleRows[3];
                marked.IsChecked = true;
                var container = ContainerOf(window, row);
                container.Focus();
                Dispatcher.UIThread.RunJobs();

                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                // The details do not change the marks of the user
                Assert.AreSame(row, viewModel.Current);
                Assert.IsFalse(row.IsChecked);
                Assert.IsTrue(marked.IsChecked);
                Assert.AreEqual(1, viewModel.CheckedCount);
                Assert.AreEqual("CopyDetailsButton", FocusedIn(window)?.Name);
                Assert.IsFalse(viewModel.Flow.IsOpen);

                // The action "Uninstall" opens the confirmation and starts nothing
                var box = window.FindControl<ComboBox>("DoubleClickBox")!;
                Assert.AreEqual(Strings.DoubleClick_Label, PeerName(box));
                box.SelectedItem = viewModel.DoubleClickOptions.Single(x => x.Value == ListDoubleClickAction.Uninstall);
                Dispatcher.UIThread.RunJobs();
                container = ContainerOf(window, row);
                container.Focus();
                Dispatcher.UIThread.RunJobs();
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                // The uninstall is for the row of the key: it is the only marked row
                Assert.IsTrue(viewModel.Flow.IsOpen);
                Assert.IsTrue(row.IsChecked);
                Assert.IsFalse(marked.IsChecked);
                Assert.IsTrue(window.FindControl<Panel>("FlowOverlay")!.IsVisible);
                Assert.AreEqual(0, rig.Uninstall.Runs.Count);
                Assert.AreEqual(ListDoubleClickAction.Uninstall, rig.Settings.Settings.DoubleClick);
            });
        }

        // ---- Details ----

        [TestMethod]
        public Task Details_pane_shows_the_new_values_and_opens_the_web_page_through_the_tools()
        {
            return RunList(1440, 900, (window, viewModel, rig) =>
            {
                viewModel.ApplyQuickFilter(QuickFilter.Everything);
                var row = viewModel.VisibleRows.First(x => x.Info.ProductCode.Length > 0 && x.Info.AboutUrl.Length > 0);
                viewModel.SelectedEntry = row;
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(row.SystemComponent, window.FindControl<TextBlock>("DetailsSystemComponent")!.Text);
                Assert.AreEqual(row.Integrity, window.FindControl<TextBlock>("DetailsIntegrity")!.Text);
                Assert.AreEqual(row.Protected, window.FindControl<TextBlock>("DetailsProtected")!.Text);
                Assert.AreEqual(row.ProductCode, window.FindControl<TextBlock>("DetailsProductCode")!.Text);
                Assert.AreEqual(row.CustomNote, window.FindControl<TextBlock>("DetailsCustomNote")!.Text);
                Assert.AreEqual(row.Info.AboutUrl, window.FindControl<TextBlock>("DetailsWebsite")!.Text);

                var open = window.FindControl<Button>("OpenWebsiteButton")!;
                Assert.IsTrue(open.IsEffectivelyVisible && open.IsEffectivelyEnabled);
                Assert.IsFalse(string.IsNullOrWhiteSpace(PeerName(open)));
                Assert.IsFalse(open.Classes.Contains("accent"));
                open.Command!.Execute(null);
                Assert.AreSame(row.Info, rig.Tools.OpenedWebsites.Single());

                var noted = viewModel.VisibleRows.First(x => x.Info.CustomNote.Length > 0);
                viewModel.SelectedEntry = noted;
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(noted.Info.CustomNote, window.FindControl<TextBlock>("DetailsCustomNote")!.Text);

                var plain = viewModel.VisibleRows.First(x => x.Info.AboutUrl.Length == 0);
                viewModel.SelectedEntry = plain;
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(open.IsEffectivelyEnabled, "an application with no web address");
            });
        }
    }
}
