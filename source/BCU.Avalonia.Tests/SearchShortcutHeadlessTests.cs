using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The search box is in the title bar, outside the filter pane, so it is always in the window (upstream
    ///     issue 532). Ctrl+F gives it the focus from each place of the window.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        [TestMethod]
        public Task The_search_box_is_in_the_title_bar_and_shows_when_the_filter_pane_is_hidden()
        {
            return RunDemo(1040, 560, (window, viewModel, _) =>
            {
                var search = window.FindControl<TextBox>("SearchBox")!;
                var pane = window.FindControl<Control>("FilterPane")!;
                Assert.IsFalse(pane.IsVisualAncestorOf(search), "the search box is not part of the filter pane");
                Assert.IsTrue(window.FindControl<Control>("TitleBar")!.IsVisualAncestorOf(search));
                Assert.IsTrue(search.IsEffectivelyVisible);

                viewModel.ShowSettingsPane = false;
                viewModel.ShowToolbar = false;
                viewModel.ShowStatusBar = false;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.IsFalse(pane.IsEffectivelyVisible);
                Assert.IsTrue(search.IsEffectivelyVisible, "the search box stays when the filter pane is hidden");
                Assert.IsTrue(search.Bounds.Width > 100 && search.Bounds.Height > 20);
                var rect = RectIn(window, search);
                Assert.IsTrue(rect.Left >= 0 && rect.Right <= window.Bounds.Width && rect.Top >= 0 && rect.Bottom <= window.Bounds.Height);
            });
        }

        [TestMethod]
        public Task Ctrl_F_gives_the_focus_to_the_search_box_and_selects_its_text_with_the_filter_pane_hidden()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                viewModel.ShowSettingsPane = false;
                viewModel.SearchText = "git";
                Dispatcher.UIThread.RunJobs();
                var search = window.FindControl<TextBox>("SearchBox")!;
                var other = window.FindControl<Button>("ReloadButton")!;
                other.Focus(NavigationMethod.Tab);
                Assert.IsFalse(search.IsFocused);

                window.KeyPressQwerty(PhysicalKey.F, RawInputModifiers.Control);
                Dispatcher.UIThread.RunJobs();

                Assert.IsTrue(search.IsFocused, "Ctrl+F focuses the search box");
                Assert.AreEqual("git", search.SelectedText, "the text is selected, so that the next key replaces it");
            });
        }

        [TestMethod]
        public Task Ctrl_F_does_nothing_while_a_dialog_is_open()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                OpenConfirm(viewModel);
                Dispatcher.UIThread.RunJobs();
                var search = window.FindControl<TextBox>("SearchBox")!;
                Assert.IsTrue(viewModel.IsOverlayOpen);

                window.KeyPressQwerty(PhysicalKey.F, RawInputModifiers.Control);
                Dispatcher.UIThread.RunJobs();

                Assert.IsFalse(search.IsFocused, "the focus stays in the dialog");
            });
        }

        private static Task RunWithStore(BCU.AvaloniaUI.Models.AppSettings saved, System.Action<BCU.AvaloniaUI.Views.MainWindow, BCU.AvaloniaUI.Services.InMemorySettingsStore> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var store = new BCU.AvaloniaUI.Services.InMemorySettingsStore(saved);
                var viewModel = new BCU.AvaloniaUI.ViewModels.MainWindowViewModel(new BCU.AvaloniaUI.Services.FakeApplicationSource(), null, store);
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new BCU.AvaloniaUI.Views.MainWindow { DataContext = viewModel };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    test(window, store);
                }
                finally
                {
                    window.Close();
                }
            }, System.Threading.CancellationToken.None);
        }

        [TestMethod]
        public Task The_window_opens_with_the_saved_size_and_place_and_saves_them_when_it_closes()
        {
            return RunWithStore(new BCU.AvaloniaUI.Models.AppSettings { WindowWidth = 1200, WindowHeight = 700, WindowLeft = 40, WindowTop = 30 }, (window, store) =>
            {
                Assert.IsNotNull(window.Screens?.All, "the headless window has screens");
                Assert.AreEqual(1200d, window.Width);
                Assert.AreEqual(700d, window.Height);
                Assert.AreEqual(new Avalonia.PixelPoint(40, 30), window.Position);

                window.Position = new Avalonia.PixelPoint(80, 60);
                window.Close();
                Assert.AreEqual(80d, store.Settings.WindowLeft);
                Assert.AreEqual(60d, store.Settings.WindowTop);
                Assert.AreEqual(1200d, store.Settings.WindowWidth);
            });
        }

        [TestMethod]
        public Task A_saved_place_off_every_screen_and_a_size_larger_than_the_screen_give_the_default_size_centred()
        {
            return RunWithStore(new BCU.AvaloniaUI.Models.AppSettings { WindowWidth = 9000, WindowHeight = 6000, WindowLeft = 40000, WindowTop = 30000 }, (window, store) =>
            {
                Assert.AreEqual(Avalonia.Controls.WindowStartupLocation.CenterScreen, window.WindowStartupLocation);
                Assert.IsTrue(window.Width <= 1920 && window.Width >= window.MinWidth, "width " + window.Width);
                Assert.IsTrue(window.Height >= window.MinHeight, "height " + window.Height);
                Assert.IsTrue(window.Position.X < 5000 && window.Position.Y < 5000);
            });
        }
    }
}
