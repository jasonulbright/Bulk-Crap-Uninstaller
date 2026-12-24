using System;
using System.IO;
using BulkCrapUninstaller.Functions;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class ExternalCommandTests
    {
        private static readonly string CmdPath = Path.Combine(Environment.SystemDirectory, "cmd.exe");

        private static string Resolve(string commandLine)
        {
            return AppUninstaller.ResolveExternalCommandFile(ProcessTools.SeparateArgsFromCommand(commandLine).FileName);
        }

        [TestMethod]
        [DataRow("cmd /c echo done")]
        [DataRow("cmd.exe /c echo done")]
        [DataRow("CMD")]
        public void BareCommandName_IsFoundOnThePath(string commandLine)
        {
            Assert.AreEqual(CmdPath, Resolve(commandLine), true);
        }

        [TestMethod]
        public void FullPath_IsKept()
        {
            Assert.AreEqual(CmdPath, Resolve("\"" + CmdPath + "\" /c echo done"), true);
        }

        [TestMethod]
        public void EnvironmentVariables_AreExpanded()
        {
            Assert.AreEqual(CmdPath, AppUninstaller.ResolveExternalCommandFile(@"%SystemRoot%\System32\cmd.exe"), true);
        }

        [TestMethod]
        public void MissingFullPath_IsNotFound()
        {
            var missing = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"), "missing.exe");

            Assert.IsNull(AppUninstaller.ResolveExternalCommandFile(missing));
        }

        [TestMethod]
        public void MissingFullPath_IsNotSearchedOnThePath()
        {
            var missing = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"), "cmd.exe");

            Assert.IsNull(AppUninstaller.ResolveExternalCommandFile(missing));
        }

        [TestMethod]
        [DataRow("bcu-tests-no-such-command-5c1d")]
        [DataRow("bcu-tests-no-such-command-5c1d.exe")]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow(null)]
        public void UnknownOrEmptyName_IsNotFound(string fileName)
        {
            Assert.IsNull(AppUninstaller.ResolveExternalCommandFile(fileName));
        }

        private static string CreateFixture(out string first, out string second)
        {
            var root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "backlog2", "extcmd-" + Guid.NewGuid().ToString("N"));
            first = Path.Combine(root, "first");
            second = Path.Combine(root, "second");
            Directory.CreateDirectory(first);
            Directory.CreateDirectory(second);
            return root;
        }

        private static string Plant(string directory, string name)
        {
            var path = Path.Combine(directory, name);
            File.WriteAllBytes(path, new byte[] { 0 });
            return path;
        }

        private static void RunInDirectory(string directory, Action action)
        {
            var previous = Environment.CurrentDirectory;
            Environment.CurrentDirectory = directory;
            try { action(); }
            finally { Environment.CurrentDirectory = previous; }
        }

        [TestMethod]
        public void FilePlantedInTheCurrentDirectory_DoesNotReplaceTheSystemProgram()
        {
            var root = CreateFixture(out var first, out _);
            try
            {
                Plant(first, "cmd.exe");
                Plant(first, "cmd.com");
                RunInDirectory(first, () =>
                {
                    Assert.AreEqual(CmdPath, Resolve("cmd /c echo done"), true);
                    Assert.AreEqual(CmdPath, Resolve("cmd.exe /c echo done"), true);
                });
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void FileOnlyInTheCurrentDirectory_IsNotFound()
        {
            var root = CreateFixture(out var first, out _);
            try
            {
                Plant(first, "bcu-planted-tool.exe");
                RunInDirectory(first, () =>
                {
                    Assert.IsNull(AppUninstaller.ResolveExternalCommandFile("bcu-planted-tool"));
                    Assert.IsNull(AppUninstaller.ResolveExternalCommandFile("bcu-planted-tool.exe"));
                    Assert.IsNull(AppUninstaller.ResolveExternalCommandFile(@".\bcu-planted-tool.exe"));
                });
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void RelativeSearchDirectories_AreNotSearched()
        {
            var root = CreateFixture(out var first, out var second);
            try
            {
                Plant(first, "tool.exe");
                var expected = Plant(second, "tool.exe");
                RunInDirectory(root, () =>
                    Assert.AreEqual(expected, AppUninstaller.ResolveExternalCommandFile("tool", new[] { ".", "first", "", @"\first", second }, ".EXE"), true));
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void EarlierDirectory_WinsOverEarlierExtension()
        {
            var root = CreateFixture(out var first, out var second);
            try
            {
                var expected = Plant(first, "tool.exe");
                Plant(second, "tool.com");

                Assert.AreEqual(expected, AppUninstaller.ResolveExternalCommandFile("tool", new[] { first, second }, ".COM;.EXE"), true);
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void SameDirectory_ExtensionOrderDecides()
        {
            var root = CreateFixture(out var first, out _);
            try
            {
                Plant(first, "tool.exe");
                var expected = Plant(first, "tool.com");

                Assert.AreEqual(expected, AppUninstaller.ResolveExternalCommandFile("tool", new[] { first }, ".COM;.EXE"), true);
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        [DataRow(@"sub\tool.exe")]
        [DataRow(@"..\tool.exe")]
        [DataRow("sub/tool.exe")]
        [DataRow("C:tool.exe")]
        [DataRow(@"\tool.exe")]
        public void RelativePath_IsNotAccepted(string fileName)
        {
            var root = CreateFixture(out var first, out _);
            try
            {
                Directory.CreateDirectory(Path.Combine(first, "sub"));
                Plant(Path.Combine(first, "sub"), "tool.exe");
                Plant(first, "tool.exe");

                Assert.IsNull(AppUninstaller.ResolveExternalCommandFile(fileName, new[] { first }, ".EXE"));
            }
            finally { Directory.Delete(root, true); }
        }
    }
}
