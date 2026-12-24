using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using BrightIdeasSoftware;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class JunkRemoveWindowTests
    {
        [TestMethod]
        public void ShouldConfirmEscape_DropDownOpen_ReturnsFalse()
        {
            Assert.IsFalse(JunkRemoveWindow.ShouldConfirmEscape(3, true));
        }

        [TestMethod]
        [DataRow(0, false)]
        [DataRow(1, true)]
        [DataRow(25, true)]
        public void ShouldConfirmEscape_OnlyWhenRowsAreSelected(int selectedRows, bool expected)
        {
            Assert.AreEqual(expected, JunkRemoveWindow.ShouldConfirmEscape(selectedRows));
        }

        [TestMethod]
        public void CloseConfirmationTexts_AreLocalised()
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(Localisable.MessageBoxes_ConfirmCloseJunkWindow_Message));
            Assert.IsFalse(string.IsNullOrWhiteSpace(Localisable.MessageBoxes_ConfirmCloseJunkWindow_Details));
        }

        // The window is built and never shown. Nothing is backed up or deleted: the junk paths do not exist.
        private static FileSystemJunk Junk(string name, int confidence)
        {
            var app = new ApplicationUninstallerEntry { RawDisplayName = "BCU test app" };
            var junk = new FileSystemJunk(new FileInfo(Path.Combine(Path.GetTempPath(), "bcu-fixtures", "backlog2", "missing", name)), app, null);
            junk.Confidence.Add(new ConfidenceRecord(confidence));
            return junk;
        }

        private static T Control<T>(JunkRemoveWindow window, string name) where T : Control
        {
            var field = typeof(JunkRemoveWindow).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            return (T)field.GetValue(window);
        }

        [TestMethod]
        public void OnlyLowConfidenceJunk_IsListedAndNotSelected()
        {
            using var window = new JunkRemoveWindow(new[] { Junk("a.txt", -1), Junk("b.txt", -4) });
            var hide = Control<CheckBox>(window, "checkBoxHideLowConfidence");
            var list = Control<ObjectListView>(window, "objectListViewMain");

            Assert.IsFalse(hide.Checked, "The filter would hide every row.");
            Assert.IsFalse(hide.Enabled);
            Assert.AreEqual(2, list.FilteredObjects.Cast<object>().Count());
            Assert.AreEqual(0, window.SelectedJunk.Count());
        }

        [TestMethod]
        public void MixedConfidenceJunk_HidesLowConfidenceRows()
        {
            using var window = new JunkRemoveWindow(new[] { Junk("a.txt", -1), Junk("b.txt", 4) });
            var hide = Control<CheckBox>(window, "checkBoxHideLowConfidence");
            var list = Control<ObjectListView>(window, "objectListViewMain");

            Assert.IsTrue(hide.Checked);
            Assert.IsTrue(hide.Enabled);
            Assert.AreEqual(1, list.FilteredObjects.Cast<object>().Count());
        }

        [TestMethod]
        public void OnlyGoodConfidenceJunk_ShowsAllRowsAndLocksTheFilter()
        {
            using var window = new JunkRemoveWindow(new[] { Junk("a.txt", 2), Junk("b.txt", 4) });
            var hide = Control<CheckBox>(window, "checkBoxHideLowConfidence");
            var list = Control<ObjectListView>(window, "objectListViewMain");

            Assert.IsFalse(hide.Enabled);
            Assert.AreEqual(2, list.FilteredObjects.Cast<object>().Count());
        }
    }
}
