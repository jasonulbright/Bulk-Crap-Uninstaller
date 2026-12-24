using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    [TestClass]
    public class WingetVersionTests
    {
        [TestMethod]
        [DataRow("v1.30.320", "1.30.320")]
        [DataRow("v1.30.320\r\n", "1.30.320")]
        [DataRow("  v1.9.25180  \n", "1.9.25180")]
        [DataRow("v1.12.350-preview", "1.12.350")]
        [DataRow("1.4.10173", "1.4.10173")]
        public void TryParse_VersionOutput_ReturnsVersion(string output, string expected)
        {
            Assert.IsTrue(WingetVersion.TryParse(output, out var version));
            Assert.AreEqual(Version.Parse(expected), version);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("winget")]
        [DataRow("v")]
        [DataRow("not a version v1.2.3")]
        public void TryParse_NotAVersion_ReturnsFalse(string output)
        {
            Assert.IsFalse(WingetVersion.TryParse(output, out var version));
            Assert.IsNull(version);
        }

        [TestMethod]
        public void GetVersion_AsksForVersionOnly()
        {
            var runner = new FakeWingetRunner().WhenArgs(["--version"], new(0, "v1.30.320\r\n", "", false));

            var version = WingetVersion.GetVersion(runner, TimeSpan.FromSeconds(5));

            Assert.AreEqual(new Version(1, 30, 320), version);
            Assert.HasCount(1, runner.Calls);
            CollectionAssert.AreEqual(new[] { "--version" }, (System.Collections.ICollection)runner.Calls[0]);
        }

        [TestMethod]
        public void GetVersion_FailedTimedOutOrMissing_ReturnsNull()
        {
            Assert.IsNull(WingetVersion.GetVersion(
                new FakeWingetRunner { DefaultResult = new(1, "v1.30.320", "", false) }, TimeSpan.FromSeconds(1)));
            Assert.IsNull(WingetVersion.GetVersion(
                new FakeWingetRunner { DefaultResult = new(-1, "", "", true) }, TimeSpan.FromSeconds(1)));
            Assert.IsNull(WingetVersion.GetVersion(
                new FakeWingetRunner { DefaultResult = new(0, "garbage", "", false) }, TimeSpan.FromSeconds(1)));
            Assert.IsNull(WingetVersion.GetVersion(
                new FakeWingetRunner { Throw = new FileNotFoundException() }, TimeSpan.FromSeconds(1)));
            // Dead app execution alias
            Assert.IsNull(WingetVersion.GetVersion(
                new FakeWingetRunner { Throw = new System.ComponentModel.Win32Exception(1920) }, TimeSpan.FromSeconds(1)));
            Assert.IsNull(WingetVersion.GetVersion(
                new FakeWingetRunner { DefaultResult = new WingetRunResult(0, "v1.30.320", "", false, true) }, TimeSpan.FromSeconds(1)));
        }
    }
}
