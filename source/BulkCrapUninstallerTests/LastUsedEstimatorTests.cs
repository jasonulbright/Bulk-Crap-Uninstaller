using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     The estimate of the last use of an application. A fake gives the UserAssist list and the Prefetch folder, so no test reads
    ///     the registry or the disk of the user. The last access time of a file is not a source: it records reads, not use.
    /// </summary>
    [TestClass]
    public class LastUsedEstimatorTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);

        private sealed class FakeSystem : ILastUsedSystem
        {
            public readonly List<KeyValuePair<string, byte[]>> UserAssist = new();
            public List<PrefetchFile> Prefetch = new();
            public readonly Dictionary<Guid, string> Folders = new();
            public int UserAssistReads;
            public Func<int, IEnumerable<KeyValuePair<string, byte[]>>> UserAssistOverride;
            public Func<int, IEnumerable<PrefetchFile>> PrefetchOverride;

            public IEnumerable<KeyValuePair<string, byte[]>> ReadUserAssist(int maximum)
            {
                UserAssistReads++;
                if (UserAssistOverride != null) return UserAssistOverride(maximum);
                return UserAssist.Take(maximum);
            }

            public IEnumerable<PrefetchFile> ReadPrefetch(int maximum) => PrefetchOverride != null ? PrefetchOverride(maximum) : Prefetch?.Take(maximum);

            public string ExpandKnownFolder(Guid id) => Folders.TryGetValue(id, out var folder) ? folder : null;
            public DateTime UtcNow => Now;

            /// <summary>Adds a record the way the registry has it: the name in ROT13 and 72 bytes with the FILETIME at offset 60.</summary>
            public void Add(string name, DateTime time)
            {
                var data = new byte[72];
                BitConverter.GetBytes(time.ToFileTimeUtc()).CopyTo(data, 60);
                UserAssist.Add(new KeyValuePair<string, byte[]>(LastUsedEstimator.Rot13(name), data));
            }
        }

        private static ApplicationUninstallerEntry Entry(string exe, string uninstaller = null)
        {
            return new ApplicationUninstallerEntry
            {
                DisplayName = "Contoso Editor",
                DisplayIcon = exe,
                UninstallerFullFilename = uninstaller
            };
        }

        private static void Run(FakeSystem system, params ApplicationUninstallerEntry[] entries)
        {
            LastUsedEstimator.Estimate(entries, system, TimeSpan.FromMinutes(1));
        }

        [TestMethod]
        public void Rot13_IsItsOwnInverse_AndKeepsTheOtherCharacters()
        {
            Assert.AreEqual("P:\\Qrzb\\ncc.rkr", LastUsedEstimator.Rot13(@"C:\Demo\app.exe"));
            Assert.AreEqual(@"C:\Demo\app.exe", LastUsedEstimator.Rot13(LastUsedEstimator.Rot13(@"C:\Demo\app.exe")));
        }

        [TestMethod]
        public void TheTimeIsReadFromOffset60_AndAZeroOrAFutureOrAnOldTimeIsNotADate()
        {
            var good = new byte[72];
            BitConverter.GetBytes(new DateTime(2026, 5, 4, 3, 2, 1, DateTimeKind.Utc).ToFileTimeUtc()).CopyTo(good, 60);
            Assert.AreEqual(new DateTime(2026, 5, 4, 3, 2, 1, DateTimeKind.Utc), LastUsedEstimator.ReadUserAssistTime(good, Now));

            Assert.IsNull(LastUsedEstimator.ReadUserAssistTime(new byte[72], Now), "zero");
            Assert.IsNull(LastUsedEstimator.ReadUserAssistTime(new byte[10], Now), "too short");
            Assert.IsNull(LastUsedEstimator.ReadUserAssistTime(null, Now));

            var future = new byte[72];
            BitConverter.GetBytes(Now.AddDays(30).ToFileTimeUtc()).CopyTo(future, 60);
            Assert.IsNull(LastUsedEstimator.ReadUserAssistTime(future, Now), "a date in the future is damaged data");

            var old = new byte[72];
            BitConverter.GetBytes(new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc).ToFileTimeUtc()).CopyTo(old, 60);
            Assert.IsNull(LastUsedEstimator.ReadUserAssistTime(old, Now));

            var huge = new byte[72];
            BitConverter.GetBytes(long.MaxValue).CopyTo(huge, 60);
            Assert.IsNull(LastUsedEstimator.ReadUserAssistTime(huge, Now));
        }

        [TestMethod]
        public void AMatchByFullPath_UsesTheUserAssistTime()
        {
            var system = new FakeSystem();
            var used = new DateTime(2026, 12, 20, 9, 15, 0, DateTimeKind.Utc);
            system.Add(@"C:\Program Files\Contoso\editor.exe", used);
            var entry = Entry(@"C:\Program Files\Contoso\Editor.exe");

            Run(system, entry);

            Assert.AreEqual(used, entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.UserAssistPath, entry.LastUsedSource);
        }

        [TestMethod]
        public void AKnownFolderIdInTheName_IsExpandedBeforeTheMatch()
        {
            var system = new FakeSystem();
            var programFiles = new Guid("905E63B6-C1BF-494E-B29C-65B732D3D21A");
            system.Folders[programFiles] = @"C:\Program Files";
            var used = new DateTime(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc);
            system.Add("{" + programFiles.ToString().ToUpperInvariant() + @"}\Contoso\editor.exe", used);
            var entry = Entry(@"C:\Program Files\Contoso\editor.exe");

            Run(system, entry);

            Assert.AreEqual(used, entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.UserAssistPath, entry.LastUsedSource);
        }

        [TestMethod]
        public void AnUnknownKnownFolderId_GivesNoMatch()
        {
            var system = new FakeSystem();
            system.Add(@"{11111111-2222-3333-4444-555555555555}\Contoso\editor.exe", Now.AddDays(-2));
            var entry = Entry(@"C:\Program Files\Contoso\editor.exe");

            Run(system, entry);

            Assert.IsNull(entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.None, entry.LastUsedSource);
        }

        [TestMethod]
        public void TheNewestOfSeveralRecords_Wins()
        {
            var system = new FakeSystem();
            system.Add(@"C:\Apps\Contoso\editor.exe", Now.AddDays(-30));
            system.Add(@"C:\Apps\Contoso\editor.exe", Now.AddDays(-3));
            system.Add(@"C:\Apps\Contoso\editor.exe", Now.AddDays(-10));
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Run(system, entry);

            Assert.AreEqual(Now.AddDays(-3), entry.LastUsedEstimate);
        }

        [TestMethod]
        public void WithNoPathMatch_TheFileNameInTheUserAssistListIsUsed_AndSaysSo()
        {
            var system = new FakeSystem();
            system.Add(@"D:\Portable\editor.exe", Now.AddDays(-5));
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Run(system, entry);

            Assert.AreEqual(Now.AddDays(-5), entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.UserAssistName, entry.LastUsedSource);
        }

        [TestMethod]
        public void APathMatchComesBeforeANameMatchThatIsNewer()
        {
            var system = new FakeSystem();
            system.Add(@"C:\Apps\Contoso\editor.exe", Now.AddDays(-20));
            system.Add(@"D:\Other\editor.exe", Now.AddDays(-1));
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Run(system, entry);

            Assert.AreEqual(Now.AddDays(-20), entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.UserAssistPath, entry.LastUsedSource);
        }

        [TestMethod]
        [DataRow("setup.exe")]
        [DataRow("Update.exe")]
        [DataRow("launcher.exe")]
        [DataRow("unins000.exe")]
        [DataRow("java.exe")]
        public void AGenericFileName_IsNeverMatchedByName(string file)
        {
            var system = new FakeSystem();
            system.Add(@"D:\Elsewhere\" + file, Now.AddDays(-2));
            system.Prefetch.Add(new PrefetchFile(file.ToUpperInvariant() + "-AB12CD34.pf", Now.AddDays(-1)));
            var entry = Entry(@"C:\Apps\Contoso\" + file);

            Run(system, entry);

            Assert.IsNull(entry.LastUsedEstimate);
        }

        [TestMethod]
        public void ThePrefetchFolder_IsUsedWhenItCanBeRead_AndTheNewerTimeWins()
        {
            var system = new FakeSystem();
            system.Prefetch.Add(new PrefetchFile("EDITOR.EXE-8F2A1B3C.pf", Now.AddDays(-2)));
            system.Prefetch.Add(new PrefetchFile("EDITOR.EXE-11112222.pf", Now.AddDays(-4)));
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Run(system, entry);

            Assert.AreEqual(Now.AddDays(-2), entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.Prefetch, entry.LastUsedSource);
        }

        [TestMethod]
        public void AnUnreadablePrefetchFolder_IsSkippedWithoutAnError()
        {
            var system = new FakeSystem { Prefetch = null };
            system.Add(@"C:\Apps\Contoso\editor.exe", Now.AddDays(-7));
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Run(system, entry);

            Assert.AreEqual(Now.AddDays(-7), entry.LastUsedEstimate);
        }

        [TestMethod]
        public void TheUninstaller_IsNeverTheFileThatTellsTheLastUse()
        {
            var system = new FakeSystem();
            system.Add(@"C:\Apps\Contoso\uninst.exe", Now.AddDays(-1));
            var entry = Entry(@"C:\Apps\Contoso\uninst.exe", @"C:\Apps\Contoso\uninst.exe");

            Run(system, entry);

            Assert.IsNull(entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.None, entry.LastUsedSource);
        }

        [TestMethod]
        public void TheNewestWriteTimeOfTheFolder_IsNotASource()
        {
            // The fake has no member for it, and the last access time of a file is not a source either (it records reads, not use):
            // the estimate has no other source than UserAssist and Prefetch. An application without a source has none.
            var system = new FakeSystem();
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Run(system, entry);

            Assert.IsNull(entry.LastUsedEstimate);
        }

        [TestMethod]
        public void AStoreApp_IsMatchedByItsPackageFamily()
        {
            var system = new FakeSystem();
            system.Add("Contoso.Notes_8wekyb3d8bbwe!App", Now.AddDays(-6));
            var entry = new ApplicationUninstallerEntry { DisplayName = "Notes", StoreAppFamilyName = "Contoso.Notes_8wekyb3d8bbwe" };

            Run(system, entry);

            Assert.AreEqual(Now.AddDays(-6), entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.UserAssistPath, entry.LastUsedSource);
        }

        [TestMethod]
        public void AShortcutRecord_IsNotAProgramFile()
        {
            var system = new FakeSystem();
            system.Add(@"{9E3995AB-1F9C-4F13-B827-48B24B6C7174}\Contoso\editor.lnk", Now.AddDays(-2));
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Run(system, entry);

            Assert.IsNull(entry.LastUsedEstimate);
        }

        [TestMethod]
        public void AFailureOfASource_IsIgnored_AndTheOthersStillWork()
        {
            var system = new FakeSystem
            {
                UserAssistOverride = _ => throw new System.IO.IOException("the key is gone")
            };
            system.Prefetch.Add(new PrefetchFile("EDITOR.EXE-8F2A1B3C.pf", Now.AddDays(-2)));
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Run(system, entry);

            Assert.AreEqual(Now.AddDays(-2), entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.Prefetch, entry.LastUsedSource);
        }

        [TestMethod]
        public void TheNumberOfUserAssistValuesRead_IsLimited()
        {
            var system = new FakeSystem
            {
                UserAssistOverride = max => Enumerable.Range(0, LastUsedEstimator.MaximumUserAssistValues * 3)
                    .Select(i => new KeyValuePair<string, byte[]>(LastUsedEstimator.Rot13(@"C:\X\a" + i + ".exe"), new byte[72]))
                    .Take(max)
            };
            Assert.AreEqual(20000, LastUsedEstimator.MaximumUserAssistValues);

            Run(system, Entry(@"C:\X\a1.exe"));

            Assert.AreEqual(1, system.UserAssistReads, "the list is read once for all applications");
        }

        [TestMethod]
        public void ARunThatIsCancelled_Stops()
        {
            var system = new FakeSystem();
            using var cancel = new CancellationTokenSource();
            cancel.Cancel();

            Assert.ThrowsExactly<OperationCanceledException>(() =>
                LastUsedEstimator.Estimate(new[] { Entry(@"C:\Apps\a.exe") }, system, TimeSpan.FromMinutes(1), cancel.Token));
        }

        [TestMethod]
        public void WhenTheBudgetIsUsed_TheOtherApplicationsAreMarkedAsNotChecked_AndAreCounted()
        {
            var system = new FakeSystem();
            system.Add(@"C:\Apps\a.exe", Now.AddDays(-1));
            var first = Entry(@"C:\Apps\a.exe");
            var second = Entry(@"C:\Apps\b.exe");

            var skipped = LastUsedEstimator.Estimate(new[] { first, second }, system, TimeSpan.FromTicks(-1));

            Assert.AreEqual(2, skipped, "a budget of zero checks nothing");
            foreach (var entry in new[] { first, second })
            {
                Assert.IsNull(entry.LastUsedEstimate);
                Assert.AreEqual(LastUsedSource.NotChecked, entry.LastUsedSource, "not the same as None: no source was asked");
            }

            var checkedAll = Entry(@"C:\Apps\a.exe");
            Assert.AreEqual(0, LastUsedEstimator.Estimate(new[] { checkedAll }, system, TimeSpan.FromMinutes(1)));
            Assert.AreEqual(LastUsedSource.UserAssistPath, checkedAll.LastUsedSource);
        }

        [TestMethod]
        public void TheLastAccessTime_IsNotASourceAnyMore()
        {
            CollectionAssert.DoesNotContain(Enum.GetNames(typeof(LastUsedSource)), "AccessTime");
            Assert.IsNull(typeof(ILastUsedSystem).GetMethod("GetLastAccessTimeUtc"));
            Assert.IsNull(typeof(ILastUsedSystem).GetMethod("KeepsLastAccessTime"));
        }

        [TestMethod]
        [DataRow(typeof(ArgumentException))]
        [DataRow(typeof(ObjectDisposedException))]
        [DataRow(typeof(InvalidCastException))]
        [DataRow(typeof(System.ComponentModel.Win32Exception))]
        public void AnyFailureThatIsNotFatal_OfASource_IsIgnored_AndTheOtherSourceStillWorks(Type exception)
        {
            var system = new FakeSystem
            {
                UserAssistOverride = _ => throw (Exception)Activator.CreateInstance(exception, "gone")
            };
            system.Prefetch.Add(new PrefetchFile("EDITOR.EXE-8F2A1B3C.pf", Now.AddDays(-2)));
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Run(system, entry);

            Assert.AreEqual(LastUsedSource.Prefetch, entry.LastUsedSource);

            var other = new FakeSystem { PrefetchOverride = _ => throw (Exception)Activator.CreateInstance(exception, "gone") };
            other.Add(@"C:\Apps\Contoso\editor.exe", Now.AddDays(-4));
            var second = Entry(@"C:\Apps\Contoso\editor.exe");
            Run(other, second);
            Assert.AreEqual(LastUsedSource.UserAssistPath, second.LastUsedSource);
        }

        [TestMethod]
        public void ALackOfMemory_IsNotIgnored()
        {
            var system = new FakeSystem { UserAssistOverride = _ => throw new OutOfMemoryException() };
            Assert.ThrowsExactly<OutOfMemoryException>(() => Run(system, Entry(@"C:\Apps\a.exe")));
        }

        [TestMethod]
        [DataRow(@"C:\Windows\System32\cmd.exe")]
        [DataRow(@"C:\Windows\System32\msiexec.exe")]
        [DataRow(@"C:\Program Files\Java\jre\bin\java.exe")]
        [DataRow(@"C:\Apps\Contoso\setup.exe")]
        public void AnIconFileThatIsASharedProgram_IsNeverMatchedByPath(string icon)
        {
            // The user started cmd.exe and java.exe a lot. That says nothing about the application whose icon file is one of them.
            var system = new FakeSystem();
            system.Add(icon, Now.AddDays(-1));
            var entry = Entry(icon);

            Run(system, entry);

            Assert.IsNull(entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.None, entry.LastUsedSource);
        }

        [TestMethod]
        public void AProgramFileInTheFolderOfTheApplication_WithAGenericName_IsStillMatchedByPath()
        {
            // The main program of some applications is called launcher.exe: the full path is a true match, only the icon is not trusted
            var system = new FakeSystem();
            system.Add(@"C:\Games\Contoso\launcher.exe", Now.AddDays(-3));
            var entry = new ApplicationUninstallerEntry { DisplayName = "Contoso Game", DisplayIcon = @"C:\Windows\System32\cmd.exe" };
            entry.SortedExecutables = new[] { @"C:\Games\Contoso\launcher.exe" };

            Run(system, entry);

            Assert.AreEqual(Now.AddDays(-3), entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.UserAssistPath, entry.LastUsedSource);
        }

        // ---- The reader of the system, with fake stores ----

        private sealed class FakeUserAssistStore : IUserAssistStore
        {
            public readonly Dictionary<string, Dictionary<string, byte[]>> Groups = new();
            public int Reads;
            public IEnumerable<string> GroupNames() => Groups.Keys.ToList();
            public IEnumerable<string> ValueNames(string group) => Groups[group].Keys.ToList();

            public byte[] ReadBinary(string group, string name)
            {
                Reads++;
                return Groups[group][name];
            }
        }

        private sealed class FakePrefetchFolder : IPrefetchFolder
        {
            public bool Present = true;
            public Func<IEnumerable<PrefetchFile>> Content = () => new PrefetchFile[0];
            public bool Exists() => Present;
            public IEnumerable<PrefetchFile> Files() => Content();
        }

        [TestMethod]
        public void TheReader_SkipsAValueThatIsNotBinary_TooLong_OrTooBig_AndStopsAtTheMaximum()
        {
            var store = new FakeUserAssistStore();
            store.Groups["{G1}"] = new Dictionary<string, byte[]>
            {
                ["good1"] = new byte[72],
                ["notBinary"] = null,
                [new string('x', SystemLastUsedReader.MaximumValueNameLength + 1)] = new byte[72],
                ["big"] = new byte[SystemLastUsedReader.MaximumValueDataLength + 1],
                ["limit"] = new byte[SystemLastUsedReader.MaximumValueDataLength],
                [""] = new byte[72]
            };
            store.Groups["{G2}"] = new Dictionary<string, byte[]> { ["good2"] = new byte[72], ["good3"] = new byte[72] };
            var reader = new SystemLastUsedReader(store, new FakePrefetchFolder());

            var names = reader.ReadUserAssist(100).Select(x => x.Key).ToList();

            CollectionAssert.AreEquivalent(new[] { "good1", "limit", "good2", "good3" }, names);
            Assert.AreEqual(2, reader.ReadUserAssist(2).Count(), "the maximum counts the values that are returned");
        }

        [TestMethod]
        public void TheReader_ReadsTheRecordsWithTheTimeAtOffset60()
        {
            var store = new FakeUserAssistStore();
            var data = new byte[72];
            BitConverter.GetBytes(Now.AddDays(-5).ToFileTimeUtc()).CopyTo(data, LastUsedEstimator.UserAssistTimeOffset);
            store.Groups["{G1}"] = new Dictionary<string, byte[]> { [LastUsedEstimator.Rot13(@"C:\Apps\Contoso\editor.exe")] = data };
            var system = new SystemLastUsedReader(store, new FakePrefetchFolder());
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            LastUsedEstimator.Estimate(new[] { entry }, system, TimeSpan.FromMinutes(1));

            Assert.AreEqual(Now.AddDays(-5), entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.UserAssistPath, entry.LastUsedSource);
        }

        [TestMethod]
        public void ThePrefetchReader_GivesNull_WhenTheFolderIsMissing_OrNeedsAdministratorRights_OrFailsWhileItIsRead()
        {
            var reader = new SystemLastUsedReader(new FakeUserAssistStore(), new FakePrefetchFolder { Present = false });
            Assert.IsNull(reader.ReadPrefetch(10));

            foreach (Exception ex in new Exception[] { new UnauthorizedAccessException(), new System.IO.IOException(), new System.Security.SecurityException() })
            {
                // An exception at the start of the enumeration and one in the middle of it (the folder is read lazily)
                var atStart = new FakePrefetchFolder { Content = () => throw ex };
                Assert.IsNull(new SystemLastUsedReader(new FakeUserAssistStore(), atStart).ReadPrefetch(10), ex.GetType().Name);

                var inMiddle = new FakePrefetchFolder { Content = () => FirstThenFail(ex) };
                Assert.IsNull(new SystemLastUsedReader(new FakeUserAssistStore(), inMiddle).ReadPrefetch(10), ex.GetType().Name);
            }
        }

        private static IEnumerable<PrefetchFile> FirstThenFail(Exception ex)
        {
            yield return new PrefetchFile("A.EXE-11111111.pf", Now);
            throw ex;
        }

        [TestMethod]
        public void ThePrefetchReader_StopsAtTheMaximum_AndGivesTheFiles()
        {
            var folder = new FakePrefetchFolder
            {
                Content = () => Enumerable.Range(0, 50).Select(i => new PrefetchFile("P" + i + ".EXE-11111111.pf", Now.AddHours(-i)))
            };
            var reader = new SystemLastUsedReader(new FakeUserAssistStore(), folder);

            Assert.AreEqual(5, reader.ReadPrefetch(5).Count());
            Assert.AreEqual(50, reader.ReadPrefetch(1000).Count());
        }

        [TestMethod]
        public void TheConsole_IgnoresAFailureOfTheEstimate_AndKeepsTheList()
        {
            var apps = new List<ApplicationUninstallerEntry> { Entry(@"C:\Apps\a.exe") };
            var calls = 0;

            Program.EstimateLastUsedSafely(apps, _ => { calls++; throw new InvalidOperationException("boom"); });
            Program.EstimateLastUsedSafely(apps, _ => { calls++; throw new ArgumentException("boom"); });
            Program.EstimateLastUsedSafely(apps, _ => { calls++; throw new ObjectDisposedException("boom"); });

            Assert.AreEqual(3, calls);
            Assert.AreEqual(1, apps.Count);
            Assert.ThrowsExactly<OutOfMemoryException>(() => Program.EstimateLastUsedSafely(apps, _ => throw new OutOfMemoryException()));
        }

        [TestMethod]
        public void NoEntries_AndANullEntry_AreNotAnError()
        {
            LastUsedEstimator.Estimate(null, new FakeSystem(), TimeSpan.FromMinutes(1));
            LastUsedEstimator.Estimate(new ApplicationUninstallerEntry[] { null }, new FakeSystem(), TimeSpan.FromMinutes(1));
        }

        [TestMethod]
        public void TheScanItself_SetsNoEstimate()
        {
            var entry = Entry(@"C:\Apps\Contoso\editor.exe");

            Assert.IsNull(entry.LastUsedEstimate);
            Assert.AreEqual(LastUsedSource.None, entry.LastUsedSource);
        }

        // ---- The console field ----

        [TestMethod]
        public void TheIsoText_IsInUtcWithAZ_AndNullWhenThereIsNoEstimate()
        {
            Assert.AreEqual("2026-12-20T09:15:00Z", LastUsedEstimator.ToIso(new DateTime(2026, 12, 20, 9, 15, 0, DateTimeKind.Utc)));
            Assert.AreEqual("2026-12-20T09:15:00Z", LastUsedEstimator.ToIso(new DateTime(2026, 12, 20, 9, 15, 0, DateTimeKind.Utc).ToLocalTime()));
            Assert.IsNull(LastUsedEstimator.ToIso(null));
        }

        [TestMethod]
        public void TheJsonModel_HasTheFieldLast_AsIsoTextOrNull()
        {
            var with = Entry(@"C:\Apps\a.exe");
            with.LastUsedEstimate = new DateTime(2026, 12, 20, 9, 15, 0, DateTimeKind.Utc);
            var without = Entry(@"C:\Apps\b.exe");

            var model = JsonSerializer.SerializeToElement(FieldSelection.Model(new[] { with, without }));

            Assert.AreEqual("2026-12-20T09:15:00Z", model[0].GetProperty("LastUsedEstimate").GetString());
            Assert.AreEqual(JsonValueKind.Null, model[1].GetProperty("LastUsedEstimate").ValueKind);
            Assert.IsFalse(model[0].TryGetProperty("LastUsedSource", out _), "the source is not a console field");
        }

        [TestMethod]
        public void Csv_WritesTheEstimate_AsPlainText_AndAnEmptyCellWhenThereIsNone()
        {
            var with = Entry(@"C:\Apps\a.exe");
            with.LastUsedEstimate = new DateTime(2026, 12, 20, 9, 15, 0, DateTimeKind.Utc);
            var without = Entry(@"C:\Apps\b.exe");
            var fields = new[] { "DisplayName", "LastUsedEstimate" };

            var csv = FieldSelection.ToCsv(FieldSelection.Project(new[] { with, without }, fields), fields).ToList();

            Assert.AreEqual("DisplayName,LastUsedEstimate", csv[0]);
            Assert.AreEqual("Contoso Editor,2026-12-20T09:15:00Z", csv[1], "a date starts with a digit: it is no formula");
            Assert.AreEqual("Contoso Editor,", csv[2]);
        }

        [TestMethod]
        public void TheFieldsAreResolvedInAnyLetterCase()
        {
            Assert.IsTrue(FieldSelection.TryResolve("name,lastusedestimate", out var fields, out var error), error);

            CollectionAssert.AreEqual(new[] { "DisplayName", "LastUsedEstimate" }, fields);
        }
    }
}
