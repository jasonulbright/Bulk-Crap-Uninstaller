using System;
using System.IO;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OculusHelper;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     Checks that were Debug.Assert calls, which do not exist in Release builds.
    /// </summary>
    [TestClass]
    public class ProductionGuardTests
    {
        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("short")]
        [DataRow("*")]
        [DataRow("..\\other-library\\app")]
        [DataRow("some*wildcard-name")]
        public void OculusRemoval_RejectsNamesThatCouldMatchOtherFiles(string name)
        {
            var app = new OculusApp(name, "1", false, null, null);

            Assert.ThrowsExactly<ArgumentException>(() => OculusManager.RemoveApp(app));
        }

        [TestMethod]
        public void OculusRemoval_RejectsMissingApp()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => OculusManager.RemoveApp((OculusApp)null));
        }

        [TestMethod]
        public void OculusRemoval_AcceptsARealCanonicalName()
        {
            OculusManager.ValidateCanonicalName(new OculusApp("oculus-example-game", "1", false, null, null));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("  ")]
        public void OculusRemoval_ByNameRejectsEmptyName(string name)
        {
            Assert.ThrowsExactly<ArgumentException>(() => OculusManager.RemoveApp(name));
        }

        [TestMethod]
        public void OculusHelper_BadAppNameExitsWithBadArguments()
        {
            var main = typeof(OculusManager).Assembly.GetType("OculusHelper.Program")
                .GetMethod("Main", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

            var code = (int)main.Invoke(null, new object[] { new[] { "/uninstall", "" } });

            Assert.AreEqual(160, code); // ERROR_BAD_ARGUMENTS
        }

        [TestMethod]
        public void UninstallThread_WithoutOptionsFailsTheEntryInsteadOfCrashing()
        {
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry { DisplayName = "App" }, true,
                UninstallStatus.Waiting);

            entry.UninstallThread(null);

            Assert.IsTrue(entry.Finished);
            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            Assert.IsInstanceOfType<ArgumentException>(entry.CurrentError);
        }

        [TestMethod]
        public void UninstallThread_WithWrongParameterTypeFailsTheEntry()
        {
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry { DisplayName = "App" }, true,
                UninstallStatus.Waiting);

            entry.UninstallThread("not options");

            Assert.IsTrue(entry.Finished);
            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("\"\"")]
        public void ExtractFullFilename_BlankCommandGivesNull(string command)
        {
            Assert.IsNull(ApplicationEntryTools.ExtractFullFilename(command));
        }

        [TestMethod]
        public void ExtractFullFilename_ReturnsTheExecutable()
        {
            Assert.AreEqual(@"C:\Tools\unins000.exe",
                ApplicationEntryTools.ExtractFullFilename("\"C:\\Tools\\unins000.exe\" /S"));
        }

        [TestMethod]
        [DataRow(@"C:\uninstall.exe", @"C:\")]
        [DataRow(@"D:\uninst.exe", @"D:\")]
        [DataRow(@"C:\Tools\uninst.exe", @"C:\Tools")]
        public void NsisCopy_KeepsTheBackslashOfADriveRoot(string path, string expected)
        {
            Assert.AreEqual(expected, UninstallManager.GetNsisOriginalDirectory(path));
        }

        [TestMethod]
        public void NsisCopy_DriveRootUninstallerIsStillCopied()
        {
            // The uninstaller does not exist, so the copy fails: a null result would mean it runs in place
            var startInfo = new System.Diagnostics.ProcessStartInfo(@"C:\uninst-bcu-missing-fixture.exe");
            Assert.ThrowsExactly<FileNotFoundException>(() => UninstallManager.UpdateNsisStartInfo(startInfo));
        }

        [TestMethod]
        public void NsisCopy_StillCopiesAnUninstallerInAFolder()
        {
            var folder = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "polish-nsis-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string copyFolder = null;
            try
            {
                var original = Path.Combine(folder, "uninstall-app.exe");
                File.WriteAllText(original, "x");
                var startInfo = new System.Diagnostics.ProcessStartInfo(original);

                copyFolder = UninstallManager.UpdateNsisStartInfo(startInfo);

                Assert.IsNotNull(copyFolder);
                Assert.AreEqual("_?=" + folder, startInfo.Arguments);
                Assert.IsTrue(File.Exists(startInfo.FileName));
            }
            finally
            {
                if (copyFolder != null && Directory.Exists(copyFolder)) Directory.Delete(copyFolder, true);
                Directory.Delete(folder, true);
            }
        }
    }
}
