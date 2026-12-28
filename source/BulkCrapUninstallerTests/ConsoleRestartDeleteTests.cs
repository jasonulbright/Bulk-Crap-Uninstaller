using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BCU_console;
using BulkCrapUninstallerTests.Junk;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     "--restart-delete": an item that is in use is scheduled for the next restart, after every other check.
    ///     The result says "scheduled", never "deleted". Nothing here writes the real restart list of Windows.
    /// </summary>
    [TestClass]
    public class ConsoleRestartDeleteTests
    {
        /// <summary>A file or folder whose delete fails, as it does when another program holds a file of it open.</summary>
        private sealed class InUseJunk : FileSystemJunk
        {
            public InUseJunk(FileSystemInfo path, int score = 40) : base(path, new ApplicationUninstallerEntry { DisplayName = "Zq Restart Program" }, null)
            {
                Confidence.Add(new ConfidenceRecord(score, "test reason"));
            }

            public int DeleteCalls { get; private set; }

            public override void Delete()
            {
                DeleteCalls++;
                throw new IOException("The process cannot access the file because it is being used by another process.");
            }
        }

        private string _dir, _program;
        private IReadOnlyList<string> _savedProgramRoots, _savedPackageRoots;
        private Func<RegistryKeyJunk, string> _savedKeyData;
        private Func<RegistryValueJunk, string> _savedValueData;
        private Func<IEnumerable<string>> _savedValueSource;

        [TestInitialize]
        public void Setup()
        {
            _dir = PathResolver.ResolvePath(Path.Combine(Path.GetTempPath(), "bcu-fixtures", "console-restart-delete", Guid.NewGuid().ToString("N")));
            _program = Path.Combine(_dir, "Zq Restart Program");
            Directory.CreateDirectory(_program);

            _savedValueData = InstalledGuard.ValueData;
            InstalledGuard.ValueData = _ => null;
            _savedKeyData = InstalledGuard.KeyData;
            InstalledGuard.KeyData = _ => null;
            _savedValueSource = RegistryReferences.ValueSource;
            RegistryReferences.ValueSource = () => Array.Empty<string>();
            RegistryReferences.ResetCache();
            _savedProgramRoots = InstalledGuard.ProgramRoots;
            InstalledGuard.ProgramRoots = _savedProgramRoots.Append(_dir).ToList();
            _savedPackageRoots = InstalledGuard.PackageRoots;
        }

        [TestCleanup]
        public void Cleanup()
        {
            InstalledGuard.ValueData = _savedValueData;
            InstalledGuard.KeyData = _savedKeyData;
            RegistryReferences.ValueSource = _savedValueSource;
            RegistryReferences.ResetCache();
            InstalledGuard.ProgramRoots = _savedProgramRoots;
            InstalledGuard.PackageRoots = _savedPackageRoots;
            Directory.Delete(_dir, true);
        }

        private RestartDeleteTests.MemoryQueue _queue;

        private JunkRunOptions Options(bool restartDelete, string scope = null, bool dryRun = false)
        {
            _queue = new RestartDeleteTests.MemoryQueue();
            return new JunkRunOptions
            {
                MinimumLevel = ConfidenceLevel.Good,
                DryRun = dryRun,
                Backup = false,
                Installed = Array.Empty<ApplicationUninstallerEntry>(),
                RestartDelete = restartDelete,
                RestartScope = _ => scope ?? _program,
                RestartQueue = _queue,
                RestartEnvironment = new RestartDeleteEnvironment { TrustedRoots = new[] { _dir } }
            };
        }

        private static List<JunkItemReport> Run(IEnumerable<IJunkResult> items, JunkRunOptions options) =>
            JunkExecutor.Run(items, options, () => false, out _);

        private string MakeFile(string relative)
        {
            var path = Path.Combine(_program, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "x");
            return path;
        }

        [TestMethod]
        public void WithoutTheOption_AnItemInUse_Fails_AndNothingIsQueued()
        {
            var locked = MakeFile("locked.dll");
            using var hold = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read);
            var junk = new InUseJunk(new FileInfo(locked));

            var report = Run(new[] { junk }, Options(false)).Single();

            Assert.AreEqual(JunkStatus.Failed, report.Status);
            Assert.AreEqual(0, _queue.Queued.Count);
        }

        [TestMethod]
        public void WithTheOption_AnItemInUse_IsScheduledForRestart_NotDeleted()
        {
            var locked = MakeFile("locked.dll");
            using var hold = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read);
            var junk = new InUseJunk(new FileInfo(locked));

            var report = Run(new[] { junk }, Options(true)).Single();

            Assert.AreEqual(JunkStatus.ScheduledForRestart, report.Status);
            Assert.IsNull(report.Error);
            StringAssert.Contains(report.Note, "not deleted yet");
            CollectionAssert.AreEqual(new[] { locked }, _queue.Queued);
            Assert.IsTrue(File.Exists(locked));
        }

        [TestMethod]
        public void WithTheOption_AFolderWithALockedFile_IsScheduledAsFilesThenFolders()
        {
            var locked = MakeFile(@"bin\locked.dll");
            MakeFile("readme.txt");
            using var hold = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read);
            var junk = new InUseJunk(new DirectoryInfo(_program));

            var report = Run(new[] { junk }, Options(true)).Single();

            Assert.AreEqual(JunkStatus.ScheduledForRestart, report.Status);
            Assert.AreEqual(_program, _queue.Queued.Last());
            Assert.IsTrue(_queue.Queued.Take(2).All(File.Exists), "the files are first");
        }

        [TestMethod]
        public void WithTheOption_AnItemOutsideTheProgramLocation_Fails_WithTheReason()
        {
            var other = Path.Combine(_dir, "Another Program");
            Directory.CreateDirectory(other);
            var locked = Path.Combine(other, "locked.dll");
            File.WriteAllText(locked, "x");
            using var hold = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read);

            var report = Run(new[] { new InUseJunk(new FileInfo(locked)) }, Options(true)).Single();

            Assert.AreEqual(JunkStatus.Failed, report.Status);
            StringAssert.Contains(report.Error, "Not scheduled for the restart");
            StringAssert.Contains(report.Error, "not inside the program location");
            Assert.AreEqual(0, _queue.Queued.Count);
        }

        [TestMethod]
        public void WithTheOption_NoProgramLocation_Fails_AndNothingIsQueued()
        {
            var locked = MakeFile("locked.dll");
            using var hold = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read);
            var options = Options(true);
            options.RestartScope = _ => null;

            var report = Run(new[] { new InUseJunk(new FileInfo(locked)) }, options).Single();

            Assert.AreEqual(JunkStatus.Failed, report.Status);
            StringAssert.Contains(report.Error, "program location");
            Assert.AreEqual(0, _queue.Queued.Count);
        }

        [TestMethod]
        public void WithTheOption_ADeleteThatFailedForAnotherReason_IsNotScheduled()
        {
            var file = MakeFile("free.dll");

            var report = Run(new[] { new InUseJunk(new FileInfo(file)) }, Options(true)).Single();

            Assert.AreEqual(JunkStatus.Failed, report.Status);
            StringAssert.Contains(report.Error, "no file or folder of the item is in use");
            Assert.AreEqual(0, _queue.Queued.Count);
        }

        [TestMethod]
        public void WithTheOption_AProtectedItem_StaysProtected_AndIsNeverTried()
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var junk = new InUseJunk(new DirectoryInfo(Path.Combine(windows, "System32", "drivers")));
            var options = Options(true, windows);

            var report = Run(new[] { junk }, options).Single();

            Assert.AreEqual(JunkStatus.Protected, report.Status);
            Assert.AreEqual(0, junk.DeleteCalls, "the delete is not tried for a protected item");
            Assert.AreEqual(0, _queue.Queued.Count);
        }

        [TestMethod]
        public void WithTheOption_ADryRun_ChangesNothingAndReportsWouldDelete()
        {
            var locked = MakeFile("locked.dll");
            using var hold = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read);

            var report = Run(new[] { new InUseJunk(new FileInfo(locked)) }, Options(true, dryRun: true)).Single();

            Assert.AreEqual(JunkStatus.WouldDelete, report.Status);
            Assert.AreEqual(0, _queue.Queued.Count);
        }

        [TestMethod]
        public void AChildOfAScheduledFolder_IsNotScheduledAgain()
        {
            var locked = MakeFile(@"bin\locked.dll");
            using var hold = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read);
            var folder = new InUseJunk(new DirectoryInfo(_program));
            var child = new InUseJunk(new FileInfo(locked));

            var reports = Run(new IJunkResult[] { folder, child }, Options(true));

            Assert.AreEqual(JunkStatus.ScheduledForRestart, reports[0].Status);
            Assert.AreEqual(JunkStatus.Skipped, reports[1].Status);
            Assert.AreEqual(0, child.DeleteCalls);
        }

        // --- the result

        [TestMethod]
        public void ExitCode_ScheduledItemsOnly_Is3010()
        {
            Assert.AreEqual(3010, ExitCodes.ForJunk(0, 0, 0, 2));
            Assert.AreEqual(3010, ExitCodes.ForJunk(4, 0, 1, 1), "something was deleted and something is scheduled");
            Assert.AreEqual("RestartPending", ExitCodes.Describe(ExitCodes.RestartPending));
        }

        [TestMethod]
        public void ExitCode_AFailureOutranksAScheduledItem()
        {
            Assert.AreEqual(ExitCodes.SomeFailed, ExitCodes.ForJunk(0, 1, 0, 2), "one failed, one scheduled");
            Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.ForJunk(0, 3, 0, 0));
            Assert.AreEqual(ExitCodes.SomeFailed, ExitCodes.ForJunk(2, 1, 0, 0));
        }

        [TestMethod]
        public void ExitCode_WithoutScheduledItems_IsAsBefore()
        {
            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForJunk(3, 0, 0));
            Assert.AreEqual(ExitCodes.NothingRemoved, ExitCodes.ForJunk(0, 0, 2));
            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForJunk(0, 0, 0));
        }

        [TestMethod]
        public void ExitCode_UninstallWithLeftoversScheduled_Is3010_OnlyWhenTheRunWasOtherwiseSuccessful()
        {
            Assert.AreEqual(3010, ExitCodes.WithScheduledLeftovers(ExitCodes.Success, 1));
            Assert.AreEqual(ExitCodes.Success, ExitCodes.WithScheduledLeftovers(ExitCodes.Success, 0));
            Assert.AreEqual(ExitCodes.SomeFailed, ExitCodes.WithScheduledLeftovers(ExitCodes.SomeFailed, 1));
            Assert.AreEqual(ExitCodes.IncompleteScan, ExitCodes.WithScheduledLeftovers(ExitCodes.IncompleteScan, 1));
        }

        [TestMethod]
        public void Report_SaysScheduledForRestart_AndNeverDeleted()
        {
            var report = new JunkEnvelope { Mode = "remove" };
            report.Items.Add(new JunkItemReport { Item = @"C:\Program Files\Zq", Confidence = "Good", Status = JunkStatus.ScheduledForRestart, Note = "queued" });
            report.Items.Add(new JunkItemReport { Item = @"C:\Program Files\Zr", Confidence = "Good", Status = JunkStatus.Deleted });

            var lines = TextReport.Junk(report).ToList();

            Assert.AreEqual(1, report.Scheduled);
            Assert.AreEqual(1, report.Deleted);
            Assert.IsTrue(report.RestartRequired);
            StringAssert.Contains(lines[0], "ScheduledForRestart");
            Assert.IsFalse(lines[0].Contains("Deleted"));
            StringAssert.Contains(lines.Single(x => x.Contains("item(s)")), "1 scheduled for restart");
            Assert.IsTrue(lines.Any(x => x.StartsWith("Restart needed")), "the text says that a restart is needed and that nothing restarted");
        }

        [TestMethod]
        public void Report_WithoutScheduledItems_KeepsTheOldSummaryLine()
        {
            var report = new JunkEnvelope { Mode = "remove" };
            report.Items.Add(new JunkItemReport { Item = "x", Confidence = "Good", Status = JunkStatus.Deleted });

            var line = TextReport.Junk(report).Single(x => x.Contains("item(s)"));

            Assert.AreEqual("1 item(s): 1 deleted, 0 would be deleted, 0 failed, 0 protected, 0 already removed, 0 listed.", line);
            Assert.IsFalse(report.RestartRequired);
        }

        // --- the command line

        [TestMethod]
        public void Parse_RestartDelete_IsValidForJunkRemoveAndUninstallWithJ_Only()
        {
            Assert.IsTrue(ArgumentParser.Parse(new[] { "junk", "remove", "--orphans", "--level=Good", "--yes", "--restart-delete" }).IsValid);
            Assert.IsTrue(ArgumentParser.Parse(new[] { "uninstall", "--name", "x", "/J=Good", "--restart-delete" }).IsValid);

            Assert.IsFalse(ArgumentParser.Parse(new[] { "uninstall", "--name", "x", "--restart-delete" }).IsValid, "no leftover cleanup");
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "scan", "--orphans", "--restart-delete" }).IsValid, "a scan deletes nothing");
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list", "--restart-delete" }).IsValid);
        }

        [TestMethod]
        public void Parse_JunkRemoveWithoutTheOption_NeverSchedules()
        {
            var args = ArgumentParser.Parse(new[] { "junk", "remove", "--orphans", "--level=Good", "--yes" });

            Assert.IsTrue(args.IsValid);
            Assert.IsFalse(args.RestartDelete, "the delete at restart is an explicit opt-in");
        }

        [TestMethod]
        public void Parse_JunkPending_TakesNoOtherOption()
        {
            Assert.IsTrue(ArgumentParser.Parse(new[] { "junk", "pending" }).IsValid);
            Assert.IsTrue(ArgumentParser.Parse(new[] { "junk", "pending", "/F=json" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "pending", "--orphans" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "pending", "--yes" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "pending", "--name", "x" }).IsValid);
        }
    }
}
