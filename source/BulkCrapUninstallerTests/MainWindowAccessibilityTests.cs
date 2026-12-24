using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class MainWindowAccessibilityTests
    {
        [TestMethod]
        public void ToolStripResources_SetAccessibleNameAndToolBarRole()
        {
            var previous = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;
            try
            {
                using var toolStrip = new ToolStrip();

                // The designer applies the same resources to the real toolbar with the control name "toolStrip"
                new ComponentResourceManager(typeof(MainWindow)).ApplyResources(toolStrip, "toolStrip");

                Assert.IsFalse(string.IsNullOrWhiteSpace(toolStrip.AccessibleName));
                Assert.AreEqual(AccessibleRole.ToolBar, toolStrip.AccessibleRole);
            }
            finally
            {
                Thread.CurrentThread.CurrentUICulture = previous;
            }
        }
    }
}
