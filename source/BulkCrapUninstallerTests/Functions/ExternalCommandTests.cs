using System;
using System.IO;
using BulkCrapUninstaller.Functions;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class ExternalCommandTests
    {
        private static readonly string CmdPath = Path.Combine(Environment.SystemDirectory, "cmd.exe");

        private static string Resolve(string commandLine)
        {
            return AppUninstaller.ResolveExternalCommandFile(ProcessTools.SeparateArgsFromCommand(commandLine).FileName);
        }

        [TestMethod]
        [DataRow("cmd /c echo done")]
        [DataRow("cmd.exe /c echo done")]
        [DataRow("CMD")]
        public void BareCommandName_IsFoundOnThePath(string commandLine)
        {
            Assert.AreEqual(CmdPath, Resolve(commandLine), true);
        }

        [TestMethod]
        public void FullPath_IsKept()
        {
            Assert.AreEqual(CmdPath, Resolve("\"" + CmdPath + "\" /c echo done"), true);
        }

        [TestMethod]
        public void EnvironmentVariables_AreExpanded()
        {
            Assert.AreEqual(CmdPath, AppUninstaller.ResolveExternalCommandFile(@"%SystemRoot%\System32\cmd.exe"), true);
        }

        [TestMethod]
        public void MissingFullPath_IsNotFound()
        {
            var missing = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"), "missing.exe");

            Assert.IsNull(AppUninstaller.ResolveExternalCommandFile(missing));
        }

        [TestMethod]
        public void MissingFullPath_IsNotSearchedOnThePath()
        {
            var missing = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"), "cmd.exe");

            Assert.IsNull(AppUninstaller.ResolveExternalCommandFile(missing));
        }

        [TestMethod]
        [DataRow("bcu-tests-no-such-command-5c1d")]
        [DataRow("bcu-tests-no-such-command-5c1d.exe")]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow(null)]
        public void UnknownOrEmptyName_IsNotFound(string fileName)
        {
            Assert.IsNull(AppUninstaller.ResolveExternalCommandFile(fileName));
        }
    }
}
