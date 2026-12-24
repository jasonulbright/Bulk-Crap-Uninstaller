using System.Drawing;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Controls;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class IconAndDpiTests
    {
        [TestMethod]
        [DataRow(96, 16)]
        [DataRow(120, 20)]
        [DataRow(144, 24)]
        [DataRow(192, 32)]
        [DataRow(288, 48)]
        public void GetIconSize_ScalesWithDpi(int dpi, int expectedSide)
        {
            Assert.AreEqual(new Size(expectedSide, expectedSide), UninstallerIconGetter.GetIconSize(dpi));
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        [DataRow(72)]
        public void GetIconSize_DpiBelowBase_UsesBaseSize(int dpi)
        {
            Assert.AreEqual(new Size(16, 16), UninstallerIconGetter.GetIconSize(dpi));
        }

        [TestMethod]
        public void UpdateIconList_HighDpi_CreatesLargerImageList()
        {
            using var getter = new UninstallerIconGetter { Dpi = 192 };

            getter.UpdateIconList(System.Array.Empty<ApplicationUninstallerEntry>());

            Assert.AreEqual(new Size(32, 32), getter.IconList.ImageSize);
        }

        [TestMethod]
        public void UpdateIconList_DefaultDpi_KeepsSmallImageList()
        {
            using var getter = new UninstallerIconGetter();

            getter.UpdateIconList(System.Array.Empty<ApplicationUninstallerEntry>());

            Assert.AreEqual(new Size(16, 16), getter.IconList.ImageSize);
        }

        [TestMethod]
        public void GetPageScrollOffset_FollowsControlSizeAfterScaling()
        {
            using var page = new Panel { Width = 400 };
            using var spacer = new Panel { Width = 20 };

            Assert.AreEqual(2 * 420, FirstStartBox.GetPageScrollOffset(2, page, spacer));

            // Form scaling to 150% resizes the controls after construction
            page.Width = 600;
            spacer.Width = 30;

            Assert.AreEqual(2 * 630, FirstStartBox.GetPageScrollOffset(2, page, spacer));
            Assert.AreEqual(0, FirstStartBox.GetPageScrollOffset(0, page, spacer));
        }
    }
}
