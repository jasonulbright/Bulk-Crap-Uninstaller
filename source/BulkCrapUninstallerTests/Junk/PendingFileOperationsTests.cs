using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Principal;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Junk;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    ///     The value PendingFileRenameOperations is shared with every program of the computer. These tests replace the
    ///     registry by a list in memory and check that an edit keeps the entries of other programs exactly as they were.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class PendingFileOperationsTests
    {
        internal sealed class MemoryStore : IPendingValueStore
        {
            public string[] Value;
            public int Reads;
            public int Writes;

            /// <summary>Changes the value at the read with this number (1 based), as another program would. 0 for never.</summary>
            public int ChangeAtRead;

            /// <summary>Changes the value at every read from the number ChangeAtRead.</summary>
            public bool ChangeAlways;

            public string[] Read()
            {
                Reads++;
                if (ChangeAtRead > 0 && (Reads == ChangeAtRead || (ChangeAlways && Reads > ChangeAtRead)))
                    Value = (Value ?? Array.Empty<string>()).Concat(new[] { @"\??\C:\Other\late" + Reads + ".tmp", "" }).ToArray();
                return Value?.ToArray();
            }

            public void Write(string[] values)
            {
                Writes++;
                Value = values?.ToArray();
            }
        }

        private IPendingValueStore _store;
        private string _logFile;
        private string _savedLog;
        private MemoryStore _memory;
        private Func<string, SecurityIdentifier> _savedOwner;
        private Func<string, bool> _savedAdminOnly;

        /// <summary>The owner and the rights of a folder in the temp folder are the user's. A test sets what it needs.</summary>
        internal static void TrustLog(out Func<string, SecurityIdentifier> savedOwner, out Func<string, bool> savedAdminOnly)
        {
            savedOwner = BcuRestartLog.OwnerOf;
            savedAdminOnly = BcuRestartLog.IsAdminOnlyFolder;
            BcuRestartLog.OwnerOf = _ => new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            BcuRestartLog.IsAdminOnlyFolder = _ => true;
        }

        [TestInitialize]
        public void Setup()
        {
            _store = PendingFileOperations.Store;
            _memory = new MemoryStore();
            PendingFileOperations.Store = _memory;
            _savedLog = BcuRestartLog.FilePath;
            _logFile = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "pending-log", Guid.NewGuid().ToString("N"), "restart-queue.txt");
            BcuRestartLog.FilePath = _logFile;
            TrustLog(out _savedOwner, out _savedAdminOnly);
            Directory.CreateDirectory(Path.GetDirectoryName(_logFile));
        }

        [TestCleanup]
        public void Cleanup()
        {
            PendingFileOperations.Store = _store;
            BcuRestartLog.FilePath = _savedLog;
            BcuRestartLog.OwnerOf = _savedOwner;
            BcuRestartLog.IsAdminOnlyFolder = _savedAdminOnly;
            var dir = Path.GetDirectoryName(_logFile);
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
        }

        private static string[] OtherPrograms() => new[]
        {
            @"*1\??\C:\Program Files\Google\Chrome", "",
            @"\??\C:\Windows\Temp\setup.tmp", @"!\??\C:\Windows\Temp\setup.exe",
            @"\??\C:\Temp\empty-target.tmp", "",
        };

        [TestMethod]
        public void Read_ParsesTheStore_IncludingTheFlagAndTheRename()
        {
            _memory.Value = OtherPrograms();

            var operations = PendingFileOperations.Read();

            Assert.AreEqual(3, operations.Count);
            Assert.AreEqual(@"C:\Program Files\Google\Chrome", operations[0].Path);
            Assert.IsFalse(operations[1].IsDelete);
            Assert.AreEqual(@"C:\Windows\Temp\setup.exe", operations[1].NewPath);
        }

        [TestMethod]
        public void Read_NoValue_IsEmpty_AndSizeIsZero()
        {
            _memory.Value = null;

            Assert.AreEqual(0, PendingFileOperations.Read().Count);
            Assert.AreEqual(0, PendingFileOperations.SizeChars());
        }

        [TestMethod]
        public void SizeChars_CountsEveryTextWithItsEnd()
        {
            _memory.Value = new[] { "abc", "", "de", "f" };

            Assert.AreEqual(4 + 1 + 3 + 2, PendingFileOperations.SizeChars());
        }

        [TestMethod]
        public void RemoveDeletes_RemovesOnlyTheNamedDeletes_AndKeepsEveryOtherEntryExactly()
        {
            var mine = new[] { @"\??\C:\Program Files\Zq\a.dll", "", @"\??\C:\Program Files\Zq", "" };
            _memory.Value = OtherPrograms().Take(2).Concat(mine).Concat(OtherPrograms().Skip(2)).ToArray();

            var removed = PendingFileOperations.RemoveDeletes(new[] { @"c:\program files\zq\A.DLL", @"C:\Program Files\Zq\" });

            Assert.AreEqual(2, removed);
            CollectionAssert.AreEqual(OtherPrograms(), _memory.Value, "flags, prefixes, the rename and the empty texts stay");
            Assert.AreEqual(1, _memory.Writes);
        }

        [TestMethod]
        public void RemoveDeletes_NeverRemovesARename_EvenWithTheSamePath()
        {
            _memory.Value = new[] { @"\??\C:\Zq\a.tmp", @"!\??\C:\Zq\a.dll" };

            var removed = PendingFileOperations.RemoveDeletes(new[] { @"C:\Zq\a.tmp" });

            Assert.AreEqual(0, removed);
            Assert.AreEqual(0, _memory.Writes);
        }

        [TestMethod]
        public void RemoveDeletes_TheLastEntry_RemovesTheValue()
        {
            _memory.Value = new[] { @"\??\C:\Zq\a.tmp", "" };

            PendingFileOperations.RemoveDeletes(new[] { @"C:\Zq\a.tmp" });

            Assert.IsNull(_memory.Value);
        }

        [TestMethod]
        public void RemoveDeletes_ATextWithoutPartnerAtTheEnd_IsKept()
        {
            _memory.Value = new[] { @"\??\C:\Zq\a.tmp", "", @"\??\C:\Odd\last" };

            PendingFileOperations.RemoveDeletes(new[] { @"C:\Zq\a.tmp" });

            CollectionAssert.AreEqual(new[] { @"\??\C:\Odd\last" }, _memory.Value);
        }

        [TestMethod]
        public void RemoveDeletes_NothingMatches_WritesNothing()
        {
            _memory.Value = OtherPrograms();

            Assert.AreEqual(0, PendingFileOperations.RemoveDeletes(new[] { @"C:\Nothing\here" }));
            Assert.AreEqual(0, _memory.Writes);
        }

        [TestMethod]
        public void RemoveDeletes_AnotherProgramChangesTheValueOnce_TheWorkRunsAgain_AndTheNewEntryStays()
        {
            _memory.Value = new[] { @"\??\C:\Zq\a.tmp", "", @"\??\C:\Other\keep.tmp", "" };
            // The second read is the check before the write
            _memory.ChangeAtRead = 2;

            var removed = PendingFileOperations.RemoveDeletes(new[] { @"C:\Zq\a.tmp" });

            Assert.AreEqual(1, removed);
            CollectionAssert.AreEqual(new[] { @"\??\C:\Other\keep.tmp", "", @"\??\C:\Other\late2.tmp", "" }, _memory.Value);
            Assert.AreEqual(1, _memory.Writes);
        }

        [TestMethod]
        public void RemoveDeletes_AnotherProgramKeepsChangingTheValue_StopsWithAnError_AndWritesNothing()
        {
            _memory.Value = new[] { @"\??\C:\Zq\a.tmp", "" };
            _memory.ChangeAtRead = 2;
            _memory.ChangeAlways = true;

            Assert.ThrowsExactly<IOException>(() => PendingFileOperations.RemoveDeletes(new[] { @"C:\Zq\a.tmp" }));

            Assert.AreEqual(0, _memory.Writes);
        }

        [TestMethod]
        public void RemoveWhere_UsesThePathWithoutFlagAndPrefix()
        {
            _memory.Value = OtherPrograms();
            var seen = new List<string>();

            PendingFileOperations.RemoveWhere(path => { seen.Add(path); return false; });

            CollectionAssert.AreEqual(new[] { @"C:\Program Files\Google\Chrome", @"C:\Temp\empty-target.tmp" }, seen, "a rename is never offered");
        }

        // --- the queue of the system, on the store in memory

        [TestMethod]
        public void SystemQueue_PendingDeletes_ListsTheDeletesOnly()
        {
            _memory.Value = OtherPrograms();

            var deletes = new SystemRestartQueue().PendingDeletes();

            CollectionAssert.AreEquivalent(
                new[] { PendingFileOperations.Key(@"C:\Program Files\Google\Chrome"), PendingFileOperations.Key(@"C:\Temp\empty-target.tmp") }, deletes.ToList());
        }

        [TestMethod]
        public void SystemQueue_Remove_TakesBackTheEntries_AndTheLogLine()
        {
            var queue = new SystemRestartQueue();
            _memory.Value = OtherPrograms().Concat(new[] { @"\??\C:\Program Files\Zq\a.dll", "" }).ToArray();
            BcuRestartLog.Add(@"C:\Program Files\Zq\a.dll");

            queue.Remove(new[] { @"C:\Program Files\Zq\a.dll" });

            CollectionAssert.AreEqual(OtherPrograms(), _memory.Value);
            Assert.AreEqual(0, BcuRestartLog.Read().Count);
            Assert.AreEqual(OtherPrograms().Sum(x => x.Length + 1), queue.SizeChars());
        }

        // --- the file of the entries that BCU queued

        [TestMethod]
        public void Log_Pending_ListsOnlyTheDeletesThatBcuQueued_AndDropsWhatWindowsDidAlready()
        {
            _memory.Value = OtherPrograms().Concat(new[] { @"\??\C:\Program Files\Zq\a.dll", "" }).ToArray();
            BcuRestartLog.Add(@"C:\Program Files\Zq\a.dll");
            BcuRestartLog.Add(@"C:\Program Files\Zq\done-at-boot.tmp");

            var pending = BcuRestartLog.Pending();

            CollectionAssert.AreEqual(new[] { @"C:\Program Files\Zq\a.dll" }, pending.Select(x => x.Path).ToList());
            CollectionAssert.AreEqual(new[] { PendingFileOperations.Key(@"C:\Program Files\Zq\a.dll") }, BcuRestartLog.Read());
        }

        [TestMethod]
        public void Log_NoFile_MeansNothingQueuedByBcu_AndAnEntryOfAnotherProgramIsNeverOurs()
        {
            _memory.Value = OtherPrograms();

            Assert.AreEqual(0, BcuRestartLog.Pending().Count);
            Assert.IsFalse(File.Exists(_logFile));
        }

        [TestMethod]
        public void Log_ADamagedFile_LosesTheHelp_AndChangesNothingElse()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_logFile));
            File.WriteAllBytes(_logFile, new byte[] { 0xFF, 0xFE, 0x00, 0x41 });
            _memory.Value = OtherPrograms();

            Assert.AreEqual(0, BcuRestartLog.Pending().Count);
            CollectionAssert.AreEqual(OtherPrograms(), _memory.Value);
        }

        // --- a file that a user can plant

        private static SecurityIdentifier Users() => new(WellKnownSidType.BuiltinUsersSid, null);

        private void Plant(string key = @"C:\Program Files\Google\Chrome")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_logFile));
            File.WriteAllLines(_logFile, new[] { PendingFileOperations.Key(key) });
            _memory.Value = OtherPrograms();
        }

        [TestMethod]
        public void Log_AFileOfAnotherOwner_IsIgnored_WithAWarning_AndLabelsNothing()
        {
            Plant();
            BcuRestartLog.OwnerOf = path => path == _logFile ? Users() : new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);

            Assert.AreEqual(0, BcuRestartLog.Pending().Count);
            Assert.IsNotNull(BcuRestartLog.Problem);
            StringAssert.Contains(BcuRestartLog.Problem, "owned by");
            CollectionAssert.AreEqual(OtherPrograms(), _memory.Value);
            Assert.IsTrue(File.Exists(_logFile), "an ignored file is not deleted");
        }

        [TestMethod]
        public void Log_AFolderOfAnotherOwner_IsIgnored()
        {
            Plant();
            BcuRestartLog.OwnerOf = path => path == Path.GetDirectoryName(_logFile) ? Users() : new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);

            Assert.AreEqual(0, BcuRestartLog.Read().Count);
            StringAssert.Contains(BcuRestartLog.Problem, "folder");
        }

        [TestMethod]
        public void Log_AFolderThatUsersCanWrite_IsIgnored()
        {
            Plant();
            BcuRestartLog.IsAdminOnlyFolder = _ => false;

            Assert.AreEqual(0, BcuRestartLog.Read().Count);
            StringAssert.Contains(BcuRestartLog.Problem, "users can write");
        }

        [TestMethod]
        public void Log_WhenTheOwnerCanNotBeRead_IsIgnored_AndDoesNotThrow()
        {
            Plant();
            BcuRestartLog.OwnerOf = _ => throw new InvalidOperationException("no rights");

            Assert.AreEqual(0, BcuRestartLog.Pending().Count);
            Assert.IsNotNull(BcuRestartLog.Problem);
        }

        [TestMethod]
        public void Log_ATrustedFile_HasNoProblem()
        {
            Plant();

            Assert.AreEqual(1, BcuRestartLog.Read().Count);
            Assert.IsNull(BcuRestartLog.Problem);
        }

        [TestMethod]
        public void Log_AHugeFile_IsIgnored_WithoutReadingIt()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_logFile));
            using (var stream = File.Create(_logFile))
                stream.SetLength(BcuRestartLog.MaxBytes + 1);

            Assert.AreEqual(0, BcuRestartLog.Read().Count);
            StringAssert.Contains(BcuRestartLog.Problem, "larger than");
            Assert.AreEqual(0, BcuRestartLog.Pending().Count);
        }

        [TestMethod]
        public void Log_GarbageAndLongLines_NeverThrow()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_logFile));
            var bytes = new byte[5000];
            new Random(7).NextBytes(bytes);
            File.WriteAllBytes(_logFile, bytes.Concat(System.Text.Encoding.UTF8.GetBytes("\n" + new string('x', 100000) + "\n\0\0\n")).ToArray());
            _memory.Value = OtherPrograms();

            Assert.AreEqual(0, BcuRestartLog.Pending().Count);
            CollectionAssert.AreEqual(OtherPrograms(), _memory.Value);
        }

        [TestMethod]
        public void Log_ALockedFile_IsIgnored_WithoutAnException()
        {
            Plant();
            using var hold = new FileStream(_logFile, FileMode.Open, FileAccess.Read, FileShare.None);

            Assert.AreEqual(0, BcuRestartLog.Pending().Count);
            Assert.IsNotNull(BcuRestartLog.Problem);
        }

        [TestMethod]
        public void Log_Add_ToAnUntrustedFolder_ReturnsFalse_AndWritesNothing()
        {
            BcuRestartLog.IsAdminOnlyFolder = _ => false;

            Assert.IsFalse(BcuRestartLog.Add(@"C:\Program Files\Zq\a.dll"));
            Assert.IsFalse(File.Exists(_logFile));
            Assert.IsNotNull(BcuRestartLog.Problem);
        }

        [TestMethod]
        public void RecordQueued_WhenTheRecordFails_TakesTheEntryBack_AndThrows()
        {
            _memory.Value = OtherPrograms().Concat(new[] { @"\??\C:\Program Files\Zq\a.dll", "" }).ToArray();
            BcuRestartLog.IsAdminOnlyFolder = _ => false;

            var ex = Assert.ThrowsExactly<IOException>(() => SystemRestartQueue.RecordQueued(@"C:\Program Files\Zq\a.dll"));

            StringAssert.Contains(ex.Message, "not queued");
            CollectionAssert.AreEqual(OtherPrograms(), _memory.Value);
        }

        [TestMethod]
        public void RecordQueued_WhenTheRecordWorks_KeepsTheEntry()
        {
            var entry = new[] { @"\??\C:\Program Files\Zq\a.dll", "" };
            _memory.Value = OtherPrograms().Concat(entry).ToArray();

            SystemRestartQueue.RecordQueued(@"C:\Program Files\Zq\a.dll");

            Assert.AreEqual(1, BcuRestartLog.Read().Count);
            Assert.AreEqual(OtherPrograms().Length + 2, _memory.Value.Length);
        }

        [TestMethod]
        public void IsAdminOnly_LooksAtTheRulesOfTheFolder()
        {
            var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            const System.Security.AccessControl.FileSystemRights full = System.Security.AccessControl.FileSystemRights.FullControl;
            const System.Security.AccessControl.FileSystemRights read = System.Security.AccessControl.FileSystemRights.ReadAndExecute;
            var allow = System.Security.AccessControl.AccessControlType.Allow;

            var good = new System.Security.AccessControl.DirectorySecurity();
            good.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(admins, full, allow));
            good.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(system, full, allow));
            good.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(Users(), read, allow));
            Assert.IsTrue(BcuRestartLog.IsAdminOnly(good));

            var writable = new System.Security.AccessControl.DirectorySecurity();
            writable.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(admins, full, allow));
            writable.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(Users(),
                System.Security.AccessControl.FileSystemRights.Modify, allow));
            Assert.IsFalse(BcuRestartLog.IsAdminOnly(writable));

            var creating = new System.Security.AccessControl.DirectorySecurity();
            creating.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                System.Security.AccessControl.FileSystemRights.WriteData, allow));
            Assert.IsFalse(BcuRestartLog.IsAdminOnly(creating));
        }
    }
}
