using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BCU_console;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     The only processes started here are hidden copies of "cmd /c exit N".
    /// </summary>
    [TestClass]
    public class RunProcessJunkTests
    {
        private Func<ProcessStartInfo, Process> _starter;

        [TestInitialize]
        public void Setup()
        {
            _starter = RunProcessJunk.ProcessStarter;
            RunProcessJunk.ProcessStarter = info => Process.Start(new ProcessStartInfo(info.FileName, info.Arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }

        [TestCleanup]
        public void Cleanup() => RunProcessJunk.ProcessStarter = _starter;

        private static RunProcessJunk Junk(int exitCode)
        {
            var junk = new RunProcessJunk(new ApplicationUninstallerEntry { DisplayName = "App" }, null,
                new ProcessStartCommand("cmd.exe", $"/c exit {exitCode}"), "Uninstall with the package manager");
            junk.Confidence.Add(new ConfidenceRecord(10, "test"));
            return junk;
        }

        [TestMethod]
        public void Delete_ExitCodeZero_Succeeds()
        {
            Junk(0).Delete();
        }

        [TestMethod]
        [DataRow(3010)]
        [DataRow(1641)]
        public void Delete_RestartRequiredCodes_Succeed(int exitCode)
        {
            Junk(exitCode).Delete();
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(5)]
        [DataRow(-1)]
        public void Delete_NonzeroExitCode_Throws_AndNamesTheCode(int exitCode)
        {
            var ex = Assert.ThrowsExactly<IOException>(() => Junk(exitCode).Delete());

            StringAssert.Contains(ex.Message, exitCode.ToString());
        }

        [TestMethod]
        public void Delete_NoProcessReturned_IsNotAFailure()
        {
            RunProcessJunk.ProcessStarter = _ => null;

            Junk(0).Delete();
        }

        [TestMethod]
        public void Delete_ProcessThatCanNotStart_Throws()
        {
            var junk = new RunProcessJunk(null, null, new ProcessStartCommand(Path.Combine(Path.GetTempPath(), "bcu-fixtures", "no-such-command.exe")), "x");
            RunProcessJunk.ProcessStarter = Process.Start;

            Assert.ThrowsExactly<System.ComponentModel.Win32Exception>(() => junk.Delete());
        }

        private static JunkRunOptions Options() => new()
        {
            MinimumLevel = ConfidenceLevel.Unknown,
            DryRun = false,
            Backup = false,
            BackupDirectory = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "run-process-junk", "backup"),
            Installed = new List<ApplicationUninstallerEntry>()
        };

        [TestMethod]
        public void Executor_NonzeroExitCode_IsReportedAsFailed_NotDeleted()
        {
            var report = JunkExecutor.Run(new[] { Junk(7) }, Options(), () => false, out _);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(JunkStatus.Failed, report[0].Status);
            StringAssert.Contains(report[0].Error, "7");
        }

        [TestMethod]
        public void Executor_ExitCodeZero_IsReportedAsDeleted()
        {
            var report = JunkExecutor.Run(new[] { Junk(0) }, Options(), () => false, out _);

            Assert.AreEqual(JunkStatus.Deleted, report.Single().Status);
        }
    }
}
