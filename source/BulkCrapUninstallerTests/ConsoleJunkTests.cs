using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;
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
            // No test reads the data of a registry value from the registry of this computer
            _savedValueData = InstalledGuard.ValueData;
            InstalledGuard.ValueData = _ => null;
            _savedKeyData = InstalledGuard.KeyData;
            InstalledGuard.KeyData = _ => null;
            _savedValueSource = RegistryReferences.ValueSource;
            RegistryReferences.ValueSource = () => Array.Empty<string>();
            RegistryReferences.ResetCache();
            _savedCanBackUp = InstalledGuard.CanBackUpValue;
            InstalledGuard.CanBackUpValue = _ => true;
            // The fixture folder stands in for a program root, wherever the temporary folder of this computer is
            _savedProgramRoots = InstalledGuard.ProgramRoots;
            InstalledGuard.ProgramRoots = _savedProgramRoots.Append(InstalledGuard.ResolvePath(_dir)).ToList();
            _savedPackageRoots = InstalledGuard.PackageRoots;
        }

        private Func<RegistryValueJunk, bool> _savedCanBackUp;
        private Func<IEnumerable<string>> _savedValueSource;
        private IReadOnlyList<string> _savedProgramRoots;
        private IReadOnlyList<string> _savedPackageRoots;

        private Func<RegistryValueJunk, string> _savedValueData;
        private Func<RegistryKeyJunk, string> _savedKeyData;

        [TestCleanup]
        public void RemoveFixtureDir()
        {
            InstalledGuard.ValueData = _savedValueData;
            InstalledGuard.KeyData = _savedKeyData;
            InstalledGuard.CanBackUpValue = _savedCanBackUp;
            RegistryReferences.ValueSource = _savedValueSource;
            RegistryReferences.ResetCache();
            InstalledGuard.ProgramRoots = _savedProgramRoots;
            InstalledGuard.PackageRoots = _savedPackageRoots;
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

            Assert.IsFalse(JunkExecutor.IsProtected(new FileSystemJunk(Directory.CreateDirectory(Path.Combine(_dir, "GoneProduct")), null, null), out _));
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

        // --- live files of installed applications

        private ApplicationUninstallerEntry InstalledApp(string name, string location, string registryPath = null) => new()
        {
            DisplayName = name,
            InstallLocation = location,
            RegistryPath = registryPath
        };

        [TestMethod]
        public void Overlaps_SameParentAndChild_AreDetected_SiblingsAreNot()
        {
            Assert.IsTrue(JunkExecutor.Overlaps(@"C:\Program Files\Obsidian", @"C:\Program Files\Obsidian\"));
            Assert.IsTrue(JunkExecutor.Overlaps(@"C:\Program Files\Obsidian\locales", @"C:\Program Files\Obsidian"));
            Assert.IsTrue(JunkExecutor.Overlaps(@"C:\Program Files", @"C:\Program Files\Obsidian"));
            Assert.IsFalse(JunkExecutor.Overlaps(@"C:\Program Files\Obsidian2", @"C:\Program Files\Obsidian"));
            Assert.IsFalse(JunkExecutor.Overlaps(null, @"C:\Program Files\Obsidian"));
            Assert.IsFalse(JunkExecutor.Overlaps(@"C:\x", ""));
        }

        [TestMethod]
        public void Run_FolderInsideAnInstalledApplication_IsProtected_AndKept()
        {
            // Reproduction: the install folder of an installed program was listed as WouldDelete
            var appFolder = Path.Combine(_dir, "Obsidian");
            Directory.CreateDirectory(appFolder);
            var junk = new FileSystemJunk(new DirectoryInfo(appFolder), null, null);
            junk.Confidence.Add(new ConfidenceRecord(20));
            var options = Options(ConfidenceLevel.Unknown);
            options.Installed = new[] { InstalledApp("Obsidian", appFolder) };

            var report = JunkExecutor.Run(new[] { junk }, options, () => false, out _);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            StringAssert.Contains(report[0].Error, "Obsidian");
            Assert.IsTrue(Directory.Exists(appFolder));
        }

        [TestMethod]
        public void Run_DryRun_AlsoMarksTheInstalledFolderProtected_NotWouldDelete()
        {
            var appFolder = Path.Combine(_dir, "Obsidian");
            Directory.CreateDirectory(Path.Combine(appFolder, "sub"));
            var junk = new FileSystemJunk(new DirectoryInfo(Path.Combine(appFolder, "sub")), null, null);
            junk.Confidence.Add(new ConfidenceRecord(20));
            var options = Options(ConfidenceLevel.Unknown, dryRun: true);
            options.Installed = new[] { InstalledApp("Obsidian", appFolder) };

            var report = JunkExecutor.Run(new[] { junk }, options, () => false, out _);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
        }

        [TestMethod]
        public void Run_FolderHoldingAnInstalledApplication_IsProtected()
        {
            var appFolder = Path.Combine(_dir, "Vendor", "App");
            Directory.CreateDirectory(appFolder);
            var junk = new FileSystemJunk(new DirectoryInfo(Path.Combine(_dir, "Vendor")), null, null);
            junk.Confidence.Add(new ConfidenceRecord(20));
            var options = Options(ConfidenceLevel.Unknown);
            options.Installed = new[] { InstalledApp("App", appFolder) };

            var report = JunkExecutor.Run(new[] { junk }, options, () => false, out _);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            Assert.IsTrue(Directory.Exists(appFolder));
        }

        [TestMethod]
        public void Run_UninstallKeyOfAnInstalledApplication_IsProtected()
        {
            // Reproduction: the HKLM Uninstall key of an installed program was listed as WouldDelete
            const string key = @"HKEY_CURRENT_USER\Software\BcuFixture\Uninstall\Obsidian";
            var own = new RegistryKeyJunk(key, null, null);
            own.Confidence.Add(new ConfidenceRecord(20));
            var inside = new RegistryValueJunk(key + @"\Sub", "Value", null, null);
            inside.Confidence.Add(new ConfidenceRecord(20));
            var other = new RegistryKeyJunk(@"HKEY_CURRENT_USER\Software\BcuFixture\Uninstall\GoneProduct", null, null);
            other.Confidence.Add(new ConfidenceRecord(20));
            var options = Options(ConfidenceLevel.Unknown, dryRun: true);
            options.Installed = new[] { InstalledApp("Obsidian", null, key.ToLowerInvariant() + @"\") };

            var report = JunkExecutor.Run(new IJunkResult[] { own, inside, other }, options, () => false, out _);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            Assert.AreEqual(JunkStatus.Protected, report[1].Status);
            Assert.AreEqual(JunkStatus.WouldDelete, report[2].Status);
        }

        [TestMethod]
        public void Scan_MarksInstalledFilesProtected()
        {
            var appFolder = Path.Combine(_dir, "Obsidian");
            Directory.CreateDirectory(appFolder);
            var junk = new FileSystemJunk(new DirectoryInfo(appFolder), null, null);
            junk.Confidence.Add(new ConfidenceRecord(20));

            var report = JunkExecutor.Scan(new[] { junk }, ConfidenceLevel.Unknown, new[] { InstalledApp("Obsidian", appFolder) });

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
        }

        [TestMethod]
        public void Run_NoInstalledList_ChecksNothingMore()
        {
            var junk = new FakeJunk("x", 10);

            var report = JunkExecutor.Run(new[] { junk }, Options(ConfidenceLevel.Good), () => false, out _);

            Assert.AreEqual(JunkStatus.Deleted, report[0].Status);
        }

        [TestMethod]
        [DataRow("--app-name", "Brother")]
        [DataRow("--app-name", "Patch My PC Home Updater")]
        [DataRow("--app-publisher", "Brother")]
        [DataRow("--app-location", @"C:\ProgramData\Brother")]
        [DataRow("--name", "Obsidian")]
        [DataRow("--publisher", "Contoso")]
        [DataRow("--regex", "Obs.*")]
        [DataRow("--guid", "{00000000-0000-0000-0000-000000000000}")]
        [DataRow("--key", "Obsidian")]
        [DataRow("--source", "Msiexec")]
        [DataRow("--installed-after", "2020-01-01")]
        [DataRow("--installed-before", "2020-01-01")]
        [DataRow("--sources", "registry")]
        public void Parse_JunkRemove_RefusesEveryRemovedOption(string option, string value)
        {
            // Reproduction: junk remove --app-name Brother listed HKLM\SOFTWARE\Brother and C:\ProgramData\Brother
            foreach (var mode in new[] { "--yes", "--dry-run" })
            {
                var error = Error("junk", "remove", option, value, "--level=Good", mode);
                StringAssert.Contains(error, "no longer accepts");
                StringAssert.Contains(error, option);
                StringAssert.Contains(error, "junk scan");
            }
            StringAssert.Contains(Error("junk", "remove", option + "=" + value, "--orphans", "--level=Good", "--dry-run"), "no longer accepts");
        }

        [TestMethod]
        public void Parse_JunkRemove_RefusesExactAndListFileAndNothingAtAll()
        {
            StringAssert.Contains(Error("junk", "remove", "--name", "Obsidian", "--exact", "--level=VeryGood", "--yes"), "--exact");
            StringAssert.Contains(Error("junk", "remove", "--orphans", "--exact", "--level=Good", "--dry-run"), "--exact");
            StringAssert.Contains(Error("junk", "remove", "list.bcul", "--level=Good", "--yes"), "a list file");
            StringAssert.Contains(Error("junk", "remove", "--level=Good", "--dry-run"), "--orphans");
            StringAssert.Contains(Error("junk", "remove", "--orphans", "list.bcul", "--level=Good", "--dry-run"), "a list file");
        }

        [TestMethod]
        public void Parse_JunkScan_KeepsEverySelectionOption()
        {
            Assert.IsNull(Error("junk", "scan", "--name", "Obsidian", "--exact"));
            Assert.IsNull(Error("junk", "scan", "--publisher", "Contoso", "--regex", "Obs.*"));
            Assert.IsNull(Error("junk", "scan", "list.bcul"));
            Assert.IsNull(Error("junk", "scan", "--app-name", "Brother", "--app-publisher", "Brother", "--app-location", @"C:\ProgramData\Brother"));
            Assert.IsNull(Error("junk", "scan", "--orphans", "--level=Good"));
        }

        [TestMethod]
        public void Parse_JunkRemove_OrphansPath_NeedsGoodOrHigher()
        {
            Assert.IsNull(Error("junk", "remove", "--orphans", "--level=Good", "--dry-run"));
            Assert.IsNull(Error("junk", "remove", "--orphans", "--level=VeryGood", "--yes"));
            StringAssert.Contains(Error("junk", "remove", "--orphans", "--level=Questionable", "--dry-run"), "Good");
        }

        // --- names, links and vendor keys of installed applications

        private static ApplicationUninstallerEntry Installed(string name, string publisher = null, string location = null) => new()
        {
            DisplayName = name,
            Publisher = publisher,
            InstallLocation = location
        };

        [TestMethod]
        [DataRow("Obsidian ", "Obsidian", true)]
        [DataRow("  OBSIDIAN", "obsidian", true)]
        [DataRow("Beyond   Compare", "Beyond Compare 5", true)]
        [DataRow("Beyond Compare 5 Pro", "Beyond Compare 5", true)]
        [DataRow("Contoso", "Obsidian", false)]
        [DataRow("", "Obsidian", false)]
        [DataRow("ab", "abc", false)]
        public void NamesOverlap_IgnoresCaseSpacingAndContainment(string given, string installed, bool expected)
        {
            Assert.AreEqual(expected, InstalledGuard.NamesOverlap(given, installed));
        }

        [TestMethod]
        public void FindConflictingApplication_ChecksNameAndPublisherAgainstBoth()
        {
            // Reproductions: "Obsidian ", "Beyond Compare" and the publisher "Scooter Software"
            var apps = new[]
            {
                Installed("Obsidian", "Dynalist Inc"),
                Installed("Beyond Compare 5", "Scooter Software Inc."),
                Installed("Other", "Contoso")
            };

            Assert.AreEqual("Obsidian", InstalledGuard.FindConflictingApplication("Obsidian ", null, apps)?.DisplayName);
            Assert.AreEqual("Beyond Compare 5", InstalledGuard.FindConflictingApplication("Beyond Compare", null, apps)?.DisplayName);
            Assert.AreEqual("Beyond Compare 5", InstalledGuard.FindConflictingApplication("Zz", "Scooter Software", apps)?.DisplayName);
            Assert.AreEqual("Beyond Compare 5", InstalledGuard.FindConflictingApplication("Scooter Software", null, apps)?.DisplayName);
            Assert.IsNull(InstalledGuard.FindConflictingApplication("Zz Gone Product", "Nobody", apps));
        }

        [TestMethod]
        [DataRow(@"\\?\C:\Program Files\Obsidian", @"C:\Program Files\Obsidian")]
        [DataRow(@"\\?\UNC\localhost\C$\Program Files\Obsidian", @"C:\Program Files\Obsidian")]
        [DataRow(@"\\localhost\C$\Program Files\Obsidian", @"C:\Program Files\Obsidian")]
        [DataRow(@"\\127.0.0.1\d$", @"d:\")]
        public void StripPrefixes_MapsExtendedAndAdministrativeSharePaths(string path, string expected)
        {
            Assert.AreEqual(expected, InstalledGuard.StripPrefixes(path), true);
        }

        [TestMethod]
        public void StripPrefixes_ThisMachineNameIsMapped_OtherHostsAreNot()
        {
            Assert.AreEqual(@"C:\x", InstalledGuard.StripPrefixes($@"\\{Environment.MachineName}\C$\x"), true);
            Assert.AreEqual(@"\\otherhost\C$\x", InstalledGuard.StripPrefixes(@"\\otherhost\C$\x"));
        }

        [TestMethod]
        public void Overlaps_ExtendedLengthAndAdminSharePaths_AreTheSameFolder()
        {
            var folder = Path.Combine(_dir, "Obsidian");
            Directory.CreateDirectory(folder);
            var drive = folder.Substring(0, 1);
            var share = $@"\\localhost\{drive}$\{folder.Substring(3)}";

            Assert.IsTrue(JunkExecutor.Overlaps(@"\\?\" + folder, folder));
            Assert.IsTrue(JunkExecutor.Overlaps(share, folder));
            Assert.IsTrue(JunkExecutor.Overlaps(@"\\?\UNC\localhost\" + drive + "$\\" + folder.Substring(3), folder));
        }

        [TestMethod]
        public void Overlaps_JunctionToAFolder_IsTheTargetFolder()
        {
            var target = Path.Combine(_dir, "Real");
            var link = Path.Combine(_dir, "Link");
            Directory.CreateDirectory(Path.Combine(target, "sub"));
            // A junction needs no privilege, unlike a symbolic link
            using (var mklink = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
                   { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true }))
            {
                mklink.StandardOutput.ReadToEnd();
                mklink.WaitForExit();
            }
            Assert.IsTrue(Directory.Exists(link), "the junction was not created");

            try
            {
                Assert.IsTrue(JunkExecutor.Overlaps(link, target));
                Assert.IsTrue(JunkExecutor.Overlaps(Path.Combine(link, "sub"), target));
                Assert.IsFalse(JunkExecutor.Overlaps(Path.Combine(_dir, "Elsewhere"), target));
            }
            finally
            {
                // Removes the junction only, never the folder it points to
                Directory.Delete(link, false);
            }
        }

        [TestMethod]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Scooter Software", true)]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Scooter Software\Beyond Compare 5", true)]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Scooter Software\Beyond Compare 5\Settings", true)]
        [DataRow(@"HKEY_CURRENT_USER\Software\Scooter Software", true)]
        [DataRow(@"HKEY_CURRENT_USER\Software\Beyond Compare 5", true)]
        [DataRow(@"HKEY_CURRENT_USER\Software\Contoso\Gone Product", false)]
        [DataRow(@"HKEY_LOCAL_MACHINE\SYSTEM\Scooter Software", false)]
        public void IsVendorOrProductKey_ProtectsVendorAndProductKeysOfInstalledPrograms(string key, bool expected)
        {
            var apps = new[] { Installed("Beyond Compare 5", "Scooter Software Inc.") };

            Assert.AreEqual(expected, InstalledGuard.IsVendorOrProductKey(key, apps, out _));
        }

        [TestMethod]
        public void Run_VendorKeysOfAnInstalledProgram_AreProtected_InAnyHive()
        {
            var keys = new[]
            {
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Scooter Software\Beyond Compare 5",
                @"HKEY_CURRENT_USER\Software\Scooter Software\Beyond Compare 5",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Scooter Software",
                @"HKEY_CURRENT_USER\Software\Contoso\Gone"
            };
            var items = keys.Select(k => { var j = new RegistryKeyJunk(k, null, null); j.Confidence.Add(new ConfidenceRecord(20)); return (IJunkResult)j; }).ToList();
            var options = Options(ConfidenceLevel.Unknown, dryRun: true);
            options.Installed = new[] { Installed("Beyond Compare 5", "Scooter Software Inc.") };

            var report = JunkExecutor.Run(items, options, () => false, out _);

            CollectionAssert.AreEqual(
                new[] { JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.WouldDelete },
                report.Select(x => x.Status).ToArray());
        }

        private IReadOnlyList<string> _savedRoots;

        private void UseFixtureRoots(params string[] names)
        {
            _savedRoots = InstalledGuard.NameRoots;
            InstalledGuard.NameRoots = names.Select(n => InstalledGuard.ResolvePath(Path.Combine(_dir, n))).ToList();
        }

        [TestMethod]
        public void Run_AppDataFolderNamedLikeAnInstalledProgram_IsProtected()
        {
            // Reproduction: AppData\Roaming\obsidian of an installed Obsidian
            UseFixtureRoots("Roaming", "ProgramData");
            try
            {
                var named = Directory.CreateDirectory(Path.Combine(_dir, "Roaming", "obsidian", "Cache")).Parent;
                var publisher = Directory.CreateDirectory(Path.Combine(_dir, "ProgramData", "Dynalist"));
                var gone = Directory.CreateDirectory(Path.Combine(_dir, "Roaming", "GoneProduct"));
                var items = new[] { named, publisher, gone }.Select(d =>
                {
                    var j = new FileSystemJunk(d, null, null);
                    j.Confidence.Add(new ConfidenceRecord(20));
                    return (IJunkResult)j;
                }).ToList();
                var options = Options(ConfidenceLevel.Unknown, dryRun: true);
                options.Installed = new[] { Installed("Obsidian", "Dynalist Inc") };

                var report = JunkExecutor.Run(items, options, () => false, out _);

                CollectionAssert.AreEqual(
                    new[] { JunkStatus.Protected, JunkStatus.Protected, JunkStatus.WouldDelete },
                    report.Select(x => x.Status).ToArray());
            }
            finally { InstalledGuard.NameRoots = _savedRoots; }
        }

        [TestMethod]
        public void Run_OrphanFoldersOfProgramsWithoutInstallLocation_AreProtected()
        {
            // Reproduction: Google\Update, Citrix\ICA Client and Microsoft SQL Server listed by --orphans
            UseFixtureRoots("Program Files (x86)");
            try
            {
                var folders = new[] { @"Google\Update", @"Citrix\ICA Client", "Microsoft SQL Server", "Gone Vendor" }
                    .Select(p => Directory.CreateDirectory(Path.Combine(_dir, "Program Files (x86)", p))).ToList();
                var items = folders.Select(d =>
                {
                    var j = new FileSystemJunk(d, null, null);
                    j.Confidence.Add(new ConfidenceRecord(20));
                    return (IJunkResult)j;
                }).ToList();
                var options = Options(ConfidenceLevel.Unknown, dryRun: true);
                options.Installed = new[]
                {
                    Installed("Google Chrome", "Google LLC"),
                    Installed("Citrix Workspace", "Citrix Systems, Inc."),
                    Installed("Microsoft SQL Server 2019 Setup", "Microsoft Corporation")
                };

                var report = JunkExecutor.Run(items, options, () => false, out _);

                CollectionAssert.AreEqual(
                    new[] { JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.WouldDelete },
                    report.Select(x => x.Status).ToArray());
            }
            finally { InstalledGuard.NameRoots = _savedRoots; }
        }

        [TestMethod]
        public void Run_FolderWithTheUninstallerOfAnInstalledProgram_IsProtected()
        {
            var uninstallerFolder = Directory.CreateDirectory(Path.Combine(_dir, "SomeVendorDir"));
            var junk = new FileSystemJunk(uninstallerFolder, null, null);
            junk.Confidence.Add(new ConfidenceRecord(20));
            var app = Installed("Tool");
            app.UninstallerLocation = uninstallerFolder.FullName;
            var options = Options(ConfidenceLevel.Unknown, dryRun: true);
            options.Installed = new[] { app };

            var report = JunkExecutor.Run(new[] { junk }, options, () => false, out _);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
        }

        // --- long paths and the Recycle Bin policy

        [TestMethod]
        [DataRow(100, false)]
        [DataRow(258, false)]
        [DataRow(259, true)]
        [DataRow(400, true)]
        public void PathTooLongForShell_FromTheShellLimit(int length, bool expected)
        {
            Assert.AreEqual(expected, SilentRecycle.PathTooLongForShell(length));
        }

        [TestMethod]
        public void RecycleBinOffByPolicy_WhenEitherHiveSetsTheValue()
        {
            Assert.IsFalse(SilentRecycle.RecycleBinOffByPolicy(null, null));
            Assert.IsFalse(SilentRecycle.RecycleBinOffByPolicy(0, 0));
            Assert.IsTrue(SilentRecycle.RecycleBinOffByPolicy(1, null));
            Assert.IsTrue(SilentRecycle.RecycleBinOffByPolicy(null, 1));
            Assert.IsFalse(SilentRecycle.RecycleBinOffByPolicy("1", null));
        }

        [TestMethod]
        public void SilentRecycle_FolderWithAVeryLongDescendant_IsRefusedAndKept()
        {
            var folder = Path.Combine(_dir, "long");
            var deep = Path.Combine(folder, new string('a', 90), new string('b', 90), new string('c', 90));
            Directory.CreateDirectory(deep);
            File.WriteAllText(Path.Combine(deep, "f.txt"), "x");
            Assert.IsTrue(Path.Combine(deep, "f.txt").Length >= 259);

            var ex = Assert.ThrowsExactly<IOException>(() => SilentRecycle.Delete(folder, allowUndo: true));

            StringAssert.Contains(ex.Message, "not deleted");
            Assert.IsTrue(File.Exists(Path.Combine(deep, "f.txt")));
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
            Assert.AreEqual("1 item(s): 0 deleted, 1 would be deleted, 0 failed, 0 protected, 0 already removed, 0 listed.", lines[1]);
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
            StringAssert.Contains(Error("junk", "remove", "--orphans", "--yes"), "--level");
            StringAssert.Contains(Error("junk", "remove", "--orphans", "--level=good"), "--yes");
            Assert.IsNull(Error("junk", "remove", "--orphans", "--level=good", "--yes"));
            Assert.IsNull(Error("junk", "remove", "--orphans", "--level", "Good", "--dry-run"));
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
    

        // --- spelling variants, names inside other names, value names and value data

        private static readonly ApplicationUninstallerEntry[] VariantApps =
        {
            Installed("Spectra PDF", "Spectra Software GmbH"),
            Installed("DBeaver 26.3.1", "DBeaver Corp"),
            Installed("WinSCP 6.7.1", "Martin Prikryl", @"C:\BcuFixtureApps\WinSCP")
        };

        [TestMethod]
        [DataRow("Spectra PDF", "spectrapdf")]
        [DataRow("spectra-pdf", "spectrapdf")]
        [DataRow("DBeaver 26.3.1", "dbeaver")]
        [DataRow("DBeaver CE", "dbeaver")]
        [DataRow("DBeaver Community Edition (x64)", "dbeaver")]
        [DataRow("WinSCP 6.7.1", "winscp")]
        [DataRow("7-Zip 24.08 (x64)", "7zip")]
        [DataRow("Mozilla Firefox (x64 en-US)", "mozillafirefox")]
        [DataRow("Pro Tools", "protools")]
        [DataRow("Scooter Software Inc.", "scootersoftware")]
        [DataRow("Contoso Ltd", "contoso")]
        [DataRow("2024", "2024")]
        [DataRow("", "")]
        public void Canonical_DropsPunctuationAndTrailingVersionArchitectureAndEditionWords(string name, string expected)
        {
            Assert.AreEqual(expected, InstalledGuard.Canonical(name));
        }

        [TestMethod]
        [DataRow("SpectraPDF", "Spectra PDF", true)]
        [DataRow("spectra_pdf", "Spectra PDF", true)]
        [DataRow("DBeaver 25", "DBeaver 26.3.1", true)]
        [DataRow("DBeaver CE", "DBeaver 26.3.1", true)]
        [DataRow("DBeaverData", "DBeaver 26.3.1", true)]
        [DataRow("WinSCP 5", "WinSCP 6.7.1", true)]
        [DataRow("Gone Product 5", "WinSCP 6.7.1", false)]
        public void NamesOverlap_IgnoresPunctuationVersionAndEdition(string given, string installed, bool expected)
        {
            Assert.AreEqual(expected, InstalledGuard.NamesOverlap(given, installed));
        }

        [TestMethod]
        [DataRow("spectrapdf", "Spectra PDF", true)]
        [DataRow("DBeaverData", "DBeaver 26.3.1", true)]
        [DataRow("WinSCP", "WinSCP 6.7.1", true)]
        [DataRow("WinSCP 5", "WinSCP 6.7.1", true)]
        [DataRow("GoneProduct", "WinSCP 6.7.1", false)]
        public void NameLooksLike_IgnoresPunctuationVersionAndEdition(string segment, string installed, bool expected)
        {
            Assert.AreEqual(expected, InstalledGuard.NameLooksLike(segment, installed));
        }

        [TestMethod]
        [DataRow("SpectraPDF", "Spectra PDF")]
        [DataRow("DBeaver 25", "DBeaver 26.3.1")]
        [DataRow("DBeaver CE", "DBeaver 26.3.1")]
        [DataRow("DBeaverData", "DBeaver 26.3.1")]
        [DataRow("WinSCP 5", "WinSCP 6.7.1")]
        [DataRow("DBeever", "DBeaver 26.3.1")]
        [DataRow("com.spectrapdf.app", "Spectra PDF")]
        public void FindConflictingApplication_RefusesSpellingVariantsOfInstalledApplications(string appName, string expected)
        {
            // Reproductions: these --app-name values listed live data of the installed applications
            Assert.AreEqual(expected, InstalledGuard.FindConflictingApplication(appName, null, VariantApps)?.DisplayName);
        }

        [TestMethod]
        public void FindConflictingApplication_UnrelatedName_IsAccepted()
        {
            Assert.IsNull(InstalledGuard.FindConflictingApplication("Gone Product 5", "Nobody Ltd", VariantApps));
        }

        [TestMethod]
        public void InstalledIndex_FindsOwnerByNamePublisherAndInstallFolderName()
        {
            var index = new InstalledIndex(new[] { Installed("Editor Suite 3", "Contoso Ltd", @"C:\BcuFixtureApps\EdSuiteBin") });

            Assert.IsNotNull(index.FindOwner("editorsuite"));
            Assert.IsNotNull(index.FindOwner("Contoso"));
            Assert.IsNotNull(index.FindOwner("EdSuiteBin"));
            Assert.IsNotNull(index.FindOwner("com.contoso.editor"));
            Assert.IsNull(index.FindOwner("GoneProduct"));
            Assert.IsNull(index.FindOwner("{00000000-0000-0000-0000-000000000000}"));
            Assert.IsNull(index.FindOwner(""));
        }

        [TestMethod]
        public void MatchStringToName_IsTheMatcherOfTheScanners()
        {
            var app = Installed("DBeaver 26.3.1", "DBeaver Corp");
            foreach (var name in new[] { "DBeaverData", "dbeaver", "DBeever", "GoneProduct", "data" })
            {
                Assert.AreEqual(ConfidenceGenerators.MatchStringToProductName(app, name),
                    ConfidenceGenerators.MatchStringToName(app.DisplayNameTrimmed.ToLowerInvariant(), app.PublisherTrimmed.ToLower(), name), name);
            }
            Assert.IsTrue(ConfidenceGenerators.MatchStringToProductName(Installed("DBeaver 26.3.1"), "DBeaverData") >= 0);
        }

        private static IJunkResult Scored(JunkResultBase junk)
        {
            junk.Confidence.Add(new ConfidenceRecord(20));
            return junk;
        }

        private List<JunkItemReport> DryRun(IEnumerable<IJunkResult> items, params ApplicationUninstallerEntry[] installed)
        {
            var options = Options(ConfidenceLevel.Unknown, dryRun: true);
            options.Installed = installed;
            return JunkExecutor.Run(items, options, () => false, out _);
        }

        [TestMethod]
        public void Run_FoldersNamedLikeASpellingVariantOfAnInstalledProgram_AreProtected()
        {
            // Reproductions: %APPDATA%\spectrapdf, com.spectrapdf.app, Packages\SpectraPDF.ExplorerCommands_* and %APPDATA%\DBeaverData
            UseFixtureRoots("Roaming", "Local");
            try
            {
                var paths = new[]
                {
                    @"Roaming\spectrapdf", @"Roaming\com.spectrapdf.app", @"Local\Packages\SpectraPDF.ExplorerCommands_8wekyb3d8bbwe",
                    @"Roaming\DBeaverData", @"Local\Vendor\Deep\WinSCP", @"Roaming\GoneProduct", @"Local\Packages\Gone.Product_8wekyb3d8bbwe"
                };
                var items = paths.Select(p => Scored(new FileSystemJunk(Directory.CreateDirectory(Path.Combine(_dir, p)), null, null))).ToList();
                var file = Path.Combine(_dir, "Roaming", "WinSCP.ini");
                File.WriteAllText(file, "x");
                items.Add(Scored(new FileSystemJunk(new FileInfo(file), null, null)));

                var report = DryRun(items, VariantApps);

                CollectionAssert.AreEqual(
                    new[]
                    {
                        JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected,
                        JunkStatus.WouldDelete, JunkStatus.WouldDelete, JunkStatus.Protected
                    },
                    report.Select(x => x.Status).ToArray());
            }
            finally { InstalledGuard.NameRoots = _savedRoots; }
        }

        [TestMethod]
        public void Run_KeysNamedLikeASpellingVariantOfAnInstalledProgram_AreProtected_AtAnyDepth()
        {
            // Reproduction: HKCU\SOFTWARE\spectrapdf
            var keys = new[]
            {
                @"HKEY_CURRENT_USER\SOFTWARE\spectrapdf",
                @"HKEY_CURRENT_USER\Software\Classes\Applications\WinSCP.exe",
                @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\DBeaver",
                @"HKEY_CURRENT_USER\Software\Classes\spectrapdf.Document.1",
                @"HKEY_CURRENT_USER\Software\Classes\Applications\GoneProduct.exe"
            };

            var report = DryRun(keys.Select(k => Scored(new RegistryKeyJunk(k, null, null))), VariantApps);

            CollectionAssert.AreEqual(
                new[] { JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.WouldDelete },
                report.Select(x => x.Status).ToArray());
        }

        [TestMethod]
        public void Run_RegistryValue_IsCheckedByItsNameAndItsData()
        {
            // Reproduction: HKLM\Software\RegisteredApplications => WinSCP, where the key itself names no application
            const string key = @"HKEY_LOCAL_MACHINE\Software\RegisteredApplications";
            var data = new Dictionary<string, string>
            {
                ["WinSCP"] = null,
                ["FileTransferTool"] = @"Software\Martin Prikryl\WinSCP 2\Capabilities",
                ["Launcher1"] = "\"C:\\BcuFixtureApps\\WinSCP\\bin\\tool.exe\" /open",
                ["GoneProduct"] = @"Software\Gone Vendor\GoneProduct\Capabilities"
            };
            InstalledGuard.ValueData = junk => data[junk.ValueName];

            var report = DryRun(data.Keys.Select(name => Scored(new RegistryValueJunk(key, name, null, null))), VariantApps);

            CollectionAssert.AreEqual(
                new[] { JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.WouldDelete },
                report.Select(x => x.Status).ToArray());
            StringAssert.Contains(report[0].Error, "WinSCP 6.7.1");
            StringAssert.Contains(report[2].Error, "WinSCP 6.7.1");
        }

        [TestMethod]
        public void Run_ItemOfAnotherKind_IsCheckedByTheNamesInItsDescription()
        {
            var items = new[] { new FakeJunk(@"WinSCP (""C:\Tools\unregister.exe"" /s)", 20), new FakeJunk("GoneProduct (cleanup.exe)", 20) };

            var report = DryRun(items, VariantApps);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            Assert.AreEqual(JunkStatus.WouldDelete, report[1].Status);
        }

        [TestMethod]
        public void Run_KeyNamedByAGuid_IsCheckedByItsData()
        {
            // Reproduction: the COM class key of the shell extension of an installed WinSCP was offered
            const string live = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\CLSID\{E15E1D68-0D1C-49F7-BEB8-812B1E00FA60}";
            const string gone = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\CLSID\{00000000-0D1C-49F7-BEB8-812B1E00FA60}";
            InstalledGuard.KeyData = junk => junk.FullRegKeyPath == live
                ? "Drag extension\nC:\\BcuFixtureApps\\WinSCP\\DragExt64.dll\nApartment"
                : "Gone extension\nC:\\BcuFixtureGone\\ext.dll";

            var report = DryRun(new[] { Scored(new RegistryKeyJunk(live, null, null)), Scored(new RegistryKeyJunk(gone, null, null)) }, VariantApps);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            Assert.AreEqual(JunkStatus.WouldDelete, report[1].Status);
        }

        [TestMethod]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\*\shell\ZqGoneVerb")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Directory\shell\ZqGoneVerb")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Directory\Background\shell\ZqGoneVerb")]
        [DataRow(@"HKEY_CURRENT_USER\SOFTWARE\Classes\Drive\shell\ZqGoneVerb")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\ZqGone.file\shell\ZqGoneVerb\command")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Folder\shellex\ContextMenuHandlers\ZqGoneMenu")]
        public void Run_ShellVerbOfAGoneApplication_IsNotKeptForAnApplicationNamedLikeAKeyOfWindows(string key)
        {
            // Reproduction: with PowerShell 7 installed, every context menu command was kept because of the key name "shell"
            InstalledGuard.KeyData = _ => "command\n\"C:\\BcuFixtureGone\\ZqGone\\zqgone.exe\" \"%1\"";
            var apps = new[]
            {
                Installed("PowerShell 7-x64", "Microsoft Corporation"), Installed("Directory Opus", "GPSoftware"),
                Installed("Command Center", "Contoso"), Installed("Drive Tools 2", "Contoso"), Installed("Folder Painter", "Contoso"),
                Installed("Background Changer", "Contoso")
            };

            var report = DryRun(new[] { Scored(new RegistryKeyJunk(key, null, null)) }, apps);

            Assert.AreEqual(JunkStatus.WouldDelete, report[0].Status, report[0].Error);
        }

        [TestMethod]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\*\shell\PowerShell7x64", "PowerShell 7-x64")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Directory\shell\WinSCP", "WinSCP")]
        public void Run_ShellVerbNamedLikeAnInstalledApplication_IsProtected(string key, string owner)
        {
            InstalledGuard.KeyData = _ => "command";
            var apps = VariantApps.Append(Installed("PowerShell 7-x64", "Microsoft Corporation")).ToArray();

            var report = DryRun(new[] { Scored(new RegistryKeyJunk(key, null, null)) }, apps);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            StringAssert.Contains(report[0].Error, owner);
        }

        [TestMethod]
        public void Run_ShellVerbWhoseCommandStartsAnInstalledApplication_IsProtected()
        {
            InstalledGuard.KeyData = _ => "command\n\"C:\\BcuFixtureApps\\WinSCP\\WinSCP.exe\" \"%1\"";

            var report = DryRun(new[] { Scored(new RegistryKeyJunk(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\*\shell\ZqGoneVerb", null, null)) }, VariantApps);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
        }

        // Applications whose names start with a generic word
        private static readonly ApplicationUninstallerEntry[] GenericStartApps =
        {
            Installed("App Resolver", "Microsoft Corporation"), Installed("Apps Hub", "Contoso"),
            Installed("Program Shelf", "Contoso"), Installed("Data Lifeguard", "Contoso"),
            Installed("Update Notifier", "Contoso"), Installed("Uninstall Wizard 3", "Contoso")
        };

        [TestMethod]
        [DataRow("app")]
        [DataRow("App")]
        [DataRow("apps")]
        [DataRow("program")]
        [DataRow("data")]
        [DataRow("Update")]
        [DataRow("app-2023.5.8")]
        [DataRow("app_1.0")]
        [DataRow("--uninstall")]
        public void GenericWord_IsNotTheNameOfAnInstalledApplicationThatStartsWithIt(string word)
        {
            // Reproduction: "app" could be the installed application "App Resolver", its publisher or its folder
            Assert.IsTrue(InstalledGuard.IsGenericWord(word), word);
            Assert.IsNull(new InstalledIndex(GenericStartApps).FindOwner(word), word);
            foreach (var app in GenericStartApps)
                Assert.IsFalse(InstalledGuard.NameLooksLike(word, app.DisplayName), word + " / " + app.DisplayName);
        }

        [TestMethod]
        [DataRow("App Resolver", "App Resolver")]
        [DataRow("AppResolver", "App Resolver")]
        [DataRow("app resolver data", "App Resolver")]
        [DataRow("Data Lifeguard", "Data Lifeguard")]
        [DataRow("DataLifeguard", "Data Lifeguard")]
        [DataRow("Update Notifier", "Update Notifier")]
        [DataRow("Uninstall Wizard", "Uninstall Wizard 3")]
        public void NameOfAnInstalledApplicationThatStartsWithAGenericWord_IsStillItsName(string name, string owner)
        {
            Assert.IsFalse(InstalledGuard.IsGenericWord(name), name);
            Assert.IsTrue(InstalledGuard.NameLooksLike(name, owner), name);
            Assert.AreEqual(owner, new InstalledIndex(GenericStartApps).FindOwner(name)?.DisplayName, name);
        }

        [TestMethod]
        public void GenericWord_IsTheNameOfAnInstalledApplicationWithExactlyThatName()
        {
            var index = new InstalledIndex(new[] { Installed("App", "Contoso"), Installed("Zq Tool", "Launcher") });

            Assert.IsTrue(InstalledGuard.NameLooksLike("app", "App"));
            Assert.AreEqual("App", index.FindOwner("app")?.DisplayName);
            Assert.AreEqual("Zq Tool", index.FindOwner("launcher")?.DisplayName);
            // The version folder of Squirrel is not the application "App"
            Assert.IsFalse(InstalledGuard.NameLooksLike("app-2023.5.8", "App"));
            Assert.IsFalse(InstalledGuard.NameLooksLike("data", "App"));
        }

        [TestMethod]
        [DataRow("Launcher_3", "Launcher 3")]
        [DataRow("Launcher.3", "Launcher 3")]
        [DataRow("launcher-3", "Launcher 3")]
        [DataRow("Launcher3", "Launcher 3")]
        [DataRow("Launcher 3", "Launcher 3")]
        [DataRow("player-2", "Player 2")]
        [DataRow("Player_2", "Player 2")]
        public void GenericWordWithANumber_InAnotherSpelling_IsTheInstalledApplicationWithThatName(string segment, string owner)
        {
            var index = new InstalledIndex(new[] { Installed("Launcher 3", "Contoso"), Installed("Player 2", "Contoso") });

            Assert.IsTrue(InstalledGuard.NameLooksLike(segment, owner), segment);
            Assert.AreEqual(owner, index.FindOwner(segment)?.DisplayName, segment);
            // The other application, and a name that only starts with the word, are not matched
            Assert.IsFalse(InstalledGuard.NameLooksLike(segment, owner == "Launcher 3" ? "Player 2" : "Launcher 3"), segment);
            Assert.IsFalse(InstalledGuard.NameLooksLike("app", "App Resolver"));
            Assert.IsFalse(InstalledGuard.NameLooksLike("launcher", "Launcher 3"));
            Assert.IsFalse(InstalledGuard.NameLooksLike("Launcher_4", "Launcher 3"));
        }

        [TestMethod]
        public void Run_FolderNamedLikeAnInstalledApplicationWithAGenericName_IsProtected()
        {
            UseFixtureRoots("Roaming");
            try
            {
                var items = new[] { "Launcher_3", "player-2", "Launcher.3", "Launcher_4" }
                    .Select(x => Scored(new FileSystemJunk(Directory.CreateDirectory(Path.Combine(_dir, "Roaming", x)), null, null))).ToArray();

                var report = DryRun(items, Installed("Launcher 3", "Contoso"), Installed("Player 2", "Contoso"));

                Assert.AreEqual(JunkStatus.Protected, report[0].Status);
                Assert.AreEqual(JunkStatus.Protected, report[1].Status);
                Assert.AreEqual(JunkStatus.Protected, report[2].Status);
                Assert.AreEqual(JunkStatus.WouldDelete, report[3].Status, report[3].Error);
            }
            finally { InstalledGuard.NameRoots = _savedRoots; }
        }

        [TestMethod]
        [DataRow("Obsidian")]
        [DataRow("appdata")]
        [DataRow("Application Verifier")]
        [DataRow("app.ico")]
        [DataRow("1.2.3")]
        [DataRow("")]
        [DataRow(null)]
        public void IsGenericWord_NameOrOtherText_IsNot(string name)
        {
            Assert.IsFalse(InstalledGuard.IsGenericWord(name), name);
        }

        // The uninstall key of a Squirrel application, as the leftover guard reads it
        private const string SquirrelUninstallKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\zqsomnia";
        private const string SquirrelFolder = @"C:\Users\zq\AppData\Local\zqsomnia";

        private const string SquirrelUninstallKeyData =
            "DisplayIcon\n" + SquirrelFolder + "\\app.ico\n" +
            "DisplayName\nZqsomnia\nDisplayVersion\n2023.5.8\nPublisher\nZq Kong\n" +
            "InstallLocation\n" + SquirrelFolder + "\\app-2023.5.8\n" +
            "UninstallString\n\"" + SquirrelFolder + "\\Update.exe\" --uninstall\n" +
            "QuietUninstallString\n\"" + SquirrelFolder + "\\Update.exe\" --uninstall -s\n";

        [TestMethod]
        public void DryRun_OwnUninstallKeyOfTheApplication_WouldBeDeleted_WithAppResolverInstalled()
        {
            // Reproduction: a dry run of "uninstall /J" reported the uninstall key of the application itself as
            // Protected, because its DisplayIcon is "app.ico" and "App Resolver" is installed
            InstalledGuard.KeyData = _ => SquirrelUninstallKeyData;
            var target = InstalledApp("Zqsomnia", SquirrelFolder, SquirrelUninstallKey);
            var key = Scored(new RegistryKeyJunk(SquirrelUninstallKey, target, null));

            // The installed applications of a dry run, without the application that is uninstalled
            var report = DryRun(new[] { key }, GenericStartApps.Concat(VariantApps).ToArray());

            Assert.AreEqual(JunkStatus.WouldDelete, report[0].Status, report[0].Error);
        }

        [TestMethod]
        public void DryRun_UninstallKeyThatNamesAnInstalledApplication_IsStillProtected()
        {
            // The same key, but a value of it points to a program of an application that stays installed
            InstalledGuard.KeyData = _ => SquirrelUninstallKeyData + "Helper\nC:\\Tools\\AppResolver\\helper.exe\n";
            var target = InstalledApp("Zqsomnia", SquirrelFolder, SquirrelUninstallKey);
            var key = Scored(new RegistryKeyJunk(SquirrelUninstallKey, target, null));

            var report = DryRun(new[] { key }, GenericStartApps);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            StringAssert.Contains(report[0].Error, "App Resolver");
        }

        [TestMethod]
        public void DryRun_OwnUninstallKey_WhileTheApplicationCountsAsInstalled_IsProtected()
        {
            InstalledGuard.KeyData = _ => SquirrelUninstallKeyData;
            var target = InstalledApp("Zqsomnia", SquirrelFolder, SquirrelUninstallKey);

            var report = DryRun(new[] { Scored(new RegistryKeyJunk(SquirrelUninstallKey, target, null)) }, target);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
        }

        [TestMethod]
        public void Run_ItemFoundForAnInstalledApplication_IsProtected()
        {
            var app = Installed("Zq Tool");
            var junk = new RegistryKeyJunk(@"HKEY_CURRENT_USER\Software\Classes\CLSID\{11111111-0D1C-49F7-BEB8-812B1E00FA60}", app, null);
            var same = new RegistryKeyJunk(junk.FullRegKeyPath, Installed("Zq Tool"), null);

            var report = DryRun(new[] { Scored(junk), Scored(same) }, app);

            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            StringAssert.Contains(report[0].Error, "Zq Tool");
            // An entry that is not in the installed list is an uninstalled application
            Assert.AreEqual(JunkStatus.WouldDelete, report[1].Status);
        }

        [TestMethod]
        public void Run_FolderThatStartsWithTheFirstWordOfAnInstalledProgram_IsProtected()
        {
            // Reproduction: C:\Program Files\EA Games was offered at VeryGood next to an installed "EA app"
            UseFixtureRoots("Program Files");
            try
            {
                var items = new[] { "EA Games", "PackageManagement", "Bitwarden" }
                    .Select(p => Scored(new FileSystemJunk(Directory.CreateDirectory(Path.Combine(_dir, "Program Files", p)), null, null))).ToList();

                var report = DryRun(items, Installed("EA app", "Electronic Arts"));

                CollectionAssert.AreEqual(new[] { JunkStatus.Protected, JunkStatus.Protected, JunkStatus.WouldDelete },
                    report.Select(x => x.Status).ToArray());
                // A request by name is not refused for a shared first word alone
                Assert.IsNull(InstalledGuard.FindConflictingApplication("EA Sports Gone", null, new[] { Installed("EA app", "Electronic Arts") }));
            }
            finally { InstalledGuard.NameRoots = _savedRoots; }
        }

        [TestMethod]
        public void TextSegments_SplitsPathsQuotesAndExtensions()
        {
            CollectionAssert.AreEqual(new[] { "Vendor", "Tool.exe", "Tool", "open" },
                InstalledGuard.TextSegments("\"C:\\Program Files\\Vendor\\Tool.exe\" /open"));
            Assert.AreEqual(0, InstalledGuard.TextSegments(null).Count);
        }

        // --- shared folders of Windows and Microsoft components

        [TestMethod]
        public void Run_SharedWindowsAndMicrosoftFolders_AreProtected_WithNoInstalledApplicationNamingThem()
        {
            // Reproductions: listed by "junk remove --orphans" at Unknown and, for ModifiableWindowsApps, at Good
            UseFixtureRoots("Program Files (x86)", "Program Files");
            try
            {
                var paths = new[]
                {
                    @"Program Files (x86)\Microsoft.NET", @"Program Files (x86)\WindowsPowerShell", @"Program Files (x86)\Windows Kits\NETFXSDK",
                    @"Program Files (x86)\Nuget", @"Program Files\ModifiableWindowsApps", @"Program Files\dotnet\shared",
                    @"Program Files\Reference Assemblies", @"Program Files\Gone Vendor"
                };
                var items = paths.Select(p => Scored(new FileSystemJunk(Directory.CreateDirectory(Path.Combine(_dir, p)), null, null))).ToList();

                var report = DryRun(items);

                CollectionAssert.AreEqual(
                    Enumerable.Repeat(JunkStatus.Protected, 7).Append(JunkStatus.WouldDelete).ToArray(),
                    report.Select(x => x.Status).ToArray());
                Assert.IsTrue(JunkExecutor.IsProtected(items[4], out var reason));
                StringAssert.Contains(reason, "ModifiableWindowsApps");
            }
            finally { InstalledGuard.NameRoots = _savedRoots; }
        }

        [TestMethod]
        public void IsSharedSystemFolder_TheDeepestRootDecides()
        {
            UseFixtureRoots("Roaming", @"Roaming\Microsoft\Windows\Start Menu\Programs");
            try
            {
                var shortcutFolder = Directory.CreateDirectory(Path.Combine(_dir, @"Roaming\Microsoft\Windows\Start Menu\Programs\Gone Product"));
                var microsoft = Directory.CreateDirectory(Path.Combine(_dir, @"Roaming\Microsoft\Crypto"));

                Assert.IsFalse(InstalledGuard.IsSharedSystemFolder(shortcutFolder.FullName, out _));
                Assert.IsTrue(InstalledGuard.IsSharedSystemFolder(microsoft.FullName, out _));
            }
            finally { InstalledGuard.NameRoots = _savedRoots; }
        }

        // --- names that start with Microsoft

        /// <summary>
        /// Applications of a computer with Microsoft products. The first one is a folder application whose program
        /// files have the product name of Windows, as the folders of the WSUS console have.
        /// </summary>
        private static readonly ApplicationUninstallerEntry[] MicrosoftApps =
        {
            Installed("Microsoft® Windows® Operating System", "Microsoft Corporation", @"C:\BcuFixtureApps\Update Services\Tools"),
            Installed("Microsoft Edge", "Microsoft Corporation"),
            Installed("Microsoft Windows Desktop Runtime - 10.0.15 (x64)", "Microsoft Corporation"),
            Installed("PowerShell 7-x64", "Microsoft Corporation"),
            Installed("Beyond Compare 5", "Scooter Software Inc.")
        };

        [TestMethod]
        [DataRow("Microsoft Visual Studio Code", null)]
        [DataRow("Microsoft Visual Studio Code", "Microsoft Corporation")]
        [DataRow("Microsoft Visual Studio Code (User)", "Microsoft")]
        [DataRow("Microsoft Zq Gone Tool", null)]
        [DataRow("Zq Gone Tool", "Microsoft Corporation")]
        public void FindConflictingApplication_NameThatOnlySharesTheWordMicrosoft_IsAccepted(string name, string publisher)
        {
            // Reproduction: junk scan --app-name "Microsoft Visual Studio Code" ended with 87, "matches the installed
            // application Microsoft® Windows® Operating System"
            Assert.IsNull(InstalledGuard.FindConflictingApplication(name, publisher, MicrosoftApps)?.DisplayName);
        }

        [TestMethod]
        [DataRow("Microsoft Edge", null, "Microsoft Edge")]
        [DataRow("microsoft edge 131", null, "Microsoft Edge")]
        [DataRow("Edge", null, "Microsoft Edge")]
        [DataRow("Microsoft Windows Desktop Runtime", null, "Microsoft Windows Desktop Runtime - 10.0.15 (x64)")]
        [DataRow("Microsoft Windows Operating System", null, "Microsoft® Windows® Operating System")]
        [DataRow("PowerShell", "Microsoft Corporation", "PowerShell 7-x64")]
        [DataRow("Beyond Compare", "Microsoft Corporation", "Beyond Compare 5")]
        [DataRow("Zq Gone Tool", "Scooter Software", "Beyond Compare 5")]
        public void FindConflictingApplication_InstalledMicrosoftProduct_IsStillRefused(string name, string publisher, string expected)
        {
            Assert.AreEqual(expected, InstalledGuard.FindConflictingApplication(name, publisher, MicrosoftApps)?.DisplayName);
        }

        [TestMethod]
        [DataRow("Microsoft")]
        [DataRow("microsoft corporation")]
        [DataRow("Microsoft Corp.")]
        public void FindConflictingApplication_NameThatIsOnlyTheVendor_IsRefused(string name)
        {
            Assert.IsNotNull(InstalledGuard.FindConflictingApplication(name, null, MicrosoftApps));
        }

        [TestMethod]
        public void FindConflictingApplication_InstalledVisualStudioCode_IsRefused()
        {
            var apps = MicrosoftApps.Append(Installed("Microsoft Visual Studio Code (User)", "Microsoft Corporation")).ToArray();

            Assert.AreEqual("Microsoft Visual Studio Code (User)",
                InstalledGuard.FindConflictingApplication("Microsoft Visual Studio Code", null, apps)?.DisplayName);
        }

        [TestMethod]
        public void Run_ShortcutBelowTheStartMenu_IsNotAnItemOfMicrosoft()
        {
            // Reproduction: ...\Microsoft\Windows\Start Menu\Programs\Kong\Insomnia.lnk was Protected, "is named like
            // the installed application Microsoft® Windows® Operating System or its publisher"
            UseFixtureRoots("Roaming", @"Roaming\Microsoft\Windows\Start Menu\Programs", "ProgramData",
                @"ProgramData\Microsoft\Windows\Start Menu\Programs");
            try
            {
                var userMenu = Path.Combine(_dir, @"Roaming\Microsoft\Windows\Start Menu\Programs");
                var commonMenu = Path.Combine(_dir, @"ProgramData\Microsoft\Windows\Start Menu\Programs");
                var files = new[]
                {
                    Path.Combine(userMenu, @"Zq Vendor\Zq Gone.lnk"), Path.Combine(commonMenu, @"Zq Vendor\Zq Gone.lnk"),
                    // Shortcuts of installed applications
                    Path.Combine(userMenu, "Microsoft Edge.lnk"), Path.Combine(commonMenu, @"Scooter Software\Help.lnk")
                };
                foreach (var file in files)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    File.WriteAllText(file, "x");
                }
                var items = files.Select(f => Scored(new FileSystemJunk(new FileInfo(f), null, null))).ToList();
                items.Add(Scored(new FileSystemJunk(new DirectoryInfo(Path.Combine(userMenu, "Zq Vendor")), null, null)));
                // A folder of Microsoft itself stays protected
                items.Add(Scored(new FileSystemJunk(Directory.CreateDirectory(Path.Combine(_dir, @"Roaming\Microsoft\Zq Gone")), null, null)));

                var report = DryRun(items, MicrosoftApps);

                CollectionAssert.AreEqual(
                    new[]
                    {
                        JunkStatus.WouldDelete, JunkStatus.WouldDelete, JunkStatus.Protected, JunkStatus.Protected,
                        JunkStatus.WouldDelete, JunkStatus.Protected
                    },
                    report.Select(x => x.Status).ToArray(), string.Join(" | ", report.Select(x => x.Status + ": " + x.Error)));
            }
            finally { InstalledGuard.NameRoots = _savedRoots; }
        }

        [TestMethod]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Tracing\ZqGone_RASAPI32")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Tracing\ZqGone_RASMANCS")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\zqgone.exe")]
        [DataRow(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\App Paths\zqgone.exe")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\zqgone.exe")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\Windows Error Reporting\LocalDumps\zqgone.exe")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\RADAR\HeapLeakDetection\DiagnosedApplications\zqgone.exe")]
        public void Run_KeyOfAnUninstalledApplicationBelowTheMicrosoftKey_IsNotProtected(string key)
        {
            // Reproduction: HKLM\SOFTWARE\Microsoft\Tracing\Update_RASAPI32 was Protected as an item of the
            // installed application "Microsoft® Windows® Operating System"
            var report = DryRun(new[] { Scored(new RegistryKeyJunk(key, null, null)) }, MicrosoftApps);

            Assert.AreEqual(JunkStatus.WouldDelete, report.Single().Status, report.Single().Error);
        }

        [TestMethod]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft")]
        [DataRow(@"HKEY_CURRENT_USER\Software\Microsoft")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion")]
        // The keys directly below a container are lists of Windows or keys of Microsoft products
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Tracing")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Zq Gone")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Run")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\Windows Error Reporting")]
        // Keys of Windows and of Microsoft products at any depth, with a name that is not the name of the application
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\SMS\Mobile Client")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\SMS\Mobile Client\Software Distribution")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\CCM\CcmExec")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\ConfigMgr10\AdminUI")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Office\16.0\Common\InstallRoot")]
        [DataRow(@"HKEY_CURRENT_USER\Software\Microsoft\Office\16.0\Outlook\Profiles")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Office\ClickToRun\Configuration")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon\Zq")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\S-1-5-21-1")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\Packages\Zq")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows Defender\Exclusions\Paths")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography\Zq\Deep")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Zq Gone\Deep\Deeper")]
        // The lists themselves
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\RADAR\HeapLeakDetection")]
        // Keys of installed Microsoft products
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Edge\Extensions")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Edge\Zq\Deep")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\PowerShell\7")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\Beyond Compare 5")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Scooter Software\Beyond Compare 5")]
        public void Run_KeyOfWindowsOrOfAnInstalledMicrosoftProduct_IsProtected(string key)
        {
            var apps = MicrosoftApps.Concat(new[]
            {
                Installed("Configuration Manager Client", "Microsoft Corporation"),
                Installed("Microsoft 365 Apps for enterprise - en-us", "Microsoft Corporation")
            }).ToArray();

            var report = DryRun(new[] { Scored(new RegistryKeyJunk(key, null, null)), Scored(new RegistryValueJunk(key, "ZqGone", null, null)) }, apps);

            // A value in such a key is protected with the key, except in a list of Windows
            Assert.AreEqual(JunkStatus.Protected, report[0].Status);
            if (InstalledGuard.ApplicationListEntry(key) == null)
                Assert.AreEqual(JunkStatus.Protected, report[1].Status);
        }

        [TestMethod]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\SMS\Mobile Client")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Office\16.0\Common\InstallRoot")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon\Zq")]
        public void Run_DeepKeyOfWindowsOrOfAMicrosoftProduct_IsProtected_WithAnyListOfApplications(string key)
        {
            Assert.AreEqual(JunkStatus.Protected, DryRun(new[] { Scored(new RegistryKeyJunk(key, null, null)) }).Single().Status);
            Assert.AreEqual(JunkStatus.Protected,
                DryRun(new[] { Scored(new RegistryKeyJunk(key, null, null)) }, Installed("Beyond Compare 5", "Scooter Software Inc.")).Single().Status);
        }

        [TestMethod]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\ZqGone Vendor\ZqGone Tool")]
        [DataRow(@"HKEY_CURRENT_USER\Software\ZqGone Vendor\ZqGone Tool\Settings")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\ZqGone Vendor")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ZqGone Tool_is1")]
        public void Run_KeyOfAnUninstalledThirdPartyApplication_IsNotProtected(string key)
        {
            var apps = MicrosoftApps.Append(Installed("Configuration Manager Client", "Microsoft Corporation")).ToArray();

            var report = DryRun(new[] { Scored(new RegistryKeyJunk(key, null, null)) }, apps);

            Assert.AreEqual(JunkStatus.WouldDelete, report.Single().Status, report.Single().Error);
        }

        [TestMethod]
        public void Run_KeysBelowTheMicrosoftKey_WithNoInstalledApplication_KeepTheContainersProtected()
        {
            var keys = new[]
            {
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft", @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Tracing\ZqGone_RASAPI32"
            };

            var report = DryRun(keys.Select(k => Scored(new RegistryKeyJunk(k, null, null))));

            CollectionAssert.AreEqual(
                new[] { JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.WouldDelete },
                report.Select(x => x.Status).ToArray());
        }

        [TestMethod]
        public void Run_ValueBelowAWindowsKey_IsJudgedByItsNameAndData()
        {
            const string run = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
            InstalledGuard.ValueData = junk => junk.ValueName == "ZqGone"
                ? "\"C:\\BcuFixtureGone\\ZqGone\\zqgone.exe\" /tray"
                : "\"C:\\BcuFixtureApps\\Scooter\\BCompare.exe\" /tray";

            var report = DryRun(new[]
            {
                Scored(new RegistryValueJunk(run, "ZqGone", null, null)),
                Scored(new RegistryValueJunk(run, "Beyond Compare 5", null, null))
            }, MicrosoftApps);

            CollectionAssert.AreEqual(new[] { JunkStatus.WouldDelete, JunkStatus.Protected }, report.Select(x => x.Status).ToArray(),
                string.Join(" | ", report.Select(x => x.Status + ": " + x.Error)));
        }

        [TestMethod]
        public void KeySegments_BelowTheMicrosoftKey_TheContainerNamesAreNoOwner()
        {
            CollectionAssert.AreEqual(new[] { "ZqGone_RASAPI32" },
                InstalledGuard.KeySegments(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Tracing\ZqGone_RASAPI32"));
            CollectionAssert.AreEqual(new[] { "zqgone.exe" },
                InstalledGuard.KeySegments(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\zqgone.exe"));
            CollectionAssert.AreEqual(new[] { "zqgone.exe" },
                InstalledGuard.KeySegments(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\zqgone.exe"));
            // Outside the software hive, and a vendor whose name only starts with Microsoft, nothing changes
            CollectionAssert.AreEqual(new[] { "Microsoft", "Office", "Updater" }, InstalledGuard.KeySegments(@"\Microsoft\Office\Updater"));
            CollectionAssert.AreEqual(new[] { "Microsoft Zq", "Tool" }, InstalledGuard.KeySegments(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft Zq\Tool"));
            CollectionAssert.AreEqual(new[] { "Zq", "Microsoft", "Windows" }, InstalledGuard.KeySegments(@"HKEY_LOCAL_MACHINE\SOFTWARE\Zq\Microsoft\Windows"));
        }

        [TestMethod]
        public void Parse_JunkRemoveOrphans_NeedsGoodOrVeryGood()
        {
            foreach (var level in new[] { "Unknown", "Bad", "Questionable" })
            {
                StringAssert.Contains(Error("junk", "remove", "--orphans", "--level=" + level, "--dry-run"), "needs --level=Good");
                StringAssert.Contains(Error("junk", "remove", "--orphans", "--level=" + level, "--yes"), "needs --level=Good");
                Assert.IsNull(Error("junk", "scan", "--orphans", "--level=" + level));
            }
            Assert.IsNull(Error("junk", "remove", "--orphans", "--level=Good", "--dry-run"));
            Assert.IsNull(Error("junk", "remove", "--orphans", "--level=VeryGood", "--yes"));
        }

        // --- sources of installed applications that fail

        private abstract class FakeSource : IIndependantUninstallerFactory
        {
            // The scan for installed applications finds every factory type in the process, these too
            public static bool Armed;

            public bool IsEnabled() => Armed;
            public string DisplayName => GetType().Name;
            public abstract IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback);
        }

        private sealed class WorkingSource : FakeSource
        {
            public override IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback) =>
                new List<ApplicationUninstallerEntry> { Installed("Fixture Application") };
        }

        private sealed class ThrowingSource : FakeSource
        {
            public override IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback) =>
                Armed ? throw new IOException("the store is locked") : new List<ApplicationUninstallerEntry>();
        }

        private sealed class UnconstructibleSource : FakeSource
        {
            public UnconstructibleSource()
            {
                if (Armed)
                    throw new InvalidOperationException("the helper is missing");
            }

            public override IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback) =>
                new List<ApplicationUninstallerEntry>();
        }

        private sealed class RecordingReporter : IErrorReporter
        {
            public List<Exception> Errors { get; } = new();
            public void Report(Exception ex) => Errors.Add(ex);
        }

        [TestMethod]
        public void RunIndependentFactories_ReportsSourcesThatThrow_AndKeepsTheOthers()
        {
            var types = new[] { typeof(ThrowingSource), typeof(UnconstructibleSource), typeof(WorkingSource) };
            var failures = new List<FactoryFailure>();
            var reporter = new RecordingReporter();
            var savedReporter = UninstallToolsGlobalConfig.ErrorReporter;
            var dialogsBefore = ModalDialogGuard.Count;
            UninstallToolsGlobalConfig.ErrorReporter = reporter;
            FakeSource.Armed = true;
            try
            {
                var entries = ApplicationUninstallerFactory.RunIndependentFactories(types, _ => { }, failures);

                // The failure goes to the error reporter and never to a dialog
                Assert.AreEqual(1, reporter.Errors.Count);
                Assert.IsInstanceOfType(reporter.Errors[0], typeof(IOException));

                CollectionAssert.AreEqual(new[] { "Fixture Application" }, entries.Select(x => x.DisplayName).ToArray());
                CollectionAssert.AreEquivalent(new[] { nameof(ThrowingSource), nameof(UnconstructibleSource) },
                    failures.Select(x => x.Source).ToArray());
                Assert.IsInstanceOfType(failures.Single(x => x.Source == nameof(ThrowingSource)).Error, typeof(IOException));

                // Without a collection the failures are skipped as before
                Assert.AreEqual(1, ApplicationUninstallerFactory.RunIndependentFactories(types, _ => { }, null).Count);
                Assert.AreEqual(2, reporter.Errors.Count);
                Assert.AreEqual(dialogsBefore, ModalDialogGuard.Count);
            }
            finally
            {
                FakeSource.Armed = false;
                UninstallToolsGlobalConfig.ErrorReporter = savedReporter;
            }
        }

        [TestMethod]
        public void RunIndependentFactories_NoFailure_ReportsNothing()
        {
            var failures = new List<FactoryFailure>();
            FakeSource.Armed = true;
            try
            {
                ApplicationUninstallerFactory.RunIndependentFactories(new[] { typeof(WorkingSource) }, _ => { }, failures);
                Assert.AreEqual(0, failures.Count);
            }
            finally { FakeSource.Armed = false; }
        }

        [TestMethod]
        public void IncompleteScanProblem_NamesTheFailedSources_AndIsNullWithoutFailures()
        {
            Assert.IsNull(JunkExecutor.IncompleteScanProblem(null));
            Assert.IsNull(JunkExecutor.IncompleteScanProblem(new List<FactoryFailure>()));

            var problem = JunkExecutor.IncompleteScanProblem(new[] { new FactoryFailure("SteamFactory", new IOException("the store is locked")) });

            StringAssert.Contains(problem, "SteamFactory");
            StringAssert.Contains(problem, "the store is locked");
            StringAssert.Contains(problem, "incomplete");
            Assert.AreEqual("IncompleteScan", ExitCodes.Describe(ExitCodes.IncompleteScan));
            Assert.AreEqual(6, ExitCodes.IncompleteScan);
        }

        // --- places that never hold leftovers

        private void UseProgramRoots(params string[] names) =>
            InstalledGuard.ProgramRoots = names.Select(n => InstalledGuard.ResolvePath(Directory.CreateDirectory(Path.Combine(_dir, n)).FullName)).ToList();

        [TestMethod]
        public void Parse_JunkRemove_RefusesAppLocation_ScanAcceptsIt()
        {
            // Reproduction: junk remove --app-name Zzqxv --app-location C:\projects listed C:\projects
            StringAssert.Contains(Error("junk", "remove", "--app-name", "Zzqxv", "--app-location", @"C:\projects", "--level=Good", "--dry-run"),
                "--app-location");
            StringAssert.Contains(Error("junk", "remove", "--app-name", "Zzqxv", "--app-location", @"C:\projects", "--level=Good", "--yes"),
                "--app-location");
            Assert.IsNull(Error("junk", "scan", "--app-name", "Zzqxv", "--app-location", @"C:\projects"));
        }

        [TestMethod]
        public void Run_FoldersOutsideTheProgramRoots_AreProtected()
        {
            // Reproductions: C:\projects, %USERPROFILE%\.ssh, \OneDrive and \Documents were listed as WouldDelete
            UseProgramRoots(@"profile\AppData\Roaming", @"profile\AppData\Local", "Program Files");
            var paths = new[]
            {
                "projects", @"profile\.ssh", @"profile\OneDrive", @"profile\Documents", @"profile\Desktop\Gone Product", @"profile\.aws",
                @"profile\AppData\LocalLow\GoneProduct", @"profile\AppData\Local", "Program Files",
                @"profile\AppData\Local\Temp", @"profile\AppData\Local\Packages", @"profile\AppData\Local\Programs",
                @"profile\AppData\Local\Google\Chrome\User Data\Default", @"profile\AppData\Local\Google",
                @"profile\AppData\Roaming\Mozilla\Firefox\Profiles", @"profile\AppData\Local\BraveSoftware",
                @"profile\AppData\Local\GoneProduct", @"profile\AppData\Local\Programs\GoneProduct", @"Program Files\Gone Vendor\Gone Product"
            };
            var items = paths.Select(p => Scored(new FileSystemJunk(Directory.CreateDirectory(Path.Combine(_dir, p)), null, null))).ToList();

            var report = DryRun(items);

            CollectionAssert.AreEqual(
                Enumerable.Repeat(JunkStatus.Protected, 16).Concat(Enumerable.Repeat(JunkStatus.WouldDelete, 3)).ToArray(),
                report.Select(x => x.Status).ToArray(), string.Join("; ", report.Select(x => x.Item + "=" + x.Status)));
        }

        [TestMethod]
        public void IsReferenced_FolderNamedOrHoldingANamedPath_WholeSegmentsOnly()
        {
            Environment.SetEnvironmentVariable("BCU_TEST_ROOT", @"C:\Program Files\Expanded");
            try
            {
                var index = new RegistryReferences(new[]
                {
                    @"C:\Program Files\Tableau\Drivers\", @"""C:\Program Files\Quoted App\app.exe"" /run",
                    @"%BCU_TEST_ROOT%\bin", "not a path", ""
                });

                Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Tableau"));
                Assert.IsTrue(index.IsReferenced(@"c:\program files\TABLEAU\drivers"));
                Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Quoted App"));
                Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Expanded"));
                Assert.IsFalse(index.IsReferenced(@"C:\Program Files\Tab"));
                Assert.IsFalse(index.IsReferenced(@"C:\Program Files\Tableau Other"));
                Assert.IsFalse(index.IsReferenced(@"C:\Program Files\Tableau\Drivers\Sub"));
            }
            finally { Environment.SetEnvironmentVariable("BCU_TEST_ROOT", null); }
        }

        [TestMethod]
        public void Run_OrphanFolderThatARegistryValuePointsInto_IsProtected_OnlyWhenChecked()
        {
            // Reproduction: HKLM\SOFTWARE\Tableau\Directories names Program Files\Tableau\Drivers, yet Tableau was listed
            UseProgramRoots("Program Files");
            var referenced = Directory.CreateDirectory(Path.Combine(_dir, @"Program Files\Tableau"));
            var free = Directory.CreateDirectory(Path.Combine(_dir, @"Program Files\Gone Vendor"));
            RegistryReferences.ValueSource = () => new[] { Path.Combine(referenced.FullName, @"Drivers\") };
            RegistryReferences.ResetCache();
            var items = new IJunkResult[] { Scored(new FileSystemJunk(referenced, null, null)), Scored(new FileSystemJunk(free, null, null)) };

            var options = Options(ConfidenceLevel.Unknown, dryRun: true);
            options.CheckRegistryReferences = true;
            var checkedRun = JunkExecutor.Run(items, options, () => false, out _);
            var scan = JunkExecutor.Scan(items, ConfidenceLevel.Unknown, null, true);
            var unchecked_ = JunkExecutor.Run(items, Options(ConfidenceLevel.Unknown, dryRun: true), () => false, out _);

            CollectionAssert.AreEqual(new[] { JunkStatus.Protected, JunkStatus.WouldDelete }, checkedRun.Select(x => x.Status).ToArray());
            StringAssert.Contains(checkedRun[0].Error, "referenced by registry");
            Assert.AreEqual(JunkStatus.Protected, scan[0].Status);
            Assert.AreEqual(JunkStatus.WouldDelete, unchecked_[0].Status);
        }

        private sealed class PermanentFolderJunk : FileSystemJunk
        {
            public PermanentFolderJunk(DirectoryInfo path) : base(path, null, null) { }
            public override void Delete() => ((DirectoryInfo)Path).Delete(true);
        }

        [TestMethod]
        public void Run_ChildOfADeletedFolderAndAnItemAlreadyGone_AreSkipped_NotFailed()
        {
            UseProgramRoots("Program Files");
            var parent = Directory.CreateDirectory(Path.Combine(_dir, @"Program Files\Gone Vendor"));
            var child = Directory.CreateDirectory(Path.Combine(parent.FullName, "Cache"));
            var missing = new DirectoryInfo(Path.Combine(_dir, @"Program Files\Never Existed"));
            var items = new IJunkResult[]
            {
                Scored(new PermanentFolderJunk(parent)), Scored(new PermanentFolderJunk(child)), Scored(new PermanentFolderJunk(missing))
            };

            var report = JunkExecutor.Run(items, Options(ConfidenceLevel.Unknown, backup: false), () => false, out _);

            CollectionAssert.AreEqual(new[] { JunkStatus.Deleted, JunkStatus.Skipped, JunkStatus.Skipped }, report.Select(x => x.Status).ToArray());
        }

        [TestMethod]
        public void IsProtected_RealPersonalFoldersAndDriveRoots()
        {
            InstalledGuard.ProgramRoots = _savedProgramRoots;
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var path in new[] { @"C:\projects", Path.Combine(profile, ".ssh"), Path.Combine(profile, "OneDrive"), Path.Combine(profile, "Documents"), profile, @"D:\Games\Gone" })
                Assert.IsTrue(JunkExecutor.IsProtected(new FileSystemJunk(new DirectoryInfo(path), null, null), out _), path);
            foreach (var root in _savedProgramRoots)
                Assert.IsTrue(JunkExecutor.IsProtected(new FileSystemJunk(new DirectoryInfo(root), null, null), out _), root);
        }

        // --- Store packages

        private static ApplicationUninstallerEntry StoreApp(string name, string family) => new()
        {
            DisplayName = name,
            UninstallerKind = UninstallerType.StoreApp,
            StorePackage = new global::StoreApps.PackageRecord { FamilyName = family, Name = family.Split('_')[0] }
        };

        [TestMethod]
        public void Run_StorePackageDataFolder_IsProtected_UnlessThePackageIsKnownToBeAbsent()
        {
            // Reproduction: %LOCALAPPDATA%\Packages\Clipchamp.Clipchamp_* of an installed package was listed
            // when the Store packages had not been read
            UseProgramRoots("Local");
            InstalledGuard.PackageRoots = new[] { InstalledGuard.ResolvePath(Path.Combine(_dir, "Local", "Packages")) };
            var installedFamily = Directory.CreateDirectory(Path.Combine(_dir, @"Local\Packages\Zqclip.Zqclip_yxz26nhyzhsrt\LocalState"));
            var goneFamily = Directory.CreateDirectory(Path.Combine(_dir, @"Local\Packages\Zqgone.Editor_8wekyb3d8bbwe"));
            var items = new[] { Scored(new FileSystemJunk(installedFamily, null, null)), Scored(new FileSystemJunk(goneFamily, null, null)) };

            var known = DryRun(items, StoreApp("Video Maker", "Zqclip.Zqclip_yxz26nhyzhsrt"), Installed("Other Thing"));
            var unknown = DryRun(items, Installed("Other Thing"));

            CollectionAssert.AreEqual(new[] { JunkStatus.Protected, JunkStatus.WouldDelete }, known.Select(x => x.Status).ToArray());
            CollectionAssert.AreEqual(new[] { JunkStatus.Protected, JunkStatus.Protected }, unknown.Select(x => x.Status).ToArray());
            StringAssert.Contains(unknown[1].Error, "not known");
        }

        // --- content of registry keys

        [TestMethod]
        public void Run_KeyWithAValueOrSubkeyOfAnInstalledProgram_IsProtectedAsAWhole()
        {
            // Reproductions: HKLM\SOFTWARE\Khronos (value names are the Vulkan layers of installed programs),
            // HKCU\SOFTWARE\JavaSoft (subkey Prefs\jetbrains) and IM Providers (subkey "Cisco Spark")
            var content = new Dictionary<string, string>
            {
                [@"HKEY_LOCAL_MACHINE\SOFTWARE\Khronos"] = "Vulkan\nImplicitLayers\nC:\\BcuFixtureApps\\obs-studio\\data\\obs-plugins\\win-capture\\obs-vulkan64.json\n",
                [@"HKEY_CURRENT_USER\SOFTWARE\JavaSoft"] = "Prefs\njetbrains\nprivacy_policy\n",
                [@"HKEY_CURRENT_USER\SOFTWARE\IM Providers"] = "DefaultIMApp\nCisco Spark\nUpAndRunning\n",
                [@"HKEY_CURRENT_USER\SOFTWARE\ZqHuge"] = InstalledGuard.TooLarge,
                [@"HKEY_CURRENT_USER\SOFTWARE\ZqGone"] = "Settings\nLanguage\nen\n"
            };
            InstalledGuard.KeyData = junk => content[junk.FullRegKeyPath];
            var apps = new[]
            {
                Installed("Screen Recorder Zq", "Zq Project", @"C:\BcuFixtureApps\obs-studio"),
                Installed("JetBrains Rider 2024.1", "JetBrains s.r.o."),
                Installed("Webex", "Cisco Systems, Inc")
            };

            var report = DryRun(content.Keys.Select(k => Scored(new RegistryKeyJunk(k, null, null))), apps);

            CollectionAssert.AreEqual(
                new[] { JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.Protected, JunkStatus.WouldDelete },
                report.Select(x => x.Status).ToArray(), string.Join("; ", report.Select(x => x.Item + "=" + x.Error)));
        }

        private sealed class RecordingValueJunk : RegistryValueJunk
        {
            public RecordingValueJunk(string key, string name) : base(key, name, null, null)
            {
                Confidence.Add(new ConfidenceRecord(20));
            }

            public bool BackedUp { get; private set; }
            public bool Deleted { get; private set; }
            public override void Backup(string backupDirectory) => BackedUp = true;
            public override void Delete() => Deleted = true;
        }

        [TestMethod]
        public void Run_ValueThatCanNotBeExported_IsKept_UnlessBackupIsOff()
        {
            // A DWORD, binary or multi-string value has no export, so with backup on it is not deleted
            InstalledGuard.CanBackUpValue = junk => junk.ValueName == "Text";
            var text = new RecordingValueJunk(@"HKEY_CURRENT_USER\Software\ZqGone", "Text");
            var number = new RecordingValueJunk(@"HKEY_CURRENT_USER\Software\ZqGone", "Number");
            var numberNoBackup = new RecordingValueJunk(@"HKEY_CURRENT_USER\Software\ZqGone", "Number");

            var report = JunkExecutor.Run(new IJunkResult[] { text, number }, Options(ConfidenceLevel.Unknown), () => false, out _);
            var noBackup = JunkExecutor.Run(new IJunkResult[] { numberNoBackup }, Options(ConfidenceLevel.Unknown, backup: false), () => false, out _);

            Assert.AreEqual(JunkStatus.Deleted, report[0].Status);
            Assert.IsTrue(text.BackedUp && text.Deleted);
            Assert.AreEqual(JunkStatus.Failed, report[1].Status);
            StringAssert.Contains(report[1].Error, "item kept");
            Assert.IsFalse(number.BackedUp || number.Deleted);
            Assert.AreEqual(JunkStatus.Deleted, noBackup[0].Status);
            Assert.IsTrue(numberNoBackup.Deleted);
        }

        // --- helpers that are missing, fail or time out

        [TestMethod]
        [DataRow(false, false, false, false, true)]
        [DataRow(false, false, false, true, true)]
        [DataRow(true, false, false, false, false)]
        [DataRow(true, false, false, true, true)]
        [DataRow(true, true, false, true, true)]
        [DataRow(true, true, true, true, false)]
        public void HelperSourceCheck_MissingOrFailedHelperIsAProblem_AbsentStoreIsNot(bool helperExists, bool storeFound, bool listRead,
            bool registered, bool isProblem)
        {
            Assert.AreEqual(isProblem, HelperSourceCheck.Problem("XHelper.exe", helperExists, storeFound, listRead, () => registered) != null);
        }

        [TestMethod]
        public void StoreAppScan_NotStartedTimedOutOrFailedHelper_IsIncomplete()
        {
            string Incomplete(FactoryTools.HelperRunResult run) => StoreAppScan.Scan(false, false, _ => run).Incomplete;

            Assert.IsNotNull(Incomplete(new FactoryTools.HelperRunResult(false, false, -1, null)));
            StringAssert.Contains(Incomplete(new FactoryTools.HelperRunResult(true, false, -1, null)), "timed out");
            StringAssert.Contains(Incomplete(new FactoryTools.HelperRunResult(true, true, 5, "")), "exit code 5");
            Assert.IsNull(Incomplete(new FactoryTools.HelperRunResult(true, true, 0, "")));
        }

        private sealed class QuietlyIncompleteSource : FakeSource
        {
            public override IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback)
            {
                if (Armed)
                    ApplicationUninstallerFactory.ReportSourceFailure(nameof(QuietlyIncompleteSource), "ZqHelper.exe is missing");
                return new List<ApplicationUninstallerEntry>();
            }
        }

        [TestMethod]
        public void RunIndependentFactories_CollectsFailuresThatASourceReportsWithoutThrowing()
        {
            var failures = new List<FactoryFailure>();
            FakeSource.Armed = true;
            try
            {
                ApplicationUninstallerFactory.RunIndependentFactories(new[] { typeof(QuietlyIncompleteSource), typeof(WorkingSource) }, _ => { }, failures);

                Assert.AreEqual(1, failures.Count);
                Assert.AreEqual(nameof(QuietlyIncompleteSource), failures[0].Source);
                StringAssert.Contains(JunkExecutor.IncompleteScanProblem(failures), "ZqHelper.exe is missing");

                // Nobody collects: nothing is thrown and nothing is kept for a later scan
                ApplicationUninstallerFactory.RunIndependentFactories(new[] { typeof(QuietlyIncompleteSource) }, _ => { }, null);
                Assert.AreEqual(1, failures.Count);
            }
            finally { FakeSource.Armed = false; }
        }
}
}
