using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleHelpConsistencyTests
    {
        private static readonly string[] Helpers =
        {
            "ScriptHelper.exe", "StoreAppHelper.exe", "SteamHelper.exe", "OculusHelper.exe", "EpicHelper.exe",
            "WinUpdateHelper.exe", "UninstallerAutomatizer.exe", "UniversalUninstaller.exe", "WingetHelper.exe"
        };

        private static string Help() =>
            typeof(Program).GetField("HelpText", BindingFlags.NonPublic | BindingFlags.Static)
                ?.GetRawConstantValue() as string;

        private static string RepositoryFile(params string[] parts)
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
                if (File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            return null;
        }

        [TestMethod]
        public void Help_NamesEveryHelperProgram()
        {
            var help = Help();
            Assert.IsNotNull(help);
            var section = help.Substring(help.IndexOf("Helper programs:", StringComparison.Ordinal));
            section = section.Substring(0, section.IndexOf("Selection options", StringComparison.Ordinal));

            foreach (var helper in Helpers)
                StringAssert.Contains(section, helper);
        }

        [TestMethod]
        public void HelperList_MatchesTheExecutableProjects()
        {
            var solutionFile = RepositoryFile("source", "BulkCrapUninstaller.sln");
            if (solutionFile == null)
                Assert.Inconclusive("The source folder is not beside the test output.");

            var sourceDir = Path.GetDirectoryName(solutionFile);
            var notHelpers = new[] { "BCU-console", "BulkCrapUninstaller", "BulkCrapUninstaller.Avalonia", "SimpleTreeMapTestApp" };
            var executables = Directory.GetFiles(sourceDir, "*.csproj", SearchOption.AllDirectories)
                .Where(x => File.ReadAllText(x).Contains("<OutputType>Exe</OutputType>") ||
                            File.ReadAllText(x).Contains("<OutputType>WinExe</OutputType>"))
                .Select(Path.GetFileNameWithoutExtension)
                .Where(x => !notHelpers.Contains(x))
                .Select(x => x + ".exe")
                .OrderBy(x => x)
                .ToList();

            CollectionAssert.AreEqual(Helpers.OrderBy(x => x).ToList(), executables);
        }

        [TestMethod]
        public void AvaloniaProject_ReferencesEveryHelperProgram()
        {
            var projectFile = RepositoryFile("source", "BulkCrapUninstaller.Avalonia", "BulkCrapUninstaller.Avalonia.csproj");
            if (projectFile == null)
                Assert.Inconclusive("The Avalonia project file is not beside the test output.");

            var text = File.ReadAllText(projectFile);
            foreach (var helper in Helpers)
            {
                var projectName = Path.GetFileNameWithoutExtension(helper);
                StringAssert.Contains(text, projectName + ".csproj");
            }

            // A copy of the helper executables leaves out assemblies that only a helper needs.
            StringAssert.Contains(text, "PublishDir=$(OutputPath)");
            StringAssert.Contains(text, "Targets=\"Publish\"");
        }

        [TestMethod]
        public void Docs_NameEveryHelperProgram()
        {
            var docFile = RepositoryFile("doc", "console.md");
            if (docFile == null)
                Assert.Inconclusive("The doc folder is not beside the test output.");

            var doc = File.ReadAllText(docFile);
            foreach (var helper in Helpers.Where(x => x != "WingetHelper.exe"))
                StringAssert.Contains(doc, "`" + helper + "`");
        }

        [TestMethod]
        public void Help_JunkDryRunStatementIsTheSameEverywhere()
        {
            var help = Help();

            // One statement: no exit code 740 for the dry run, and exit code 6 when a helper source fails
            StringAssert.Contains(help, "not stopped for missing elevation (no exit code 740)");
            StringAssert.Contains(help, "\"junk scan\" and \"junk remove --dry-run\" then exit with 6");
            StringAssert.Contains(help, "\"junk scan\" still lists its items and exits with 6");
            Assert.IsFalse(help.Contains("start\r\n without elevation, but") || help.Contains("start\n without elevation, but"),
                "The old wording said that the command starts without elevation and then that it exits with 6.");
        }

        [TestMethod]
        public void Doc_JunkDryRunStatementMatchesTheHelp()
        {
            var docFile = RepositoryFile("doc", "console.md");
            if (docFile == null)
                Assert.Inconclusive("The doc folder is not beside the test output.");

            var doc = File.ReadAllText(docFile);
            StringAssert.Contains(doc, "`junk scan` and `junk remove --dry-run` then exit with 6");
            StringAssert.Contains(doc, "`junk scan` still lists its items, for review, and exits with 6");
        }

        [TestMethod]
        public void JunkScan_ExitsWithSixWhenASourceFailed()
        {
            var failures = new[] { new FactoryFailure("StoreAppFactory", new IOException("helper failed")) };
            var problem = JunkExecutor.IncompleteScanProblem(failures);
            var warning = JunkExecutor.ScanWarning(problem);

            Assert.AreEqual(ExitCodes.IncompleteScan, ExitCodes.ForJunkScan(warning));
            StringAssert.Contains(warning, "Do not remove the listed items");
            StringAssert.Contains(warning, "StoreAppFactory");
            Assert.IsFalse(warning.Contains("No leftovers were removed"));
        }

        [TestMethod]
        public void JunkScan_ExitsWithZeroWhenEverySourceWasRead()
        {
            var warning = JunkExecutor.ScanWarning(JunkExecutor.IncompleteScanProblem(new List<FactoryFailure>()));

            Assert.IsNull(warning);
            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForJunkScan(warning));
        }
    }
}
