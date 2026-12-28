using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;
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
        private const string Hklm64 = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes";
        private const string Hklm32 = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\WOW6432Node";
        private const string Hkcu64 = @"HKEY_CURRENT_USER\SOFTWARE\Classes";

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

        /// <summary>A registry in memory. A class that is listed in <see cref="UnreadableClasses"/> throws when it is read.</summary>
        private sealed class FakeReader : ComAppIdScanner.ComClassesReader
        {
            public readonly Dictionary<string, List<ComAppIdEntry>> AppIds = new(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, List<ComClassReference>> Classes = new(StringComparer.OrdinalIgnoreCase);
            public readonly HashSet<string> UnreadableClasses = new(StringComparer.OrdinalIgnoreCase);
            public readonly List<string> AppIdListings = new();
            public int Disposed;

            public override bool Open(string classesKeyPath) => AppIds.ContainsKey(classesKeyPath) || Classes.ContainsKey(classesKeyPath);

            public override void Dispose() => Disposed++;

            public override IEnumerable<string> GetAppIdNames(string classesKeyPath)
            {
                AppIdListings.Add(classesKeyPath);
                return AppIds.TryGetValue(classesKeyPath, out var list) ? list.Select(x => x.Name).ToList() : null;
            }

            public override ComAppIdEntry ReadAppId(string classesKeyPath, string name) =>
                AppIds[classesKeyPath].FirstOrDefault(x => x.Name == name);

            public override IEnumerable<string> GetClassNames(string classesKeyPath) =>
                Classes.TryGetValue(classesKeyPath, out var list) ? list.Select(x => x.Guid).ToList() : null;

            public override ComClassReference ReadClass(string classesKeyPath, string guid)
            {
                if (UnreadableClasses.Contains(guid)) throw new UnauthorizedAccessException("access denied");
                return Classes[classesKeyPath].FirstOrDefault(x => x.Guid == guid);
            }

            public FakeReader WithAppId(string name, string classesKey = Hklm64, string linked = null, string surrogate = null)
            {
                if (!AppIds.TryGetValue(classesKey, out var list)) AppIds[classesKey] = list = new List<ComAppIdEntry>();
                list.Add(new ComAppIdEntry { ClassesKeyPath = classesKey, Name = name, LinkedAppId = linked, DllSurrogate = surrogate });
                return this;
            }

            public FakeReader WithClass(string guid, string appId, string server, string classesKey = Hklm64)
            {
                if (!Classes.TryGetValue(classesKey, out var list)) Classes[classesKey] = list = new List<ComClassReference>();
                var reference = new ComClassReference { ClassesKeyPath = classesKey, Guid = guid, AppId = appId };
                reference.ServerValues.Add(server);
                if (server.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) reference.ProgramValues.Add(server);
                list.Add(reference);
                return this;
            }
        }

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
        public void ReadRegistry_TheAppIdKeyOfTheOtherViewIsNotListedAgain()
        {
            // Both views show the same AppID key, as they do on Windows 7 and later
            var reader = new FakeReader()
                .WithAppId(Ours, Hklm64)
                .WithAppId(Ours, Hklm32)
                .WithClass(OursClass, Ours, Inside("a.exe"), Hklm64)
                .WithClass(OursClass, Ours, Inside("a.exe"), Hklm32);

            ComAppIdScanner.ReadRegistry(reader, out var appIds, out _);

            Assert.AreEqual(1, appIds.Count(x => x.Name == Ours));
            Assert.IsFalse(reader.AppIdListings.Any(x => x.EndsWith("WOW6432Node", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(1, reader.AppIdListings.Count(x => x == Hklm64));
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

        [TestMethod]
        public void Guid_ServerInShortNameForm_NeverMakesAForeignClassLookPrivate()
        {
            // The short name of the Program Files folder. Whatever the rules decide for the application folder, a foreign program is kept.
            var reader = new FakeReader().WithAppId(Ours).WithClass(OursClass, Ours, Inside("a.exe"))
                .WithClass(OtherClass, Ours, @"C:\PROGRA~1\Second Program\b.exe");

            Assert.IsFalse(Evaluate(reader, Ours).IsLeftover);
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
            var classGuid = "{" + Guid.NewGuid().ToString().ToUpperInvariant() + "}";
            var path = @"SOFTWARE\Classes\AppID\" + appId;
            try
            {
                using (Registry.CurrentUser.CreateSubKey(path)) { }
                using (var cls = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Classes\CLSID\" + classGuid))
                {
                    cls.SetValue("AppID", appId);
                    using var server = cls.CreateSubKey("LocalServer32");
                    server.SetValue(null, Path.Combine(Location, "a.exe"));
                }

                var installed = true;
                var junk = new ComAppIdJunk(Hkcu64 + @"\AppID\" + appId, Location, null, null, () => installed);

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
                Registry.CurrentUser.DeleteSubKeyTree(@"SOFTWARE\Classes\CLSID\" + classGuid, false);
            }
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
