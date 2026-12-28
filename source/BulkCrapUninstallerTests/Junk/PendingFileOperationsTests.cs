using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

        [TestInitialize]
        public void Setup()
        {
            _store = PendingFileOperations.Store;
            _memory = new MemoryStore();
            PendingFileOperations.Store = _memory;
            _savedLog = BcuRestartLog.FilePath;
            _logFile = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "pending-log", Guid.NewGuid().ToString("N"), "restart-queue.txt");
            BcuRestartLog.FilePath = _logFile;
        }

        [TestCleanup]
        public void Cleanup()
        {
            PendingFileOperations.Store = _store;
            BcuRestartLog.FilePath = _savedLog;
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
    }
}
