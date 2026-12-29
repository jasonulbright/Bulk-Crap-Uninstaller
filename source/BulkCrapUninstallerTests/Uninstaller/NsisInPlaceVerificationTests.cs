using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     The stub of a silent NSIS uninstaller copies itself and ends with 0. The exit code is not the result,
    ///     so the run checks that the application is gone. No uninstaller runs here: every process start is
    ///     replaced by a command prompt that returns 0, and the checks are replaced by fakes.
    /// </summary>
    [TestClass]
    public class NsisInPlaceVerificationTests
    {
        private const string InPlace = "\"C:\\Fake\\uninstall\\helper.exe\" /S";

        private Func<ProcessStartInfo, Process> _starter;
        private Func<ApplicationUninstallerEntry, string> _checker;
        private Func<bool> _copyRunning;
        private int _grace;
        private int _limit;
        private bool _quietAutomatization;
        private Func<List<Process>, int[], Func<Process, IEnumerable<Process>>, Process, List<Process>> _refresher;

        [TestInitialize]
        public void Setup()
        {
            _starter = UninstallManager.ProcessStarter;
            _checker = BulkUninstallEntry.NsisRemovalChecker;
            _copyRunning = BulkUninstallEntry.NsisCopyRunning;
            _grace = BulkUninstallEntry.NsisVerifyGraceMilliseconds;
            _limit = BulkUninstallEntry.NsisVerifyLimitMilliseconds;
            _refresher = BulkUninstallEntry.ProcessRefresher;
            _quietAutomatization = UninstallToolsGlobalConfig.QuietAutomatization;
            UninstallToolsGlobalConfig.QuietAutomatization = true;

            UninstallManager.ProcessStarter = _ => Process.Start(new ProcessStartInfo(
                Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c exit 0") { UseShellExecute = false, CreateNoWindow = true });
            BulkUninstallEntry.NsisCopyRunning = () => false;
            BulkUninstallEntry.NsisVerifyGraceMilliseconds = 0;
            BulkUninstallEntry.NsisVerifyLimitMilliseconds = 0;
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            BulkUninstallEntry.NsisRemovalChecker = _checker;
            BulkUninstallEntry.NsisCopyRunning = _copyRunning;
            BulkUninstallEntry.NsisVerifyGraceMilliseconds = _grace;
            BulkUninstallEntry.NsisVerifyLimitMilliseconds = _limit;
            BulkUninstallEntry.ProcessRefresher = _refresher;
            UninstallToolsGlobalConfig.QuietAutomatization = _quietAutomatization;
        }

        private static ApplicationUninstallerEntry Entry(UninstallerType kind = UninstallerType.Nsis, string quiet = InPlace) => new()
        {
            DisplayName = "Example",
            UninstallerKind = kind,
            RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Example",
            UninstallString = "\"C:\\Fake\\uninstall\\helper.exe\"",
            QuietUninstallString = quiet
        };

        private static BulkUninstallEntry Run(ApplicationUninstallerEntry entry)
        {
            var result = new BulkUninstallEntry(entry, true, UninstallStatus.Waiting);
            result.UninstallThread(new BulkUninstallEntry.RunUninstallerOptions(false, false, true, false, null));
            return result;
        }

        [TestMethod]
        public void UninstallThread_InPlaceRunThatLeavesTheApplication_IsNotCompleted()
        {
            BulkUninstallEntry.NsisRemovalChecker = _ => "its uninstall key still exists";

            var result = Run(Entry());

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            StringAssert.Contains(result.CurrentError.Message, "still installed");
        }

        [TestMethod]
        public void UninstallThread_InPlaceRunThatRemovesTheApplication_IsCompleted()
        {
            BulkUninstallEntry.NsisRemovalChecker = _ => null;

            Assert.AreEqual(UninstallStatus.Completed, Run(Entry()).CurrentStatus);
        }

        [TestMethod]
        public void UninstallThread_RunFromACopy_KeepsTheExitCodeAsTheResult()
        {
            var calls = 0;
            BulkUninstallEntry.NsisRemovalChecker = _ => { calls++; return "its uninstall key still exists"; };

            var result = Run(Entry(quiet: "\"C:\\Fake\\uninstall\\helper.exe\" /S _?=C:\\Fake\\uninstall"));

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            Assert.AreEqual(0, calls);
        }

        [TestMethod]
        public void UninstallThread_FollowsTheChildrenOfTheWatchedProcesses()
        {
            var calls = 0;
            BulkUninstallEntry.NsisRemovalChecker = _ => null;
            BulkUninstallEntry.ProcessRefresher = (watched, ids, list, root) =>
            {
                calls++;
                return _refresher(watched, ids, list, root);
            };

            Run(Entry());

            Assert.IsTrue(calls > 0);
        }

        [TestMethod]
        public void UninstallThread_ChildListingThatFails_StillChecksTheResult()
        {
            // The listing of the children throws: the run must not end as completed without the check
            BulkUninstallEntry.NsisRemovalChecker = _ => "its uninstall key still exists";
            BulkUninstallEntry.ProcessRefresher = (watched, ids, list, root) =>
                _refresher(watched, ids, _ => [], root);

            Assert.AreEqual(UninstallStatus.Failed, Run(Entry()).CurrentStatus);
        }

        [TestMethod]
        public void Check_WaitsWhileTheCopyRunsThenAcceptsTheRemoval()
        {
            var checks = 0;
            var slept = 0;
            var error = BulkUninstallEntry.GetNsisNotRemovedError(Entry(), InPlace,
                _ => ++checks < 4 ? "its uninstall key still exists" : null, () => true, ms => slept += ms, 0, 60000);

            Assert.IsNull(error);
            Assert.AreEqual(3000, slept);
        }

        [TestMethod]
        public void Check_StopsAtTheLimitWhileTheCopyRuns()
        {
            var error = BulkUninstallEntry.GetNsisNotRemovedError(Entry(), InPlace,
                _ => "its uninstall key still exists", () => true, _ => { }, 0, 5000);

            StringAssert.Contains(error, "still installed");
        }

        [TestMethod]
        public void Check_GivesTheGraceTimeBeforeItDecidesWithoutACopy()
        {
            var slept = 0;
            var error = BulkUninstallEntry.GetNsisNotRemovedError(Entry(), InPlace,
                _ => "its uninstall key still exists", () => false, ms => slept += ms, 3000, 60000);

            Assert.IsNotNull(error);
            Assert.AreEqual(3000, slept);
        }

        [TestMethod]
        public void Check_EntryWithoutAKeyOrAFolder_IsNotChecked()
        {
            var entry = Entry();
            entry.RegistryPath = null;

            Assert.IsNull(BulkUninstallEntry.GetNsisNotRemovedError(entry, InPlace, _ => "x", () => false, _ => { }, 0, 0));
        }

        [TestMethod]
        public void Check_ASkippedEntry_EndsTheWaitWithoutAFailure()
        {
            var skipped = false;
            var slept = 0;
            var error = BulkUninstallEntry.GetNsisNotRemovedError(Entry(), InPlace,
                _ => "its uninstall key still exists", () => true, ms => { slept += ms; skipped = slept >= 2000; }, 0, 120000,
                () => skipped);

            Assert.IsNull(error);
            Assert.AreEqual(2000, slept);
        }

        [TestMethod]
        public void Check_NothingThatProvesTheRemoval_IsOpenAndNotAFailure()
        {
            var entry = Entry();
            entry.RegistryPath = null;
            entry.InstallLocation = Path.GetTempPath();

            Assert.IsNull(BulkUninstallEntry.GetNsisNotRemovedError(entry, InPlace,
                _ => UninstallVerifier.NoProofMessage, () => false, _ => { }, 0, 0));
        }

        [TestMethod]
        public void DefaultCheck_AKeylessEntryWithAFolderThatProvesNothing_IsNotFailed()
        {
            var folder = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "nsis", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var entry = Entry();
                entry.RegistryPath = null;
                entry.InstallLocation = folder;

                Assert.AreEqual(UninstallVerifier.NoProofMessage, BulkUninstallEntry.NsisRemovalChecker(entry));
                Assert.IsNull(BulkUninstallEntry.GetNsisNotRemovedError(entry, InPlace, BulkUninstallEntry.NsisRemovalChecker,
                    () => false, _ => { }, 0, 0));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [TestMethod]
        [DataRow(@"C:\Users\LabAdmin\AppData\Local\Temp\~nsuA.tmp\Un_A.exe", true)]
        [DataRow(@"C:\Users\LONGUS~1\AppData\Local\Temp\~nsuB.tmp\Un_A.exe", true)]
        [DataRow(@"c:\temp\~NSUA.TMP\un_a.exe", true)]
        [DataRow(@"C:\Users\Someone\AppData\Local\Temp\~nsuA.tmp", false)]
        [DataRow(@"C:\Program Files\App\app.exe", false)]
        [DataRow(@"C:\Temp\nsu~A.tmp\Un_A.exe", false)]
        [DataRow(null, false)]
        public void IsNsisCopyPath_MatchesTheFolderOfTheCopyInAnyFormOfTheTempPath(string file, bool expected)
        {
            Assert.AreEqual(expected, BulkUninstallEntry.IsNsisCopyPath(file));
        }

        [TestMethod]
        public void Check_OtherKindOfUninstaller_IsNotChecked()
        {
            Assert.IsNull(BulkUninstallEntry.GetNsisNotRemovedError(Entry(UninstallerType.InnoSetup), InPlace,
                _ => "x", () => false, _ => { }, 0, 0));
        }
    }
}
