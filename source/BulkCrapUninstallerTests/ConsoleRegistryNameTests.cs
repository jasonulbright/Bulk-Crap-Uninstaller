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

        private static string[] Selected(AppFilter filter, params ApplicationUninstallerEntry[] apps) =>
            filter.Apply(apps).Select(x => x.RegistryKeyName).ToArray();

        // Listed as "Contoso", like its uninstall key
        private static ApplicationUninstallerEntry ListedContoso()
        {
            var entry = Registered("Contoso");
            entry.RegistryKeyName = "Contoso";
            entry.UninstallString = null;
            return entry;
        }

        // Listed under another name than the "Contoso" of its uninstall key
        private static ApplicationUninstallerEntry RenamedContoso(string listedName, string keyName)
        {
            var entry = Registered("Contoso");
            entry.DisplayName = listedName;
            entry.RegistryKeyName = keyName;
            entry.UninstallString = null;
            return entry;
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
            var matched = Filter("--name", "Contoso", "--exact").Apply(new[] { Merged() }).ToList();

            Assert.HasCount(1, matched);
            Assert.IsNull(ExitCodes.ForSelection(matched.Count, true));
        }

        [TestMethod]
        public void NameExact_ListedName_SelectsTheMergedEntry()
        {
            Assert.HasCount(1, Filter("--name", "contoso browser", "--exact").Apply(new[] { Merged() }).ToList());
        }

        [TestMethod]
        public void NameExact_OtherText_DoesNotSelect()
        {
            Assert.IsEmpty(Filter("--name", "Contoso B", "--exact").Apply(new[] { Merged() }).ToList());
            Assert.IsEmpty(Filter("--name", "Browser", "--exact").Apply(new[] { Merged() }).ToList());
        }

        [TestMethod]
        public void NameContains_TextOnlyInTheRegistryName_Selects()
        {
            var entry = Registered("Contoso (system)");
            entry.DisplayName = "Contoso Browser";

            Assert.HasCount(1, Filter("--name", "(SYSTEM)").Apply(new[] { entry }).ToList());
            Assert.IsEmpty(Filter("--name", "Fabrikam").Apply(new[] { entry }).ToList());
        }

        [TestMethod]
        public void Regex_ComparesTheListedNameOnly()
        {
            var apps = new[] { Merged() };

            Assert.IsEmpty(Filter("--regex", "^Contoso$").Apply(apps).ToList());
            Assert.HasCount(1, Filter("--regex", "^Contoso Browser$").Apply(apps).ToList());
            Assert.IsEmpty(Filter("--regex", "^Browser").Apply(apps).ToList());
        }

        [TestMethod]
        public void Regex_NegativePattern_IsNotWidenedByTheRegistryName()
        {
            // The registry name "Contoso" has no "Browser" in it, the listed name has
            Assert.IsEmpty(Filter("--regex", "^(?!.*Browser)").Apply(new[] { Merged() }).ToList());
        }

        [TestMethod]
        public void Regex_WithName_RegistryNameIsUsedForTheNameOnly()
        {
            var apps = new[] { Merged() };

            Assert.HasCount(1, Filter("--name", "Contoso", "--exact", "--regex", "Browser$").Apply(apps).ToList());
            Assert.IsEmpty(Filter("--name", "Contoso", "--exact", "--regex", "^Contoso$").Apply(apps).ToList());
        }

        [TestMethod]
        public void NameExact_ListedNameOfAnotherEntryMatches_RegistryNameIsNotUsed()
        {
            var matched = Selected(Filter("--name", "Contoso", "--exact"), Merged(), ListedContoso());

            CollectionAssert.AreEqual(new[] { "Contoso" }, matched);
        }

        [TestMethod]
        public void NameContains_ListedNameOfAnotherEntryMatches_RegistryNameIsNotUsed()
        {
            var matched = Selected(Filter("--name", "contoso"), RenamedContoso("Fabrikam Navigator", "Renamed"), ListedContoso());

            CollectionAssert.AreEqual(new[] { "Contoso" }, matched);
        }

        [TestMethod]
        public void Name_ListedNameMatchesAnEntryThatAnotherOptionExcludes_RegistryNameIsNotUsed()
        {
            var listed = ListedContoso();
            listed.Publisher = "Fabrikam";
            var renamed = RenamedContoso("Fabrikam Navigator", "Renamed");

            // The listed name finds an entry, the publisher excludes it: nothing is selected, as before
            Assert.IsEmpty(Selected(Filter("--name", "Contoso", "--exact", "--publisher", "Contoso Software Inc"), renamed, listed));
            CollectionAssert.AreEqual(new[] { "Contoso" },
                Selected(Filter("--name", "Contoso", "--exact", "--publisher", "Fabrikam"), renamed, listed));
        }

        [TestMethod]
        public void Name_RegistryName_OtherOptionsStillApply()
        {
            var renamed = RenamedContoso("Fabrikam Navigator", "Renamed");

            CollectionAssert.AreEqual(new[] { "Renamed" },
                Selected(Filter("--name", "Contoso", "--exact", "--publisher", "Contoso Software Inc"), renamed));
            Assert.IsEmpty(Selected(Filter("--name", "Contoso", "--exact", "--publisher", "Fabrikam"), renamed));
        }

        [TestMethod]
        public void Name_NoEntryMatchesByEitherName_SelectsNothing()
        {
            var matched = Filter("--name", "Northwind", "--exact").Apply(new[] { Merged(), ListedContoso() }).ToList();

            Assert.IsEmpty(matched);
            Assert.AreEqual(ExitCodes.NoMatch, ExitCodes.ForSelection(matched.Count, true));
        }

        [TestMethod]
        public void Name_TwoEntriesMatchByRegistryNameOnly_IsAmbiguous()
        {
            var matched = Selected(Filter("--name", "Contoso", "--exact"),
                RenamedContoso("Fabrikam Navigator", "One"), RenamedContoso("Fabrikam Reader", "Two"));

            CollectionAssert.AreEqual(new[] { "One", "Two" }, matched);
            Assert.AreEqual(ExitCodes.AmbiguousMatch, ExitCodes.ForSelection(matched.Length, true));
            Assert.IsNull(ExitCodes.ForSelection(matched.Length, false));
        }

        [TestMethod]
        public void Name_TwoEntriesMatchByListedName_IsAmbiguousAsBefore()
        {
            var matched = Selected(Filter("--name", "Contoso"), Merged(), ListedContoso(), RenamedContoso("Fabrikam Navigator", "Renamed"));

            CollectionAssert.AreEqual(new[] { "ContosoSoft Contoso-Browser", "Contoso" }, matched);
            Assert.AreEqual(ExitCodes.AmbiguousMatch, ExitCodes.ForSelection(matched.Length, true));
        }

        [TestMethod]
        public void Matches_SingleEntry_ComparesTheListedNameOnly()
        {
            Assert.IsFalse(Filter("--name", "Contoso", "--exact").Matches(Merged()));
            Assert.IsTrue(Filter("--name", "Contoso Browser", "--exact").Matches(Merged()));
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
