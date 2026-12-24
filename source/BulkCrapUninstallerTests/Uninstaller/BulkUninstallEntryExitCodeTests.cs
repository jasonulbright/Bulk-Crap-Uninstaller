using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     No uninstaller runs in these tests. Every process start is replaced by a command prompt that only
    ///     returns the scripted exit code.
    /// </summary>
    [TestClass]
    public class BulkUninstallEntryExitCodeTests
    {
        private Func<ProcessStartInfo, Process> _starter;
        private int _exitCode;
        private int _starts;
        private string _root;
        private string _uninstaller;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "uninstall-exit-codes", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _uninstaller = Path.Combine(_root, "setup.exe");
            File.WriteAllBytes(_uninstaller, []);

            _starts = 0;
            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = _ =>
            {
                Interlocked.Increment(ref _starts);
                return Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c exit " + _exitCode)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            };
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            Directory.Delete(_root, true);
        }

        private BulkUninstallEntry Run(UninstallerType kind, int exitCode)
        {
            _exitCode = exitCode;
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuExitCodeFixture",
                UninstallerKind = kind,
                // Msiexec is not used here: its watch loop lists the msiexec processes of the machine.
                // An argument stops the NSIS command from being changed to run from a copy.
                UninstallString = "\"" + _uninstaller + "\" /S"
            }, false, UninstallStatus.Waiting);
            var options = new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null);

            var limit = Stopwatch.StartNew();
            while (!entry.Finished)
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The uninstall did not finish.");
                if (!entry.IsRunning && entry.CurrentStatus == UninstallStatus.Waiting)
                    entry.RunUninstaller(options);
                Thread.Sleep(50);
            }
            return entry;
        }

        [TestMethod]
        [DataRow(UninstallerType.InnoSetup, 3010)]
        [DataRow(UninstallerType.Chocolatey, 1641)]
        [DataRow(UninstallerType.InnoSetup, 3010)]
        [DataRow(UninstallerType.Chocolatey, 3010)]
        [DataRow(UninstallerType.Unknown, 1641)]
        public void RestartRequiredCodes_CompleteWithANote(UninstallerType kind, int exitCode)
        {
            var entry = Run(kind, exitCode);

            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
            Assert.IsNull(entry.CurrentError);
            Assert.IsFalse(string.IsNullOrWhiteSpace(entry.CompletionNote));
            StringAssert.Contains(entry.CompletionNote, exitCode.ToString());
            Assert.AreEqual(1, _starts);
        }

        [TestMethod]
        public void SuccessCode_CompletesWithoutANote()
        {
            var entry = Run(UninstallerType.InnoSetup, 0);

            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
            Assert.IsNull(entry.CompletionNote);
        }

        [TestMethod]
        public void NsisFunctionFailedCode_IsAFailure()
        {
            // 1627 is ERROR_FUNCTION_FAILED, which is also what the automation helper returns when it fails.
            var entry = Run(UninstallerType.Nsis, 1627);

            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            Assert.IsNotNull(entry.CurrentError);
            Assert.IsNull(entry.CompletionNote);
        }

        [TestMethod]
        [DataRow(1359)] // ERROR_INTERNAL_ERROR, the Oculus helper after an unexpected error
        [DataRow(160)]
        [DataRow(-2147024864)] // 0x80070020, a file error code that the helper passes on
        public void OculusHelperFailureCode_IsAFailure(int exitCode)
        {
            var entry = Run(UninstallerType.Oculus, exitCode);

            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            Assert.IsNotNull(entry.CurrentError);
            Assert.IsNull(entry.CompletionNote);
        }

        [TestMethod]
        public void OculusHelperSuccessCode_Completes()
        {
            Assert.AreEqual(UninstallStatus.Completed, Run(UninstallerType.Oculus, 0).CurrentStatus);
        }

        [TestMethod]
        public void UnknownCode_IsAFailureWithoutANote()
        {
            var entry = Run(UninstallerType.InnoSetup, 1234);

            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            Assert.IsNull(entry.CompletionNote);
        }
    }
}
