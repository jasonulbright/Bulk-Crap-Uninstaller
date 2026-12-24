using System;
using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    [TestClass]
    public class WingetUninstallPathTests
    {
        private const string FakeWingetPath = @"C:\Users\test\AppData\Local\Microsoft\WindowsApps\winget.exe";
        private const string Arguments = "uninstall --product-code Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe";

        private Func<string, string> _originalResolver;

        [TestInitialize]
        public void SaveResolver() => _originalResolver = UninstallManager.ExecutableResolver;

        [TestCleanup]
        public void RestoreResolver() => UninstallManager.ExecutableResolver = _originalResolver;

        [TestMethod]
        [DataRow("winget")]
        [DataRow("WINGET")]
        [DataRow("winget.exe")]
        public void ResolveBareWinget_ReplacesFileNameAndKeepsArguments(string fileName)
        {
            var startInfo = new ProcessStartInfo(fileName, Arguments);
            string requested = null;

            UninstallManager.ResolveBareWinget(startInfo, name =>
            {
                requested = name;
                return FakeWingetPath;
            });

            Assert.AreEqual("winget.exe", requested);
            Assert.AreEqual(FakeWingetPath, startInfo.FileName);
            Assert.AreEqual(Arguments, startInfo.Arguments);
        }

        [TestMethod]
        [DataRow("winget")]
        [DataRow("winget.exe")]
        public void ResolveBareWinget_NotFound_ThrowsNoWayToUninstall(string fileName)
        {
            var startInfo = new ProcessStartInfo(fileName, Arguments);

            Assert.ThrowsExactly<NoWayToUninstallException>(
                () => UninstallManager.ResolveBareWinget(startInfo, _ => null));
            Assert.ThrowsExactly<NoWayToUninstallException>(
                () => UninstallManager.ResolveBareWinget(startInfo, _ => ""));
        }

        [TestMethod]
        [DataRow("cmd")]
        [DataRow("msiexec.exe")]
        [DataRow(@"C:\Tools\winget.exe")]
        [DataRow(@"C:\Program Files\App\winget-helper.exe")]
        public void ResolveBareWinget_OtherFileNames_AreNotChanged(string fileName)
        {
            var startInfo = new ProcessStartInfo(fileName, "/x");

            UninstallManager.ResolveBareWinget(startInfo, _ => throw new AssertFailedException("resolver must not run"));

            Assert.AreEqual(fileName, startInfo.FileName);
            Assert.AreEqual("/x", startInfo.Arguments);
        }

        [TestMethod]
        public void RunUninstaller_WingetMissing_ThrowsNoWayToUninstall()
        {
            UninstallManager.ExecutableResolver = _ => null;
            var entry = new ApplicationUninstallerEntry
            {
                DisplayName = "Exiv2",
                UninstallString = "winget " + Arguments
            };

            Assert.ThrowsExactly<NoWayToUninstallException>(() => entry.RunUninstaller(false, true));
        }
    }
}
