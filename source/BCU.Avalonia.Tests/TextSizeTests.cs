using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The text size setting (upstream issue 268): the default, the saved value, the view model and the files of the
    ///     levels. The settings tests write only below the fixture folder in the temporary folder, and no test reads or writes
    ///     the settings file of the user.
    /// </summary>
    [TestClass]
    public class TextSizeTests
    {
        private static readonly string FixtureRoot =
            Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-text-size", Guid.NewGuid().ToString("N"));

        [ClassCleanup]
        public static void RemoveFixtures()
        {
            if (Directory.Exists(FixtureRoot)) Directory.Delete(FixtureRoot, true);
        }

        private static string WriteFile(string name, string content)
        {
            var path = Path.Combine(FixtureRoot, name, JsonSettingsStore.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            return path;
        }

        private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

        private static string SourceFile(string relative, [System.Runtime.CompilerServices.CallerFilePath] string thisFile = "")
        {
            return Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "BCU.Avalonia", relative);
        }

        private static Dictionary<string, string> KeysOf(string relative)
        {
            return XDocument.Load(SourceFile(relative)).Root!.Elements()
                .Where(x => x.Attribute(Xaml + "Key") != null)
                .ToDictionary(x => (string)x.Attribute(Xaml + "Key")!, x => x.Value.Trim());
        }

        private static double Value(Dictionary<string, string> keys, string key) => double.Parse(keys[key], CultureInfo.InvariantCulture);

        [TestMethod]
        public void The_default_text_size_is_standard_the_stock_ramp()
        {
            Assert.AreEqual(TextSizeLevel.Standard, new AppSettings().TextSize);
            Assert.AreEqual(0, (int)TextSizeLevel.Standard);
            Assert.AreEqual(TextSizeLevel.Standard, new MainWindowViewModel(new FakeApplicationSource()).TextSize);
            Assert.IsNull(AppTextSize.FileOf(TextSizeLevel.Standard), "Standard has no file: the values are the stock values of Metrics.axaml");
            Assert.IsNull(AppTextSize.ClassOf(TextSizeLevel.Standard));
            Assert.AreEqual(1d, AppTextSize.ScaleOf(TextSizeLevel.Standard));
        }

        [TestMethod]
        public void The_text_size_is_saved_as_text_and_read_back()
        {
            var path = Path.Combine(FixtureRoot, "text-size", JsonSettingsStore.FileName);
            new JsonSettingsStore(path).Save(new AppSettings { TextSize = TextSizeLevel.Largest });

            StringAssert.Contains(File.ReadAllText(path), "\"TextSize\": \"Largest\"");
            Assert.AreEqual(TextSizeLevel.Largest, new JsonSettingsStore(path).Load().TextSize);
        }

        [TestMethod]
        public void A_text_size_that_is_not_a_level_gives_standard_and_keeps_the_other_settings()
        {
            foreach (var text in new[] { "\"Huge\"", "\"\"", "7", "-1", "true", "[1]", "null", "{}" })
            {
                var path = WriteFile("text-size-bad", "{ \"Theme\": \"Dark\", \"TextSize\": " + text + ", \"HideMicrosoft\": true }");

                var loaded = new JsonSettingsStore(path).Load();
                Assert.AreEqual(TextSizeLevel.Standard, loaded.TextSize, text);
                Assert.AreEqual(ThemeChoice.Dark, loaded.Theme, text);
                Assert.IsTrue(loaded.HideMicrosoft, text);
            }

            Assert.AreEqual(TextSizeLevel.Standard, new AppSettings { TextSize = (TextSizeLevel)9 }.Sanitized().TextSize);
            Assert.AreEqual(TextSizeLevel.Larger, new JsonSettingsStore(WriteFile("text-size-case", "{ \"TextSize\": \"larger\" }")).Load().TextSize);
            Assert.AreEqual(TextSizeLevel.Standard, new JsonSettingsStore(WriteFile("text-size-missing", "{ \"Theme\": \"Dark\" }")).Load().TextSize,
                "a file of an older version has no text size");
        }

        [TestMethod]
        public void The_view_model_offers_three_sizes_keeps_the_choice_and_saves_it()
        {
            var store = new InMemorySettingsStore();
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(), null, store);

            CollectionAssert.AreEqual(new[] { Strings.TextSize_Standard, Strings.TextSize_Larger, Strings.TextSize_Largest },
                viewModel.TextSizeOptions.Select(x => x.Label).ToArray());
            Assert.AreEqual(TextSizeLevel.Standard, viewModel.SelectedTextSize.Value);

            var changed = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            viewModel.SelectedTextSize = viewModel.TextSizeOptions[2];
            Assert.AreEqual(TextSizeLevel.Largest, viewModel.TextSize);
            Assert.AreEqual(TextSizeLevel.Largest, store.Load().TextSize);
            CollectionAssert.Contains(changed, nameof(MainWindowViewModel.TextSize));

            // A list control sets null while its items change: the size stays
            viewModel.SelectedTextSize = null!;
            Assert.AreEqual(TextSizeLevel.Largest, viewModel.TextSize);

            // The saved size comes back with the next window
            Assert.AreEqual(TextSizeLevel.Largest, new MainWindowViewModel(new FakeApplicationSource(), null, store).TextSize);
        }

        [TestMethod]
        public void Each_level_file_scales_the_whole_ramp_by_its_percent_and_changes_nothing_else()
        {
            var stock = KeysOf(Path.Combine("Themes", "Fluent2", "Metrics.axaml"));
            var ramp = new[] { "Caption", "Body", "BodyLarge", "Subtitle", "Title" };

            foreach (var (level, file, scale) in new[] { (TextSizeLevel.Larger, "Larger.axaml", 1.15), (TextSizeLevel.Largest, "Largest.axaml", 1.30) })
            {
                Assert.AreEqual(file, AppTextSize.FileOf(level));
                Assert.AreEqual(scale, AppTextSize.ScaleOf(level));
                var keys = KeysOf(Path.Combine("Themes", "TextSize", file));

                // Only the type ramp, the default size of a control and the line of a row: no color, no brush, no radius, no spacing, no height of a control
                foreach (var key in keys.Keys)
                    Assert.IsTrue(key.StartsWith("FontSize", StringComparison.Ordinal) || key.StartsWith("LineHeight", StringComparison.Ordinal)
                                  || key == "ControlContentThemeFontSize" || key == "RowNameLineHeight", file + " has the key " + key);
                foreach (var key in keys.Keys) Assert.IsTrue(stock.ContainsKey(key), file + " has the key " + key + " that Metrics.axaml has not");

                foreach (var name in ramp)
                {
                    var size = Value(keys, "FontSize" + name);
                    var line = Value(keys, "LineHeight" + name);
                    var stockSize = Value(stock, "FontSize" + name);
                    var stockLine = Value(stock, "LineHeight" + name);
                    Assert.AreEqual(stockSize * scale, size, 1.0, file + " FontSize" + name + " is about " + scale * 100 + "% of the stock size");
                    Assert.AreEqual(stockLine * scale, line, 2.0, file + " LineHeight" + name + " follows the ramp");
                    Assert.AreEqual(Math.Floor(size), size, file + " FontSize" + name + " is a whole number");
                    Assert.IsTrue(line > size, file + " LineHeight" + name + " is more than the size");
                    Assert.IsTrue(size >= 12, file + " the smallest text is not below 12");
                }

                Assert.AreEqual(Value(keys, "FontSizeBody"), Value(keys, "ControlContentThemeFontSize"), file);
                // The steps stay in order, so a larger class never has a smaller text than a smaller class
                var sizes = ramp.Select(x => Value(keys, "FontSize" + x)).ToList();
                CollectionAssert.AreEqual(sizes.OrderBy(x => x).ToList(), sizes, file);
            }

            // The Largest ramp is larger than the Larger ramp in each step
            var larger = KeysOf(Path.Combine("Themes", "TextSize", "Larger.axaml"));
            var largest = KeysOf(Path.Combine("Themes", "TextSize", "Largest.axaml"));
            foreach (var name in ramp)
            {
                Assert.IsTrue(Value(larger, "FontSize" + name) > Value(stock, "FontSize" + name), name);
                Assert.IsTrue(Value(largest, "FontSize" + name) > Value(larger, "FontSize" + name), name);
            }
        }

        [TestMethod]
        public void The_settings_pane_texts_exist_in_each_language_with_a_translation()
        {
            var keys = new[] { "Appearance_TextSize", "Appearance_TextSizeTooltip", "TextSize_Standard", "TextSize_Larger", "TextSize_Largest" };
            foreach (var key in keys)
            {
                var english = Strings.ResourceManager.GetString(key, CultureInfo.InvariantCulture);
                Assert.IsFalse(string.IsNullOrWhiteSpace(english), key);
                foreach (var culture in StringsTests.Cultures)
                {
                    var text = Strings.ResourceManager.GetString(key, new CultureInfo(culture));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(text), culture + " " + key);
                    // Each language has its own text (the word "Standard" is the same in some languages)
                    if (key != "TextSize_Standard") Assert.AreNotEqual(english, text, culture + " " + key);
                }
            }
        }
    }
}
