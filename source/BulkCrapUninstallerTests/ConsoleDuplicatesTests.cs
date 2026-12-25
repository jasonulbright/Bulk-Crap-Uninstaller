using System.Collections.Generic;
using System.Linq;
using BCU_console;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleDuplicatesTests
    {
        // Built in code, nothing here scans the machine
        private static ApplicationUninstallerEntry App(string name, string version = null, string publisher = "Contoso Ltd",
            UninstallerType kind = UninstallerType.Msiexec, MachineType machine = MachineType.Unknown) =>
            new()
            {
                DisplayName = name, DisplayVersion = version, Publisher = publisher, RegistryKeyName = name + version,
                UninstallerKind = kind, Is64Bit = machine
            };

        private static List<string> Names(IEnumerable<ApplicationUninstallerEntry> entries) =>
            entries.Select(x => x.DisplayName).ToList();

        private static void AssertOneGroup(params ApplicationUninstallerEntry[] entries)
        {
            Assert.AreEqual(1, DuplicateFinder.FindGroups(entries).Count, string.Join(" / ", entries.Select(x => DuplicateFinder.GetKey(x))));
            Assert.AreEqual(entries.Length, DuplicateFinder.Apply(entries).Count);
        }

        private static void AssertNoGroup(params ApplicationUninstallerEntry[] entries)
        {
            Assert.AreEqual(0, DuplicateFinder.FindGroups(entries).Count, string.Join(" / ", entries.Select(x => DuplicateFinder.GetKey(x))));
        }

        [TestMethod]
        public void Apply_KeepsOnlyTheProductsThatAreListedMoreThanOnce()
        {
            var result = DuplicateFinder.Apply(new[]
            {
                App("Fabrikam Viewer 2.0", "2.0"),
                App("Contoso Modeler 3.6", "3.6"),
                App("Northwind Notes"),
                App("Contoso Modeler 4.1", "4.1")
            });

            CollectionAssert.AreEqual(new[] { "Contoso Modeler 3.6", "Contoso Modeler 4.1" }, Names(result));
        }

        [TestMethod]
        public void DifferentVersionsOfOneProduct_AreOneGroup()
        {
            AssertOneGroup(App("Contoso Modeler 3.6", "3.6.0"), App("Contoso Modeler 4.1", "4.1.2"));
            AssertOneGroup(App("Contoso Modeler 3.6.1-beta"), App("Contoso Modeler v4.1"), App("Contoso Modeler version 5.0"));
            AssertOneGroup(App("Contoso Modeler (3.6.1)"), App("Contoso Modeler - 4.1.0"));
        }

        [TestMethod]
        public void TwoEntriesOfTheSameVersion_AreOneGroup()
        {
            AssertOneGroup(App("Contoso Modeler 4.1", "4.1"), App("Contoso Modeler 4.1", "4.1"));
            AssertOneGroup(App("Contoso Modeler", "4.1"), App("Contoso Modeler", "4.1"));
        }

        [TestMethod]
        public void VersionInTheEntryOnly_IsOneGroup()
        {
            AssertOneGroup(App("Contoso Modeler", "3.6"), App("Contoso Modeler", "4.1"));
        }

        [TestMethod]
        public void MajorVersionAtTheEndOfTheName_IsRemovedWhenTheEntryVersionStartsWithIt()
        {
            AssertOneGroup(App("Contoso Modeler 3", "3.6.0"), App("Contoso Modeler 4", "4.1.2"));
        }

        [TestMethod]
        public void SequelWithANumberThatEqualsItsMajorVersion_IsNotGroupedWithTheFirstProduct()
        {
            AssertNoGroup(App("Left 4 Dead 2", "2.0.1"), App("Left 4 Dead", "1.0"));
            AssertNoGroup(App("Contoso Racing", "1.4"), App("Contoso Racing 2", "2"));
        }

        [TestMethod]
        public void SequelNextToTwoVersionsOfTheFirstProduct_StaysOutOfTheirGroup()
        {
            var groups = DuplicateFinder.FindGroups(new[]
            {
                App("Left 4 Dead", "1.0"), App("Left 4 Dead 2", "2.0.1"), App("Left 4 Dead", "1.1")
            });

            Assert.AreEqual(1, groups.Count);
            CollectionAssert.AreEqual(new[] { "Left 4 Dead", "Left 4 Dead" }, Names(groups[0].Entries));
        }

        [TestMethod]
        public void TwoEntriesOfANumberedProduct_AreOneGroupThatKeepsTheNumber()
        {
            var group = DuplicateFinder.FindGroups(new[]
            {
                App("Contoso Modeler 4", "4.1.2"), App("Contoso Modeler 4", "4.0.0"), App("Contoso Modeler", "1.0")
            }).Single();

            Assert.AreEqual("Contoso Modeler 4", group.Key.Name);
            Assert.AreEqual(2, group.Entries.Count);
        }

        [TestMethod]
        public void TwoCopiesOfASequel_AreNotGroupedWithTheFirstProduct()
        {
            var group = DuplicateFinder.FindGroups(new[]
            {
                App("Left 4 Dead 2", "2.0.1"), App("Left 4 Dead 2", "2.0.1"), App("Left 4 Dead", "1.0")
            }).Single();

            CollectionAssert.AreEqual(new[] { "Left 4 Dead 2", "Left 4 Dead 2" }, Names(group.Entries));
        }

        [TestMethod]
        public void GetKey_KeepsTheNumberOfASingleEntry()
        {
            Assert.AreEqual("Left 4 Dead 2", DuplicateFinder.GetKey(App("Left 4 Dead 2", "2.0.1")).Name);
        }

        [TestMethod]
        public void NumberAtTheEndOfTheName_StaysWhenItIsNotTheVersion()
        {
            AssertNoGroup(App("Contoso Racing 2", "1.0.5"), App("Contoso Racing 3", "1.0.2"));
        }

        [TestMethod]
        public void NamesAreComparedWithoutCase()
        {
            AssertOneGroup(App("contoso modeler 3.6", publisher: "CONTOSO LTD"), App("Contoso Modeler 4.1"));
        }

        [TestMethod]
        public void DifferentArchitecturesInTheName_AreNotGrouped()
        {
            AssertNoGroup(App("7-Zip 23.01 (x64)", "23.01"), App("7-Zip 23.01 (x86)", "23.01"));
            AssertNoGroup(App("Contoso Tool 64-bit"), App("Contoso Tool 32-bit"));
            AssertNoGroup(App("Contoso Tool (arm64)"), App("Contoso Tool (x64)"));
        }

        [TestMethod]
        public void RedistributablesOfDifferentArchitectures_AreNotGrouped()
        {
            AssertNoGroup(
                App("Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.38.33130", "14.38.33130.0", "Microsoft Corporation"),
                App("Microsoft Visual C++ 2015-2022 Redistributable (x86) - 14.38.33130", "14.38.33130.0", "Microsoft Corporation"));
        }

        [TestMethod]
        public void RedistributablesOfOneArchitecture_AreOneGroup()
        {
            var groups = DuplicateFinder.FindGroups(new[]
            {
                App("Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.38.33130", "14.38.33130.0", "Microsoft Corporation"),
                App("Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.40.33810", "14.40.33810.0", "Microsoft Corporation"),
                App("Microsoft Visual C++ 2013 Redistributable (x64) - 12.0.40664", "12.0.40664.0", "Microsoft Corporation")
            });

            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual("Microsoft Visual C++ 2015-2022 Redistributable", groups[0].Key.Name);
            Assert.AreEqual("x64", groups[0].Key.Architecture);
            Assert.AreEqual(2, groups[0].Entries.Count);
        }

        [TestMethod]
        public void SameArchitectureInTheName_IsOneGroup()
        {
            AssertOneGroup(App("7-Zip 22.01 (x64)", "22.01"), App("7-Zip 23.01 (x64)", "23.01"));
        }

        [TestMethod]
        public void ArchitectureOfTheEntry_IsUsedWhenTheNameHasNone()
        {
            AssertNoGroup(App("Contoso Tool", machine: MachineType.X64), App("Contoso Tool", machine: MachineType.X86));
            AssertOneGroup(App("Contoso Tool (x64)"), App("Contoso Tool", machine: MachineType.X64));
            AssertNoGroup(App("Contoso Tool"), App("Contoso Tool", machine: MachineType.X64));
        }

        [TestMethod]
        public void ProductYears_AreNotGrouped()
        {
            AssertNoGroup(App("Visual Studio 2019", "16.11.34"), App("Visual Studio 2022", "17.9.2"));
            AssertNoGroup(App("Office 2016", "16.0.4266"), App("Office 2019", "16.0.10827"));
            AssertNoGroup(App("Contoso Suite 2020", "2020.1"), App("Contoso Suite 2021", "2021.3"));
        }

        [TestMethod]
        public void DifferentPublishers_AreNotGrouped()
        {
            AssertNoGroup(App("Contoso Modeler 3.6", publisher: "Contoso Ltd"), App("Contoso Modeler 4.1", publisher: "Fabrikam"));
            AssertNoGroup(App("Contoso Modeler", publisher: "Contoso Ltd"), App("Contoso Modeler", publisher: null));
        }

        [TestMethod]
        public void StoreAppAndDesktopApplication_AreNotGrouped()
        {
            AssertNoGroup(App("Contoso Notes", kind: UninstallerType.StoreApp), App("Contoso Notes", kind: UninstallerType.InnoSetup));
            AssertOneGroup(App("Contoso Notes", kind: UninstallerType.Msiexec), App("Contoso Notes", kind: UninstallerType.InnoSetup));
        }

        private static ApplicationUninstallerEntry StoreApp(string name, string version, string family)
        {
            var entry = App(name, version, "Contoso Ltd", UninstallerType.StoreApp, MachineType.X64);
            entry.StoreAppFamilyName = family;
            return entry;
        }

        [TestMethod]
        public void StorePackagesOfDifferentFamiliesWithOneName_AreNotGrouped()
        {
            // Windows gives one display name to several of its packages
            AssertNoGroup(
                StoreApp("Contoso Experience Pack", "1000.1.385.0", "Contoso.Client.Shell_abcdefgh12345"),
                StoreApp("Contoso Experience Pack", "1000.1.134.0", "Contoso.Client.Core_abcdefgh12345"),
                StoreApp("Contoso Experience Pack", "1000.1.134.0", "Contoso.Client.Setup_abcdefgh12345"));
        }

        [TestMethod]
        public void TwoVersionsOfOneStorePackage_AreOneGroup()
        {
            AssertOneGroup(
                StoreApp("Contoso Notes", "1.0.0.0", "Contoso.Notes_abcdefgh12345"),
                StoreApp("Contoso Notes", "2.0.0.0", "CONTOSO.Notes_abcdefgh12345"));
        }

        [TestMethod]
        public void StorePackageFamily_SeparatesOnlyTheOtherFamily()
        {
            var groups = DuplicateFinder.FindGroups(new[]
            {
                StoreApp("Contoso Notes", "1.0.0.0", "Contoso.Notes_abcdefgh12345"),
                StoreApp("Contoso Notes", "2.0.0.0", "Contoso.Notes_abcdefgh12345"),
                StoreApp("Contoso Notes", "2.0.0.0", "Contoso.NotesHelper_abcdefgh12345")
            });

            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual(2, groups[0].Entries.Count);
            Assert.IsTrue(groups[0].Entries.All(x => x.StoreAppFamilyName == "Contoso.Notes_abcdefgh12345"));
            StringAssert.Contains(DuplicateFinder.Describe(groups[0]), "| kind: Store app | package family: Contoso.Notes_abcdefgh12345 | entries: 2 |");
            Assert.AreEqual("Contoso.Notes_abcdefgh12345", DuplicateGroupModel.From(groups[0]).PackageFamily);
        }

        [TestMethod]
        public void GroupWithoutAPackageFamily_HasNoPackageFamilyInTheOutput()
        {
            var group = DuplicateFinder.FindGroups(new[] { App("Contoso Editor", "1.0"), App("Contoso Editor", "2.0") }).Single();

            Assert.IsFalse(DuplicateFinder.Describe(group).Contains("package family"));
            Assert.IsNull(DuplicateGroupModel.From(group).PackageFamily);
        }

        [TestMethod]
        public void StorePackagesWithoutAFamilyName_AreGroupedByName()
        {
            AssertOneGroup(StoreApp("Contoso Notes", "1.0.0.0", null), StoreApp("Contoso Notes", "2.0.0.0", string.Empty));
        }

        [TestMethod]
        public void FamilyNameOfADesktopEntry_IsNotCompared()
        {
            var first = App("Contoso Editor", "1.0");
            first.StoreAppFamilyName = "One";
            var second = App("Contoso Editor", "2.0");
            second.StoreAppFamilyName = "Two";
            AssertOneGroup(first, second);
        }

        [TestMethod]
        public void HelperAndApplicationSuffixes_AreNotGrouped()
        {
            AssertNoGroup(App("Foo"), App("Foo Helper"));
            AssertNoGroup(App("Foo"), App("Foo Application"));
            AssertNoGroup(App("Foo"), App("Foo CE"));
            AssertNoGroup(App("Contoso Editor"), App("Contoso Editor Plus"));
        }

        [TestMethod]
        public void OtherTextInBrackets_StaysInTheName()
        {
            AssertNoGroup(App("Contoso Editor (Beta)"), App("Contoso Editor (Preview)"));
            AssertNoGroup(App("Contoso Editor (remove only)"), App("Contoso Editor"));
        }

        [TestMethod]
        public void ProductName_RemovesOnlyTheVersionAndTheArchitecture()
        {
            Assert.AreEqual("7-Zip", DuplicateFinder.ProductName("7-Zip 23.01 (x64)", "23.01", out var architecture));
            Assert.AreEqual("x64", architecture);
            Assert.AreEqual("Visual Studio 2019", DuplicateFinder.ProductName("Visual Studio 2019", "16.11", out architecture));
            Assert.IsNull(architecture);
            Assert.AreEqual("Foo Helper", DuplicateFinder.ProductName("Foo Helper", null, out _));
            Assert.AreEqual("Contoso Tool", DuplicateFinder.ProductName("Contoso Tool 32-bit", null, out architecture));
            Assert.AreEqual("x86", architecture);
            Assert.AreEqual("1.2.3", DuplicateFinder.ProductName("1.2.3", "1.2.3", out _));
        }

        [TestMethod]
        public void Groups_AreInNameOrderAndKeepTheInputOrderInside()
        {
            var result = DuplicateFinder.Apply(new[]
            {
                App("Fabrikam Viewer 2.0"),
                App("Contoso Modeler 4.1"),
                App("Fabrikam Viewer 2.1"),
                App("Contoso Modeler 3.6")
            });

            CollectionAssert.AreEqual(
                new[] { "Contoso Modeler 4.1", "Contoso Modeler 3.6", "Fabrikam Viewer 2.0", "Fabrikam Viewer 2.1" },
                Names(result));
        }

        [TestMethod]
        public void Group_ReportsTheKeyAndTheVersions()
        {
            var group = DuplicateFinder.FindGroups(new[]
            {
                App("Contoso Modeler 3.6 (x64)", "3.6"), App("Contoso Modeler 4.1 (x64)", "4.1"), App("Contoso Modeler 4.1 (x64)", "4.1")
            }).Single();

            Assert.AreEqual(new DuplicateKey("Contoso Modeler", "Contoso Ltd", "x64", DuplicateKey.DesktopKind), group.Key);
            CollectionAssert.AreEqual(new[] { "3.6", "4.1" }, group.Versions.ToList());
            Assert.AreEqual(
                "Contoso Modeler | publisher: Contoso Ltd | architecture: x64 | kind: Desktop | entries: 3 | versions: 3.6, 4.1",
                DuplicateFinder.Describe(group));

            var model = DuplicateGroupModel.From(group);
            Assert.AreEqual("Contoso Modeler", model.Name);
            Assert.AreEqual("Contoso Ltd", model.Publisher);
            Assert.AreEqual("x64", model.Architecture);
            Assert.AreEqual("Desktop", model.Kind);
            Assert.AreEqual(3, model.Count);
        }

        [TestMethod]
        public void Describe_NamesMissingParts()
        {
            var group = DuplicateFinder.FindGroups(new[]
            {
                App("Contoso Notes", publisher: null, kind: UninstallerType.StoreApp),
                App("Contoso Notes", publisher: null, kind: UninstallerType.StoreApp)
            }).Single();

            Assert.AreEqual(
                "Contoso Notes | publisher: (none) | architecture: unknown | kind: Store app | entries: 2 | versions: (none)",
                DuplicateFinder.Describe(group));
        }

        [TestMethod]
        public void ListEnvelope_HasNoDuplicateGroupsPropertyWithoutTheOption()
        {
            var json = JsonOutput.Serialize(new ListEnvelope { Count = 0, Applications = new List<object>() });

            Assert.IsFalse(json.Contains("DuplicateGroups"), json);
        }

        [TestMethod]
        public void Apply_IgnoresEntriesWithoutAName()
        {
            var result = DuplicateFinder.Apply(new[]
            {
                new ApplicationUninstallerEntry(), new ApplicationUninstallerEntry(), null
            });

            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void Apply_ReturnsNothingForAnEmptyList()
        {
            Assert.AreEqual(0, DuplicateFinder.Apply(new List<ApplicationUninstallerEntry>()).Count);
        }

        [TestMethod]
        public void SelectionOptionsApplyBeforeTheDuplicateCheck()
        {
            var entries = new[]
            {
                App("Contoso Modeler 3.6", publisher: "Contoso Ltd"),
                App("Contoso Modeler 4.1", publisher: "Contoso Ltd"),
                App("Fabrikam Viewer 1.0", publisher: "Fabrikam"),
                App("Fabrikam Viewer 2.0", publisher: "Fabrikam")
            };
            var args = ArgumentParser.Parse(new[] { "list", "--publisher", "Contoso", "--duplicates" });
            Assert.IsTrue(args.IsValid, args.Error);
            Assert.IsTrue(AppFilter.TryCreate(args, out var filter, out _));

            Assert.AreEqual(2, DuplicateFinder.Apply(filter.Apply(entries)).Count);
            Assert.AreEqual(4, DuplicateFinder.Apply(entries).Count);
        }

        [TestMethod]
        public void Parse_AcceptsDuplicatesForList()
        {
            var args = ArgumentParser.Parse(new[] { "list", "--duplicates" });

            Assert.IsTrue(args.IsValid, args.Error);
            Assert.IsTrue(args.Duplicates);
        }

        [TestMethod]
        public void Parse_DuplicatesIsOffByDefault()
        {
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list" }).Duplicates);
        }

        [TestMethod]
        [DataRow("uninstall", "--name", "Contoso", "--duplicates")]
        [DataRow("export", "out.xml", "--duplicates")]
        [DataRow("junk", "scan", "--orphans", "--duplicates")]
        [DataRow("junk", "remove", "--orphans", "--level=Good", "--dry-run", "--duplicates")]
        public void Parse_RefusesDuplicatesOutsideList(params string[] commandLine)
        {
            var args = ArgumentParser.Parse(commandLine);

            Assert.IsFalse(args.IsValid);
            StringAssert.Contains(args.Error, "--duplicates is valid for list only");
        }

        [TestMethod]
        public void Parse_RefusesAValueForDuplicates()
        {
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list", "--duplicates=yes" }).IsValid);
        }
    }
}
