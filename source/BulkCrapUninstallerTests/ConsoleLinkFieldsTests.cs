using System.Linq;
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
            // The links are written after the website, so a script that reads the columns by position still finds the old ones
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
            foreach (var name in new[] { nameof(ApplicationUninstallerEntry.SupportLink), nameof(ApplicationUninstallerEntry.UpdateLink) })
            {
                var property = typeof(ApplicationUninstallerEntry).GetProperty(name)!;
                // The attribute is internal, so the test matches its name
                Assert.AreEqual(0, property.GetCustomAttributes(true).Count(x => x.GetType().Name == "ComparisonTargetAttribute"), name);
            }
        }
    }
}
