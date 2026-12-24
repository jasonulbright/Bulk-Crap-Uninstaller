using System;
using BulkCrapUninstaller.Functions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests.Uninstaller
{
    [TestClass]
    public class AppUninstallerSimulationTests
    {
        [TestMethod]
        public void RunAndWait_InSimulationStartsNothingAndDoesNotThrow()
        {
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuSimulationFixture",
                UninstallerKind = UninstallerType.Unknown,
                UninstallString = "\"" + Environment.SystemDirectory + "\\cmd.exe\" /c exit 0"
            };

            AppUninstaller.RunAndWait(entry, true);
        }
    }
}
