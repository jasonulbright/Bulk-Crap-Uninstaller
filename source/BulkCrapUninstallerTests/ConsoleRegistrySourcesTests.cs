using System;
using System.Collections.Generic;
using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    /// <summary>Reads a fake registry tree: nothing of the real registry is touched.</summary>
    [TestClass]
    public class ConsoleRegistrySourcesTests
    {
        private sealed class FakeKey : RegistryReferences.IRegistryNode
        {
            public readonly Dictionary<string, FakeKey> Children = new(StringComparer.OrdinalIgnoreCase);
            public readonly List<(string Name, string Text)> Values = new();

            public FakeKey Add(string path)
            {
                var key = this;
                foreach (var part in path.Split('\\'))
                {
                    if (!key.Children.TryGetValue(part, out var next))
                        key.Children[part] = next = new FakeKey();
                    key = next;
                }
                return key;
            }

            public FakeKey With(string name, string text)
            {
                Values.Add((name, text));
                return this;
            }

            public string[] GetSubKeyNames() => Children.Keys.ToArray();
            public RegistryReferences.IRegistryNode OpenSubKey(string name) => Children.TryGetValue(name, out var k) ? k : null;
            public IEnumerable<(string Name, string Text)> GetTextValues() => Values;
            public void Dispose() { }
        }

        private static RegistryReferences Index(FakeKey machine, FakeKey user = null)
        {
            user ??= new FakeKey();
            var values = RegistryReferences.ReadValues((isMachine, path) =>
            {
                var root = isMachine ? machine : user;
                var key = root;
                foreach (var part in path.Split('\\'))
                    if (!key.Children.TryGetValue(part, out key))
                        return null;
                return key;
            });
            return new RegistryReferences(values.ToList());
        }

        [TestMethod]
        public void ServiceImagePath_IsIndexed()
        {
            var machine = new FakeKey();
            machine.Add(@"SYSTEM\CurrentControlSet\Services\SvcA")
                .With("ImagePath", @"""C:\Program Files\Service Vendor\svc.exe"" -k run")
                .With("DisplayName", @"C:\Program Files\Not An Image\x.exe");

            var index = Index(machine);

            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Service Vendor"));
            Assert.IsFalse(index.IsReferenced(@"C:\Program Files\Not An Image"));
        }

        [TestMethod]
        public void ShellCommand_BelowTheWalkDepth_IsIndexed()
        {
            var machine = new FakeKey();
            machine.Add(@"SOFTWARE\Classes\VendorFile\shell\open\command").With("", @"""D:\Apps\Vendor Viewer\view.exe"" ""%1""");
            var user = new FakeKey();
            user.Add(@"SOFTWARE\Classes\.ext\shell\edit\command").With("", @"E:\Tools\Editor\edit.exe %1");

            var index = Index(machine, user);

            Assert.IsTrue(index.IsReferenced(@"D:\Apps\Vendor Viewer"));
            Assert.IsTrue(index.IsReferenced(@"E:\Tools\Editor"));
        }

        [TestMethod]
        public void AppPaths_DefaultAndPathValues_AreIndexed()
        {
            var machine = new FakeKey();
            machine.Add(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\tool.exe")
                .With("", @"C:\Program Files\Tool App\tool.exe")
                .With("Path", @"C:\Program Files\Tool App\lib;C:\Program Files\Tool Libs");
            var user = new FakeKey();
            user.Add(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\user.exe").With("", @"F:\Portable\User App\user.exe");

            var index = Index(machine, user);

            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Tool App"));
            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Tool App\lib"));
            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Tool Libs"));
            Assert.IsTrue(index.IsReferenced(@"F:\Portable\User App"));
        }

        [TestMethod]
        public void GeneralWalk_StillReadsValuesUpToTheDepthLimit_AndNoDeeper()
        {
            var machine = new FakeKey();
            machine.Add(@"SOFTWARE\a\b\c\d").With("p", @"C:\Program Files\Shallow\x.exe");
            machine.Add(@"SOFTWARE\a\b\c\d\e").With("p", @"C:\Program Files\Too Deep\x.exe");

            var index = Index(machine);

            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Shallow"));
            Assert.IsFalse(index.IsReferenced(@"C:\Program Files\Too Deep"));
        }

        [TestMethod]
        public void MissingKeys_GiveAnEmptyIndex()
        {
            var index = Index(new FakeKey());

            Assert.IsFalse(index.IsReferenced(@"C:\Program Files\Anything"));
        }
    }
}
