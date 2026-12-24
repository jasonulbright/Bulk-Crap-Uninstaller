using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleJunkTests
    {
        private sealed class FakeJunk : IJunkResult
        {
            public FakeJunk(string name, int score, string app = "App")
            {
                Name = name;
                Application = new ApplicationUninstallerEntry { DisplayName = app };
                Confidence = new ConfidenceCollection();
                Confidence.Add(new ConfidenceRecord(score, "test reason"));
            }

            public string Name { get; }
            public bool BackedUp { get; private set; }
            public bool Deleted { get; private set; }
            public Exception BackupError { get; set; }
            public Exception DeleteError { get; set; }

            public ConfidenceCollection Confidence { get; }
            public IJunkCreator Source => null;
            public ApplicationUninstallerEntry Application { get; }

            public void Backup(string backupDirectory)
            {
                if (BackupError != null) throw BackupError;
                BackedUp = true;
            }

            public void Delete()
            {
                if (DeleteError != null) throw DeleteError;
                Deleted = true;
            }

            public string GetDisplayName() => Name;
            public void Open() { }
            public string ToLongString() => Name;
        }

        private string _dir;

        [TestInitialize]
        public void MakeFixtureDir()
        {
            _dir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "cli", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TestCleanup]
        public void RemoveFixtureDir()
        {
            if (Directory.Exists(_dir))
                Directory.Delete(_dir, true);
        }

        private JunkRunOptions Options(ConfidenceLevel level, bool dryRun = false, bool backup = true) => new()
        {
            MinimumLevel = level,
            DryRun = dryRun,
            Backup = backup,
            BackupDirectory = Path.Combine(_dir, "backup")
        };

        private static List<FakeJunk> Items() => new()
        {
            new FakeJunk("very good", 10),
            new FakeJunk("good", 3),
            new FakeJunk("bad", -1)
        };

        // --- executor

        [TestMethod]
        public void Run_OnlyItemsAtOrAboveTheLevelAreDeleted()
        {
            var items = Items();

            var report = JunkExecutor.Run(items, Options(ConfidenceLevel.Good), () => false, out var cancelled);

            Assert.IsFalse(cancelled);
            CollectionAssert.AreEqual(new[] { "very good", "good" }, report.Select(x => x.Item).ToArray());
            Assert.IsTrue(items[0].Deleted);
            Assert.IsTrue(items[1].Deleted);
            Assert.IsFalse(items[2].Deleted);
            Assert.IsTrue(report.All(x => x.Status == JunkStatus.Deleted));
        }

        [TestMethod]
        public void Run_DryRun_DeletesAndBacksUpNothing()
        {
            var items = Items();

            var report = JunkExecutor.Run(items, Options(ConfidenceLevel.Unknown, dryRun: true), () => false, out _);

            Assert.AreEqual(3, report.Count);
            Assert.IsTrue(report.All(x => x.Status == JunkStatus.WouldDelete));
            Assert.IsFalse(items.Any(x => x.Deleted || x.BackedUp));
            Assert.IsFalse(Directory.Exists(Path.Combine(_dir, "backup")));
        }

        [TestMethod]
        public void Run_BacksUpBeforeDeleting_AndCreatesTheBackupFolder()
        {
            var items = Items().Take(1).ToList();

            JunkExecutor.Run(items, Options(ConfidenceLevel.Good), () => false, out _);

            Assert.IsTrue(items[0].BackedUp);
            Assert.IsTrue(items[0].Deleted);
            Assert.IsTrue(Directory.Exists(Path.Combine(_dir, "backup")));
        }

        [TestMethod]
        public void Run_NoBackup_DoesNotBackUp()
        {
            var items = Items().Take(1).ToList();

            JunkExecutor.Run(items, Options(ConfidenceLevel.Good, backup: false), () => false, out _);

            Assert.IsFalse(items[0].BackedUp);
            Assert.IsTrue(items[0].Deleted);
        }

        [TestMethod]
        public void Run_FailedBackup_KeepsTheItem()
        {
            var item = new FakeJunk("registry", 10) { BackupError = new IOException("disk full") };

            var report = JunkExecutor.Run(new[] { item }, Options(ConfidenceLevel.Good), () => false, out _);

            Assert.IsFalse(item.Deleted);
            Assert.AreEqual(JunkStatus.Failed, report[0].Status);
            StringAssert.Contains(report[0].Error, "disk full");
        }

        [TestMethod]
        public void Run_FailedDelete_IsReported_AndTheRunContinues()
        {
            var first = new FakeJunk("first", 10) { DeleteError = new UnauthorizedAccessException("denied") };
            var second = new FakeJunk("second", 10);

            var report = JunkExecutor.Run(new[] { first, second }, Options(ConfidenceLevel.Good), () => false, out _);

            Assert.AreEqual(JunkStatus.Failed, report[0].Status);
            Assert.AreEqual("denied", report[0].Error);
            Assert.AreEqual(JunkStatus.Deleted, report[1].Status);
            Assert.IsTrue(second.Deleted);
        }

        [TestMethod]
        public void Run_Cancelled_StopsBeforeTheNextItem()
        {
            var items = Items();
            var calls = 0;

            var report = JunkExecutor.Run(items, Options(ConfidenceLevel.Unknown), () => ++calls > 1, out var cancelled);

            Assert.IsTrue(cancelled);
            Assert.AreEqual(1, report.Count);
            Assert.IsFalse(items[1].Deleted);
        }

        [TestMethod]
        public void Describe_IncludesConfidenceScoreAndReasons()
        {
            var item = JunkExecutor.Describe(new FakeJunk("x", 3, "Contoso"));

            Assert.AreEqual("Contoso", item.Application);
            Assert.AreEqual("Good", item.Confidence);
            Assert.AreEqual(3, item.Score);
            CollectionAssert.AreEqual(new[] { "+3 test reason" }, item.Reasons);
            Assert.AreEqual(JunkStatus.Found, item.Status);
        }

        [TestMethod]
        public void Scan_ListsEverythingAtOrAboveTheLevel_WithoutDeleting()
        {
            var items = Items();

            var report = JunkExecutor.Scan(items, ConfidenceLevel.Unknown);

            Assert.AreEqual(3, report.Count);
            Assert.IsTrue(report.All(x => x.Status == JunkStatus.Found));
            Assert.IsFalse(items.Any(x => x.Deleted));
        }

        [TestMethod]
        public void UninstalledEntries_OnlyCompletedOnesHaveRemovableLeftovers()
        {
            var statuses = new[]
            {
                UninstallStatus.Completed, UninstallStatus.Failed, UninstallStatus.Skipped,
                UninstallStatus.Protected, UninstallStatus.Invalid, UninstallStatus.Waiting
            };
            var entries = statuses
                .Select(s => new BulkUninstallEntry(new ApplicationUninstallerEntry { DisplayName = s.ToString() }, false, s))
                .ToList();

            var result = JunkExecutor.UninstalledEntries(entries);

            CollectionAssert.AreEqual(new[] { "Completed" }, result.Select(x => x.DisplayName).ToArray());
        }

        // --- protected locations (the library checks, applied again before deleting)

        [TestMethod]
        public void IsProtected_WindowsDirectoryAndDriveRoot()
        {
            var windows = new FileSystemJunk(new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Windows)), null, null);
            var root = new FileSystemJunk(new DirectoryInfo(Path.GetPathRoot(Environment.SystemDirectory)), null, null);

            Assert.IsTrue(JunkExecutor.IsProtected(windows, out _));
            Assert.IsTrue(JunkExecutor.IsProtected(root, out var reason));
            Assert.AreEqual("drive root", reason);
        }

        [TestMethod]
        public void IsProtected_KnownFolderLikeProgramFiles()
        {
            var programFiles = new FileSystemJunk(
                new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)), null, null);

            Assert.IsTrue(JunkExecutor.IsProtected(programFiles, out _));
        }

        [TestMethod]
        public void IsProtected_OrdinaryFixtureFolderAndNonFileJunk_AreNotProtected()
        {
            if (_dir.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase))
                Assert.Inconclusive("The temp folder is inside the Windows directory.");

            Assert.IsFalse(JunkExecutor.IsProtected(new FileSystemJunk(new DirectoryInfo(_dir), null, null), out _));
            Assert.IsFalse(JunkExecutor.IsProtected(new FakeJunk("registry", 10), out _));
        }

        [TestMethod]
        public void Run_ProtectedItem_IsNeverDeleted_EvenAtTheHighestConfidence()
        {
            var windows = new FileSystemJunk(new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Windows)), null, null);
            windows.Confidence.Add(new ConfidenceRecord(20));

            // A dry run flag is not set: the executor must refuse by itself
            var report = JunkExecutor.Run(new[] { windows }, Options(ConfidenceLevel.Unknown, backup: false), () => false, out _);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            Assert.IsTrue(Directory.Exists(Environment.GetFolderPath(Environment.SpecialFolder.Windows)));
        }

        [TestMethod]
        public void Scan_MarksProtectedItems()
        {
            var windows = new FileSystemJunk(new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Windows)), null, null);
            windows.Confidence.Add(new ConfidenceRecord(20));

            Assert.AreEqual(JunkStatus.Protected, JunkExecutor.Scan(new[] { windows }, ConfidenceLevel.Unknown)[0].Status);
        }

        // --- silent deletion (permanent mode only, the Recycle Bin is not touched by tests)

        [TestMethod]
        public void SilentRecycle_DeletesFolderAndFile_WithoutDialog()
        {
            var folder = Path.Combine(_dir, "leftover");
            Directory.CreateDirectory(Path.Combine(folder, "sub"));
            File.WriteAllText(Path.Combine(folder, "sub", "a.txt"), "x");
            var file = Path.Combine(_dir, "single.txt");
            File.WriteAllText(file, "x");

            SilentRecycle.Delete(folder, allowUndo: false);
            SilentRecycle.Delete(file, allowUndo: false);

            Assert.IsFalse(Directory.Exists(folder));
            Assert.IsFalse(File.Exists(file));
        }

        [TestMethod]
        public void SilentRecycle_RelativePath_IsRejected()
        {
            Assert.ThrowsExactly<ArgumentException>(() => SilentRecycle.Delete("relative\\path", false));
        }

        [TestMethod]
        public void SilentRecycle_LockedFile_ThrowsInsteadOfShowingADialog()
        {
            var file = Path.Combine(_dir, "locked.txt");
            File.WriteAllText(file, "x");
            using var hold = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            Assert.ThrowsExactly<IOException>(() => SilentRecycle.Delete(file, false));
        }

        [TestMethod]
        [DataRow(1L, 100L, false, true)]
        [DataRow(100L, 100L, false, true)]
        [DataRow(101L, 100L, false, false)]
        [DataRow(1L, 100L, true, false)]
        [DataRow(1L, 0L, false, false)]
        public void CanRecycle_RefusesItemsTheBinWouldNotKeep(long size, long capacity, bool disabled, bool expected)
        {
            Assert.AreEqual(expected, SilentRecycle.CanRecycle(size, capacity, disabled));
        }

        // --- exit codes and reports

        [TestMethod]
        public void ForJunk_MapsFailures()
        {
            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForJunk(3, 0, 0));
            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForJunk(0, 0, 0));
            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForJunk(2, 0, 3));
            Assert.AreEqual(ExitCodes.NothingRemoved, ExitCodes.ForJunk(0, 0, 3));
            Assert.AreEqual(ExitCodes.SomeFailed, ExitCodes.ForJunk(2, 1, 0));
            Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.ForJunk(0, 2, 0));
            Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.ForJunk(0, 1, 4));
        }

        [TestMethod]
        public void JunkEnvelope_JsonHasCountsConfidenceAndReasons()
        {
            var report = JsonOutput.Fill(new JunkEnvelope { Mode = "scan", Level = "Unknown", Targets = { "App" } },
                "junk", ExitCodes.Success, true);
            report.Items = JunkExecutor.Scan(new[] { new FakeJunk("a", 10), new FakeJunk("b", 3) }, ConfidenceLevel.Unknown);

            var root = JsonDocument.Parse(JsonOutput.Serialize(report)).RootElement;

            Assert.AreEqual("junk", root.GetProperty("Command").GetString());
            Assert.AreEqual("scan", root.GetProperty("Mode").GetString());
            Assert.AreEqual(2, root.GetProperty("Found").GetInt32());
            Assert.AreEqual(0, root.GetProperty("Deleted").GetInt32());
            Assert.AreEqual("App", root.GetProperty("Targets")[0].GetString());
            var item = root.GetProperty("Items")[0];
            Assert.AreEqual("VeryGood", item.GetProperty("Confidence").GetString());
            Assert.AreEqual(10, item.GetProperty("Score").GetInt32());
            Assert.AreEqual("+10 test reason", item.GetProperty("Reasons")[0].GetString());
            Assert.AreEqual("Found", item.GetProperty("Status").GetString());
        }

        [TestMethod]
        public void JunkText_ListsItemsAndSummary()
        {
            var report = JsonOutput.Fill(new JunkEnvelope { Mode = "remove", DryRun = true }, "junk", 0, true);
            report.Items = JunkExecutor.Run(new[] { new FakeJunk("item", 10, "Contoso") },
                Options(ConfidenceLevel.Good, dryRun: true), () => false, out _);

            var lines = TextReport.Junk(report).ToList();

            Assert.AreEqual("WouldDelete (VeryGood): Contoso - item", lines[0]);
            Assert.AreEqual("1 item(s): 0 deleted, 0 failed, 0 protected.", lines[1]);
            Assert.AreEqual("Dry run finished. No changes were made.", lines[2]);
        }

        // --- arguments

        private static string Error(params string[] args) => ArgumentParser.Parse(args).Error;

        [TestMethod]
        public void Parse_JunkScan_WithSelectionIsValid()
        {
            var a = ArgumentParser.Parse(new[] { "junk", "scan", "--name", "Contoso" });

            Assert.IsNull(a.Error);
            Assert.AreEqual("scan", a.JunkAction);
        }

        [TestMethod]
        public void Parse_JunkNeedsActionAndExactlyOneSource()
        {
            Assert.IsNotNull(Error("junk"));
            Assert.IsNotNull(Error("junk", "wipe", "--name", "x"));
            Assert.IsNotNull(Error("junk", "scan"));
            Assert.IsNotNull(Error("junk", "scan", "--name", "x", "--orphans"));
            Assert.IsNotNull(Error("junk", "scan", "--name", "x", "--app-name", "y"));
            Assert.IsNull(Error("junk", "scan", "--orphans"));
            Assert.IsNull(Error("junk", "scan", "--app-name", "Old App", "--app-publisher", "Contoso"));
            Assert.IsNull(Error("junk", "scan", "list.bcul"));
        }

        [TestMethod]
        public void Parse_JunkRemove_NeedsLevelAndYesOrDryRun()
        {
            StringAssert.Contains(Error("junk", "remove", "--name", "x", "--yes"), "--level");
            StringAssert.Contains(Error("junk", "remove", "--name", "x", "--level=good"), "--yes");
            Assert.IsNull(Error("junk", "remove", "--name", "x", "--level=good", "--yes"));
            Assert.IsNull(Error("junk", "remove", "--name", "x", "--level", "Good", "--dry-run"));
        }

        [TestMethod]
        public void Parse_JunkLevel_RejectsNumbersAndUnknownNames()
        {
            Assert.IsNotNull(Error("junk", "scan", "--orphans", "--level=9"));
            Assert.IsNotNull(Error("junk", "scan", "--orphans", "--level=great"));
            Assert.IsNull(Error("junk", "scan", "--orphans", "--level=VERYGOOD"));
        }

        [TestMethod]
        public void Parse_JunkOptions_AreRejectedOutsideJunk()
        {
            Assert.IsNotNull(Error("list", "--orphans"));
            Assert.IsNotNull(Error("list", "--level=good"));
            Assert.IsNotNull(Error("uninstall", "a.bcul", "--yes"));
            Assert.IsNotNull(Error("junk", "scan", "--orphans", "/J=good"));
            Assert.IsNotNull(Error("junk", "scan", "--orphans", "--yes"));
        }

        [TestMethod]
        public void Parse_BackupOptions()
        {
            Assert.IsNull(Error("uninstall", "a.bcul", "/J", "--no-backup"));
            Assert.IsNull(Error("junk", "remove", "--orphans", "--level=good", "--yes", "--backup-dir", @"D:\b"));
            Assert.IsNotNull(Error("junk", "remove", "--orphans", "--level=good", "--yes", "--no-backup", "--backup-dir", @"D:\b"));
            Assert.IsNotNull(Error("list", "--no-backup"));
        }

        [TestMethod]
        public void Parse_OrphansCanNotBeCombinedWithLimitedSources()
        {
            StringAssert.Contains(Error("junk", "scan", "--orphans", "--sources", "registry"), "--sources");
            StringAssert.Contains(Error("junk", "remove", "--app-name", "Foo", "--sources", "store", "--level", "Good", "--yes"), "--sources");
            StringAssert.Contains(Error("junk", "scan", "--name", "Foo", "--sources", "store"), "--sources");
            StringAssert.Contains(Error("uninstall", "--name", "Foo", "/J", "--sources", "store"), "--sources");
            Assert.IsNull(Error("uninstall", "--name", "Foo", "--sources", "store"));
        }

        [TestMethod]
        public void Parse_AppPublisherNeedsAppName()
        {
            Assert.IsNotNull(Error("junk", "scan", "--orphans", "--app-publisher", "x"));
        }

        [TestMethod]
        public void Decide_Junk_Runs()
        {
            Assert.AreEqual(StartupAction.Run, CommandLine.Decide(new[] { "junk", "scan", "--orphans" }, false));
        }

        [TestMethod]
        public void DefaultBackupDirectory_IsTimeStampedPerRun()
        {
            var path = JunkExecutor.DefaultBackupDirectory(new DateTime(2026, 12, 23, 20, 5, 9));

            StringAssert.EndsWith(path, @"BCU-console\junk-backup\20261223-200509");
        }
    }
}
