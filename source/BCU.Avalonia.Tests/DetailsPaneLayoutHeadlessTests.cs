using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     DF1: the actions of the details pane stay reachable. The pane scrolls, and at the end of the scroll
    ///     range the last action lies inside the visible part of the pane.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static Task RunScaled(double width, double height, double scale, Action<MainWindow, MainWindowViewModel> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(FakeApplicationSource.CreateDemoData()), new FakeUninstallService());
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel, Width = width * scale, Height = height * scale };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    if (scale != 1)
                    {
                        var content = (Control)window.Content!;
                        window.Content = null;
                        window.Content = new LayoutTransformControl { LayoutTransform = new ScaleTransform(scale, scale), Child = content };
                        Dispatcher.UIThread.RunJobs();
                    }
                    test(window, viewModel);
                }
                finally
                {
                    window.Close();
                    Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Default;
                }
            }, CancellationToken.None);
        }

        private static void CheckDetailsActionsReachable(MainWindow window, MainWindowViewModel viewModel, string appName)
        {
            viewModel.SelectedEntry = viewModel.VisibleRows.First(x => x.Name == appName);
            Dispatcher.UIThread.RunJobs();
            var details = window.FindControl<ScrollViewer>("DetailsView")!;
            Assert.IsTrue(details.IsVisible);
            var actions = window.FindControl<Control>("DetailsActions")!;
            var buttons = actions.GetVisualDescendants().OfType<Button>().ToList();
            Assert.IsTrue(buttons.Count >= 4);

            // The actions are outside the scroll area, below it, and inside the pane: nothing cuts them
            var pane = window.FindControl<Control>("DetailsPane")!;
            var paneBox = new Rect(pane.Bounds.Size);
            var detailsBottom = details.TranslatePoint(new Point(0, details.Bounds.Height), pane)!.Value.Y;
            foreach (var button in buttons.Where(x => x.IsVisible))
            {
                Assert.IsFalse(details.IsVisualAncestorOf(button), button.Name + " is inside the scroll area");
                var origin = button.TranslatePoint(new Point(0, 0), pane)!.Value;
                var box = new Rect(origin, button.Bounds.Size);
                Assert.IsTrue(box.Top >= detailsBottom - 0.5, $"{button.Name} overlaps the scroll area");
                Assert.IsTrue(box.Left >= -0.5 && box.Right <= paneBox.Right + 0.5 && box.Bottom <= paneBox.Bottom + 0.5,
                    $"{button.Name} at {box} lies outside the pane {paneBox}");
            }
            var uninstall = window.FindControl<Button>("UninstallSelectedButton")!;
            var uninstallBox = new Rect(uninstall.TranslatePoint(new Point(0, 0), pane)!.Value, uninstall.Bounds.Size);
            Assert.IsTrue(uninstallBox.Bottom <= paneBox.Bottom + 0.5, "the uninstall button of the pane is cut");
            Assert.IsTrue(uninstallBox.Top >= buttons.Max(x => x.TranslatePoint(new Point(0, x.Bounds.Height), pane)!.Value.Y) - 0.5);

            // The values still have room to scroll in, and the scroll area reaches the end of its content
            Assert.IsTrue(details.Bounds.Height >= 100, $"the scroll area of the values is only {details.Bounds.Height} high");
            var content = (Control)details.Content!;
            Assert.IsTrue(details.Extent.Height >= content.Bounds.Height - 0.5);
            details.Offset = new Vector(0, Math.Max(0, details.Extent.Height - details.Viewport.Height));
            Dispatcher.UIThread.RunJobs();
            var last = window.FindControl<Control>("DetailsValues")!;
            var lastBottom = last.TranslatePoint(new Point(0, last.Bounds.Height), details)!.Value.Y;
            Assert.IsTrue(lastBottom <= details.Bounds.Height + 0.5, "the last value cannot be scrolled into view");
        }

        [TestMethod]
        [DataRow(1440d, 900d, 1d)]
        [DataRow(1440d, 900d, 1.5d)]
        [DataRow(1040d, 560d, 1d)]
        [DataRow(1040d, 560d, 1.5d)]
        public Task Details_actions_are_reachable_for_each_size_and_scale(double width, double height, double scale)
        {
            return RunScaled(width, height, scale, (window, viewModel) =>
            {
                CheckDetailsActionsReachable(window, viewModel, "Beacon Mail");
                var more = viewModel.VisibleRows.First(x => x.Info.ProductCode.Length > 0 && x.Info.CustomNote.Length > 0).Name;
                CheckDetailsActionsReachable(window, viewModel, more);
            });
        }

        [TestMethod]
        public Task The_values_of_the_details_pane_scroll_with_the_keyboard_at_the_smallest_size()
        {
            return RunScaled(1040, 560, 1.5, (window, viewModel) =>
            {
                viewModel.SelectedEntry = viewModel.VisibleRows.First(x => x.Name == "Beacon Mail");
                Dispatcher.UIThread.RunJobs();
                var details = window.FindControl<ScrollViewer>("DetailsView")!;
                Assert.IsTrue(details.Extent.Height > details.Viewport.Height + 1, "the values need a scroll");
                Assert.IsTrue(details.Focusable && details.IsTabStop);
                Assert.IsFalse(string.IsNullOrWhiteSpace(Avalonia.Automation.AutomationProperties.GetName(details)));

                // Tab reaches the scroll area from the row above it in the order of the keys
                var list = window.FindControl<ListBox>("ProgramList")!;
                var reached = false;
                var start = window.GetVisualDescendants().OfType<ListBoxItem>().First(x => x.IsEffectivelyVisible);
                start.Focus();
                for (var i = 0; i < 40 && !reached; i++)
                {
                    window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    reached = details.IsKeyboardFocusWithin && ReferenceEquals(window.FocusManager!.GetFocusedElement(), details);
                }
                Assert.IsTrue(reached, "Tab does not reach the scroll area of the details");

                var before = details.Offset.Y;
                window.KeyPressQwerty(PhysicalKey.PageDown, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(details.Offset.Y > before, "Page down does not scroll");
                var afterPage = details.Offset.Y;
                window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(details.Offset.Y < afterPage, "Arrow up does not scroll");
                window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(afterPage, details.Offset.Y, 0.5);
            });
        }
    }
}
