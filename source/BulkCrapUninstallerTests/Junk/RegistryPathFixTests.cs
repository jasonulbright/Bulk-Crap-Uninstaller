using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    [TestClass]
    public class RegistryPathFixTests
    {
        [TestMethod]
        public void StoreAppKey_IncludesTheHive()
        {
            var valueName = "App" + new string('a', 33);
            var path = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages\Example.App_1.0_x64__abc\App";
            var entry = new RegisteredApplicationsFinder.RegAppEntry(valueName, @"HKEY_CURRENT_USER\", path);

            Assert.AreEqual("Example.App_1.0_x64__abc", entry.AppName);
            StringAssert.StartsWith(entry.AppKey, @"HKEY_CURRENT_USER\Software\");
            StringAssert.EndsWith(entry.AppKey, @"Packages\Example.App_1.0_x64__abc");
        }

        [TestMethod]
        public void UserAssistGuids_AreWellFormed()
        {
            foreach (var guid in UserAssistScanner.UserAssistGuids)
                Assert.IsTrue(Guid.TryParseExact(guid, "B", out _), guid);

            Assert.AreEqual(4, UserAssistScanner.UserAssistGuids.Distinct().Count());
        }
    }
}
