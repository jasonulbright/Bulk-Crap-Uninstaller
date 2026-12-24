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
        private static ApplicationUninstallerEntry Entry(string name)
        {
            return new ApplicationUninstallerEntry { RawDisplayName = name };
        }

        private static ObjectListView CreateList(ApplicationUninstallerEntry[] apps)
        {
            var list = new ObjectListView { CheckBoxes = true, View = View.Details, UseFiltering = true };
            list.Columns.Add(new OLVColumn("Name", nameof(ApplicationUninstallerEntry.DisplayName)));
            // The list applies a filter to its rows only when its window exists. The window is never shown.
            Assert.AreNotEqual(System.IntPtr.Zero, list.Handle);
            list.SetObjects(apps);
            return list;
        }

        private static ApplicationUninstallerEntry[] Selection(ObjectListView list, ApplicationUninstallerEntry[] all)
        {
            return UninstallerListViewUpdater.GetVisibleCheckedEntries(list.CheckedObjects.Cast<ApplicationUninstallerEntry>(), all).ToArray();
        }

        [TestMethod]
        public void CheckedRows_AreSelectedOnceAndInOrder()
        {
            var one = Entry("One");
            var two = Entry("Two");

            var result = UninstallerListViewUpdater.GetVisibleCheckedEntries(new[] { one, null, two, one }, new[] { two, one });

            CollectionAssert.AreEqual(new[] { one, two }, result);
        }

        [TestMethod]
        public void CheckedRowOfAnOlderList_IsNotSelected()
        {
            var current = Entry("Current");
            var old = Entry("Old");

            var result = UninstallerListViewUpdater.GetVisibleCheckedEntries(new[] { old, current }, new[] { current, null });

            CollectionAssert.AreEqual(new[] { current }, result);
        }

        [TestMethod]
        public void NoCheckedRows_NothingIsSelected()
        {
            var app = Entry("App");

            Assert.AreEqual(0, UninstallerListViewUpdater.GetVisibleCheckedEntries(new ApplicationUninstallerEntry[0], new[] { app }).Count);
        }

        // An entry that was checked and is then hidden by a filter must not be part of an uninstall:
        // the user cannot see it and the selection count does not include it.
        [TestMethod]
        public void CheckedEntryHiddenByTheFilter_IsNotSelected()
        {
            var apps = new[] { Entry("Shown"), Entry("Hidden") };
            using var list = CreateList(apps);
            list.CheckObject(apps[0]);
            list.CheckObject(apps[1]);

            list.ModelFilter = new ModelFilter(x => ((ApplicationUninstallerEntry)x).DisplayName == "Shown");

            CollectionAssert.Contains(list.GetAllObjectsWithMappedCheckState(CheckState.Checked).Cast<object>().ToList(), apps[1],
                "The test needs a list that still remembers the hidden check.");
            CollectionAssert.AreEqual(new[] { apps[0] }, Selection(list, apps));
        }

        [TestMethod]
        public void HiddenCheckedEntry_IsSelectedAgainWhenTheFilterShowsIt()
        {
            var apps = new[] { Entry("Shown"), Entry("Hidden") };
            using var list = CreateList(apps);
            list.CheckObject(apps[1]);
            list.ModelFilter = new ModelFilter(x => ((ApplicationUninstallerEntry)x).DisplayName == "Shown");
            Assert.AreEqual(0, Selection(list, apps).Length);

            list.ModelFilter = null;

            CollectionAssert.AreEqual(new[] { apps[1] }, Selection(list, apps));
        }

        // The list control keeps check state in the rows and in a map. When they differ, the row stays checked for the
        // user while the map says unchecked, and a click cannot repair it. The selection must follow the rows.
        [TestMethod]
        public void RowCheckedButNotRemembered_SelectionFollowsTheRow()
        {
            var apps = new[] { Entry("One"), Entry("Two"), Entry("Three") };
            using var list = CreateList(apps);
            list.CheckObject(apps[0]);
            list.ModelToItem(apps[1]).CheckState = CheckState.Checked;

            var remembered = list.GetAllObjectsWithMappedCheckState(CheckState.Checked).Cast<ApplicationUninstallerEntry>().ToList();
            CollectionAssert.AreEqual(new[] { apps[0] }, remembered, "The test must start from a list whose map misses a checked row.");

            CollectionAssert.AreEquivalent(new[] { apps[0], apps[1] }, Selection(list, apps));
        }
    }
}
