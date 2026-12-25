using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using FakeScheduler = BulkCrapUninstallerTests.Junk.ScheduledTaskScannerTests.FakeScheduler;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// Backup, deletion and the guards of a scheduled task item. The scheduler is a fake, and backups go to a
    /// temporary directory.
    /// </summary>
    [TestClass]
    public class ScheduledTaskJunkTests
    {
        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        private static readonly string System32 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32");
        private static readonly string AppDir = Path.Combine(ProgramFiles, "BcuTestSchedApp");
        private static readonly string AppExe = Path.Combine(AppDir, "updater.exe");

        private static readonly ApplicationUninstallerEntry App = new() { DisplayName = "BcuTestSchedApp", InstallLocation = AppDir };

        private sealed class StubScanner : IJunkCreator
        {
            public string CategoryName => "Stub";
            public void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers) { }
            public IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target) => [];
        }

        private string _dir;
        private FakeScheduler _scheduler;

        [TestInitialize]
        public void Initialize()
        {
            _dir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "sched", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _scheduler = new FakeScheduler();
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        /// <summary>Register a task in the fake scheduler and make its item, with the confidence of an owned program.</summary>
        private ScheduledTaskJunk Junk(string taskPath, params string[] actions)
        {
            var xml = ScheduledTaskScannerTests.TaskXml(actions);
            _scheduler.Tasks[taskPath] = xml;
            var junk = new ScheduledTaskJunk(new ScheduledTaskData(taskPath, xml), ScheduledTaskRules.ReadActions(xml), App, new StubScanner(), _scheduler);
            junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            return junk;
        }

        private ScheduledTaskJunk OwnTask(string taskPath = @"\BcuTestVendor\Check") =>
            Junk(taskPath, ScheduledTaskScannerTests.Exec(AppExe, "/check"));

        [TestMethod]
        public void Delete_RemovesTheTaskThroughTheScheduler()
        {
            OwnTask().Delete();

            CollectionAssert.AreEqual(new[] { @"\BcuTestVendor\Check" }, _scheduler.Deleted);
        }

        [TestMethod]
        public void Delete_TaskThatIsGone_DoesNothing()
        {
            var junk = OwnTask();
            _scheduler.Tasks.Clear();

            junk.Delete();

            Assert.AreEqual(0, _scheduler.Deleted.Count);
        }

        [TestMethod]
        public void Delete_TaskChangedAfterTheScan_IsRefused()
        {
            var junk = OwnTask();
            _scheduler.Tasks[junk.TaskPath] = ScheduledTaskScannerTests.TaskXml(ScheduledTaskScannerTests.Exec(Path.Combine(ProgramFiles, "BcuTestSchedOther", "other.exe")));

            Assert.ThrowsExactly<InvalidOperationException>(junk.Delete);
            Assert.AreEqual(0, _scheduler.Deleted.Count);
        }

        [TestMethod]
        public void Delete_ProtectedTask_IsRefused()
        {
            var windowsTask = Junk(@"\Microsoft\Windows\BcuTest\Check", ScheduledTaskScannerTests.Exec(AppExe));
            var systemProgram = Junk(@"\BcuTestVendor\Shell", ScheduledTaskScannerTests.Exec(Path.Combine(System32, "cmd.exe"), "/c \"" + AppExe + "\""));

            Assert.ThrowsExactly<InvalidOperationException>(windowsTask.Delete);
            Assert.ThrowsExactly<InvalidOperationException>(systemProgram.Delete);
            Assert.AreEqual(0, _scheduler.Deleted.Count);
        }

        [TestMethod]
        public void Backup_WritesTheTaskXmlBelowTheFolderOfTheApplication()
        {
            var junk = OwnTask();

            junk.Backup(_dir);

            var file = Directory.GetFiles(_dir, "*.xml", SearchOption.AllDirectories).Single();
            Assert.AreEqual(Path.Combine(_dir, "BcuTestSchedApp", "ScheduledTasks"), Path.GetDirectoryName(file));
            Assert.AreEqual(_scheduler.Tasks[junk.TaskPath], File.ReadAllText(file, Encoding.Unicode));
            Assert.AreEqual(0, _scheduler.Deleted.Count);
        }

        [TestMethod]
        public void Backup_NeverOverwritesAnEarlierBackup()
        {
            var junk = OwnTask();

            junk.Backup(_dir);
            junk.Backup(_dir);

            Assert.AreEqual(2, Directory.GetFiles(_dir, "*.xml", SearchOption.AllDirectories).Length);
        }

        [TestMethod]
        public void Backup_TasksWithTheSameNameInDifferentFolders_GetDifferentFiles()
        {
            var first = OwnTask(@"\BcuTestVendor\A\Check");
            var second = OwnTask(@"\BcuTestVendor\A_Check");

            Assert.AreNotEqual(first.GetBackupFileName(), second.GetBackupFileName());
            foreach (var name in new[] { first.GetBackupFileName(), second.GetBackupFileName() })
            {
                Assert.AreEqual(-1, name.IndexOfAny(Path.GetInvalidFileNameChars()), name);
                StringAssert.EndsWith(name, ".xml");
            }
        }

        [TestMethod]
        public void Backup_TaskChangedAfterTheScan_FailsAndWritesNothing()
        {
            var junk = OwnTask();
            _scheduler.Tasks[junk.TaskPath] = ScheduledTaskScannerTests.TaskXml(ScheduledTaskScannerTests.Exec(AppExe, "/other"));

            Assert.ThrowsExactly<InvalidOperationException>(() => junk.Backup(_dir));
            Assert.AreEqual(0, Directory.GetFiles(_dir, "*", SearchOption.AllDirectories).Length);
        }

        [TestMethod]
        public void ResultSetGuard_AtTheLimit_LeavesTasksAlone()
        {
            var results = Enumerable.Range(0, JunkManager.MaxScheduledTaskResultsPerScannerAndTarget)
                .Select(i => (IJunkResult)OwnTask($@"\BcuTestVendor\Check{i}")).ToList();

            JunkManager.ApplyResultSetGuard(results);

            Assert.IsTrue(results.All(x => x.Confidence.GetConfidence() == ConfidenceLevel.Good));
        }

        [TestMethod]
        public void ResultSetGuard_AboveTheLimit_RemovesTheConnectionAndPenalizes()
        {
            var results = Enumerable.Range(0, JunkManager.MaxScheduledTaskResultsPerScannerAndTarget + 1)
                .Select(i => (IJunkResult)OwnTask($@"\BcuTestVendor\Check{i}")).ToList();
            results[0].Confidence.Add(ConfidenceRecords.ScheduledTaskStartsProgramOfApplication);

            JunkManager.ApplyResultSetGuard(results);

            foreach (var result in results)
            {
                Assert.IsFalse(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
                Assert.IsFalse(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ScheduledTaskStartsProgramOfApplication));
                Assert.AreEqual(ConfidenceLevel.Bad, result.Confidence.GetConfidence());
            }
        }

        [TestMethod]
        public void CleanUpResults_OwnTask_IsOffered()
        {
            Assert.AreEqual(1, JunkManager.CleanUpResults([OwnTask()], _ => 0).Count());
        }

        [TestMethod]
        public void CleanUpResults_ProtectedTask_IsNeverOffered()
        {
            var results = new List<IJunkResult>
            {
                Junk(@"\Microsoft\Windows\BcuTest\Check", ScheduledTaskScannerTests.Exec(AppExe)),
                Junk(@"\BcuTestVendor\Shell", ScheduledTaskScannerTests.Exec(Path.Combine(System32, "cmd.exe"), "/c \"" + AppExe + "\"")),
                Junk(@"\BcuTestVendor\Script", ScheduledTaskScannerTests.Exec("powershell", "-File \"" + Path.Combine(AppDir, "a.ps1") + "\"", AppDir)),
                Junk(@"\BcuTestVendor\Handler", "<ComHandler><ClassId>{11111111-2222-3333-4444-555555555555}</ClassId></ComHandler>"),
                Junk(@"\BcuTestVendor\Empty")
            };

            Assert.AreEqual(0, JunkManager.CleanUpResults(results, _ => 0).Count());
        }

        [TestMethod]
        public void ConsoleGuard_ProtectedTask_IsProtected()
        {
            var windowsTask = Junk(@"\Microsoft\Windows\BcuTest\Check", ScheduledTaskScannerTests.Exec(AppExe));
            var systemProgram = Junk(@"\BcuTestVendor\Shell", ScheduledTaskScannerTests.Exec(Path.Combine(System32, "rundll32.exe"), "\"" + Path.Combine(AppDir, "a.dll") + "\",Run"));

            Assert.IsTrue(JunkExecutor.IsProtected(windowsTask, out var reason), reason);
            Assert.IsTrue(JunkExecutor.IsProtected(systemProgram, out reason), reason);
            Assert.IsFalse(JunkExecutor.IsProtected(OwnTask(), out reason), reason);
        }

        [TestMethod]
        public void ConsoleGuard_TaskOfAnInstalledApplication_IsProtected()
        {
            var installed = new ApplicationUninstallerEntry { DisplayName = "Another Product", InstallLocation = AppDir };

            Assert.IsTrue(JunkExecutor.BelongsToInstalledApplication(OwnTask(), [installed], out var reason));
            StringAssert.Contains(reason, "Another Product");
        }

        [TestMethod]
        public void ConsoleGuard_TaskThatWorksInTheFolderOfAnInstalledApplication_IsProtected()
        {
            var otherDir = Path.Combine(ProgramFiles, "BcuTestSchedOther");
            var installed = new ApplicationUninstallerEntry { DisplayName = "Another Product", InstallLocation = otherDir };
            var junk = Junk(@"\BcuTestVendor\Check", ScheduledTaskScannerTests.Exec(AppExe, null, otherDir));

            Assert.IsTrue(JunkExecutor.BelongsToInstalledApplication(junk, [installed], out _));
        }

        [TestMethod]
        public void ConsoleGuard_TaskNamedLikeAnInstalledApplication_IsProtected()
        {
            var installed = new ApplicationUninstallerEntry
            {
                DisplayName = "Zyxqor Player", InstallLocation = Path.Combine(ProgramFiles, "Zyxqor Player")
            };

            Assert.IsTrue(JunkExecutor.BelongsToInstalledApplication(OwnTask(@"\Zyxqor Player\Check"), [installed], out _));
        }

        [TestMethod]
        public void ConsoleGuard_TaskOfTheUninstalledApplication_IsNotProtected()
        {
            var installed = new ApplicationUninstallerEntry
            {
                DisplayName = "Zyxqor Player", InstallLocation = Path.Combine(ProgramFiles, "Zyxqor Player")
            };

            Assert.IsFalse(JunkExecutor.BelongsToInstalledApplication(OwnTask(), [installed], out var reason), reason);
        }

        [TestMethod]
        public void ConsoleRun_DryRun_DeletesNothing()
        {
            var junk = OwnTask();

            var report = JunkExecutor.Run([junk], new JunkRunOptions { MinimumLevel = ConfidenceLevel.Good, DryRun = true },
                () => false, out _).Single();

            Assert.AreEqual(JunkStatus.WouldDelete, report.Status);
            Assert.AreEqual(nameof(ScheduledTaskJunk), report.Type);
            Assert.AreEqual(0, _scheduler.Deleted.Count);
        }

        [TestMethod]
        public void ConsoleRun_BacksUpThenDeletes()
        {
            var junk = OwnTask();

            var report = JunkExecutor.Run([junk],
                new JunkRunOptions { MinimumLevel = ConfidenceLevel.Good, Backup = true, BackupDirectory = _dir },
                () => false, out _).Single();

            Assert.AreEqual(JunkStatus.Deleted, report.Status, report.Error);
            Assert.AreEqual(1, Directory.GetFiles(_dir, "*.xml", SearchOption.AllDirectories).Length);
            CollectionAssert.AreEqual(new[] { junk.TaskPath }, _scheduler.Deleted);
        }

        [TestMethod]
        public void ConsoleRun_ProtectedTask_IsKept()
        {
            var junk = Junk(@"\Microsoft\Windows\BcuTest\Check", ScheduledTaskScannerTests.Exec(AppExe));

            var report = JunkExecutor.Run([junk], new JunkRunOptions { MinimumLevel = ConfidenceLevel.Good },
                () => false, out _).Single();

            Assert.AreEqual(JunkStatus.Protected, report.Status);
            Assert.AreEqual(0, _scheduler.Deleted.Count);
        }
    }

    /// <summary>Text rules only: nothing is read from the system except environment variables.</summary>
    [TestClass]
    public class ScheduledTaskRulesTests
    {
        private static readonly string Windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

        [TestMethod]
        [DataRow(@"\Microsoft\Windows", true)]
        [DataRow(@"\Microsoft\Windows\", true)]
        [DataRow(@"\Microsoft\Windows\Defrag\ScheduledDefrag", true)]
        [DataRow(@"/Microsoft/Windows/Defrag/ScheduledDefrag", true)]
        [DataRow(@"\ Microsoft \ Windows \Task", true)]
        [DataRow(@"\Vendor\..\Microsoft\Windows\Task", true)]
        [DataRow(@"Vendor\Task", true)]
        [DataRow(null, true)]
        [DataRow(@"\Microsoft\WindowsTools\Task", false)]
        [DataRow(@"\Microsoft\Office\Task", false)]
        [DataRow(@"\Vendor\Microsoft\Windows\Task", false)]
        [DataRow(@"\Task", false)]
        public void IsProtectedTaskPath(string path, bool expected)
        {
            Assert.AreEqual(expected, ScheduledTaskRules.IsProtectedTaskPath(path));
        }

        [TestMethod]
        [DataRow(@"C:\Program Files\App\cmd.exe", true)]
        [DataRow(@"C:\Program Files\App\PowerShell.EXE", true)]
        [DataRow("\"C:\\Program Files\\App\\wscript.exe\"", true)]
        [DataRow("schtasks", true)]
        [DataRow("", true)]
        [DataRow(null, true)]
        [DataRow(@"C:\Program Files\App\cmdline.exe", false)]
        [DataRow(@"C:\Program Files\App\updater.exe", false)]
        public void IsSharedSystemProgram(string path, bool expected)
        {
            Assert.AreEqual(expected, ScheduledTaskRules.IsSharedSystemProgram(path, @"C:\Windows"));
        }

        [TestMethod]
        public void IsSharedSystemProgram_AnyFileInTheWindowsDirectory()
        {
            Assert.IsTrue(ScheduledTaskRules.IsSharedSystemProgram(Path.Combine(Windows, "System32", "anything.exe")));
            Assert.IsTrue(ScheduledTaskRules.IsSharedSystemProgram(Path.Combine(Windows, "SysWOW64", "sub", "anything.exe")));
            Assert.IsFalse(ScheduledTaskRules.IsSharedSystemProgram(Windows + "Apps\\anything.exe"));
        }

        [TestMethod]
        public void ReadActions_ReadsEveryActionInOrder()
        {
            var xml = ScheduledTaskScannerTests.TaskXml(
                ScheduledTaskScannerTests.Exec("\"C:\\Program Files\\App\\a.exe\"", "/x", @"C:\Program Files\App"),
                "<ShowMessage><Title>T</Title><Body>B</Body></ShowMessage>",
                ScheduledTaskScannerTests.Exec("relative.exe"));

            var actions = ScheduledTaskRules.ReadActions(xml);

            Assert.AreEqual(3, actions.Count);
            Assert.AreEqual(new ScheduledTaskAction(true, "\"C:\\Program Files\\App\\a.exe\"", @"C:\Program Files\App\a.exe", @"C:\Program Files\App"), actions[0]);
            Assert.IsFalse(actions[1].IsExec);
            Assert.AreEqual(new ScheduledTaskAction(true, "relative.exe", null, null), actions[2]);
        }

        [TestMethod]
        [DataRow(@"C:\Program Files\App\a.exe:stream")]
        [DataRow(@"\\?\C:\Program Files\App\a.exe")]
        [DataRow(@"C:a.exe")]
        [DataRow(@"\App\a.exe")]
        [DataRow(@"a.exe")]
        [DataRow(@"%LocalAppData%\App\a.exe")]
        [DataRow(@"C:\Program Files\App\run.exe C:\Windows\System32\cmd.exe")]
        public void ResolveFullPath_TextThatIsNotOneFullPath_IsNull(string text)
        {
            Assert.IsNull(ScheduledTaskRules.ResolveFullPath(text));
        }

        [TestMethod]
        public void ResolveFullPath_NormalizesTheFullPath()
        {
            Assert.AreEqual(@"C:\Program Files\Other\a.exe", ScheduledTaskRules.ResolveFullPath(@"""C:\Program Files\App\..\Other\a.exe"""));
        }
    }
}
