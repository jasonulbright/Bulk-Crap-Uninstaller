using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The texts of the window in each language. The satellite files Strings.&lt;culture&gt;.resx hold community text
    ///     of the old window (where it had the same phrase) and machine translation. These tests keep the files
    ///     complete and keep the placeholders, the product names and the key names of the English text.
    /// </summary>
    [TestClass]
    public class StringsTests
    {
        /// <summary>The languages of the old window.</summary>
        internal static readonly string[] Cultures =
        {
            "ar", "cs", "de", "el", "es", "fr", "hu", "id", "it", "ja", "ko", "nl", "pl", "pt-BR", "pt", "ru", "sl", "sv", "tr", "uk", "vi",
            "zh-Hans", "zh-Hant"
        };

        /// <summary>
        ///     Keys that a language leaves out on purpose, so that the text of the parent language or the English text
        ///     shows. The list is empty: each language has every key.
        /// </summary>
        private static readonly string[] InheritedKeys = Array.Empty<string>();

        private static readonly Regex Placeholder = new(@"\{\d+(?:,-?\d+)?(?::[^}]*)?\}", RegexOptions.CultureInvariant);

        /// <summary>Names that stay as they are in each language.</summary>
        private static readonly string[] ProductNames = { "Bulk Crap Uninstaller", "Microsoft", "Windows", "Mica", "winget", "PowerShell" };

        /// <summary>Names of keys of the keyboard. A text that names one shows the same name in each language.</summary>
        private static readonly string[] KeyNames = { "Esc", "F5", "Ctrl+A", "Alt+Enter" };

        /// <summary>The name that a keyboard of a language prints on a key, where it differs from the English name.</summary>
        private static readonly Dictionary<(string Culture, string Key), string> KeyCaps = new()
        {
            [("fr", "Esc")] = "Échap"
        };

        private static Dictionary<string, string> Own(CultureInfo culture)
        {
            // tryParents is false: only the keys that the satellite file has itself
            var set = Strings.ResourceManager.GetResourceSet(culture, true, false);
            Assert.IsNotNull(set, "no satellite resources for " + culture.Name);
            return set!.Cast<DictionaryEntry>().ToDictionary(x => (string)x.Key, x => (string)x.Value!);
        }

        private static Dictionary<string, string> English()
        {
            return Own(CultureInfo.InvariantCulture);
        }

        [TestMethod]
        public void Designer_keys_equal_the_keys_of_the_resx()
        {
            var designer = typeof(Strings).GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(x => x.PropertyType == typeof(string)).Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var resx = English().Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray();
            CollectionAssert.AreEqual(resx, designer);
        }

        [TestMethod]
        public void There_is_a_satellite_for_each_language_of_the_old_window()
        {
            Assert.AreEqual(23, Cultures.Length);
            foreach (var name in Cultures) Assert.IsNotNull(Strings.ResourceManager.GetResourceSet(new CultureInfo(name), true, false), name);
        }

        [TestMethod]
        public void Each_language_has_each_key_or_inherits_it_on_purpose()
        {
            var english = English();
            foreach (var name in Cultures)
            {
                var own = Own(new CultureInfo(name));
                var missing = english.Keys.Except(own.Keys).Except(InheritedKeys).ToList();
                Assert.AreEqual(0, missing.Count, name + " misses " + string.Join(", ", missing.Take(10)));
                var extra = own.Keys.Except(english.Keys).ToList();
                Assert.AreEqual(0, extra.Count, name + " has keys that the English text has not: " + string.Join(", ", extra.Take(10)));
            }
        }

        [TestMethod]
        public void No_text_is_empty()
        {
            foreach (var (name, values) in Cultures.Select(x => (x, Own(new CultureInfo(x)))).Append(("en", English())))
            {
                foreach (var pair in values)
                    Assert.IsFalse(string.IsNullOrWhiteSpace(pair.Value), name + " " + pair.Key + " is empty");
            }
        }

        [TestMethod]
        public void Placeholders_equal_those_of_the_English_text()
        {
            var english = English();
            foreach (var name in Cultures)
            {
                foreach (var pair in Own(new CultureInfo(name)))
                {
                    var expected = Placeholder.Matches(english[pair.Key]).Select(x => x.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
                    var actual = Placeholder.Matches(pair.Value).Select(x => x.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
                    CollectionAssert.AreEqual(expected, actual, name + " " + pair.Key + ": " + pair.Value);
                    // A brace that is not a placeholder breaks string.Format
                    Assert.AreEqual(english[pair.Key].Count(c => c == '{'), pair.Value.Count(c => c == '{'), name + " " + pair.Key);
                    Assert.AreEqual(english[pair.Key].Count(c => c == '}'), pair.Value.Count(c => c == '}'), name + " " + pair.Key);
                }
            }
        }

        /// <summary>
        ///     The texts that show a count, with the index of each count placeholder. The count stands after a colon or in
        ///     parentheses, so that no noun or verb has to agree with it ("1 items", "1 programs run").
        /// </summary>
        private static readonly Dictionary<string, int[]> CountTexts = new()
        {
            ["Status_Selected"] = new[] { 0 },
            ["Leftovers_Removing"] = new[] { 0 },
            ["Details_StartupCount"] = new[] { 0 },
            ["Confirm_ProcessesFound"] = new[] { 0 },
            ["Leftovers_ProcessesFound"] = new[] { 0 },
            ["Stop_Confirm"] = new[] { 0 },
            ["Stop_AllStopped"] = new[] { 0 },
            ["Stop_SomeRemain"] = new[] { 0, 1 },
            ["Export_Done"] = new[] { 0 },
            ["Export_Skipped"] = new[] { 0 },
            ["Export_TooltipChecked"] = new[] { 0 },
            ["Export_TooltipShown"] = new[] { 0 },
            ["Script_Done"] = new[] { 0 },
            ["Properties_Copied"] = new[] { 0 },
            ["SizeMap_Summary"] = new[] { 0, 2 },
            ["RestorePoint_Description"] = new[] { 0 },
            ["Confirm_Start"] = new[] { 0 },
            ["Confirm_StartSimulation"] = new[] { 0 },
            ["Status_Total"] = new[] { 0 },
            ["Leftovers_Selection"] = new[] { 0 },
            ["Leftovers_ConfirmLow"] = new[] { 0 },
            ["SizeMap_SummaryNone"] = new[] { 0 },
            ["Filter_Applied"] = new[] { 0 },
            ["Filter_Opened"] = new[] { 1 },
            ["Script_AboutBatch"] = new[] { 0 },
            ["Script_AboutStore"] = new[] { 0 },
            ["Script_DialogTitleBatchCount"] = new[] { 0 },
            ["Script_DialogTitleStoreCount"] = new[] { 0 },
            ["Easy_Summary"] = new[] { 0, 1 },
            ["Easy_RunSummary"] = new[] { 0, 1 },
            ["Easy_LeftoversHidden"] = new[] { 0 }
        };

        private static bool CountIsNeutral(string text, int index)
        {
            return Regex.IsMatch(text, @"(?:[:：]\s*|[(（])\{" + index + @"\}");
        }

        [TestMethod]
        public void A_text_with_a_count_reads_the_same_for_one_item_in_English()
        {
            var english = English();
            foreach (var pair in CountTexts)
                foreach (var index in pair.Value)
                    Assert.IsTrue(CountIsNeutral(english[pair.Key], index), pair.Key + ": " + english[pair.Key]);
        }

        [TestMethod]
        public void A_text_with_a_count_does_not_agree_with_the_count_in_a_language_that_inflects_the_noun()
        {
            // These languages have no plural form that agrees with a number in a phrase such as "{0} programs".
            // The other languages put the count after a noun that does not change, or use a plural of their own.
            foreach (var name in new[] { "ar", "de", "el", "es", "fr", "it", "nl", "pt", "pt-BR", "sv", "cs", "pl", "ru", "sl", "uk" })
            {
                var own = Own(new CultureInfo(name));
                foreach (var pair in CountTexts)
                    foreach (var index in pair.Value)
                        Assert.IsTrue(CountIsNeutral(own[pair.Key], index), name + " " + pair.Key + ": " + own[pair.Key]);
            }
        }

        [TestMethod]
        public void Each_text_with_a_placeholder_formats_in_each_language()
        {
            var english = English();
            foreach (var name in Cultures)
            {
                var culture = new CultureInfo(name);
                foreach (var pair in Own(culture).Where(x => x.Value.Contains('{')))
                {
                    var count = Placeholder.Matches(english[pair.Key]).Select(x => x.Value).Distinct().Count();
                    var text = string.Format(culture, pair.Value, Enumerable.Range(0, Math.Max(count, 1)).Select(x => (object)(x + 1)).ToArray());
                    Assert.IsFalse(string.IsNullOrWhiteSpace(text), name + " " + pair.Key);
                }
            }
        }

        [TestMethod]
        public void Product_names_and_key_names_stay_as_they_are()
        {
            var english = English();
            var failures = new List<string>();
            foreach (var name in Cultures)
            {
                foreach (var pair in Own(new CultureInfo(name)))
                {
                    foreach (var product in ProductNames.Where(x => english[pair.Key].Contains(x, StringComparison.Ordinal)))
                    {
                        if (!pair.Value.Contains(product, StringComparison.Ordinal)) failures.Add(name + " " + pair.Key + " lost " + product + ": " + pair.Value);
                    }

                    foreach (var key in KeyNames.Where(x => Regex.IsMatch(english[pair.Key], @"\b" + Regex.Escape(x) + @"\b")))
                    {
                        // A key cap has the name of the keyboard of the language, for example Echap on a French keyboard
                        var accepted = new List<string> { key };
                        if (KeyCaps.TryGetValue((name, key), out var cap)) accepted.Add(cap);
                        if (!accepted.Any(x => pair.Value.Contains(x, StringComparison.Ordinal))) failures.Add(name + " " + pair.Key + " lost " + key + ": " + pair.Value);
                    }
                }
            }

            Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));
        }

        [TestMethod]
        public void A_line_break_of_the_English_text_is_kept()
        {
            var english = English();
            foreach (var name in Cultures)
            {
                foreach (var pair in Own(new CultureInfo(name)))
                    Assert.AreEqual(english[pair.Key].Count(c => c == '\n'), pair.Value.Count(c => c == '\n'), name + " " + pair.Key);
            }
        }

        [TestMethod]
        public void A_short_label_of_a_language_stays_short()
        {
            // The filter pane gives a label about 172 pixels. The design page allows 24 characters. The labels of
            // the switches and the column names are short in each language (Chinese, Japanese and Korean letters
            // count twice).
            var failures = new List<string>();
            foreach (var name in Cultures)
            {
                foreach (var pair in Own(new CultureInfo(name)).Where(x => x.Key.StartsWith("Toggle_", StringComparison.Ordinal) && !x.Key.EndsWith("Tooltip", StringComparison.Ordinal)))
                {
                    var width = pair.Value.Sum(c => c >= 0x2E80 ? 2 : 1);
                    if (width > 26) failures.Add(name + " " + pair.Key + " " + width);
                }
            }

            Assert.AreEqual(0, failures.Count, string.Join("; ", failures));
        }

        [TestMethod]
        public void A_state_badge_of_a_row_stays_short()
        {
            // The badge of the certificate column is about 86 pixels wide at 12 pixels. The real font check
            // (No_text_of_the_main_window_is_cut_in_any_language) measures it; this check works with each font.
            var failures = new List<string>();
            var keys = new[] { "Certificate_Verified", "Certificate_Unverified", "Certificate_Unregistered", "Certificate_StoreApp", "Certificate_NoCertificate", "Certificate_CheckFailed" };
            foreach (var name in Cultures)
            {
                var own = Own(new CultureInfo(name));
                foreach (var key in keys)
                {
                    var width = own[key].Sum(c => c >= 0x2E80 ? 2 : 1);
                    if (width > 16) failures.Add(name + " " + key + " " + width);
                }
            }

            Assert.AreEqual(0, failures.Count, string.Join("; ", failures));
        }

        [TestMethod]
        public void The_switch_reads_a_culture_in_two_forms_and_ignores_a_wrong_name()
        {
            Assert.AreEqual("de", UiLanguage.ReadCulture(new[] { "--culture=de" })!.Name);
            Assert.AreEqual("pt-BR", UiLanguage.ReadCulture(new[] { "--sample-data", "--culture", "pt-BR" })!.Name);
            Assert.AreEqual("ja", UiLanguage.ReadCulture(new[] { "--CULTURE=ja" })!.Name);
            Assert.IsNull(UiLanguage.ReadCulture(new[] { "--sample-data" }));
            Assert.IsNull(UiLanguage.ReadCulture(new[] { "--culture" }));
            Assert.IsNull(UiLanguage.ReadCulture(new[] { "--culture=" }));
            Assert.IsNull(UiLanguage.ReadCulture(new[] { "--culture=not a culture!" }));
            // Well formed names with no texts are ignored
            Assert.IsNull(UiLanguage.ReadCulture(new[] { "--culture=xx" }));
            Assert.IsNull(UiLanguage.ReadCulture(new[] { "--culture=qq-ZZ" }));
            // Chinese without a script is Simplified Chinese; a region falls back to its language
            Assert.AreEqual("zh-Hans", UiLanguage.ReadCulture(new[] { "--culture=zh" })!.Name);
            Assert.AreEqual("zh-Hant", UiLanguage.ReadCulture(new[] { "--culture=zh-Hant" })!.Name);
            Assert.AreEqual("de-AT", UiLanguage.ReadCulture(new[] { "--culture=de-AT" })!.Name);
            Assert.AreEqual("en-GB", UiLanguage.ReadCulture(new[] { "--culture=en-GB" })!.Name);
            // The last valid name counts
            Assert.AreEqual("de", UiLanguage.ReadCulture(new[] { "--culture=de", "--culture=zz!" })!.Name);
            Assert.AreEqual("fr", UiLanguage.ReadCulture(new[] { "--culture=de", "--culture", "fr" })!.Name);
            CollectionAssert.AreEqual(Cultures, UiLanguage.Shipped);
        }

        [TestMethod]
        public void The_switch_sets_the_name_for_the_restart_only_for_a_valid_name()
        {
            var previous = CultureInfo.CurrentUICulture;
            var previousDefault = CultureInfo.DefaultThreadCurrentUICulture;
            try
            {
                UiLanguage.ApplySwitch(new[] { "--culture=de" });
                Assert.AreEqual("de", UiLanguage.ExplicitName);
                UiLanguage.ApplySwitch(new[] { "--culture=qq" });
                Assert.IsNull(UiLanguage.ExplicitName);
            }
            finally
            {
                UiLanguage.ApplySwitch(Array.Empty<string>());
                CultureInfo.CurrentUICulture = previous;
                CultureInfo.DefaultThreadCurrentUICulture = previousDefault;
            }
        }

        [TestMethod]
        public void Right_to_left_follows_the_culture()
        {
            Assert.AreEqual(Avalonia.Media.FlowDirection.RightToLeft, UiLanguage.FlowDirectionOf(new CultureInfo("ar")));
            foreach (var name in Cultures.Where(x => x != "ar"))
                Assert.AreEqual(Avalonia.Media.FlowDirection.LeftToRight, UiLanguage.FlowDirectionOf(new CultureInfo(name)), name);
        }

        [TestMethod]
        public void The_text_of_the_property_follows_the_culture_of_the_thread()
        {
            var previous = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo("de");
                Assert.AreEqual(Own(new CultureInfo("de"))["Command_Reload"], Strings.Command_Reload);
                CultureInfo.CurrentUICulture = new CultureInfo("de-AT");
                Assert.AreEqual(Own(new CultureInfo("de"))["Command_Reload"], Strings.Command_Reload);
                CultureInfo.CurrentUICulture = new CultureInfo("zh-CN");
                Assert.AreEqual(Own(new CultureInfo("zh-Hans"))["Command_Reload"], Strings.Command_Reload);
                CultureInfo.CurrentUICulture = new CultureInfo("en-GB");
                Assert.AreEqual(English()["Command_Reload"], Strings.Command_Reload);
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }
    }
}
