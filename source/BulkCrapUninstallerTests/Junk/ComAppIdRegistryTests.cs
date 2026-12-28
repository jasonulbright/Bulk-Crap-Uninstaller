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
    /// The scanner against the real registry. Every key is made in the user hive below fresh GUIDs and removed afterwards.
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

        private static string NewGuid() => "{" + Guid.NewGuid().ToString().ToUpperInvariant() + "}";

        [TestCleanup]
        public void RemoveKeys()
        {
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

        private string MakeClass(string appId, string server)
        {
            var guid = NewGuid();
            if (appId == null)
                MakeKey(@"CLSID\" + guid);
            else
                MakeKey(@"CLSID\" + guid, ("AppID", appId));
            MakeKey(@"CLSID\" + guid + @"\LocalServer32", (null, "\"" + server + "\" /Embedding"));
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
            MakeKey(@"AppID\" + privateId);
            MakeKey(@"AppID\" + sharedId);
            MakeClass(privateId, Path.Combine(_location, "a.exe"));
            MakeClass(sharedId, Path.Combine(_location, "b.exe"));
            var otherClass = MakeClass(sharedId, Path.Combine(_otherLocation, "other.exe"));

            Assert.IsNull(ComAppIdScanner.GetReasonToKeep(ClassesPath + @"\AppID\" + privateId, _location));
            var reason = ComAppIdScanner.GetReasonToKeep(ClassesPath + @"\AppID\" + sharedId, _location);

            Assert.IsNotNull(reason);
            StringAssert.Contains(reason, otherClass);
        }

        [TestMethod]
        public void Delete_AClassOfAnotherProgramNamesTheAppIdAfterTheScan_KeepsTheKey()
        {
            var appId = NewGuid();
            MakeKey(@"AppID\" + appId);
            MakeClass(appId, Path.Combine(_location, "a.exe"));
            var junk = new ComAppIdJunk(ClassesPath + @"\AppID\" + appId, _location, null, null);
            Assert.IsNull(ComAppIdScanner.GetReasonToKeep(junk.FullRegKeyPath, _location));

            // Another program registers a class after the scan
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
            MakeKey(@"AppID\" + appId, ("DllSurrogate", ""));
            MakeKey(@"AppID\" + untouched);
            var classGuid = MakeClass(appId, Path.Combine(_location, "a.exe"));
            var junk = new ComAppIdJunk(ClassesPath + @"\AppID\" + appId, _location, null, null);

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
            MakeKey(@"AppID\" + appId);
            MakeKey(@"AppID\" + name, ("AppID", appId));
            MakeClass(appId, Path.Combine(_location, name));

            ComAppIdScanner.ReadRegistry(out var entries, out var index);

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
            MakeKey(@"AppID\" + baseName + ".exe");
            MakeKey(@"AppID\" + baseName + ".exe ");
            MakeKey(@"AppID\" + baseName + "-name-without-extension");

            ComAppIdScanner.ReadRegistry(out var entries, out _);

            CollectionAssert.AreEqual(new[] { baseName + ".exe" }, entries.Where(x => x.Name.StartsWith(baseName)).Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void ReadRegistry_AppIdKeysAreReadOnceAndNotAgainThroughTheLinkOfTheOtherView()
        {
            // HKLM\SOFTWARE\Classes\WOW6432Node\AppID is a link to the AppID key (Windows 7 and later): the same key must not be offered twice
            var appId = NewGuid();
            MakeKey(@"AppID\" + appId);

            ComAppIdScanner.ReadRegistry(out var entries, out _);

            Assert.IsFalse(entries.Any(x => x.ClassesKeyPath.EndsWith("WOW6432Node", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(1, entries.Count(x => x.Name == appId));
        }

        [TestMethod]
        public void Delete_KeyIsAlreadyGone_DoesNothing()
        {
            var appId = NewGuid();
            var junk = new ComAppIdJunk(ClassesPath + @"\AppID\" + appId, _location, null, null);

            junk.Delete();

            Assert.IsFalse(Exists(@"AppID\" + appId));
        }

        [TestMethod]
        public void Delete_ProgramKeyWithOddCharacters_DeletesOnlyThatKey()
        {
            var name = "BcuAppIdTest-" + Guid.NewGuid().ToString("N") + " (x86) & co - \u043f\u0440\u0438\u043b\u043e\u0436\u0435\u043d\u0438\u0435 \u540d\u524d.exe";
            var neighbour = "BcuAppIdTest-" + Guid.NewGuid().ToString("N") + ".exe";
            MakeKey(@"AppID\" + name);
            MakeKey(@"AppID\" + neighbour);
            MakeClass(null, Path.Combine(_location, name));

            new ComAppIdJunk(ClassesPath + @"\AppID\" + name, _location, null, null).Delete();

            Assert.IsFalse(Exists(@"AppID\" + name));
            Assert.IsTrue(Exists(@"AppID\" + neighbour));
        }

        [TestMethod]
        public void Delete_ProgramKeyWhoseFileNameAnotherProgramUses_KeepsTheKey()
        {
            var name = "BcuAppIdTest-" + Guid.NewGuid().ToString("N") + ".exe";
            MakeKey(@"AppID\" + name);
            MakeClass(null, Path.Combine(_location, name));
            MakeClass(null, Path.Combine(_otherLocation, name));

            Assert.ThrowsExactly<IOException>(() => new ComAppIdJunk(ClassesPath + @"\AppID\" + name, _location, null, null).Delete());
            Assert.IsTrue(Exists(@"AppID\" + name));
        }
    }
}
