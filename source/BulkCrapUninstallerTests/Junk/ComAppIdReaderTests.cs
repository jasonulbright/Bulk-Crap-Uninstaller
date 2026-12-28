using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;
using UninstallTools;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The reading of the registry and the delete-time check, against a registry in memory. Nothing here depends on what the machine holds.
    /// </summary>
    [TestClass]
    public class ComAppIdReaderTests
    {
        private const string Hklm64 = FakeReader.Hklm64;
        private const string Hklm32 = FakeReader.Hklm32;
        private const string Hkcu64 = FakeReader.Hkcu64;

        private const string Ours = "{AAAAAAAA-0000-4000-8000-000000000001}";
        private const string OursClass = "{AAAAAAAA-0000-4000-8000-0000000000A1}";
        private const string OtherClass = "{BBBBBBBB-0000-4000-8000-0000000000B1}";
        private const string BrokenClass = "{CCCCCCCC-0000-4000-8000-0000000000C1}";

        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        private static readonly string Location = Path.Combine(ProgramFiles, "Example Application");
        private static readonly string OtherLocation = Path.Combine(ProgramFiles, "Second Program");

        [TestInitialize]
        public void ResetSnapshot() => ComAppIdScanner.InvalidateSnapshot();

        [TestCleanup]
        public void ResetSnapshotAfter() => ComAppIdScanner.InvalidateSnapshot();

        private static string Inside(string file) => Path.Combine(Location, file);
        private static string Outside(string file) => Path.Combine(OtherLocation, file);

        private static ComAppIdVerdict Evaluate(FakeReader reader, string name, string location = null)
        {
            ComAppIdScanner.ReadRegistry(reader, out var appIds, out var index);
            var entry = appIds.Single(x => x.Name == name);
            return ComAppIdRules.Evaluate(entry, location ?? Location, index, _ => null, _ => false);
        }

        private static string Reason(FakeReader reader, string name) =>
            ComAppIdScanner.GetReasonToKeep(Hklm64 + @"\AppID\" + name, Location, () => reader, _ => false, _ => null);

        // ---- 1: a key that exists but cannot be found in the new read is kept

        [TestMethod]
        public void GetReasonToKeep_KeyIsNotInTheNewRead_IsKept()
        {
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));

            var reason = ComAppIdScanner.GetReasonToKeep(Hklm64 + @"\AppID\{DDDDDDDD-0000-4000-8000-000000000009}", Location,
                () => reader, _ => false, _ => null);

            Assert.IsNotNull(reason);
            StringAssert.Contains(reason, "could not be evaluated");
        }

        [TestMethod]
        public void GetReasonToKeep_PrivateAppId_ReturnsNull_AndSharedAppIdReturnsTheReason()
        {
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));
            Assert.IsNull(Reason(reader, Ours));

            ComAppIdScanner.InvalidateSnapshot();
            reader.WithClass(OtherClass, Ours, Outside("b.exe"));
            Assert.IsNotNull(Reason(reader, Ours));
        }

        // ---- 2: a part of the registry that cannot be read keeps everything

        [TestMethod]
        public void ReadRegistry_AClassThrows_TheIndexIsIncomplete_AndEveryKeyIsKept()
        {
            // The class that cannot be read could be the one of another program that names the AppID
            var reader = new FakeReader()
                .WithAppId(Ours)
                .WithAppId("program.exe")
                .WithClass(OursClass, Ours, Inside("a.exe"))
                .WithClass("{CCCCCCCC-0000-4000-8000-0000000000C2}", null, Inside("program.exe"))
                .WithClass(BrokenClass, Ours, Outside("b.exe"));
            reader.UnreadableClasses.Add(BrokenClass);

            ComAppIdScanner.ReadRegistry(reader, out _, out var index);

            Assert.IsTrue(index.IsIncomplete);
            Assert.IsFalse(Evaluate(reader, Ours).IsLeftover);
            Assert.IsFalse(Evaluate(reader, "program.exe").IsLeftover);
        }

        [TestMethod]
        public void ReadRegistry_AnAppIdKeyThrows_TheIndexIsIncomplete()
        {
            var reader = new ThrowingAppIdReader().WithAppId(Ours) as ThrowingAppIdReader;
            reader.WithClass(OursClass, Ours, Inside("a.exe"));

            ComAppIdScanner.ReadRegistry(reader, out _, out var index);

            Assert.IsTrue(index.IsIncomplete);
        }

        private sealed class ThrowingAppIdReader : FakeReaderBase
        {
        }

        private class FakeReaderBase : ComAppIdScanner.ComClassesReader
        {
            private readonly FakeReader _inner = new();
            public FakeReaderBase WithAppId(string name) { _inner.WithAppId(name); return this; }
            public FakeReaderBase WithClass(string guid, string appId, string server) { _inner.WithClass(guid, appId, server); return this; }
            public override bool Open(string classesKeyPath) => _inner.Open(classesKeyPath);
            public override IEnumerable<string> GetAppIdNames(string classesKeyPath) => _inner.GetAppIdNames(classesKeyPath);
            public override ComAppIdEntry ReadAppId(string classesKeyPath, string name) => throw new UnauthorizedAccessException();
            public override IEnumerable<string> GetClassNames(string classesKeyPath) => _inner.GetClassNames(classesKeyPath);
            public override ComClassReference ReadClass(string classesKeyPath, string guid) => _inner.ReadClass(classesKeyPath, guid);
        }

        [TestMethod]
        public void GetReasonToKeep_IncompleteRead_KeepsTheKey_AndIsNotKept()
        {
            var broken = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe")).WithClass(BrokenClass, Ours, Outside("b.exe"));
            broken.UnreadableClasses.Add(BrokenClass);
            Assert.IsNotNull(Reason(broken, Ours));

            // The incomplete read is not reused: a healthy read right after it is evaluated again
            var healthy = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));
            Assert.IsNull(Reason(healthy, Ours));
        }

        // ---- 3: any key below AppID that names the AppID counts as a user of it

        [TestMethod]
        public void Guid_AForeignLibraryKeyNamesTheAppId_IsKept_AndTheLibraryKeyIsNotOffered()
        {
            var reader = new FakeReader()
                .WithAppId(Ours)
                .WithAppId("foreign.dll", linked: Ours)
                .WithClass(OursClass, Ours, Inside("a.exe"));

            ComAppIdScanner.ReadRegistry(reader, out var appIds, out _);
            var verdict = Evaluate(reader, Ours);

            Assert.IsFalse(verdict.IsLeftover, verdict.Reason);
            StringAssert.Contains(verdict.Reason, "foreign.dll");
            CollectionAssert.DoesNotContain(appIds.Select(x => x.Name).ToList(), "foreign.dll");
        }

        [TestMethod]
        public void Guid_AKeyOfAnyOtherNameNamesTheAppId_IsKept()
        {
            var reader = new FakeReader()
                .WithAppId(Ours)
                .WithAppId("SomeName", linked: Ours.Trim('{', '}'))
                .WithClass(OursClass, Ours, Inside("a.exe"));

            Assert.IsFalse(Evaluate(reader, Ours).IsLeftover);
        }

        // ---- 7: a value without braces

        [TestMethod]
        public void Guid_AClassNamesTheAppIdWithoutBraces_CountsAsAUserOfIt()
        {
            var reader = new FakeReader()
                .WithAppId(Ours)
                .WithClass(OursClass, Ours, Inside("a.exe"))
                .WithClass(OtherClass, Ours.Trim('{', '}').ToLowerInvariant(), Outside("b.exe"));

            var verdict = Evaluate(reader, Ours);

            Assert.IsFalse(verdict.IsLeftover, verdict.Reason);
        }

        [TestMethod]
        public void NormalizeGuid_AddsBracesOnlyToAGuid()
        {
            Assert.AreEqual("{aaaaaaaa-0000-4000-8000-000000000001}", ComAppIdRules.NormalizeGuid("AAAAAAAA-0000-4000-8000-000000000001").ToLowerInvariant());
            Assert.AreEqual(Ours, ComAppIdRules.NormalizeGuid(" " + Ours + " "));
            Assert.AreEqual("not a guid", ComAppIdRules.NormalizeGuid("not a guid"));
            Assert.IsNull(ComAppIdRules.NormalizeGuid("  "));
            Assert.IsNull(ComAppIdRules.NormalizeGuid(null));
        }

        // ---- 6: the AppID key of the 32-bit view is read once

        [TestMethod]
        public void ReadRegistry_TheSameAppIdNameOfTheOtherViewIsOfferedOnce()
        {
            // The 32-bit key of the machine hive is a link to the 64-bit key on Windows 7 and later, so both views show the same name.
            // The link cannot be told from a key of its own, so both are read and the name is offered once.
            var reader = new FakeReader()
                .WithAppId(Ours, Hklm64)
                .WithAppId(Ours, Hklm32)
                .WithAppId("{DDDDDDDD-0000-4000-8000-0000000000D1}", Hklm32)
                .WithClass(OursClass, Ours, Inside("a.exe"), Hklm64)
                .WithClass(OursClass, Ours, Inside("a.exe"), Hklm32);

            ComAppIdScanner.ReadRegistry(reader, out var appIds, out var index);

            var offered = appIds.Where(x => x.Name == Ours).ToList();
            Assert.AreEqual(1, offered.Count);
            Assert.AreEqual(Hklm64, offered[0].ClassesKeyPath);
            // A name that only the 32-bit key has is a key of its own and is offered with its own path
            Assert.AreEqual(Hklm32, appIds.Single(x => x.Name == "{DDDDDDDD-0000-4000-8000-0000000000D1}").ClassesKeyPath);
            Assert.AreEqual(2, reader.AppIdListings.Count(x => x == Hklm32 || x == Hklm64));
            Assert.IsFalse(index.IsIncomplete);
        }

        [TestMethod]
        public void ReadRegistry_TheSameNameInTheUserHiveIsAKeyOfItsOwn()
        {
            var reader = new FakeReader().WithAppId(Ours, Hklm64).WithAppId(Ours, Hkcu64);

            ComAppIdScanner.ReadRegistry(reader, out var appIds, out _);

            Assert.AreEqual(2, appIds.Count(x => x.Name == Ours));
        }

        [TestMethod]
        public void ReadRegistry_TheClassesOfBothViewsAreRead()
        {
            var reader = new FakeReader()
                .WithAppId(Ours, Hklm64)
                .WithClass(OursClass, Ours, Inside("a.exe"), Hklm64)
                .WithClass(OtherClass, Ours, Outside("b.exe"), Hklm32);

            Assert.IsFalse(Evaluate(reader, Ours).IsLeftover);
        }

        // ---- HKCU only classes

        [TestMethod]
        public void Guid_ClassesOnlyInTheUserHive_AreHonoured()
        {
            var privateReader = new FakeReader().WithAppId(Ours, Hkcu64).WithClass(OursClass, Ours, Inside("a.exe"), Hkcu64);
            Assert.IsTrue(Evaluate(privateReader, Ours).IsLeftover);

            var sharedReader = new FakeReader().WithAppId(Ours, Hklm64).WithClass(OursClass, Ours, Inside("a.exe"), Hklm64)
                .WithClass(OtherClass, Ours, Outside("b.exe"), Hkcu64);
            Assert.IsFalse(Evaluate(sharedReader, Ours).IsLeftover);
        }

        // ---- server forms: environment variables and 8.3 names

        [TestMethod]
        public void Guid_ServerWithAnEnvironmentVariable_IsExpandedBeforeTheCheck()
        {
            var inside = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, @"%ProgramFiles%\Example Application\a.exe");
            Assert.IsTrue(Evaluate(inside, Ours).IsLeftover);

            var outside = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, @"%ProgramFiles%\Example Application\a.exe")
                .WithClass(OtherClass, Ours, @"%ProgramFiles%\Second Program\b.exe");
            Assert.IsFalse(Evaluate(outside, Ours).IsLeftover);
        }

        [TestMethod]
        public void Guid_ServerWithAnUnknownEnvironmentVariable_KeepsTheKey()
        {
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, @"%BCU_NO_SUCH_VARIABLE%\a.exe");
            Assert.IsFalse(Evaluate(reader, Ours).IsLeftover);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetShortPathName(string longPath, StringBuilder shortPath, uint bufferLength);

        private static string ShortPath(string path)
        {
            var buffer = new StringBuilder(520);
            return GetShortPathName(path, buffer, (uint)buffer.Capacity) == 0 ? path : buffer.ToString();
        }

        [TestMethod]
        public void Guid_ServerInShortNameForm_IsTreatedAsInsideOrOutsideByWhereItReallyIs()
        {
            var root = Path.Combine(Path.GetTempPath(), "BcuAppIdShortName-" + Guid.NewGuid().ToString("N"));
            var inside = Path.Combine(root, "Application With A Long Folder Name");
            var foreign = Path.Combine(root, "Another Program With A Long Folder Name");
            try
            {
                Directory.CreateDirectory(inside);
                Directory.CreateDirectory(foreign);
                File.WriteAllText(Path.Combine(inside, "a.exe"), "");
                File.WriteAllText(Path.Combine(foreign, "b.exe"), "");
                var shortInside = ShortPath(Path.Combine(inside, "a.exe"));
                var shortForeign = ShortPath(Path.Combine(foreign, "b.exe"));
                if (!shortInside.Contains('~') || !shortForeign.Contains('~'))
                    Assert.Inconclusive("The volume does not make short names, so the 8.3 form cannot be tested here.");

                // A server written in the short form that is inside the install location counts as inside
                var privateReader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, shortInside);
                Assert.IsTrue(Evaluate(privateReader, Ours, inside).IsLeftover);

                // A foreign server in the short form counts as outside, so it keeps the AppID
                var sharedReader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, shortInside).WithClass(OtherClass, Ours, shortForeign);
                Assert.IsFalse(Evaluate(sharedReader, Ours, inside).IsLeftover);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        // ---- 4: one read for a batch

        [TestMethod]
        public void GetReasonToKeep_ChecksOfOneBatchShareOneRead_AndAFailureStartsANewRead()
        {
            var created = 0;
            Func<ComAppIdScanner.ComClassesReader> create = () =>
            {
                created++;
                return new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));
            };

            for (var i = 0; i < 5; i++)
                Assert.IsNull(ComAppIdScanner.GetReasonToKeep(Hklm64 + @"\AppID\" + Ours, Location, create, _ => false, _ => null));
            Assert.AreEqual(1, created);

            ComAppIdScanner.InvalidateSnapshot();
            ComAppIdScanner.GetReasonToKeep(Hklm64 + @"\AppID\" + Ours, Location, create, _ => false, _ => null);
            Assert.AreEqual(2, created);
        }

        [TestMethod]
        public void GetReasonToKeep_TheReadIsDisposed()
        {
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));
            Reason(reader, Ours);
            Assert.AreEqual(1, reader.Disposed);
        }

        // ---- 5: an application that is still installed keeps its keys

        [TestMethod]
        public void Delete_TheApplicationIsStillInstalled_KeepsTheKey()
        {
            var appId = "{" + Guid.NewGuid().ToString().ToUpperInvariant() + "}";
            var path = @"SOFTWARE\Classes\AppID\" + appId;
            try
            {
                using (Registry.CurrentUser.CreateSubKey(path)) { }
                var reader = new FakeReader().WithAppId(appId, Hkcu64).WithClass(OursClass, appId, Inside("a.exe"), Hkcu64);

                var installed = true;
                var junk = new ComAppIdJunk(Hkcu64 + @"\AppID\" + appId, Location, null, null, () => installed, () => reader);

                Assert.ThrowsExactly<IOException>(() => junk.Delete());
                using (var key = Registry.CurrentUser.OpenSubKey(path)) Assert.IsNotNull(key);

                installed = false;
                ComAppIdScanner.InvalidateSnapshot();
                junk.Delete();
                using (var key = Registry.CurrentUser.OpenSubKey(path)) Assert.IsNull(key);
            }
            finally
            {
                Registry.CurrentUser.DeleteSubKeyTree(path, false);
            }
        }

        [TestMethod]
        public void Junk_WithoutAnInstalledCheck_IsRefused()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new ComAppIdJunk(Hkcu64 + @"\AppID\" + Ours, Location, null, null, null));
        }

        // ---- the scan skips an application that is still installed

        private static ApplicationUninstallerEntry Target() => new()
        {
            DisplayName = "Example Application",
            Publisher = "Example Company",
            InstallLocation = Location
        };

        [TestMethod]
        public void FindJunk_TheApplicationIsStillInstalled_FindsNothing_AndOnceRemovedFindsTheKey()
        {
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));
            var target = Target();
            var scanner = new ComAppIdScanner();
            scanner.Setup(new List<ApplicationUninstallerEntry> { target }, reader);

            // The entry has no registry path, so it counts as still present
            Assert.AreEqual(0, scanner.FindJunk(target).Count());

            scanner.TargetsAreNotInstalled = true;
            Assert.AreEqual(1, scanner.FindJunk(target).Count());
        }

        // ---- a part of the registry that cannot be opened or listed

        [TestMethod]
        public void ReadRegistry_AClassesKeyThatExistsButIsDenied_MakesTheIndexIncomplete()
        {
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));
            reader.Classes[FakeReader.Hkcu64] = new List<ComClassReference>();
            reader.DeniedKeys.Add(FakeReader.Hkcu64);

            ComAppIdScanner.ReadRegistry(reader, out _, out var index);

            Assert.IsTrue(index.IsIncomplete);
            Assert.IsFalse(Evaluate(reader, Ours).IsLeftover);
        }

        [TestMethod]
        public void ReadRegistry_AClassesKeyThatDoesNotExist_IsNotIncomplete()
        {
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));

            ComAppIdScanner.ReadRegistry(reader, out _, out var index);

            Assert.IsFalse(index.IsIncomplete);
            Assert.IsTrue(Evaluate(reader, Ours).IsLeftover);
        }

        [TestMethod]
        public void ReadRegistry_TheListOfClassesThrows_TheIndexIsIncomplete()
        {
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));
            reader.UnlistableClasses.Add(Hklm64);

            ComAppIdScanner.ReadRegistry(reader, out _, out var index);

            Assert.IsTrue(index.IsIncomplete);
            Assert.IsFalse(Evaluate(reader, Ours).IsLeftover);
        }

        [TestMethod]
        public void ReadRegistry_TheListOfAppIdKeysThrows_TheIndexIsIncomplete()
        {
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"));
            reader.UnlistableAppIds.Add(Hklm64);

            ComAppIdScanner.ReadRegistry(reader, out var appIds, out var index);

            Assert.IsTrue(index.IsIncomplete);
            Assert.AreEqual(0, appIds.Count);
        }

        // ---- the signature check

        [TestMethod]
        public void IsSignedByMicrosoft_AFileOfWindows_IsTrue()
        {
            var cmd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
            Assert.IsTrue(File.Exists(cmd));
            Assert.IsTrue(ComAppIdScanner.IsSignedByMicrosoft(cmd));
        }

        [TestMethod]
        public void IsSignedByMicrosoft_OtherFiles_AreFalse()
        {
            Assert.IsFalse(ComAppIdScanner.IsSignedByMicrosoft(typeof(ComAppIdReaderTests).Assembly.Location));
            Assert.IsFalse(ComAppIdScanner.IsSignedByMicrosoft(Path.Combine(Location, "does-not-exist.exe")));
            Assert.IsFalse(ComAppIdScanner.IsSignedByMicrosoft(""));
        }
    }
}
