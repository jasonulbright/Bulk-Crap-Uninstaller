using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    ///     The delete at the next restart. The queue of Windows is replaced by a list in memory, so a test never schedules
    ///     a real delete. The locks are real: a file or a library that a test process holds open.
    /// </summary>
    [TestClass]
    public class RestartDeleteTests
    {
        internal sealed class MemoryQueue : IRestartDeleteQueue
        {
            public List<string> Queued { get; } = new();
            public List<string> Removed { get; } = new();
            public HashSet<string> Preset { get; } = new(StringComparer.Ordinal);

            /// <summary>The call number (1 based) at which queueing fails, or 0.</summary>
            public int FailAt { get; set; }

            public int Size { get; set; }

            public int SizeChars() => Size;

            public IReadOnlyCollection<string> PendingDeletes() =>
                Preset.Concat(Queued.Select(PendingFileOperations.Key)).ToList();

            public void QueueDelete(string fullPath)
            {
                if (FailAt > 0 && Queued.Count + 1 == FailAt)
                    throw new Win32Exception(5);
                Queued.Add(fullPath);
            }

            public void Remove(IEnumerable<string> fullPaths)
            {
                var list = fullPaths.ToList();
                Removed.AddRange(list);
                Queued.RemoveAll(x => list.Contains(x));
            }
        }

        private string _root;
        private string _program;
        private RestartDeleteEnvironment _env;

        [TestInitialize]
        public void Setup()
        {
            _root = PathResolver.ResolvePath(Path.Combine(Path.GetTempPath(), "bcu-fixtures", "restart-delete", Guid.NewGuid().ToString("N")));
            _program = Path.Combine(_root, "Zq Restart Program");
            Directory.CreateDirectory(_program);
            _env = new RestartDeleteEnvironment { TrustedRoots = new[] { _root } };
        }

        [TestCleanup]
        public void Cleanup()
        {
            foreach (var link in Directory.EnumerateDirectories(_root, "*", SearchOption.AllDirectories)
                         .Where(x => new DirectoryInfo(x).Attributes.HasFlag(FileAttributes.ReparsePoint)))
                Directory.Delete(link);
            Directory.Delete(_root, true);
        }

        private string File_(string relative, string text = "x")
        {
            var path = Path.Combine(_program, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
            return path;
        }

        private RestartDeleteResult Schedule(FileSystemInfo item, MemoryQueue queue, string scope = null) =>
            RestartDelete.Schedule(item, scope ?? _program, queue, _env);

        // --- the rules for the place

        [TestMethod]
        public void Refusal_AnItemInsideTheProgramLocation_IsAllowed()
        {
            var file = File_("a.dll");

            Assert.IsNull(RestartDelete.Refusal(new FileInfo(file), _program, _env));
            Assert.IsNull(RestartDelete.Refusal(new DirectoryInfo(_program), _program, _env));
        }

        [TestMethod]
        public void Refusal_AnItemOutsideTheProgramLocation_IsRefused()
        {
            var other = Path.Combine(_root, "Another Program");
            Directory.CreateDirectory(other);
            var sibling = Path.Combine(_root, "Zq Restart Program2");
            Directory.CreateDirectory(sibling);

            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(other), _program, _env), "not inside the program location");
            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(sibling), _program, _env), "not inside the program location");
            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(_root), _program, _env), "not inside the program location");
        }

        [TestMethod]
        public void Refusal_TheProgramLocationIsATrustedRootOrAFolderAboveIt_IsRefused()
        {
            Assert.IsNotNull(RestartDelete.Refusal(new DirectoryInfo(_program), _root, _env), "the root holds many programs");
            Assert.IsNotNull(RestartDelete.Refusal(new DirectoryInfo(_program), Path.GetDirectoryName(_root), _env), "above the roots");
        }

        [TestMethod]
        public void Refusal_NoProgramLocation_IsRefused()
        {
            Assert.IsNotNull(RestartDelete.Refusal(new DirectoryInfo(_program), null, _env));
            Assert.IsNotNull(RestartDelete.Refusal(new DirectoryInfo(_program), "  ", _env));
        }

        [TestMethod]
        public void Refusal_ADriveRoot_IsRefusedAsItemAndAsLocation()
        {
            var root = Path.GetPathRoot(_root);

            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(root), root, _env), "root of a drive");
            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(_program), root, _env), "root of a drive");
        }

        [TestMethod]
        public void Refusal_APathOnTheNetwork_IsRefused()
        {
            var unc = new DirectoryInfo(@"\\server\share\Program");

            Assert.IsNotNull(RestartDelete.Refusal(unc, @"\\server\share\Program", _env));
        }

        [TestMethod]
        public void Refusal_AFolderThatIsNotOnAFixedDrive_IsRefused()
        {
            var env = new RestartDeleteEnvironment { TrustedRoots = _env.TrustedRoots, IsFixedDrive = _ => false };

            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(_program), _program, env), "fixed drive");
        }

        [TestMethod]
        public void Refusal_ASystemOrKnownFolderAsLocation_IsRefused()
        {
            var env = new RestartDeleteEnvironment { TrustedRoots = _env.TrustedRoots, IsProtectedFolder = x => x == _program };

            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(_program), _program, env), "system folder");
        }

        [TestMethod]
        public void Refusal_ARelativePath_IsRefused()
        {
            Assert.IsNotNull(RestartDelete.Refusal(new DirectoryInfo("Program"), "Program", _env));
        }

        [TestMethod]
        public void Refusal_TheSystemFolders_AreNeverAllowed_WithTheReasonOfTheRule()
        {
            var env = RestartDeleteEnvironment.Current;
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var system = Environment.SystemDirectory;
            var users = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            var driveRoot = Path.GetPathRoot(windows);

            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(Path.Combine(system, "drivers")), system, env), "not below Program Files");
            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(windows), windows, env), "not below Program Files");
            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(users), users, env), "not below Program Files");
            StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(driveRoot), driveRoot, env), "root of a drive");
        }

        [TestMethod]
        public void Refusal_TheRootsAreAdministratorFoldersOnly_ProgramDataAndApplicationDataAreNotTrusted()
        {
            var env = RestartDeleteEnvironment.Current;
            var writable = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            };

            foreach (var root in writable)
            {
                Assert.IsFalse(env.TrustedRoots.Any(x => PathResolver.IsSameOrInside(root, x)), $"\"{root}\" is writable by a user and must not be inside a trusted root");
                var program = Path.Combine(root, "Zq Restart Program");
                StringAssert.Contains(RestartDelete.Refusal(new DirectoryInfo(program), program, env), "not below Program Files");
                StringAssert.Contains(RestartDelete.Refusal(new FileInfo(Path.Combine(program, "a.dll")), program, env), "not below Program Files");
            }
        }

        [TestMethod]
        public void Refusal_AProgramIsInstalledAgainInTheLocation_IsRefused_AndNothingIsQueued()
        {
            var locked = File_("locked.dll");
            var env = new RestartDeleteEnvironment { TrustedRoots = _env.TrustedRoots, IsInstalledAgain = x => x == _program };
            var queue = new MemoryQueue();

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var result = RestartDelete.Schedule(new FileInfo(locked), _program, queue, env);

                Assert.AreEqual(RestartDeleteOutcome.Refused, result.Outcome);
                StringAssert.Contains(result.Reason, "installed");
            }

            Assert.AreEqual(0, queue.Queued.Count);
        }

        [TestMethod]
        public void Schedule_AListThatWouldGrowTooLarge_RefusesTheWholeItem()
        {
            var locked = File_("locked.dll");
            var queue = new MemoryQueue { Size = PendingFileOperations.MaxValueChars - 5 };

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var result = Schedule(new FileInfo(locked), queue);

                Assert.AreEqual(RestartDeleteOutcome.Refused, result.Outcome);
                StringAssert.Contains(result.Reason, "too large");
            }

            Assert.AreEqual(0, queue.Queued.Count);
        }

        [TestMethod]
        public void Schedule_AListWithRoom_QueuesTheItem()
        {
            var locked = File_("locked.dll");
            var queue = new MemoryQueue { Size = 1000 };

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.AreEqual(RestartDeleteOutcome.Scheduled, Schedule(new FileInfo(locked), queue).Outcome);
        }

        [TestMethod]
        public void ReinstalledProgram_FindsAPathInsideTheFolder_ButNotASiblingOrTheParent()
        {
            var saved = ReinstalledProgram.PathSource;
            try
            {
                ReinstalledProgram.PathSource = () => new[] { @"C:\Program Files\Zq Program\unins000.exe", @"C:\Program Files\Zq Program2\x.exe", null, "" };

                Assert.IsTrue(ReinstalledProgram.IsInstalledAt(@"C:\Program Files\Zq Program"));
                Assert.IsTrue(ReinstalledProgram.IsInstalledAt(@"c:\program files\ZQ PROGRAM\"));
                Assert.IsFalse(ReinstalledProgram.IsInstalledAt(@"C:\Program Files\Zq Prog"));
                Assert.IsFalse(ReinstalledProgram.IsInstalledAt(@"C:\Program Files\Zq Program\bin"));
                Assert.IsFalse(ReinstalledProgram.IsInstalledAt(null));
            }
            finally
            {
                ReinstalledProgram.PathSource = saved;
            }
        }

        [TestMethod]
        public void ReinstalledProgram_TheRegistryCanNotBeRead_Refuses()
        {
            var saved = ReinstalledProgram.PathSource;
            try
            {
                ReinstalledProgram.PathSource = () => throw new UnauthorizedAccessException("no access");

                Assert.IsTrue(ReinstalledProgram.IsInstalledAt(@"C:\Program Files\Zq Program"));
            }
            finally
            {
                ReinstalledProgram.PathSource = saved;
            }
        }

        [TestMethod]
        [DataRow("\"C:\\Program Files\\Zq\\unins000.exe\" /SILENT", @"C:\Program Files\Zq\unins000.exe")]
        [DataRow(@"C:\Program Files\Zq\unins000.exe /SILENT", @"C:\Program Files\Zq\unins000.exe")]
        [DataRow(@"C:\Program Files\Zq\app.exe,0", @"C:\Program Files\Zq\app.exe")]
        [DataRow(@"C:\Program Files\Zq\app.ico,2", @"C:\Program Files\Zq\app.ico")]
        [DataRow("MsiExec.exe /X{GUID}", null)]
        [DataRow("", null)]
        public void ReinstalledProgram_LeadingPath_ReadsTheFileOfACommand(string text, string expected) =>
            Assert.AreEqual(expected, ReinstalledProgram.LeadingPath(text));

        [TestMethod]
        public void Refusal_TheProgramFoldersOfThisComputer_AreRootsAndFolderBelowAreAllowed()
        {
            var env = RestartDeleteEnvironment.Current;
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var own = Path.Combine(programFiles, "Zq Restart Program");

            Assert.IsNotNull(RestartDelete.Refusal(new DirectoryInfo(programFiles), programFiles, env));
            Assert.IsNotNull(RestartDelete.Refusal(new DirectoryInfo(Path.Combine(programFiles, "Common Files")),
                Path.Combine(programFiles, "Common Files"), env));
            Assert.IsNull(RestartDelete.Refusal(new DirectoryInfo(Path.Combine(own, "bin")), own, env));
        }

        [TestMethod]
        public void Refusal_TheUserProfileOutsideTheApplicationData_IsNeverAllowed()
        {
            var env = RestartDeleteEnvironment.Current;
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            Assert.IsNotNull(RestartDelete.Refusal(new DirectoryInfo(Path.Combine(documents, "Zq")), Path.Combine(documents, "Zq"), env));
            Assert.IsNotNull(RestartDelete.Refusal(new DirectoryInfo(Path.Combine(profile, ".ssh")), Path.Combine(profile, ".ssh"), env));
        }

        [TestMethod]
        public void Refusal_AJunctionAsItem_IsRefused_AndNothingBehindItIsQueued()
        {
            var target = Path.Combine(_root, "Elsewhere");
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target, "keep.txt"), "x");
            var link = Path.Combine(_program, "link");
            MakeJunction(link, target);

            var queue = new MemoryQueue();
            var result = Schedule(new DirectoryInfo(link), queue);

            Assert.AreEqual(RestartDeleteOutcome.Refused, result.Outcome);
            Assert.AreEqual(0, queue.Queued.Count);
        }

        [TestMethod]
        public void Refusal_APathThroughAJunction_IsRefused()
        {
            var target = Path.Combine(_root, "Elsewhere");
            Directory.CreateDirectory(target);
            var file = Path.Combine(target, "inside.dll");
            File.WriteAllText(file, "x");
            var link = Path.Combine(_program, "link");
            MakeJunction(link, target);

            var through = Path.Combine(link, "inside.dll");
            var result = Schedule(new FileInfo(through), new MemoryQueue());

            Assert.AreEqual(RestartDeleteOutcome.Refused, result.Outcome);
            StringAssert.Contains(result.Reason, "link");
        }

        private static void MakeJunction(string link, string target)
        {
            using var process = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
            {
                CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true
            });
            process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            Assert.AreEqual(0, process.ExitCode, "mklink failed");
        }

        // --- the check that the item is in use

        [TestMethod]
        public void NotInUse_NothingIsQueued()
        {
            var file = File_("free.dll");
            var queue = new MemoryQueue();

            var result = Schedule(new FileInfo(file), queue);

            Assert.AreEqual(RestartDeleteOutcome.NotInUse, result.Outcome);
            Assert.AreEqual(0, queue.Queued.Count);
        }

        [TestMethod]
        public void AReadOnlyFile_IsNotInUse()
        {
            var file = File_("readonly.dll");
            File.SetAttributes(file, FileAttributes.ReadOnly);
            try
            {
                Assert.AreEqual(RestartDeleteOutcome.NotInUse, Schedule(new FileInfo(file), new MemoryQueue()).Outcome);
            }
            finally
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
        }

        [TestMethod]
        public void AFileThatAnotherProgramHoldsOpen_IsQueued_AndNotDeleted()
        {
            var file = File_("locked.dat");
            var queue = new MemoryQueue();

            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var result = Schedule(new FileInfo(file), queue);

                Assert.AreEqual(RestartDeleteOutcome.Scheduled, result.Outcome);
                Assert.AreEqual(1, result.Queued);
            }

            CollectionAssert.AreEqual(new[] { file }, queue.Queued);
            Assert.IsTrue(File.Exists(file), "Scheduling never deletes the file now");
        }

        [TestMethod]
        public void ALoadedLibrary_IsInUse()
        {
            var system = Path.Combine(Environment.SystemDirectory, "version.dll");
            var copy = Path.Combine(_program, "loaded.dll");
            File.Copy(system, copy);
            var handle = NativeLibrary.Load(copy);
            try
            {
                var queue = new MemoryQueue();
                var result = Schedule(new FileInfo(copy), queue);

                Assert.AreEqual(RestartDeleteOutcome.Scheduled, result.Outcome);
                CollectionAssert.AreEqual(new[] { copy }, queue.Queued);
            }
            finally
            {
                NativeLibrary.Free(handle);
            }
        }

        // --- folders: files first, folders last, deepest folder first

        [TestMethod]
        public void AFolderWithALockedFile_QueuesEveryFileBeforeAnyFolder_AndTheItemLast()
        {
            File_("a.txt");
            File_(@"bin\b.txt");
            File_(@"bin\deep\er\c.txt");
            var locked = File_(@"data\locked.db");
            Directory.CreateDirectory(Path.Combine(_program, "empty"));
            var queue = new MemoryQueue();

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var result = Schedule(new DirectoryInfo(_program), queue);

                Assert.AreEqual(RestartDeleteOutcome.Scheduled, result.Outcome);
                Assert.AreEqual(queue.Queued.Count, result.Queued);
            }

            var files = queue.Queued.Where(File.Exists).ToList();
            var folders = queue.Queued.Where(Directory.Exists).ToList();
            Assert.AreEqual(4, files.Count, "a.txt, b.txt, c.txt, locked.db");
            CollectionAssert.AreEqual(files, queue.Queued.Take(files.Count).ToList(), "every file comes before the first folder");
            Assert.AreEqual(_program, queue.Queued.Last(), "the item itself is last");
            foreach (var folder in folders)
            {
                var inside = queue.Queued.Where(x => x.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase));
                foreach (var entry in inside)
                    Assert.IsLessThan(queue.Queued.IndexOf(folder), queue.Queued.IndexOf(entry),
                        $"\"{entry}\" is inside \"{folder}\" and must be deleted first");
            }
            var expectedFolders = new[] { "bin", @"bin\deep", @"bin\deep\er", "data", "empty" }.Select(x => Path.Combine(_program, x)).Append(_program);
            CollectionAssert.AreEquivalent(expectedFolders.ToList(), folders);
        }

        [TestMethod]
        public void AFolderWithALockedFile_NothingOutsideTheItemIsQueued()
        {
            var locked = File_(@"bin\locked.dll");
            var neighbour = Path.Combine(_root, "Neighbour");
            Directory.CreateDirectory(neighbour);
            File.WriteAllText(Path.Combine(neighbour, "keep.txt"), "x");
            var queue = new MemoryQueue();

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
                Schedule(new DirectoryInfo(Path.Combine(_program, "bin")), queue);

            Assert.IsTrue(queue.Queued.All(x => x.StartsWith(Path.Combine(_program, "bin"), StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(queue.Queued.Any(x => x.StartsWith(neighbour, StringComparison.OrdinalIgnoreCase)));
        }

        [TestMethod]
        public void AJunctionInsideTheFolder_IsQueuedAsALink_AndItsTargetIsNeverRead()
        {
            var target = Path.Combine(_root, "Elsewhere");
            Directory.CreateDirectory(target);
            var keep = Path.Combine(target, "keep.txt");
            File.WriteAllText(keep, "x");
            var locked = File_(@"bin\locked.dll");
            MakeJunction(Path.Combine(_program, "bin", "link"), target);
            var queue = new MemoryQueue();

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
                Schedule(new DirectoryInfo(_program), queue);

            Assert.IsTrue(queue.Queued.Contains(Path.Combine(_program, "bin", "link")), "the link is queued");
            Assert.IsFalse(queue.Queued.Any(x => x.StartsWith(target, StringComparison.OrdinalIgnoreCase)), "nothing of the target");
            Assert.IsTrue(File.Exists(keep));
            var linkIndex = queue.Queued.IndexOf(Path.Combine(_program, "bin", "link"));
            Assert.IsLessThan(queue.Queued.IndexOf(Path.Combine(_program, "bin")), linkIndex, "the link goes before its folder");
        }

        [TestMethod]
        public void ADeepPathAndNamesWithSpacesAndUnicode_AreQueued()
        {
            var deepFolder = string.Join("\\", Enumerable.Repeat("verzeichnis mit längerem Namen und Leerzeichen", 6));
            var locked = File_(Path.Combine(deepFolder, "Größe café 日本語.dat"));
            Assert.IsGreaterThan(260, locked.Length);
            var queue = new MemoryQueue();

            using (new FileStream(@"\\?\" + locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var result = Schedule(new DirectoryInfo(_program), queue);

                Assert.AreEqual(RestartDeleteOutcome.Scheduled, result.Outcome, result.Reason);
            }

            Assert.IsTrue(queue.Queued.Contains(locked));
            Assert.AreEqual(_program, queue.Queued.Last());
        }

        [TestMethod]
        public void MoreEntriesThanTheLimit_AreRefused_AndNothingIsQueued()
        {
            var locked = File_("locked.dat");
            var many = Path.Combine(_program, "many");
            Directory.CreateDirectory(many);
            for (var i = 0; i <= RestartDelete.MaxEntriesPerItem; i++)
                File.WriteAllBytes(Path.Combine(many, i + ".tmp"), Array.Empty<byte>());
            var queue = new MemoryQueue();

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var result = Schedule(new DirectoryInfo(_program), queue);

                Assert.AreEqual(RestartDeleteOutcome.Refused, result.Outcome);
                StringAssert.Contains(result.Reason, RestartDelete.MaxEntriesPerItem.ToString());
            }

            Assert.AreEqual(0, queue.Queued.Count);
        }

        // --- the queue

        [TestMethod]
        public void TheSameItemTwice_IsQueuedOnlyOnce()
        {
            var locked = File_(@"bin\locked.dll");
            var queue = new MemoryQueue();

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var first = Schedule(new DirectoryInfo(_program), queue);
                var count = queue.Queued.Count;
                var second = Schedule(new DirectoryInfo(_program), queue);

                Assert.AreEqual(RestartDeleteOutcome.Scheduled, first.Outcome);
                Assert.AreEqual(RestartDeleteOutcome.AlreadyScheduled, second.Outcome);
                Assert.AreEqual(0, second.Queued);
                Assert.AreEqual(count, second.AlreadyPending);
                Assert.AreEqual(count, queue.Queued.Count, "no entry twice");
            }
        }

        [TestMethod]
        public void EntriesThatAreAlreadyPending_AreNotQueuedAgain()
        {
            var locked = File_(@"bin\locked.dll");
            var other = File_("other.txt");
            var queue = new MemoryQueue();
            // Another program queued this file earlier, in the spelling of the registry
            queue.Preset.Add(PendingFileOperations.Key(@"\??\" + other));

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var result = Schedule(new DirectoryInfo(_program), queue);

                Assert.AreEqual(1, result.AlreadyPending);
            }

            CollectionAssert.DoesNotContain(queue.Queued, other);
            CollectionAssert.Contains(queue.Queued, locked);
        }

        [TestMethod]
        public void AFailureWhileQueueing_TakesBackWhatWasQueued_AndReportsFailed()
        {
            var locked = File_(@"bin\locked.dll");
            File_("a.txt");
            File_("b.txt");
            var queue = new MemoryQueue { FailAt = 3 };

            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var result = Schedule(new DirectoryInfo(_program), queue);

                Assert.AreEqual(RestartDeleteOutcome.Failed, result.Outcome);
                StringAssert.Contains(result.Reason, "after 2 of");
            }

            Assert.AreEqual(2, queue.Removed.Count, "the two entries that were queued are taken back");
            Assert.AreEqual(0, queue.Queued.Count);
        }

        // --- the list of Windows

        [TestMethod]
        public void Parse_ReadsDeletesAndRenames_AndIgnoresTheNativePrefix()
        {
            var operations = PendingFileOperations.Parse(new[]
            {
                @"\??\C:\Temp\a.dll", "",
                @"\??\C:\Temp\b.tmp", @"!\??\C:\Temp\b.dll",
                @"\??\C:\Temp\Folder", "",
                @"\??\C:\Temp\odd"
            });

            Assert.AreEqual(3, operations.Count, "a last text without a partner is ignored");
            Assert.IsTrue(operations[0].IsDelete);
            Assert.AreEqual(@"C:\Temp\a.dll", operations[0].Path);
            Assert.IsFalse(operations[1].IsDelete);
            Assert.AreEqual(@"C:\Temp\b.dll", operations[1].NewPath);
            Assert.AreEqual(@"C:\Temp\Folder", operations[2].Path);
        }

        [TestMethod]
        public void Parse_AFlagInFrontOfTheNativePrefix_IsIgnored()
        {
            // A real entry of Windows 11: the flag "*1" comes before "\??\"
            var operations = PendingFileOperations.Parse(new[]
            {
                @"*1\??\C:\Program Files\Google\Chrome", "",
                @"*12\??\C:\Temp\a.tmp", @"!*1\??\C:\Temp\a.dll"
            });

            Assert.AreEqual(@"C:\Program Files\Google\Chrome", operations[0].Path);
            Assert.IsTrue(operations[0].IsDelete);
            Assert.AreEqual(@"C:\Temp\a.tmp", operations[1].Path);
            Assert.AreEqual(@"C:\Temp\a.dll", operations[1].NewPath);
            Assert.AreEqual(PendingFileOperations.Key(@"C:\Temp\A.TMP\"), PendingFileOperations.Key(@"*1\??\C:\Temp\a.tmp"));
        }

        [TestMethod]
        public void Parse_NothingPending_IsAnEmptyList()
        {
            Assert.AreEqual(0, PendingFileOperations.Parse(null).Count);
            Assert.AreEqual(0, PendingFileOperations.Parse(Array.Empty<string>()).Count);
        }

        [TestMethod]
        public void Key_IgnoresCaseTheNativePrefixAndATrailingBackslash()
        {
            Assert.AreEqual(PendingFileOperations.Key(@"C:\Temp\Folder"), PendingFileOperations.Key(@"\??\c:\temp\folder\"));
        }

        [TestMethod]
        public void TrustedRoots_HaveTheProgramFolders_OfTheEnvironment_AndNothingElse()
        {
            var roots = RestartDeleteEnvironment.Current.TrustedRoots;
            var expected = new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    Environment.GetEnvironmentVariable("ProgramW6432"),
                    Environment.GetEnvironmentVariable("ProgramFiles(Arm)")
                }.Where(x => !string.IsNullOrEmpty(x)).ToList();

            foreach (var root in roots)
                Assert.IsTrue(expected.Any(x => string.Equals(x.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)), root);
            foreach (var path in expected)
                Assert.IsTrue(roots.Any(x => string.Equals(x.TrimEnd('\\'), path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)), path);
            Assert.IsFalse(roots.Any(x => x.Contains("ProgramData", StringComparison.OrdinalIgnoreCase)));
        }
    }
}
