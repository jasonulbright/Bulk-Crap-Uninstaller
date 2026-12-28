using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The deletion of keys in the real registry. Every key is made in the user hive below fresh GUIDs and removed afterwards.
    /// The check before the deletion reads a registry in memory that mirrors those keys, so that a class that is unreadable somewhere
    /// else on the machine cannot change the result. One test reads the real registry through the real reader.
    /// </summary>
    [TestClass]
    public class ComAppIdRegistryTests
    {
        private const string ClassesPath = @"HKEY_CURRENT_USER\SOFTWARE\Classes";

        private readonly string _location = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "BcuAppIdTest-" + Guid.NewGuid().ToString("N"));

        private readonly string _otherLocation = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "BcuAppIdOther-" + Guid.NewGuid().ToString("N"));

        private readonly System.Collections.Generic.List<string> _created = new();
        private readonly FakeReader _reader = new();

        private static string NewGuid() => "{" + Guid.NewGuid().ToString().ToUpperInvariant() + "}";

        [TestInitialize]
        public void ResetSnapshot() => ComAppIdScanner.InvalidateSnapshot();

        [TestCleanup]
        public void RemoveKeys()
        {
            ComAppIdScanner.InvalidateSnapshot();
            foreach (var path in _created)
                Registry.CurrentUser.DeleteSubKeyTree(path, false);
        }

        private void MakeKey(string classesRelativePath, params (string Name, string Value)[] values)
        {
            var path = @"SOFTWARE\Classes\" + classesRelativePath;
            using var key = Registry.CurrentUser.CreateSubKey(path);
            foreach (var (name, value) in values)
                key.SetValue(name, value);
            // Remember the first key that was created below the classes key, so that cleanup removes the whole branch
            _created.Add(path);
        }

        /// <summary>Makes an AppID key in the registry and in the registry in memory.</summary>
        private void MakeAppId(string name, string linked = null, string surrogate = null)
        {
            if (linked != null) MakeKey(@"AppID\" + name, ("AppID", linked));
            else if (surrogate != null) MakeKey(@"AppID\" + name, ("DllSurrogate", surrogate));
            else MakeKey(@"AppID\" + name);
            _reader.WithAppId(name, FakeReader.Hkcu64, linked, surrogate);
        }

        private ComAppIdJunk NewJunk(string name, Func<bool> isInstalled = null) =>
            new(ClassesPath + @"\AppID\" + name, _location, null, null, isInstalled ?? (() => false), () => _reader);

        private string MakeClass(string appId, string server)
        {
            var guid = NewGuid();
            var value = "\"" + server + "\" /Embedding";
            if (appId == null)
                MakeKey(@"CLSID\" + guid);
            else
                MakeKey(@"CLSID\" + guid, ("AppID", appId));
            MakeKey(@"CLSID\" + guid + @"\LocalServer32", (null, value));

            var reference = new ComClassReference { ClassesKeyPath = FakeReader.Hkcu64, Guid = guid, AppId = appId };
            if (appId != null) reference.ServerValues.Add(value);
            reference.ProgramValues.Add(value);
            if (!_reader.Classes.TryGetValue(FakeReader.Hkcu64, out var list))
                _reader.Classes[FakeReader.Hkcu64] = list = new System.Collections.Generic.List<ComClassReference>();
            list.Add(reference);
            return guid;
        }

        private static bool Exists(string classesRelativePath)
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Classes\" + classesRelativePath);
            return key != null;
        }

        [TestMethod]
        public void ReadRegistry_PrivateAppId_IsReportedAsKeepable_AndSharedAppIdIsKept()
        {
            var privateId = NewGuid();
            var sharedId = NewGuid();
            MakeAppId(privateId);
            MakeAppId(sharedId);
            MakeClass(privateId, Path.Combine(_location, "a.exe"));
            MakeClass(sharedId, Path.Combine(_location, "b.exe"));
            var otherClass = MakeClass(sharedId, Path.Combine(_otherLocation, "other.exe"));

            Assert.IsNull(ComAppIdScanner.GetReasonToKeep(ClassesPath + @"\AppID\" + privateId, _location, () => _reader));
            var reason = ComAppIdScanner.GetReasonToKeep(ClassesPath + @"\AppID\" + sharedId, _location, () => _reader);

            Assert.IsNotNull(reason);
            StringAssert.Contains(reason, otherClass);
        }

        [TestMethod]
        public void Delete_AClassOfAnotherProgramNamesTheAppIdAfterTheScan_KeepsTheKey()
        {
            var appId = NewGuid();
            MakeAppId(appId);
            MakeClass(appId, Path.Combine(_location, "a.exe"));
            var junk = NewJunk(appId);
            Assert.IsNull(ComAppIdScanner.GetReasonToKeep(junk.FullRegKeyPath, _location, () => _reader));

            // Another program registers a class after the scan. The scan is older than the time for which a read is shared.
            ComAppIdScanner.InvalidateSnapshot();
            MakeClass(appId, Path.Combine(_otherLocation, "other.exe"));

            var error = Assert.ThrowsExactly<IOException>(() => junk.Delete());
            StringAssert.Contains(error.Message, "is kept");
            Assert.IsTrue(Exists(@"AppID\" + appId));
        }

        [TestMethod]
        public void Delete_OnlyOurClassesNameTheAppId_DeletesTheAppIdAndNothingElse()
        {
            var appId = NewGuid();
            var untouched = NewGuid();
            MakeAppId(appId, surrogate: "");
            MakeAppId(untouched);
            var classGuid = MakeClass(appId, Path.Combine(_location, "a.exe"));
            var junk = NewJunk(appId);

            junk.Delete();

            Assert.IsFalse(Exists(@"AppID\" + appId));
            Assert.IsTrue(Exists(@"AppID\" + untouched));
            Assert.IsTrue(Exists(@"CLSID\" + classGuid));
        }

        [TestMethod]
        public void ReadRegistry_ProgramKey_IsMatchedByTheServerFileName()
        {
            var appId = NewGuid();
            var name = "BcuAppIdTest-" + Guid.NewGuid().ToString("N") + ".exe";
            MakeAppId(appId);
            MakeAppId(name, linked: appId);
            MakeClass(appId, Path.Combine(_location, name));

            ComAppIdScanner.ReadRegistry(_reader, out var entries, out var index);

            var entry = entries.Single(x => x.Name == name);
            Assert.AreEqual(appId, entry.LinkedAppId);
            Assert.IsTrue(ComAppIdRules.Evaluate(entry, _location, index, _ => null, _ => false).IsLeftover);
            // Both keys go: the AppID is named only by the class of the application and by this program key
            Assert.IsTrue(ComAppIdRules.Evaluate(entries.Single(x => x.Name == appId), _location, index, _ => null, _ => false).IsLeftover);
        }

        [TestMethod]
        public void ReadRegistry_KeyNamesThatAreNotSafe_AreNotRead()
        {
            // A name with a trailing space would be shortened by the registry tools and could name the key of another program
            var baseName = "BcuAppIdTest-" + Guid.NewGuid().ToString("N");
            MakeAppId(baseName + ".exe");
            MakeAppId(baseName + ".exe ");
            MakeAppId(baseName + "-name-without-extension");

            ComAppIdScanner.ReadRegistry(_reader, out var entries, out _);

            CollectionAssert.AreEqual(new[] { baseName + ".exe" }, entries.Where(x => x.Name.StartsWith(baseName)).Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void ReadRegistry_TheRealReader_FindsTheKeysOfTheTest()
        {
            // Only what the test made is checked. The result does not depend on the rest of the registry of the machine,
            // which can hold a class that cannot be read.
            var appId = NewGuid();
            MakeAppId(appId);
            var classGuid = MakeClass(appId, Path.Combine(_location, "a.exe"));

            ComAppIdScanner.ReadRegistry(out var entries, out var index);

            Assert.AreEqual(1, entries.Count(x => x.Name == appId && x.ClassesKeyPath == ClassesPath));
            Assert.AreEqual(classGuid, index.ClassesOf(appId).Single().Guid);
            Assert.AreEqual(Path.Combine(_location, "a.exe"), ComAppIdRules.ParseServerValue(index.ClassesOf(appId).Single().ServerValues.Single()));
        }

        [TestMethod]
        public void Delete_KeyIsAlreadyGone_DoesNothing()
        {
            var appId = NewGuid();
            var junk = NewJunk(appId);

            junk.Delete();

            Assert.IsFalse(Exists(@"AppID\" + appId));
        }

        [TestMethod]
        public void Delete_ProgramKeyWithOddCharacters_DeletesOnlyThatKey()
        {
            var name = "BcuAppIdTest-" + Guid.NewGuid().ToString("N") + " (x86) & co - \u043f\u0440\u0438\u043b\u043e\u0436\u0435\u043d\u0438\u0435 \u540d\u524d.exe";
            var neighbour = "BcuAppIdTest-" + Guid.NewGuid().ToString("N") + ".exe";
            MakeAppId(name);
            MakeAppId(neighbour);
            MakeClass(null, Path.Combine(_location, name));

            NewJunk(name).Delete();

            Assert.IsFalse(Exists(@"AppID\" + name));
            Assert.IsTrue(Exists(@"AppID\" + neighbour));
        }

        [TestMethod]
        public void Delete_ProgramKeyWhoseFileNameAnotherProgramUses_KeepsTheKey()
        {
            var name = "BcuAppIdTest-" + Guid.NewGuid().ToString("N") + ".exe";
            MakeAppId(name);
            MakeClass(null, Path.Combine(_location, name));
            MakeClass(null, Path.Combine(_otherLocation, name));

            Assert.ThrowsExactly<IOException>(() => NewJunk(name).Delete());
            Assert.IsTrue(Exists(@"AppID\" + name));
        }
    }
}
