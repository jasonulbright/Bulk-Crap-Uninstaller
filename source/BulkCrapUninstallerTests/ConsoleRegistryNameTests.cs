using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     The name of a registered application can be replaced by a longer name from its program files when the
    ///     scan results are merged. The name in the uninstall key must still select the application.
    ///     The entries are built in code. Nothing here scans the machine.
    /// </summary>
    [TestClass]
    public class ConsoleRegistryNameTests
    {
        private const string Root = @"C:\BcuTestPf";

        private static ApplicationUninstallerEntry Registered(string registryName)
        {
            var entry = new ApplicationUninstallerEntry
            {
                RegistryKeyName = "ContosoSoft Contoso-Browser",
                Publisher = "Contoso Software Inc",
                IsRegistered = true,
                UninstallString = "\"" + Root + @"\ContosoSoft\Contoso-Browser\Application\1.2.3\Installer\setup.exe"" --uninstall --system-level"
            };
            RegistryFactory.SetDisplayName(entry, registryName);
            return entry;
        }

        // What the folder scan makes of the product folder: the name comes from the version data of the main program
        private static ApplicationUninstallerEntry FromFolder() => new()
        {
            DisplayName = "Contoso Browser",
            InstallLocation = Root + @"\ContosoSoft\Contoso-Browser",
            IsOrphaned = true,
            UninstallerKind = UninstallerType.SimpleDelete
        };

        private static ApplicationUninstallerEntry Merged()
        {
            var entries = new List<ApplicationUninstallerEntry> { Registered("Contoso") };
            ApplicationUninstallerFactory.MergeResults(entries, new List<ApplicationUninstallerEntry> { FromFolder() }, null);
            Assert.HasCount(1, entries);
            return entries[0];
        }

        private static AppFilter Filter(params string[] args)
        {
            var parsed = ArgumentParser.Parse(new[] { "uninstall" }.Concat(args).ToArray());
            Assert.IsTrue(parsed.IsValid, parsed.Error);
            Assert.IsTrue(AppFilter.TryCreate(parsed, out var filter, out var error), error);
            return filter;
        }

        [TestMethod]
        public void SetDisplayName_KeepsTheRegistryName()
        {
            var entry = Registered("Contoso");

            Assert.AreEqual("Contoso", entry.DisplayName);
            Assert.AreEqual("Contoso", entry.RegistryDisplayName);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("  ")]
        public void SetDisplayName_NoValue_GivesNoRegistryName(string value)
        {
            Assert.IsNull(Registered(value).RegistryDisplayName);
        }

        [TestMethod]
        public void Merge_LongerNameFromTheFolderIsListed_RegistryNameIsKept()
        {
            var merged = Merged();

            Assert.AreEqual("Contoso Browser", merged.DisplayName);
            Assert.AreEqual("Contoso", merged.RegistryDisplayName);
        }

        [TestMethod]
        public void Merge_RegistryNameOfAnotherEntryIsNotCopied()
        {
            var registered = Registered(null);
            var other = FromFolder();
            other.RegistryDisplayName = "Name of another key";

            ApplicationUninstallerFactory.MergeResults(new List<ApplicationUninstallerEntry> { registered },
                new List<ApplicationUninstallerEntry> { other }, null);

            Assert.IsNull(registered.RegistryDisplayName);
        }

        [TestMethod]
        public void NameExact_RegistryName_SelectsTheMergedEntry()
        {
            Assert.IsTrue(Filter("--name", "Contoso", "--exact").Matches(Merged()));
        }

        [TestMethod]
        public void NameExact_ListedName_SelectsTheMergedEntry()
        {
            Assert.IsTrue(Filter("--name", "contoso browser", "--exact").Matches(Merged()));
        }

        [TestMethod]
        public void NameExact_OtherText_DoesNotSelect()
        {
            Assert.IsFalse(Filter("--name", "Contoso B", "--exact").Matches(Merged()));
            Assert.IsFalse(Filter("--name", "Browser", "--exact").Matches(Merged()));
        }

        [TestMethod]
        public void NameContains_TextOnlyInTheRegistryName_Selects()
        {
            var entry = Registered("Contoso (system)");
            entry.DisplayName = "Contoso Browser";

            Assert.IsTrue(Filter("--name", "(SYSTEM)").Matches(entry));
            Assert.IsFalse(Filter("--name", "Fabrikam").Matches(entry));
        }

        [TestMethod]
        public void Regex_RegistryName_Selects()
        {
            var merged = Merged();

            Assert.IsTrue(Filter("--regex", "^Contoso$").Matches(merged));
            Assert.IsTrue(Filter("--regex", "^Contoso Browser$").Matches(merged));
            Assert.IsFalse(Filter("--regex", "^Browser").Matches(merged));
        }

        [TestMethod]
        public void Regex_EntryWithoutRegistryName_IsComparedWithTheListedNameOnly()
        {
            var entry = FromFolder();

            Assert.IsFalse(Filter("--regex", "^$").Matches(entry));
            Assert.IsTrue(Filter("--regex", "Browser$").Matches(entry));
        }

        [TestMethod]
        public void Selection_RegistryNameExact_IsOneMatchAmongSimilarNames()
        {
            var other = Registered("Contoso Browser Beta");
            other.RegistryKeyName = "ContosoSoft Contoso-Browser-Beta";
            var apps = new List<ApplicationUninstallerEntry> { Merged(), other };

            var matched = Filter("--name", "Contoso", "--exact").Apply(apps).ToList();

            Assert.HasCount(1, matched);
            Assert.AreEqual("Contoso Browser", matched[0].DisplayName);
            Assert.IsNull(ExitCodes.ForSelection(matched.Count, true));
            Assert.AreEqual(ExitCodes.NoMatch, ExitCodes.ForSelection(Filter("--name", "Fabrikam", "--exact").Apply(apps).Count(), true));
        }

        [TestMethod]
        public void JsonModel_HasTheRegistryName()
        {
            var json = JsonSerializer.SerializeToElement(ApplicationEntrySerializer.ToJsonModel(new[] { Merged() }))[0];

            Assert.AreEqual("Contoso Browser", json.GetProperty("DisplayName").GetString());
            Assert.AreEqual("Contoso", json.GetProperty("RegistryDisplayName").GetString());
        }

        [TestMethod]
        public void Fields_RegistryDisplayName_IsAValidField()
        {
            Assert.IsTrue(FieldSelection.TryResolve("name,RegistryDisplayName", out var fields, out var error), error);
            CollectionAssert.AreEqual(new[] { "DisplayName", "RegistryDisplayName" }, fields);
        }

        [TestMethod]
        public void InstalledIndex_KnowsTheRegistryName()
        {
            var entry = Registered("Contoso");
            entry.DisplayName = "Fabrikam Navigator";
            entry.Publisher = "Fabrikam";
            entry.UninstallString = null;

            Assert.AreSame(entry, new InstalledIndex(new[] { entry }).FindOwner("Contoso", false));
        }
    }
}
