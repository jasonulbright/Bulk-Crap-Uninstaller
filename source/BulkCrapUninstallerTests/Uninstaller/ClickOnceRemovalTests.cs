using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    [TestClass]
    public class ClickOnceRemovalTests
    {
        [TestMethod]
        [DataRow("rundll32.exe dfshim.dll,ShArpMaintain Example.app, Culture=neutral", true)]
        [DataRow(@"""C:\Windows\System32\RUNDLL32.EXE"" ""C:\Windows\System32\dfshim.dll"", ShArpMaintain Example.app", true)]
        [DataRow("rundll32.exe dfshim.dll,ShOpenVerbApplication sample.application", false)]
        [DataRow("rundll32.exe other.dll,ShArpMaintain Example.app", false)]
        [DataRow("rundll32.exe dfshim.dll,ShArpMaintainOther Example.app", false)]
        [DataRow("other.exe dfshim.dll,ShArpMaintain Example.app", false)]
        [DataRow("", false)]
        public void DetectsOnlyClickOnceMaintenance(string command, bool expected)
        {
            Assert.AreEqual(expected, ClickOnceRemoval.IsMaintenanceCommand(command));
        }

        [TestMethod]
        public void RegistrationStillPresentFailsAfterBoundedWait()
        {
            var entry = new ApplicationUninstallerEntry { RegistryPath = @"HKEY_CURRENT_USER\Software\Example" };
            var elapsed = 0;
            Assert.IsFalse(ClickOnceRemoval.Verify(entry, _ => true, delay => elapsed += delay));
            Assert.AreEqual(3000, elapsed);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(2)]
        [DataRow(12)]
        public void RegistrationRemovedDuringGracePeriodSucceeds(int waits)
        {
            var entry = new ApplicationUninstallerEntry { RegistryPath = @"HKEY_CURRENT_USER\Software\Example" };
            var elapsed = 0;
            Assert.IsTrue(ClickOnceRemoval.Verify(entry, e => e == entry && elapsed < waits, _ => elapsed++));
            Assert.AreEqual(waits, elapsed);
        }

        [TestMethod]
        public void MissingRegistrationPathCannotProveRemoval()
        {
            Assert.IsFalse(ClickOnceRemoval.Verify(new ApplicationUninstallerEntry(), _ => false, _ => Assert.Fail()));
        }
    }
}
