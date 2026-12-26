using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     O2 and O3: what a screen reader gets from the dialogs and the scroll bars. The tests walk the tree of
    ///     UI Automation peers (the control view) of the window with each dialog open.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private sealed record PeerNode(AutomationPeer Peer, string Name, AutomationControlType Type, bool Enabled, int Depth);

        /// <summary>The peers of the control view in tree order.</summary>
        private static List<PeerNode> WalkControlView(Control root)
        {
            var result = new List<PeerNode>();
            void Visit(AutomationPeer peer, int depth)
            {
                foreach (var child in peer.GetChildren())
                {
                    if (child.IsControlElement())
                        result.Add(new PeerNode(child, child.GetName() ?? string.Empty, child.GetAutomationControlType(), child.IsEnabled(), depth));
                    Visit(child, depth + 1);
                }
            }
            Visit(ControlAutomationPeer.CreatePeerForElement(root), 0);
            return result;
        }

        private static readonly AutomationControlType[] InteractiveTypes =
        {
            AutomationControlType.Button, AutomationControlType.CheckBox, AutomationControlType.ComboBox, AutomationControlType.Edit,
            AutomationControlType.RadioButton, AutomationControlType.Slider, AutomationControlType.SplitButton
        };

        private static readonly string[] ScrollBarButtonNames = { "Line up", "Line down", "Page up", "Page down", "Line left", "Line right", "Page left", "Page right" };

        /// <summary>The checks of one state of the window. Returns the scroll bars that the walk found.</summary>
        private static int AssertWindowTree(MainWindow window, string state, string? dialogTitle)
        {
            Dispatcher.UIThread.RunJobs();
            AssertEveryScrollBarIsNamed(window, state);
            var nodes = WalkControlView(window);

            // O3: each scroll bar has a name for its region, and the names differ
            var bars = nodes.Where(x => x.Type == AutomationControlType.ScrollBar).ToList();
            var barProblems = bars.Where(x => string.IsNullOrWhiteSpace(x.Name)).Select(x => state + ": a scroll bar has no name").ToList();
            var duplicateBars = bars.Where(x => x.Enabled).GroupBy(x => x.Name).Where(g => g.Count() > 1).Select(g => state + ": scroll bar name twice: " + g.Key);
            Assert.AreEqual(0, barProblems.Count, string.Join("\n", barProblems));
            Assert.AreEqual(0, duplicateBars.Count(), string.Join("\n", duplicateBars));

            // The buttons of a scroll bar are parts for the pointer: a screen reader does not get them
            foreach (var node in nodes)
                Assert.IsFalse(ScrollBarButtonNames.Contains(node.Name), state + ": the control view has the part '" + node.Name + "' of a scroll bar");
            foreach (var button in window.GetVisualDescendants().OfType<ScrollBar>().SelectMany(x => x.GetVisualDescendants().OfType<RepeatButton>()))
                Assert.AreEqual(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(button), state + ": " + button.Name);

            // No interactive control without a name
            foreach (var node in nodes.Where(x => InteractiveTypes.Contains(x.Type)))
                Assert.IsFalse(string.IsNullOrWhiteSpace(node.Name), state + ": an unnamed " + node.Type);

            if (dialogTitle == null) return bars.Count;

            // O2: the dialog is one window element in the tree, and its name is its title
            var regions = window.GetVisualDescendants().OfType<DialogRegion>().Where(x => x.IsEffectivelyVisible).ToList();
            Assert.AreEqual(1, regions.Count, state + ": one dialog is open");
            var region = regions[0];
            var peer = ControlAutomationPeer.CreatePeerForElement(region);
            Assert.AreEqual(AutomationControlType.Window, peer.GetAutomationControlType(), state);
            Assert.IsTrue(peer.IsControlElement(), state);
            Assert.IsFalse(string.IsNullOrWhiteSpace(peer.GetName()), state + ": the dialog has no name");
            Assert.AreEqual(dialogTitle, peer.GetName(), state + ": the name is not the title");
            Assert.IsTrue(nodes.Any(x => ReferenceEquals(x.Peer, peer) || x.Peer.Equals(peer)), state + ": the dialog is not in the control view");

            // The window behind the dialog is disabled
            Assert.IsFalse(window.FindControl<Grid>("MainContent")!.IsEnabled, state);

            // No two interactive controls of the dialog have the same name
            var inDialog = new List<PeerNode>();
            void Collect(AutomationPeer p)
            {
                foreach (var child in p.GetChildren())
                {
                    if (child.IsControlElement())
                        inDialog.Add(new PeerNode(child, child.GetName() ?? string.Empty, child.GetAutomationControlType(), child.IsEnabled(), 0));
                    Collect(child);
                }
            }
            Collect(peer);
            var twice = inDialog.Where(x => InteractiveTypes.Contains(x.Type) && x.Enabled).GroupBy(x => x.Name).Where(g => g.Count() > 1)
                .Select(g => state + ": '" + g.Key + "' is the name of " + g.Count() + " controls").ToList();
            Assert.AreEqual(0, twice.Count, string.Join("\n", twice));
            return bars.Count;
        }

        private static string TextOf(MainWindow window, string name) =>
            window.GetVisualDescendants().OfType<TextBlock>().First(x => x.Name == name && x.IsEffectivelyVisible).Text!;

        [TestMethod]
        public Task The_window_has_named_scroll_bars_and_no_scroll_bar_buttons_in_the_tree()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                AssertWindowTree(window, "main", null);
                AssertEveryScrollBarIsNamed(window, "main");
                viewModel.SelectedEntry = viewModel.VisibleRows.First(x => x.Name == "Beacon Mail");
                Dispatcher.UIThread.RunJobs();
                AssertWindowTree(window, "main with a selection", null);
                var names = AssertEveryScrollBarIsNamed(window, "main with a selection");
                CollectionAssert.Contains(names, "Programs vertical scroll bar");
                CollectionAssert.Contains(names, "Application details vertical scroll bar");
                CollectionAssert.Contains(names, "Filters and view vertical scroll bar");
            });
        }

        /// <summary>The scroll bars of the window, shown or not, have a name with their region and direction, and the names differ.</summary>
        private static List<string> AssertEveryScrollBarIsNamed(MainWindow window, string state)
        {
            var bars = window.GetVisualDescendants().OfType<ScrollBar>().Where(x => x.IsAttachedToVisualTree()).ToList();
            Assert.IsTrue(bars.Count >= 3, state + ": the window has scroll bars");
            var names = bars.Select(x => AutomationProperties.GetName(x) ?? string.Empty).ToList();
            Assert.IsFalse(names.Any(string.IsNullOrWhiteSpace), state + ": a scroll bar has no name");
            Assert.IsTrue(names.All(x => x.EndsWith(" vertical scroll bar") || x.EndsWith(" horizontal scroll bar")), string.Join(", ", names));
            Assert.AreEqual(names.Count, names.Distinct().Count(), state + ": names twice: " + string.Join(", ", names));
            return names;
        }

        [TestMethod]
        public Task Each_dialog_has_a_name_that_is_its_title_and_a_window_role()
        {
            return RunList(1440, 900, (window, viewModel, _) =>
            {
                void Close()
                {
                    if (viewModel.Dialog.IsOpen) viewModel.Dialog.CloseCommand.Execute(null);
                    if (viewModel.ActiveDialog != null) viewModel.ActiveDialog.CancelCommand.Execute(null);
                    if (viewModel.Flow.IsOpen) viewModel.Flow.CancelCommand.Execute(null);
                    Dispatcher.UIThread.RunJobs();
                }

                try
                {
                    // Help and About
                    viewModel.HelpCommand.Execute(null);
                    Dispatcher.UIThread.RunJobs();
                    AssertWindowTree(window, "help", TextOf(window, "ToolTitle"));
                    Assert.AreEqual("Help", TextOf(window, "ToolTitle"));
                    // The close button of the dialog and the close button of the title bar differ in their names
                    Assert.AreEqual("Close Help", AutomationProperties.GetName(window.FindControl<Button>("ToolCloseButton")!));
                    Close();
                    viewModel.AboutCommand.Execute(null);
                    Dispatcher.UIThread.RunJobs();
                    AssertWindowTree(window, "about", TextOf(window, "ToolTitle"));
                    Close();

                    // Properties of the selected application
                    viewModel.SelectedEntry = viewModel.VisibleRows.First(x => x.Name == "Beacon Mail");
                    Dispatcher.UIThread.RunJobs();
                    viewModel.PropertiesCommand.Execute(null);
                    Dispatcher.UIThread.RunJobs();
                    AssertWindowTree(window, "properties", TextOf(window, "ToolTitle"));
                    Close();

                    // The dialogs of the list
                    viewModel.OpenColumnsCommand.Execute(null);
                    Dispatcher.UIThread.RunJobs();
                    AssertWindowTree(window, "columns", TextOf(window, "ColumnsTitle"));
                    Close();
                    viewModel.OpenAdvancedFilterCommand.Execute(null);
                    Dispatcher.UIThread.RunJobs();
                    AssertWindowTree(window, "filter", TextOf(window, "FilterTitle"));
                    Close();

                    // The uninstall flow: the name follows the title of the step
                    viewModel.SelectedEntry = null;
                    viewModel.VisibleRows[0].IsChecked = true;
                    viewModel.UninstallCommand.Execute(null);
                    Dispatcher.UIThread.RunJobs();
                    AssertWindowTree(window, "uninstall", TextOf(window, "FlowTitle"));
                    Assert.IsTrue(window.FindControl<TextBlock>("FlowTitle")!.IsEffectivelyVisible);
                    Close();
                }
                catch (Exception ex)
                {
                    throw;
                }
                finally
                {
                    Close();
                }
            });
        }
    }
}
