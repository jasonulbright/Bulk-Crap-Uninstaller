using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;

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
    }
}
