using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;
using Microsoft.Win32;
using System.Text.Json;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     The support link and the update link of an application (the HelpLink and URLUpdateInfo values of its
    ///     uninstall key): the entry keeps them, "list --fields" writes them, and a missing value is empty.
    /// </summary>
    [TestClass]
    public class ConsoleLinkFieldsTests
    {
        private static ApplicationUninstallerEntry Entry(string support, string update) => new()
        {
            DisplayName = "Contoso Editor",
            AboutUrl = "https://contoso.example/",
            SupportLink = support,
            UpdateLink = update
        };

        [TestMethod]
        public void AllFields_NamesTheSupportAndTheUpdateLink()
        {
            var all = FieldSelection.AllFields().ToList();

            CollectionAssert.Contains(all, "SupportLink");
            CollectionAssert.Contains(all, "UpdateLink");
            // The links are written after the fields of older versions, so a script that reads the columns by position still finds the old ones
            // The estimate of the last use follows them, as the last field
            Assert.AreEqual(all.Count - 3, all.IndexOf("SupportLink"));
            Assert.AreEqual(all.Count - 2, all.IndexOf("UpdateLink"));
            Assert.AreEqual(all.Count - 1, all.IndexOf("LastUsedEstimate"));
            Assert.IsTrue(all.IndexOf("AboutUrl") < all.IndexOf("SupportLink"));
        }

        [TestMethod]
        public void Fields_AcceptTheNamesInAnyLetterCase()
        {
            Assert.IsTrue(FieldSelection.TryResolve("name,supportlink,UPDATELINK", out var fields, out var error), error);

            CollectionAssert.AreEqual(new[] { "DisplayName", "SupportLink", "UpdateLink" }, fields);
        }

        [TestMethod]
        public void Text_Json_AndCsv_WriteTheTwoLinks()
        {
            var entries = new[]
            {
                Entry("https://support.contoso.example/help", "https://contoso.example/update?id=7"),
                Entry(null, null)
            };
            var fields = new[] { "DisplayName", "SupportLink", "UpdateLink" };

            var text = FieldSelection.ToText(FieldSelection.Project(entries, fields), fields).ToList();
            Assert.AreEqual("DisplayName\tSupportLink\tUpdateLink", text[0]);
            Assert.AreEqual("Contoso Editor\thttps://support.contoso.example/help\thttps://contoso.example/update?id=7", text[1]);
            Assert.AreEqual("Contoso Editor\t\t", text[2], "an application with no link has empty cells");

            var csv = FieldSelection.ToCsv(FieldSelection.Project(entries, fields), fields).ToList();
            Assert.AreEqual("Contoso Editor,https://support.contoso.example/help,https://contoso.example/update?id=7", csv[1]);
            Assert.AreEqual("Contoso Editor,,", csv[2]);

            var json = JsonSerializer.SerializeToElement(FieldSelection.Project(entries, fields));
            Assert.AreEqual("https://support.contoso.example/help", json[0].GetProperty("SupportLink").GetString());
            Assert.AreEqual(JsonValueKind.Null, json[1].GetProperty("UpdateLink").ValueKind);
        }

        [TestMethod]
        public void TheLinksAreInTheJsonModelOfTheListCommand()
        {
            var model = JsonSerializer.SerializeToElement(FieldSelection.Model(new[] { Entry("https://s.example/", "https://u.example/") }));

            Assert.AreEqual("https://s.example/", model[0].GetProperty("SupportLink").GetString());
            Assert.AreEqual("https://u.example/", model[0].GetProperty("UpdateLink").GetString());
            Assert.AreEqual("https://contoso.example/", model[0].GetProperty("AboutUrl").GetString(), "the website value is unchanged");
        }

        [TestMethod]
        [DataRow("  https://support.example/help \t", "https://support.example/help")]
        [DataRow("https://support.example/help", "https://support.example/help")]
        [DataRow("   ", null)]
        [DataRow("", null)]
        [DataRow(null, null)]
        public void TheRegistryValueIsKeptWithoutTheWhiteSpaceAroundIt(string value, string expected)
        {
            Assert.AreEqual(expected, RegistryFactory.CleanLink(value));
        }

        [TestMethod]
        public void TheLinksAreReadFromTheHelpLinkAndUrlUpdateInfoValues_AndTheWebsiteStaysTheFirstOfThreeValues()
        {
            Assert.AreEqual("HelpLink", RegistryFactory.RegistryNameHelpLink);
            Assert.AreEqual("URLUpdateInfo", RegistryFactory.RegistryNameUrlUpdateInfo);
            // The Windows Forms window reads the website from the same three values in the same order as before
            CollectionAssert.AreEqual(new[] { "URLInfoAbout", "URLUpdateInfo", "HelpLink" }, RegistryFactory.RegistryNamesOfUrlSources.ToArray());
        }

        [TestMethod]
        public void TheNewPropertiesAreNotComparisonTargets_SoTheWindowsFormsMergeDoesNotChange()
        {
            foreach (var name in new[] { nameof(ApplicationUninstallerEntry.SupportLink), nameof(ApplicationUninstallerEntry.UpdateLink),
                         nameof(ApplicationUninstallerEntry.LastUsedEstimate), nameof(ApplicationUninstallerEntry.LastUsedSource) })
            {
                var property = typeof(ApplicationUninstallerEntry).GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
                // The attribute is internal, so the test matches its name
                Assert.AreEqual(0, property.GetCustomAttributes(true).Count(x => x.GetType().Name == "ComparisonTargetAttribute"), name);
            }
        }

        // ---- The icon value of the registry ----

        private static ApplicationUninstallerEntry ReadEntry(string displayIcon)
        {
            var name = @"Software\BCU-test-" + Guid.NewGuid().ToString("N");
            using var key = Registry.CurrentUser.CreateSubKey(name);
            try
            {
                key!.SetValue("DisplayName", "Icon test");
                key.SetValue("DisplayIcon", displayIcon);
                key.SetValue("HelpLink", "  https://support.example/help  ");
                key.SetValue("URLUpdateInfo", "   ");
                return RegistryFactory.GetBasicInformation(key);
            }
            finally
            {
                Registry.CurrentUser.DeleteSubKeyTree(name, false);
            }
        }

        [TestMethod]
        [DataRow(@"C:\App\app.exe,1", @"C:\App\app.exe,1")]
        [DataRow(@"C:\App\app.exe,-5", @"C:\App\app.exe,-5")]
        [DataRow("\"C:\\App\\app.exe\",2", "\"C:\\App\\app.exe\",2")]
        [DataRow(@"%SystemRoot%\system32\x.dll,3", @"%SystemRoot%\system32\x.dll,3")]
        [DataRow(@"C:\App\app.exe", @"C:\App\app.exe")]
        public void TheRegistryReaderKeepsTheIndexOfTheIcon_WhichTheSetterOfDisplayIconCuts(string value, string expectedRaw)
        {
            var entry = ReadEntry(value);

            Assert.AreEqual(expectedRaw, entry.DisplayIconRaw, "the value of the registry as it is");
            if (value.Contains(','))
            {
                Assert.IsFalse(entry.DisplayIcon.Contains(','), "the setter keeps only the file name: " + entry.DisplayIcon);
                Assert.AreNotEqual(entry.DisplayIconRaw, entry.DisplayIcon);
            }
            Assert.AreEqual("https://support.example/help", entry.SupportLink, "the link is trimmed");
            Assert.IsNull(entry.UpdateLink, "a value of spaces is no link");
        }

        // ---- The Windows Forms program does not change ----

        private static readonly string[] NewNames = { "SupportLink", "UpdateLink", "DisplayIconRaw", "LastUsedEstimate", "LastUsedSource" };

        [TestMethod]
        public void TheNewPropertiesAreNotPublic_SoThePublicReflectionOfTheWindowsFormsProgramDoesNotSeeThem()
        {
            // The properties dialog (AppPropertiesGatherer), the copy to the clipboard (ClipboardCopyItem), the export and the
            // cache in XML and the script factory all list the public instance properties
            var names = typeof(ApplicationUninstallerEntry).GetProperties(BindingFlags.Instance | BindingFlags.Public).Select(x => x.Name).ToList();
            foreach (var name in NewNames) CollectionAssert.DoesNotContain(names, name);

            // The entry still has them, for the code that has access
            var all = typeof(ApplicationUninstallerEntry).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Select(x => x.Name).ToList();
            foreach (var name in NewNames) CollectionAssert.Contains(all, name);
        }

        [TestMethod]
        public void ThePropertiesDialogListsTheSameRows_WithAndWithoutTheLinks()
        {
            var plain = new ApplicationUninstallerEntry { DisplayName = "Contoso Editor", AboutUrl = "https://contoso.example/" };
            var withLinks = new ApplicationUninstallerEntry
            {
                DisplayName = "Contoso Editor", AboutUrl = "https://contoso.example/",
                SupportLink = "https://support.example/", UpdateLink = "https://update.example/", DisplayIconRaw = @"C:\App\app.exe,1"
            };
            var text = new AppPropertiesText();

            var before = AppPropertiesGatherer.GetInfo(plain, InfoType.Overview, text).Rows.Cast<DataRow>().Select(x => x[0] + "=" + x[1]).ToList();
            var after = AppPropertiesGatherer.GetInfo(withLinks, InfoType.Overview, text).Rows.Cast<DataRow>().Select(x => x[0] + "=" + x[1]).ToList();

            CollectionAssert.AreEqual(before, after);
            Assert.IsTrue(before.Count > 3, "the dialog lists the values that the entry has");
            Assert.IsFalse(after.Any(x => x.Contains("support.example") || x.Contains("update.example") || x.Contains("app.exe,1")));
        }

        [TestMethod]
        public void TheXmlExportAndTheXmlCacheAreTheSame_WithAndWithoutTheLinks()
        {
            ApplicationUninstallerEntry Make(bool links)
            {
                var entry = new ApplicationUninstallerEntry { DisplayName = "Contoso Editor", AboutUrl = "https://contoso.example/", Publisher = "Contoso" };
                if (links)
                {
                    entry.SupportLink = "https://support.example/";
                    entry.UpdateLink = "https://update.example/";
                    entry.DisplayIconRaw = @"C:\App\app.exe,1";
                    entry.LastUsedEstimate = new DateTime(2026, 12, 1, 8, 30, 0, DateTimeKind.Utc);
                    entry.LastUsedSource = LastUsedSource.UserAssistPath;
                }
                return entry;
            }

            var export = ApplicationEntrySerializer.SerializeApplicationEntriesToXml(new[] { Make(false) });
            var exportWith = ApplicationEntrySerializer.SerializeApplicationEntriesToXml(new[] { Make(true) });
            Assert.AreEqual(export, exportWith);
            foreach (var name in NewNames) Assert.IsFalse(exportWith.Contains(name, StringComparison.Ordinal), name);

            // The cache writes an entry with the default serializer of the type
            string Cache(ApplicationUninstallerEntry entry)
            {
                using var writer = new StringWriter();
                new XmlSerializer(typeof(ApplicationUninstallerEntry)).Serialize(writer, entry);
                return writer.ToString();
            }

            Assert.AreEqual(Cache(Make(false)), Cache(Make(true)));

            // The JSON model of the console is the one place that writes the links
            var json = JsonSerializer.Serialize(ApplicationEntrySerializer.ToJsonModel(new[] { Make(true) }));
            StringAssert.Contains(json, "https://support.example/");
        }
    }
}
