using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Registry;
using IShellKeyNode = UninstallTools.Junk.Finders.Registry.ShellVerbScanner.IShellKeyNode;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The tests read keys that are built in code and never open the registry.
    /// </summary>
    [TestClass]
    public class ShellVerbReaderTests
    {
        private const string Machine = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes";
        private const string User = @"HKEY_CURRENT_USER\SOFTWARE\Classes";

        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        private static readonly string AppDir = Path.Combine(ProgramFiles, "BcuTestHexEditor");
        private static readonly string Owned = "\"" + Path.Combine(AppDir, "hexeditor.exe") + "\" \"%1\"";
        private static readonly string Foreign = "\"" + Path.Combine(ProgramFiles, "BcuTestOther", "other.exe") + "\" \"%1\"";

        private sealed class FakeKey : IShellKeyNode
        {
            private readonly List<FakeKey> _children = new();
            private readonly string _shortName;
            private FakeKey _parent;

            public FakeKey(string name, string defaultValue = null, params FakeKey[] children)
            {
                _shortName = name;
                DefaultValue = defaultValue;
                foreach (var child in children)
                {
                    child._parent = this;
                    _children.Add(child);
                }
            }

            public string DefaultValue { get; }
            public bool ThrowOnRead { get; init; }

            public string Name => _parent == null ? _shortName : _parent.Name + "\\" + _shortName;

            public IEnumerable<string> GetSubKeyNames()
            {
                if (ThrowOnRead) throw new UnauthorizedAccessException("Test key that can not be read");
                return _children.Select(x => x._shortName).ToList();
            }

            public IShellKeyNode OpenSubKey(string path)
            {
                var current = this;
                foreach (var part in path.Split('\\'))
                {
                    current = current._children.FirstOrDefault(x => x._shortName.Equals(part, StringComparison.OrdinalIgnoreCase));
                    if (current == null) return null;
                }
                return current;
            }

            public string GetDefaultString() => DefaultValue;

            public void Dispose()
            {
            }
        }

        private static FakeKey Key(string name, params FakeKey[] children) => new(name, null, children);
        private static FakeKey Command(string commandLine) => new("command", commandLine);

        /// <summary>A classes key with one "shell" key below the given shared class.</summary>
        private static FakeKey Classes(string hive, string sharedClass, params FakeKey[] verbs)
        {
            var shell = Key("shell", verbs);
            var parts = sharedClass.Split('\\');
            var node = parts.Length == 1 ? Key(parts[0], shell) : Key(parts[0], Key(parts[1], shell));
            return Key(hive, node);
        }

        private static List<ShellVerbScanner.ShellVerb> Read(FakeKey machine, FakeKey user) =>
            ShellVerbScanner.ReadVerbs(path => path == Machine ? machine : path == User ? user : null);

        private static List<string> Offered(FakeKey machine, FakeKey user)
        {
            var target = new ApplicationUninstallerEntry
            {
                InstallLocation = AppDir, DisplayName = "Test",
                // The uninstaller inside the folder is what makes the location trusted
                UninstallString = "\"" + Path.Combine(AppDir, "unins000.exe") + "\""
            };
            return new ShellVerbScanner().FindMatches(target, Read(machine, user), [])
                .Cast<RegistryKeyJunk>().Select(x => x.FullRegKeyPath).ToList();
        }

        [TestMethod]
        public void Read_VerbWithACommand_IsOfferedWithTheFullKeyPath()
        {
            var user = Classes(User, "*", Key("HexEditor", Command(Owned)));

            CollectionAssert.AreEqual(new[] { User + @"\*\shell\HexEditor" }, Offered(null, user));
        }

        [TestMethod]
        public void Read_ClassBelowBackground_IsRead()
        {
            var user = Classes(User, @"Directory\Background", Key("HexEditor", Command(Owned)));

            CollectionAssert.AreEqual(new[] { User + @"\Directory\Background\shell\HexEditor" }, Offered(null, user));
        }

        [TestMethod]
        public void Read_ClassThatIsNotShared_IsNotRead()
        {
            var user = Classes(User, "hexfile", Key("HexEditor", Command(Owned)));

            Assert.AreEqual(0, Read(null, user).Count);
        }

        [TestMethod]
        public void Read_MachineKeyIsReadBeforeTheUserKey()
        {
            var machine = Classes(Machine, "*", Key("First", Command(Owned)));
            var user = Classes(User, "*", Key("Second", Command(Owned)));

            CollectionAssert.AreEqual(
                new[] { Machine + @"\*\shell\First", User + @"\*\shell\Second" },
                Read(machine, user).Select(x => x.KeyPath).ToList());
        }

        [TestMethod]
        public void Read_SameVerbInBothHives_OnlyTheKeyWithTheOwnedCommandIsOffered()
        {
            var machine = Classes(Machine, "*", Key("Edit with", Command(Foreign)));
            var user = Classes(User, "*", Key("Edit with", Command(Owned)));

            CollectionAssert.AreEqual(new[] { User + @"\*\shell\Edit with" }, Offered(machine, user));
        }

        [TestMethod]
        public void Read_MissingClassesKey_IsSkipped()
        {
            var user = Classes(User, "*", Key("HexEditor", Command(Owned)));

            Assert.AreEqual(1, Read(null, user).Count);
            Assert.AreEqual(0, Read(null, null).Count);
        }

        [TestMethod]
        public void Read_KeyThatCanNotBeRead_DoesNotStopTheOtherKeys()
        {
            var machine = Key(Machine, Key("*", new FakeKey("shell") { ThrowOnRead = true }));
            var user = Classes(User, "*", Key("HexEditor", Command(Owned)));

            CollectionAssert.AreEqual(new[] { User + @"\*\shell\HexEditor" }, Offered(machine, user));
        }

        [TestMethod]
        public void Read_VerbWithOnlyADdeCommand_IsNeverOffered()
        {
            var user = Classes(User, "*", Key("HexEditor", Key("ddeexec", new FakeKey("application", "HexEditor"))));

            Assert.AreEqual(0, Offered(null, user).Count);
        }

        [TestMethod]
        public void Read_VerbWithOnlyADelegateExecuteHandler_IsNeverOffered()
        {
            // The command key exists, and its handler is named by a value that is not the default value
            var user = Classes(User, "*", Key("HexEditor", Command(null)));

            Assert.AreEqual(0, Offered(null, user).Count);
        }

        [TestMethod]
        public void Read_CascadingMenuWithOwnedItems_IsOffered()
        {
            var user = Classes(User, "Directory", Key("Tools",
                Key("shell", Key("one", Command(Owned)), Key("two", Command(Owned)))));

            CollectionAssert.AreEqual(new[] { User + @"\Directory\shell\Tools" }, Offered(null, user));
        }

        [TestMethod]
        public void Read_CascadingMenuWithAnItemOfAnotherProgram_IsNotOffered()
        {
            var user = Classes(User, "Directory", Key("Tools", Command(Owned),
                Key("shell", Key("one", Command(Owned)), Key("two", Command(Foreign)))));

            Assert.AreEqual(0, Offered(null, user).Count);
        }

        [TestMethod]
        public void Read_CascadingMenuWithAnItemWithoutACommand_IsNotOffered()
        {
            var user = Classes(User, "Directory", Key("Tools", Command(Owned),
                Key("shell", Key("one", Command(Owned)), Key("handlerOnly"))));

            Assert.AreEqual(0, Offered(null, user).Count);
        }

        [TestMethod]
        public void Read_NestedItemOfAnotherProgramBelowOwnedCommands_IsNotOffered()
        {
            var user = Classes(User, "Directory", Key("Tools", Command(Owned),
                Key("shell", Key("one", Command(Owned),
                    Key("shell", Key("deep", Command(Foreign)))))));

            var offered = Offered(null, user);

            Assert.AreEqual(0, offered.Count, string.Join(", ", offered));
        }

        [TestMethod]
        public void Read_NestedItemWithoutACommandBelowOwnedCommands_IsNotOffered()
        {
            var user = Classes(User, "Directory", Key("Tools", Command(Owned),
                Key("shell", Key("one", Command(Owned),
                    Key("shell", Key("deep", Key("ddeexec")))))));

            Assert.AreEqual(0, Offered(null, user).Count);
        }

        [TestMethod]
        public void Read_NestedMenusWithOnlyOwnedCommands_AreOfferedAsOneVerbKey()
        {
            var user = Classes(User, "Directory", Key("Tools",
                Key("shell", Key("one",
                    Key("shell", Key("deep", Command(Owned)))))));

            CollectionAssert.AreEqual(new[] { User + @"\Directory\shell\Tools" }, Offered(null, user));
        }

        [TestMethod]
        public void Read_MenuDeeperThanTheLimit_IsNotOffered()
        {
            var item = Key("item", Command(Owned));
            for (var i = 0; i <= ShellVerbScanner.MaxCascadeDepth; i++)
                item = Key("level" + i, Command(Owned), Key("shell", item));
            var user = Classes(User, "*", item);

            Assert.AreEqual(1, Read(null, user).Count);
            Assert.AreEqual(0, Offered(null, user).Count);
        }

        [TestMethod]
        public void Read_MenuAtTheLimit_IsOffered()
        {
            var item = Key("item", Command(Owned));
            for (var i = 0; i < ShellVerbScanner.MaxCascadeDepth; i++)
                item = Key("level" + i, Command(Owned), Key("shell", item));
            var user = Classes(User, "*", item);

            Assert.AreEqual(1, Offered(null, user).Count);
        }
    }
}
