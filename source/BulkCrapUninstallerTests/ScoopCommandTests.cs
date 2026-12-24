using System;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Klocman.Tools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    /// Runs a fake scoop.ps1 that only records its arguments. Real Scoop is never started.
    /// </summary>
    [TestClass]
    public class ScoopCommandTests
    {
        private string _root;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "scoop-command", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        private string RunFakeScoop(string folderName, string scoopArgs, out string recorded)
        {
            var shims = Path.Combine(_root, folderName, "shims");
            Directory.CreateDirectory(shims);
            var script = Path.Combine(shims, "scoop.ps1");
            var log = Path.Combine(_root, "args-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(script, "param()\r\n$args | Set-Content -LiteralPath '" + log + "'\r\nWrite-Output 'ran'\r\n");

            var powershell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
            var command = ScoopFactory.MakeScoopCommand(powershell, script, scoopArgs);
            using var process = Process.Start(new ProcessStartInfo(command.FileName, command.Arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            });
            var output = process.StandardOutput.ReadToEnd();
            Assert.IsTrue(process.WaitForExit(60000), "The fake scoop did not finish");
            recorded = File.Exists(log) ? File.ReadAllText(log) : null;
            return output;
        }

        [TestMethod]
        public void MakeScoopCommand_ScriptPathWithSpaces_RunsTheScript()
        {
            var output = RunFakeScoop("Program Files Scoop", "uninstall foo", out var recorded);

            StringAssert.Contains(output, "ran");
            Assert.IsNotNull(recorded);
            Assert.AreEqual("uninstall" + Environment.NewLine + "foo" + Environment.NewLine, recorded);
        }

        [TestMethod]
        public void MakeScoopCommand_ScriptPathWithSpacesAndUnicode_RunsTheScript()
        {
            var output = RunFakeScoop("Pr\u00f3gram S\u00e7oop \u65e5\u672c", "uninstall foo --global", out var recorded);

            StringAssert.Contains(output, "ran");
            Assert.AreEqual("uninstall" + Environment.NewLine + "foo" + Environment.NewLine + "--global" + Environment.NewLine, recorded);
        }

        [TestMethod]
        public void MakeScoopCommand_UninstallString_SurvivesParsing()
        {
            var script = @"C:\Users\Jane Doe\scoop\shims\scoop.ps1";
            var text = ScoopFactory.MakeScoopCommand(@"C:\Windows\powershell.exe", script, ScoopFactory.GetUninstallArguments("git", true)).ToString();

            Assert.IsTrue(ProcessStartCommand.TryParse(text, out var parsed));
            Assert.AreEqual(@"C:\Windows\powershell.exe", parsed.FileName);
            Assert.AreEqual("-NoProfile -ExecutionPolicy Unrestricted -File \"" + script + "\" uninstall git --global", parsed.Arguments);
        }

        [TestMethod]
        public void MakeScoopCommand_ScriptPathWithoutSpaces_RunsTheScript()
        {
            RunFakeScoop("scoopdir", "export", out var recorded);

            Assert.AreEqual("export" + Environment.NewLine, recorded);
        }

        [TestMethod]
        [DataRow("git")]
        [DataRow("7zip")]
        [DataRow("node-lts")]
        [DataRow("python3.12")]
        [DataRow("a_b+c@1")]
        public void IsSafeAppName_NormalNames_AreAccepted(string name)
        {
            Assert.IsTrue(ScoopFactory.IsSafeAppName(name));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("foo;Write-Output INJECTED")]
        [DataRow("foo bar")]
        [DataRow("foo\"bar")]
        [DataRow("foo&calc")]
        [DataRow("$(calc)")]
        [DataRow("foo`nbar")]
        [DataRow("-global")]
        [DataRow("foo\r\nbar")]
        public void IsSafeAppName_UnsafeNames_AreRejected(string name)
        {
            Assert.IsFalse(ScoopFactory.IsSafeAppName(name));
        }
    }
}
