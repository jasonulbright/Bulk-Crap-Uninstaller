using System;
using System.Windows.Forms;
using BrightIdeasSoftware;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class ObjectListViewSpaceKeyTests
    {
        private sealed class KeyList : ObjectListView
        {
            public void PressSpace()
            {
                var message = Message.Create(Handle, 0x0100, (IntPtr)(int)Keys.Space, IntPtr.Zero);
                WndProc(ref message);
            }
        }

        private static KeyList CreateList(object[] rows)
        {
            var list = new KeyList { CheckBoxes = true, View = View.Details, ShowGroups = false };
            list.Columns.Add(new OLVColumn("Name", "ToString"));
            Assert.AreNotEqual(IntPtr.Zero, list.Handle);
            list.SetObjects(rows);
            return list;
        }

        // A click on the empty area below the rows clears the selection, but the row keeps the focus.
        // Space must then still change the check box of the row with the focus, and the list must
        // agree with the row about it.
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Space_WithFocusedRowAndNoSelection_TogglesThatRow(bool startChecked)
        {
            var row = "Row";
            using var list = CreateList(new object[] { row });
            if (startChecked)
                list.CheckObject(row);
            var item = list.ModelToItem(row);
            list.FocusedItem = item;
            Assert.AreEqual(0, list.SelectedIndices.Count);

            list.PressSpace();

            Assert.AreEqual(!startChecked, item.Checked);
            Assert.AreEqual(!startChecked, list.IsChecked(row));
            Assert.AreEqual(0, list.SelectedIndices.Count);
        }

        [TestMethod]
        public void Space_WithSelection_StillTogglesSelectedRows()
        {
            var one = "One";
            var two = "Two";
            using var list = CreateList(new object[] { one, two });
            list.SelectedObject = two;

            list.PressSpace();

            Assert.IsTrue(list.IsChecked(two));
            Assert.IsFalse(list.IsChecked(one));
        }
    }
}
