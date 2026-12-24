using System.Linq;
using System.Windows.Forms;
using BrightIdeasSoftware;
using BulkCrapUninstaller.Functions.ApplicationList;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class CheckedSelectionTests
    {
        private static readonly ApplicationUninstallerEntry[] None = new ApplicationUninstallerEntry[0];

        private static ApplicationUninstallerEntry Entry(string name)
        {
            return new ApplicationUninstallerEntry { RawDisplayName = name };
        }

        [TestMethod]
        public void CheckedRowWithoutRememberedState_IsSelected()
        {
            var app = Entry("App");

            var result = UninstallerListViewUpdater.CombineCheckedEntries(None, new[] { app }, new[] { app });

            CollectionAssert.AreEqual(new[] { app }, result);
        }

        [TestMethod]
        public void UncheckedRowWithRememberedState_IsNotSelected()
        {
            var app = Entry("App");

            var result = UninstallerListViewUpdater.CombineCheckedEntries(new[] { app }, new[] { app }, None);

            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void CheckedEntryHiddenByTheFilter_StaysSelected()
        {
            var hidden = Entry("Hidden");
            var shown = Entry("Shown");

            var result = UninstallerListViewUpdater.CombineCheckedEntries(new[] { hidden }, new[] { shown }, None);

            CollectionAssert.AreEqual(new[] { hidden }, result);
        }

        [TestMethod]
        public void EntryInBothSources_IsReturnedOnce()
        {
            var app = Entry("App");
            var hidden = Entry("Hidden");

            var result = UninstallerListViewUpdater.CombineCheckedEntries(new[] { app, hidden, hidden }, new[] { app }, new[] { app });

            CollectionAssert.AreEqual(new[] { app, hidden }, result);
        }

        [TestMethod]
        public void NullEntries_AreIgnored()
        {
            var app = Entry("App");

            var result = UninstallerListViewUpdater.CombineCheckedEntries(new[] { null, app }, new ApplicationUninstallerEntry[] { null }, new ApplicationUninstallerEntry[] { null });

            CollectionAssert.AreEqual(new[] { app }, result);
        }

        // The list control keeps check state in the rows and in a map. When they differ, the row stays checked for the
        // user while the map says unchecked, and a click cannot repair it. The selection must follow the rows.
        [TestMethod]
        public void ListWithRowCheckedButNotRemembered_SelectionFollowsTheRow()
        {
            var apps = new[] { Entry("One"), Entry("Two"), Entry("Three") };

            using var list = new ObjectListView { CheckBoxes = true, View = View.Details };
            list.Columns.Add(new OLVColumn("Name", nameof(ApplicationUninstallerEntry.DisplayName)));
            list.SetObjects(apps);
            list.CheckObject(apps[0]);
            list.ModelToItem(apps[1]).CheckState = CheckState.Checked;

            var remembered = list.GetAllObjectsWithMappedCheckState(CheckState.Checked).Cast<ApplicationUninstallerEntry>().ToList();
            CollectionAssert.AreEqual(new[] { apps[0] }, remembered, "The test must start from a list whose map misses a checked row.");

            var result = UninstallerListViewUpdater.CombineCheckedEntries(remembered,
                list.FilteredObjects.Cast<ApplicationUninstallerEntry>(),
                list.CheckedObjects.Cast<ApplicationUninstallerEntry>());

            CollectionAssert.AreEquivalent(new[] { apps[0], apps[1] }, result);
        }
    }
}
