using System.Collections.Generic;
using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleDuplicatesTests
    {
        // Built in code, nothing here scans the machine
        private static ApplicationUninstallerEntry App(string name, string version = null, string key = null) =>
            new() { DisplayName = name, DisplayVersion = version, RegistryKeyName = key ?? name };

        private static List<string> Names(IEnumerable<ApplicationUninstallerEntry> entries) =>
            entries.Select(x => x.DisplayName).ToList();

        [TestMethod]
        public void Apply_KeepsOnlyTheApplicationsThatShareAName()
        {
            var result = DuplicateFinder.Apply(new[]
            {
                App("Fabrikam Viewer 2.0"),
                App("Contoso Modeler 3.6"),
                App("Northwind Notes"),
                App("Contoso Modeler 4.1")
            });

            CollectionAssert.AreEqual(new[] { "Contoso Modeler 3.6", "Contoso Modeler 4.1" }, Names(result));
        }

        [TestMethod]
        public void Apply_ComparesNamesWithoutCase()
        {
            var result = DuplicateFinder.Apply(new[] { App("contoso modeler 3.6"), App("Contoso Modeler 4.1") });

            Assert.AreEqual(2, result.Count);
        }

        [TestMethod]
        public void Apply_PutsTheMembersOfAGroupTogetherInNameOrder()
        {
            var result = DuplicateFinder.Apply(new[]
            {
                App("Fabrikam Viewer 2.0"),
                App("Contoso Modeler 3.6"),
                App("Fabrikam Viewer 2.1"),
                App("Contoso Modeler 4.1")
            });

            CollectionAssert.AreEqual(
                new[] { "Contoso Modeler 3.6", "Contoso Modeler 4.1", "Fabrikam Viewer 2.0", "Fabrikam Viewer 2.1" },
                Names(result));
        }

        [TestMethod]
        public void Apply_DoesNotGroupDifferentNames()
        {
            var result = DuplicateFinder.Apply(new[] { App("Contoso Editor"), App("Contoso Editor Plus") });

            Assert.AreEqual(0, result.Count);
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
                new ApplicationUninstallerEntry { DisplayName = "Contoso Modeler 3.6", Publisher = "Contoso Ltd", RegistryKeyName = "a" },
                new ApplicationUninstallerEntry { DisplayName = "Contoso Modeler 4.1", Publisher = "Fabrikam", RegistryKeyName = "b" }
            };
            var args = ArgumentParser.Parse(new[] { "list", "--publisher", "Contoso", "--duplicates" });
            Assert.IsTrue(args.IsValid, args.Error);
            Assert.IsTrue(AppFilter.TryCreate(args, out var filter, out _));

            Assert.AreEqual(0, DuplicateFinder.Apply(filter.Apply(entries)).Count);
            Assert.AreEqual(2, DuplicateFinder.Apply(entries).Count);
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

        [DataTestMethod]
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
