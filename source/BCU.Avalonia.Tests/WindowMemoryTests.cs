using System;
using System.IO;
using System.Text.Json;
using Avalonia;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The memory of the size, the place and the state of the main window (upstream issue 567). The file tests
    ///     write only below a fixture folder in the temporary folder. No test reads or writes the settings file of
    ///     the user.
    /// </summary>
    [TestClass]
    public class WindowMemoryTests
    {
        private static readonly string FixtureRoot =
            Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-window-memory", Guid.NewGuid().ToString("N"));

        [ClassCleanup]
        public static void RemoveFixtures()
        {
            if (Directory.Exists(FixtureRoot)) Directory.Delete(FixtureRoot, true);
        }

        private static string NewPath(string name) => Path.Combine(FixtureRoot, name, JsonSettingsStore.FileName);

        private static string WriteFile(string name, string content)
        {
            var path = NewPath(name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            return path;
        }

        private static readonly Size Minimum = new(1040, 560);
        private static readonly Size Design = new(1440, 900);

        // A screen at the left (1920 x 1040 working area, scale 1) and a screen at the right (2560 x 1400, scale 1.5)
        private static readonly ScreenArea Left = new(new PixelRect(0, 0, 1920, 1040), 1);
        private static readonly ScreenArea Right = new(new PixelRect(1920, 0, 2560, 1400), 1.5);

        private static AppSettings Saved(double width, double height, double left, double top, bool maximized = false) => new()
        {
            WindowWidth = width, WindowHeight = height, WindowLeft = left, WindowTop = top, IsMaximized = maximized
        };

        // ---- The settings file ----

        [TestMethod]
        public void The_place_of_the_window_is_saved_and_read_again()
        {
            var path = NewPath("place");
            var store = new JsonSettingsStore(path);

            Assert.IsTrue(store.Save(new AppSettings { WindowWidth = 1300, WindowHeight = 800, WindowLeft = -1500, WindowTop = 40, IsMaximized = true, Theme = ThemeChoice.Dark }));
            var loaded = store.Load();

            Assert.AreEqual(-1500d, loaded.WindowLeft);
            Assert.AreEqual(40d, loaded.WindowTop);
            Assert.AreEqual(1300d, loaded.WindowWidth);
            Assert.IsTrue(loaded.IsMaximized);
            Assert.AreEqual(ThemeChoice.Dark, loaded.Theme);
        }

        [TestMethod]
        public void A_file_of_an_older_version_without_the_place_keeps_every_other_setting()
        {
            var path = WriteFile("older", "{ \"Theme\": \"Light\", \"HideMicrosoft\": true, \"Sort\": \"Size\", \"WindowWidth\": 1200, \"WindowHeight\": 700, \"IsMaximized\": true }");

            var loaded = new JsonSettingsStore(path).Load();

            Assert.IsNull(loaded.WindowLeft);
            Assert.IsNull(loaded.WindowTop);
            Assert.AreEqual(ThemeChoice.Light, loaded.Theme);
            Assert.IsTrue(loaded.HideMicrosoft);
            Assert.AreEqual(SortOrder.Size, loaded.Sort);
            Assert.AreEqual(1200d, loaded.WindowWidth);
            Assert.IsTrue(loaded.IsMaximized);
        }

        [TestMethod]
        [DataRow("\"WindowLeft\": \"far left\"")]
        [DataRow("\"WindowLeft\": { \"x\": 1 }, \"WindowTop\": [1, 2]")]
        [DataRow("\"WindowLeft\": true")]
        [DataRow("\"WindowLeft\": 120")]
        [DataRow("\"WindowLeft\": 99999999, \"WindowTop\": 5")]
        public void A_damaged_place_is_dropped_and_the_other_settings_stay(string place)
        {
            var path = WriteFile("place-bad-" + Guid.NewGuid().ToString("N"), "{ \"Theme\": \"Dark\", \"ShowGroups\": false, " + place + ", \"WindowWidth\": 1300, \"WindowHeight\": 800 }");

            var loaded = new JsonSettingsStore(path).Load();

            Assert.IsNull(loaded.WindowLeft, "one value alone, or a damaged value, is no place");
            Assert.IsNull(loaded.WindowTop);
            Assert.AreEqual(ThemeChoice.Dark, loaded.Theme);
            Assert.IsFalse(loaded.ShowGroups);
            Assert.AreEqual(1300d, loaded.WindowWidth);
        }

        [TestMethod]
        public void The_window_state_is_saved_in_the_store_with_every_other_setting_and_a_bad_place_keeps_the_old_one()
        {
            var store = new InMemorySettingsStore(new AppSettings { Theme = ThemeChoice.Dark, HideMicrosoft = true, WindowLeft = 10, WindowTop = 20, WindowWidth = 1100, WindowHeight = 600 });
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(), null, store);
            Assert.AreEqual(10d, viewModel.WindowLeft);

            viewModel.SetWindowState(1250, 750, false, 300, 200);
            Assert.AreEqual(300d, store.Settings.WindowLeft);
            Assert.AreEqual(200d, store.Settings.WindowTop);
            Assert.AreEqual(1250d, store.Settings.WindowWidth);
            Assert.AreEqual(ThemeChoice.Dark, store.Settings.Theme);
            Assert.IsTrue(store.Settings.HideMicrosoft);

            viewModel.SetWindowState(1250, 750, true, double.NaN, 5);
            Assert.AreEqual(300d, store.Settings.WindowLeft, "a place that is not a number keeps the place before");
            Assert.IsTrue(store.Settings.IsMaximized);

            viewModel.SetWindowState(1250, 750, true);
            Assert.AreEqual(300d, store.Settings.WindowLeft, "a window that has no place keeps the place before");
        }

        [TestMethod]
        public void The_file_of_the_user_is_not_the_default_path_of_these_tests()
        {
            Assert.IsFalse(NewPath("x").StartsWith(Path.GetDirectoryName(JsonSettingsStore.DefaultPath)!, StringComparison.OrdinalIgnoreCase));
        }

        [TestMethod]
        public void The_settings_hold_numbers_for_the_place_and_no_text()
        {
            var json = JsonSerializer.Serialize(new AppSettings { WindowLeft = 5, WindowTop = 6 });
            StringAssert.Contains(json, "\"WindowLeft\":5");
            StringAssert.Contains(json, "\"WindowTop\":6");
        }

        // ---- The check against the screens ----

        [TestMethod]
        public void A_saved_size_and_place_on_a_screen_are_used()
        {
            var result = WindowPlacement.Resolve(Saved(1300, 800, 200, 100), new[] { Left, Right }, Minimum, Design);

            Assert.AreEqual(new Size(1300, 800), result.Size);
            Assert.AreEqual(new PixelPoint(200, 100), result.Position);
            Assert.IsFalse(result.IsMaximized);
        }

        [TestMethod]
        public void A_place_on_the_second_screen_is_used_and_the_size_is_checked_with_the_scale_of_that_screen()
        {
            // 2560 x 1400 pixels at 1.5 hold 1706 x 933 device independent pixels
            var fits = WindowPlacement.Resolve(Saved(1600, 900, 2000, 50), new[] { Left, Right }, Minimum, Design);
            Assert.AreEqual(new PixelPoint(2000, 50), fits.Position);

            var tooLarge = WindowPlacement.Resolve(Saved(1800, 900, 2000, 50), new[] { Left, Right }, Minimum, Design);
            Assert.IsNull(tooLarge.Position);
            Assert.AreEqual(new Size(1440, 900), tooLarge.Size);
        }

        [TestMethod]
        [DataRow(5000, 100)]
        [DataRow(-3000, 100)]
        [DataRow(200, 3000)]
        [DataRow(200, -2000)]
        [DataRow(1900, 100)]
        [DataRow(200, 1030)]
        public void A_place_that_is_off_every_screen_gives_the_default_size_centred(int x, int y)
        {
            var result = WindowPlacement.Resolve(Saved(1300, 800, x, y), new[] { Left }, Minimum, Design);

            Assert.IsNull(result.Position, "no place: the window is centred");
            Assert.AreEqual(new Size(1440, 900), result.Size);
        }

        [TestMethod]
        public void A_place_on_a_screen_that_was_removed_gives_the_default_size_centred()
        {
            var result = WindowPlacement.Resolve(Saved(1300, 800, 2100, 100), new[] { Left }, Minimum, Design);

            Assert.IsNull(result.Position);
            Assert.AreEqual(new Size(1440, 900), result.Size);
        }

        [TestMethod]
        public void A_window_that_is_a_little_off_the_screen_is_used_when_its_title_bar_shows()
        {
            var result = WindowPlacement.Resolve(Saved(1300, 800, -300, 0), new[] { Left }, Minimum, Design);

            Assert.AreEqual(new PixelPoint(-300, 0), result.Position);
        }

        [TestMethod]
        public void A_size_larger_than_the_working_area_gives_the_default_size_centred()
        {
            var result = WindowPlacement.Resolve(Saved(2200, 1300, 0, 0), new[] { Left }, Minimum, Design);

            Assert.IsNull(result.Position);
            Assert.AreEqual(new Size(1440, 900), result.Size);
        }

        [TestMethod]
        public void The_default_size_is_kept_inside_a_small_screen_and_not_below_the_minimum()
        {
            var small = new ScreenArea(new PixelRect(0, 0, 1366, 728), 1);
            var result = WindowPlacement.Resolve(Saved(2000, 2000, 0, 0), new[] { small }, Minimum, Design);

            Assert.IsNull(result.Position);
            Assert.AreEqual(1366d, result.Size!.Value.Width);
            Assert.AreEqual(728d, result.Size.Value.Height);

            var tiny = new ScreenArea(new PixelRect(0, 0, 800, 480), 1);
            var onTiny = WindowPlacement.Resolve(new AppSettings(), new[] { tiny }, Minimum, Design);
            Assert.AreEqual(800d, onTiny.Size!.Value.Width, "the screen is smaller than the minimum size: the screen limits");
        }

        [TestMethod]
        public void A_saved_size_below_the_minimum_is_raised_to_it()
        {
            var result = WindowPlacement.Resolve(Saved(400, 300, 100, 100), new[] { Left }, Minimum, Design);

            Assert.AreEqual(new Size(1040, 560), result.Size);
            Assert.AreEqual(new PixelPoint(100, 100), result.Position);
        }

        [TestMethod]
        public void Nothing_saved_gives_the_size_of_the_design_centred_and_a_maximized_window_stays_maximized()
        {
            var none = WindowPlacement.Resolve(new AppSettings(), new[] { Left }, Minimum, Design);
            Assert.IsNull(none.Position);
            Assert.IsNull(none.Size, "no saved size: the window keeps the size of the design");
            Assert.IsFalse(none.IsMaximized);

            // The window is maximized on a screen that no longer exists: it is maximized, with the default normal size
            var maximized = WindowPlacement.Resolve(Saved(1300, 800, 9000, 9000, true), new[] { Left }, Minimum, Design);
            Assert.IsTrue(maximized.IsMaximized);
            Assert.IsNull(maximized.Position);
        }

        [TestMethod]
        public void A_window_with_no_saved_place_is_checked_against_the_first_screen_which_is_the_primary_one()
        {
            var primary = new ScreenArea(new PixelRect(0, 0, 1366, 728), 1);
            var secondary = new ScreenArea(new PixelRect(1366, 0, 3840, 2100), 1);

            var onSmallPrimary = WindowPlacement.Resolve(new AppSettings(), new[] { primary, secondary }, Minimum, Design);
            Assert.AreEqual(new Size(1366, 728), onSmallPrimary.Size, "the design size does not fit the primary screen");

            var onBigPrimary = WindowPlacement.Resolve(new AppSettings(), new[] { secondary, primary }, Minimum, Design);
            Assert.IsNull(onBigPrimary.Size, "with the big screen first the design size fits");
        }

        [TestMethod]
        public void The_origin_and_the_size_of_a_maximized_window_are_known()
        {
            var screens = new[] { Left };
            Assert.IsTrue(WindowPlacement.LooksLikeMaximizedOrigin(screens, new PixelPoint(-8, -8)));
            Assert.IsFalse(WindowPlacement.LooksLikeMaximizedOrigin(screens, new PixelPoint(300, 200)));
            Assert.IsFalse(WindowPlacement.LooksLikeMaximizedOrigin(screens, new PixelPoint(-300, 0)), "a window that is a little off the screen is a normal place");
            Assert.IsFalse(WindowPlacement.LooksLikeMaximizedOrigin(null, new PixelPoint(-8, -8)));
            Assert.IsTrue(WindowPlacement.LooksLikeMaximizedSize(screens, new PixelPoint(-8, -8), new Size(1920, 1040)));
            Assert.IsFalse(WindowPlacement.LooksLikeMaximizedSize(screens, new PixelPoint(300, 200), new Size(1300, 800)));
        }

        [TestMethod]
        public void Without_a_list_of_screens_the_saved_size_is_used_and_no_place()
        {
            var result = WindowPlacement.Resolve(Saved(1300, 800, 9000, 9000), null, Minimum, Design);

            Assert.AreEqual(new Size(1300, 800), result.Size);
            Assert.IsNull(result.Position);
        }
    }
}
