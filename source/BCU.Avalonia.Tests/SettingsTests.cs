using System;
using System.IO;
using System.Linq;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The saved settings. The file tests write only below the fixture folder in the temporary folder. No
    ///     test reads or writes the settings file of the user.
    /// </summary>
    [TestClass]
    public class SettingsTests
    {
        private static readonly string FixtureRoot =
            Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-settings", Guid.NewGuid().ToString("N"));

        [ClassCleanup]
        public static void RemoveFixtures()
        {
            if (Directory.Exists(FixtureRoot)) Directory.Delete(FixtureRoot, true);
        }

        private static string NewPath(string name)
        {
            return Path.Combine(FixtureRoot, name, JsonSettingsStore.FileName);
        }

        private static string WriteFile(string name, string content)
        {
            var path = NewPath(name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            return path;
        }

        private static readonly AppSettings Changed = new()
        {
            Theme = ThemeChoice.Dark,
            Density = DensityLevel.Comfortable,
            UseMica = false,
            Filter = CertificateState.Unverified,
            HideMicrosoft = true,
            ShowUnregistered = false,
            ShowSystemComponents = true,
            ShowProtected = true,
            ShowTweaks = false,
            ShowStoreApps = false,
            ShowGroups = false,
            Sort = SortOrder.Size,
            ShowSizeMap = true,
            WindowWidth = 1200,
            WindowHeight = 700,
            IsMaximized = true
        };

        // ---- The density of the window ----

        [TestMethod]
        public void The_default_density_is_standard_the_stock_baseline()
        {
            Assert.AreEqual(DensityLevel.Standard, new AppSettings().Density);
            Assert.AreEqual(1, (int)DensityLevel.Standard, "the slider position of Standard");
            Assert.AreEqual(DensityLevel.Standard, new MainWindowViewModel(new FakeApplicationSource()).Density);
        }

        [TestMethod]
        public void The_density_is_saved_as_text_and_read_back()
        {
            var path = NewPath("density");
            new JsonSettingsStore(path).Save(new AppSettings { Density = DensityLevel.Compact });

            StringAssert.Contains(File.ReadAllText(path), "\"Density\": \"Compact\"");
            Assert.AreEqual(DensityLevel.Compact, new JsonSettingsStore(path).Load().Density);
        }

        [TestMethod]
        public void A_density_that_is_not_a_level_gives_standard()
        {
            var path = WriteFile("density-bad", "{ \"Density\": 7 }");

            Assert.AreEqual(DensityLevel.Standard, new JsonSettingsStore(path).Load().Density);
            Assert.AreEqual(DensityLevel.Standard, (new AppSettings { Density = (DensityLevel)9 }).Sanitized().Density);
        }

        [TestMethod]
        public void An_unknown_density_name_gives_standard_and_keeps_the_other_settings()
        {
            foreach (var text in new[] { "\"Huge\"", "\"\"", "-1", "true", "[1]", "null" })
            {
                var path = WriteFile("density-unknown", "{ \"Theme\": \"Dark\", \"Density\": " + text + ", \"HideMicrosoft\": true }");

                var loaded = new JsonSettingsStore(path).Load();
                Assert.AreEqual(DensityLevel.Standard, loaded.Density, text);
                Assert.AreEqual(ThemeChoice.Dark, loaded.Theme, text);
                Assert.IsTrue(loaded.HideMicrosoft, text);
            }

            // A name in other letter case still counts
            Assert.AreEqual(DensityLevel.Comfortable, new JsonSettingsStore(WriteFile("density-case", "{ \"Density\": \"comfortable\" }")).Load().Density);
        }

        [TestMethod]
        public void A_file_without_a_density_gives_standard()
        {
            var path = WriteFile("density-missing", "{ \"Theme\": \"Dark\" }");

            var loaded = new JsonSettingsStore(path).Load();
            Assert.AreEqual(DensityLevel.Standard, loaded.Density);
            Assert.AreEqual(ThemeChoice.Dark, loaded.Theme);
        }

        [TestMethod]
        public void The_view_model_keeps_the_slider_step_and_saves_it()
        {
            var store = new InMemorySettingsStore();
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(), null, store);

            viewModel.DensityStep = 2;
            Assert.AreEqual(DensityLevel.Comfortable, viewModel.Density);
            Assert.AreEqual(DensityLevel.Comfortable, store.Load().Density);
            Assert.AreEqual(Properties.Strings.Density_Comfortable, viewModel.DensityText);

            // A step that is not on the slider changes nothing
            viewModel.DensityStep = 5;
            Assert.AreEqual(2, viewModel.DensityStep);

            // The next start reads the saved level
            Assert.AreEqual(2, new MainWindowViewModel(new FakeApplicationSource(), null, store).DensityStep);
        }

        // ---- The JSON file ----

        [TestMethod]
        public void The_default_file_is_below_the_local_application_data_of_the_user()
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            Assert.AreEqual(Path.Combine(local, "BCU-Avalonia", "settings.json"), JsonSettingsStore.DefaultPath);
            Assert.AreEqual(JsonSettingsStore.DefaultPath, new JsonSettingsStore().Path);
        }

        [TestMethod]
        public void A_missing_file_gives_the_defaults()
        {
            var store = new JsonSettingsStore(NewPath("missing"));

            Assert.AreEqual(new AppSettings(), store.Load());
            Assert.IsFalse(File.Exists(store.Path), "a load must not write the file");
        }

        [TestMethod]
        public void Saved_settings_are_read_back()
        {
            var path = NewPath("round-trip");

            Assert.IsTrue(new JsonSettingsStore(path).Save(Changed));

            Assert.AreEqual(Changed, new JsonSettingsStore(path).Load());
            Assert.IsFalse(File.Exists(path + ".tmp"), "the temporary file stayed");
        }

        [TestMethod]
        public void A_save_replaces_the_file_that_is_there()
        {
            var path = NewPath("replace");
            var store = new JsonSettingsStore(path);

            Assert.IsTrue(store.Save(Changed));
            Assert.IsTrue(store.Save(Changed with { Theme = ThemeChoice.Light, Filter = null }));

            var loaded = store.Load();
            Assert.AreEqual(ThemeChoice.Light, loaded.Theme);
            Assert.IsNull(loaded.Filter);
        }

        [TestMethod]
        public void The_file_names_its_values_as_text()
        {
            var path = NewPath("text");
            new JsonSettingsStore(path).Save(Changed);

            var text = File.ReadAllText(path);

            StringAssert.Contains(text, "\"Theme\": \"Dark\"");
            StringAssert.Contains(text, "\"Filter\": \"Unverified\"");
            StringAssert.Contains(text, "\"Sort\": \"Size\"");
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("not json")]
        [DataRow("{ \"Theme\": ")]
        [DataRow("null")]
        [DataRow("[1, 2, 3]")]
        [DataRow("42")]
        [DataRow("{ \"Theme\": \"Purple\" }")]
        [DataRow("{ \"Theme\": { \"a\": 1 } }")]
        [DataRow("{ \"UseMica\": \"yes\" }")]
        [DataRow("{ \"WindowWidth\": \"wide\" }")]
        [DataRow("{ \"Filter\": \"NoSuchState\" }")]
        public void A_damaged_file_gives_the_defaults(string content)
        {
            var path = WriteFile("damaged-" + Guid.NewGuid().ToString("N"), content);

            Assert.AreEqual(new AppSettings(), new JsonSettingsStore(path).Load());
            Assert.AreEqual(content, File.ReadAllText(path), "a load must not change the file");
        }

        [TestMethod]
        public void A_file_of_binary_data_gives_the_defaults()
        {
            var path = NewPath("binary");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, new byte[] { 0, 159, 146, 150, 255, 254, 0, 0 });

            Assert.AreEqual(new AppSettings(), new JsonSettingsStore(path).Load());
        }

        [TestMethod]
        public void A_file_that_is_too_large_is_not_read()
        {
            var path = WriteFile("large", "{ \"Theme\": \"Dark\", \"Padding\": \"" +
                                          new string('x', (int)JsonSettingsStore.MaximumFileLength) + "\" }");

            Assert.AreEqual(new AppSettings(), new JsonSettingsStore(path).Load());
        }

        [TestMethod]
        public void A_folder_in_the_place_of_the_file_gives_the_defaults_and_a_failed_save()
        {
            var path = NewPath("folder");
            Directory.CreateDirectory(path);
            var store = new JsonSettingsStore(path);

            Assert.AreEqual(new AppSettings(), store.Load());
            Assert.IsFalse(store.Save(Changed));
            Assert.IsTrue(Directory.Exists(path));
        }

        [TestMethod]
        public void Values_out_of_range_get_their_defaults_and_the_other_values_stay()
        {
            var path = WriteFile("range",
                "{ \"Theme\": 99, \"Sort\": -3, \"Filter\": 77, \"WindowWidth\": 5, \"WindowHeight\": 700, \"HideMicrosoft\": true, \"UseMica\": false }");

            var loaded = new JsonSettingsStore(path).Load();

            Assert.AreEqual(ThemeChoice.System, loaded.Theme);
            Assert.AreEqual(SortOrder.Name, loaded.Sort);
            Assert.IsNull(loaded.Filter);
            Assert.IsNull(loaded.WindowWidth);
            Assert.IsNull(loaded.WindowHeight, "one value alone is no size");
            Assert.IsTrue(loaded.HideMicrosoft);
            Assert.IsFalse(loaded.UseMica);
        }

        [TestMethod]
        public void Unknown_properties_are_ignored_and_missing_ones_get_their_defaults()
        {
            var path = WriteFile("partial", "{ \"Theme\": \"Light\", \"SomethingNew\": [1, 2], \"PreCommands\": [\"calc.exe\"] }");

            var loaded = new JsonSettingsStore(path).Load();

            Assert.AreEqual(new AppSettings { Theme = ThemeChoice.Light }, loaded);
        }

        [TestMethod]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        [DataRow(-800d)]
        [DataRow(0d)]
        [DataRow(199d)]
        [DataRow(100000d)]
        public void A_window_size_that_is_not_usable_is_dropped(double width)
        {
            var settings = new AppSettings { WindowWidth = width, WindowHeight = 700 }.Sanitized();

            Assert.IsNull(settings.WindowWidth);
            Assert.IsNull(settings.WindowHeight);
        }

        [TestMethod]
        public void A_save_writes_no_value_that_is_out_of_range()
        {
            var path = NewPath("save-range");
            var store = new JsonSettingsStore(path);

            Assert.IsTrue(store.Save(new AppSettings { Theme = (ThemeChoice)42, WindowWidth = double.NaN, WindowHeight = 500 }));

            Assert.AreEqual(new AppSettings(), store.Load());
        }

        [TestMethod]
        public void The_settings_hold_no_command_and_no_search_text()
        {
            // A command that is read from a file of the user would run with the rights of an elevated program.
            var names = typeof(AppSettings).GetProperties().Select(x => x.Name).ToList();

            Assert.IsFalse(names.Any(x => x.Contains("Command", StringComparison.OrdinalIgnoreCase)), string.Join(", ", names));
            Assert.IsFalse(names.Any(x => x.Contains("Search", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(names.Any(x => x.Contains("Simulate", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(typeof(AppSettings).GetProperties().Any(x => x.PropertyType == typeof(string)), "no free text is saved");
        }

        // ---- The store in memory ----

        [TestMethod]
        public void The_store_in_memory_keeps_the_last_save_and_can_fail()
        {
            var store = new InMemorySettingsStore();
            Assert.AreEqual(new AppSettings(), store.Load());

            Assert.IsTrue(store.Save(Changed));
            Assert.AreEqual(Changed, store.Load());
            Assert.AreEqual(1, store.SaveCount);

            store.FailSaves = true;
            Assert.IsFalse(store.Save(new AppSettings()));
            Assert.AreEqual(Changed, store.Load());
            Assert.AreEqual(1, store.SaveCount);
        }

        // ---- The window ----

        private static MainWindowViewModel Loaded(ISettingsStore store, params ApplicationInfo[] applications)
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(applications), null, store);
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            return viewModel;
        }

        [TestMethod]
        public void The_window_starts_with_the_saved_settings()
        {
            var store = new InMemorySettingsStore(Changed);

            var viewModel = Loaded(store,
                TestData.App("Signed", CertificateState.Verified),
                TestData.App("Small", CertificateState.Unverified, sizeBytes: 10),
                TestData.App("Large", CertificateState.Unverified, sizeBytes: 5000));

            Assert.AreEqual(ThemeChoice.Dark, viewModel.SelectedTheme.Value);
            Assert.IsFalse(viewModel.UseMica);
            Assert.IsTrue(viewModel.Chip(CertificateState.Unverified).IsActive);
            Assert.IsFalse(viewModel.Chip(null).IsActive);
            Assert.IsTrue(viewModel.HideMicrosoft);
            Assert.IsFalse(viewModel.ShowUnregistered);
            Assert.IsTrue(viewModel.ShowSystemComponents);
            Assert.IsTrue(viewModel.ShowProtected);
            Assert.IsFalse(viewModel.ShowTweaks);
            Assert.IsFalse(viewModel.ShowStoreApps);
            Assert.IsFalse(viewModel.ShowGroups);
            Assert.AreEqual(SortOrder.Size, viewModel.SelectedSort.Value);
            Assert.IsTrue(viewModel.ShowSizeMap);
            Assert.AreEqual(1200d, viewModel.WindowWidth);
            Assert.AreEqual(700d, viewModel.WindowHeight);
            Assert.IsTrue(viewModel.IsWindowMaximized);

            // The saved filter and order are in effect for the first list
            CollectionAssert.AreEqual(new[] { "Large", "Small" }, viewModel.Names());
            Assert.AreEqual(Changed, viewModel.CurrentSettings());
        }

        [TestMethod]
        public void Loading_the_settings_and_the_list_saves_nothing()
        {
            var store = new InMemorySettingsStore(Changed);

            var viewModel = Loaded(store, TestData.App("Git"));
            viewModel.SearchText = "git";
            viewModel.SelectAllCommand.Execute(null);

            Assert.AreEqual(0, store.SaveCount);
        }

        [TestMethod]
        public void Each_change_of_a_kept_setting_is_saved_at_once()
        {
            var store = new InMemorySettingsStore();
            var viewModel = Loaded(store, TestData.App("Git", CertificateState.Verified));
            var saves = 0;

            void Expect(Action change, Func<AppSettings, bool> saved, string name)
            {
                change();
                saves++;
                Assert.AreEqual(saves, store.SaveCount, name);
                Assert.IsTrue(saved(store.Settings), name);
            }

            Expect(() => viewModel.SelectedTheme = viewModel.ThemeOptions.Single(x => x.Value == ThemeChoice.Light),
                x => x.Theme == ThemeChoice.Light, "theme");
            Expect(() => viewModel.UseMica = false, x => !x.UseMica, "backdrop");
            Expect(() => viewModel.Chip(CertificateState.Verified).SelectCommand.Execute(null),
                x => x.Filter == CertificateState.Verified, "filter");
            Expect(() => viewModel.HideMicrosoft = true, x => x.HideMicrosoft, "hide Microsoft");
            Expect(() => viewModel.ShowUnregistered = false, x => !x.ShowUnregistered, "unregistered");
            Expect(() => viewModel.ShowSystemComponents = true, x => x.ShowSystemComponents, "system components");
            Expect(() => viewModel.ShowProtected = true, x => x.ShowProtected, "protected");
            Expect(() => viewModel.ShowTweaks = false, x => !x.ShowTweaks, "tweaks");
            Expect(() => viewModel.ShowStoreApps = false, x => !x.ShowStoreApps, "Store apps");
            Expect(() => viewModel.ShowGroups = false, x => !x.ShowGroups, "groups");
            Expect(() => viewModel.SelectedSort = viewModel.SortOptions.Single(x => x.Value == SortOrder.Publisher),
                x => x.Sort == SortOrder.Publisher, "sort");
            Expect(() => viewModel.ShowSizeMap = true, x => x.ShowSizeMap, "size map");
            Expect(() => viewModel.SetWindowState(1000, 640, true),
                x => x.WindowWidth == 1000 && x.WindowHeight == 640 && x.IsMaximized, "window");

            Assert.AreEqual(viewModel.CurrentSettings(), store.Settings);
        }

        [TestMethod]
        public void A_value_that_does_not_change_is_not_saved_again()
        {
            var store = new InMemorySettingsStore();
            var viewModel = Loaded(store, TestData.App("Git"));

            viewModel.UseMica = true;
            viewModel.ShowGroups = true;
            viewModel.SelectedTheme = viewModel.ThemeOptions[0];
            viewModel.SelectedSort = viewModel.SortOptions[0];
            viewModel.Chip(null).SelectCommand.Execute(null);
            viewModel.SelectedTheme = null!;
            viewModel.SelectedSort = null!;

            Assert.AreEqual(0, store.SaveCount);
        }

        [TestMethod]
        public void A_window_size_that_is_not_usable_keeps_the_saved_size()
        {
            var store = new InMemorySettingsStore(new AppSettings { WindowWidth = 1200, WindowHeight = 700 });
            var viewModel = Loaded(store);

            viewModel.SetWindowState(double.NaN, 0, false);

            Assert.AreEqual(1200d, store.Settings.WindowWidth);
            Assert.AreEqual(700d, store.Settings.WindowHeight);
            Assert.IsFalse(store.Settings.IsMaximized);
        }

        [TestMethod]
        public void A_store_that_can_not_save_does_not_stop_the_window()
        {
            var store = new InMemorySettingsStore { FailSaves = true };
            var viewModel = Loaded(store, TestData.App("Git"));

            viewModel.HideMicrosoft = true;
            viewModel.ShowGroups = false;

            Assert.IsTrue(viewModel.HideMicrosoft);
            Assert.IsFalse(viewModel.SaveSettings());
            Assert.AreEqual(new AppSettings(), store.Settings);
        }

        [TestMethod]
        public void A_window_without_a_store_keeps_no_settings()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"));

            viewModel.HideMicrosoft = true;

            Assert.IsFalse(viewModel.SaveSettings());
            Assert.AreEqual(new AppSettings { HideMicrosoft = true }, viewModel.CurrentSettings());
        }

        [TestMethod]
        public void The_window_uses_the_file_store_from_the_first_start_to_the_next()
        {
            var path = NewPath("window");
            var first = Loaded(new JsonSettingsStore(path), TestData.App("Git"));
            Assert.IsFalse(File.Exists(path), "the first start wrote a file before any change");

            first.SelectedTheme = first.ThemeOptions.Single(x => x.Value == ThemeChoice.Dark);
            first.ShowSizeMap = true;
            first.SetWindowState(1111, 666, false);

            var second = Loaded(new JsonSettingsStore(path), TestData.App("Git"));

            Assert.AreEqual(ThemeChoice.Dark, second.SelectedTheme.Value);
            Assert.IsTrue(second.ShowSizeMap);
            Assert.AreEqual(1111d, second.WindowWidth);
            Assert.AreEqual(666d, second.WindowHeight);
        }

        [TestMethod]
        public void A_damaged_file_gives_a_window_with_the_defaults_and_the_next_change_repairs_the_file()
        {
            var path = WriteFile("repair", "{{{ not json");

            var viewModel = Loaded(new JsonSettingsStore(path), TestData.App("Git"));
            Assert.AreEqual(new AppSettings(), viewModel.CurrentSettings());

            viewModel.UseMica = false;

            Assert.AreEqual(new AppSettings { UseMica = false }, new JsonSettingsStore(path).Load());
        }
    }
}
