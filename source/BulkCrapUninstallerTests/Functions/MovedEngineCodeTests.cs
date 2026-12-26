using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using BulkCrapUninstaller.Functions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Functions
{
    /// <summary>
    ///     The code that the window of the old user interface and the Avalonia window share: the lookup of an
    ///     application by file and by directory, the checks before Modify and MsiExec, the script export and the
    ///     property tables. No test here starts a process.
    /// </summary>
    [TestClass]
    public class MovedEngineCodeTests
    {
        private string _root;

        // The folders are real: a folder that does not exist counts as a system folder.
        [TestInitialize]
        public void CreateFixture()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "moved-engine-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void RemoveFixture()
        {
            try { Directory.Delete(_root, true); }
            catch (IOException) { }
        }

        private string Dir(string relative)
        {
            var path = Path.Combine(_root, relative);
            Directory.CreateDirectory(path);
            return path;
        }

        private static ApplicationUninstallerEntry Entry(string name, string installLocation = null)
        {
            return new ApplicationUninstallerEntry { RawDisplayName = name, InstallLocation = installLocation };
        }

        [TestMethod]
        public void GetApplicationsFromFile_MatchesInstallLocationAndUninstallerLocation_IgnoringCase()
        {
            var byInstall = Entry("ByInstall", Dir("ByInstall"));
            var byUninstaller = Entry("ByUninstaller");
            byUninstaller.UninstallerLocation = Dir("ByUninstaller");
            var other = Entry("Other", Dir("Other"));
            var all = new[] { byInstall, byUninstaller, other };

            CollectionAssert.AreEqual(new[] { byInstall },
                ApplicationLookup.GetApplicationsFromFile(all, Path.Combine(byInstall.InstallLocation.ToUpperInvariant(), "bin", "app.exe")).ToArray());
            CollectionAssert.AreEqual(new[] { byUninstaller },
                ApplicationLookup.GetApplicationsFromFile(all, Path.Combine(byUninstaller.UninstallerLocation, "tool.exe")).ToArray());
            Assert.AreEqual(0, ApplicationLookup.GetApplicationsFromFile(all, Path.Combine(_root, "Nothing", "x.exe")).Count());
        }

        [TestMethod]
        public void GetApplicationsFromFile_NullFile_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => ApplicationLookup.GetApplicationsFromFile([], null));
        }

        [TestMethod]
        public void GetApplicationsFromProcess_NullProcess_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => ApplicationLookup.GetApplicationsFromProcess([], null));
            Assert.ThrowsExactly<ArgumentNullException>(() => AppUninstaller.GetApplicationsFromProcess([], null));
        }

        [TestMethod]
        public void GetApplicationsFromDirectories_ListedApplication_IsReturnedAndNothingFoundIsNotCalled()
        {
            var app = Entry("App", Dir("App"));
            var missing = new List<string>();

            var result = ApplicationLookup.GetApplicationsFromDirectories(
                new[] { app, Entry("Other", Dir("Other")) },
                new[] { new DirectoryInfo(app.InstallLocation) }, x => missing.Add(x.FullName));

            CollectionAssert.AreEqual(new[] { app }, result.ToArray());
            Assert.AreEqual(0, missing.Count);
        }

        [TestMethod]
        public void GetApplicationsFromDirectories_EmptyDirectory_CallsNothingFoundOnceAndReturnsNothing()
        {
            var empty = Dir("Empty");
            var missing = new List<string>();

            // The same directory two times: it is processed once.
            var result = ApplicationLookup.GetApplicationsFromDirectories(
                new[] { Entry("Other", Dir("Other")) },
                new[] { new DirectoryInfo(empty), new DirectoryInfo(empty) }, x => missing.Add(x.FullName));

            Assert.AreEqual(0, result.Count);
            CollectionAssert.AreEqual(new[] { empty }, missing);
        }

        [TestMethod]
        public void GetApplicationsFromDirectories_NullCallback_IsAllowed()
        {
            var result = ApplicationLookup.GetApplicationsFromDirectories(
                Array.Empty<ApplicationUninstallerEntry>(), new[] { new DirectoryInfo(Dir("Empty")) }, null);

            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void FindEntriesForDirectory_OldAndNewEntryPoint_GiveTheSameResult()
        {
            var entries = new[] { Entry("App", Dir("App")), Entry("Deep", Dir(@"Vendor\Deep")), Entry("Other", Dir("Other")) };

            foreach (var directory in new[] { Dir("App"), Dir("Vendor"), Dir(@"App\bin"), Dir("Unknown"), @"C:\" })
            {
                CollectionAssert.AreEqual(
                    AppUninstaller.FindEntriesForDirectory(entries, directory),
                    ApplicationLookup.FindEntriesForDirectory(entries, directory), directory);
            }
        }

        [TestMethod]
        public void GetEntriesThatProtectFolders_OldAndNewEntryPoint_GiveTheSameResult()
        {
            var removedNow = Entry("Removed now");
            var otherStore = Entry("Installed Store app");
            ApplicationUninstallerEntry[] all = [removedNow, otherStore];

            CollectionAssert.AreEqual(new[] { otherStore }, ApplicationLookup.GetEntriesThatProtectFolders(all, [removedNow]));
            CollectionAssert.AreEqual(new[] { otherStore }, AppUninstaller.GetEntriesThatProtectFolders(all, [removedNow]));
        }

        [TestMethod]
        public void CheckModify_ReportsEachProblemInTheOrderOfTheOldWindow()
        {
            var good = Entry("Good");
            good.ModifyPath = @"C:\Setup\setup.exe /modify";
            var noCommand = Entry("No command");
            var protectedNoCommand = Entry("Protected");
            protectedNoCommand.IsProtected = true;

            Assert.AreEqual(SingleEntryActionProblem.NotSingleEntry, SingleEntryActions.CheckModify([], false, out var none));
            Assert.IsNull(none);
            Assert.AreEqual(SingleEntryActionProblem.NotSingleEntry, SingleEntryActions.CheckModify([good, noCommand], false, out _));

            // The protection is checked before the command.
            Assert.AreEqual(SingleEntryActionProblem.ProtectedEntry, SingleEntryActions.CheckModify([protectedNoCommand], false, out var found));
            Assert.AreSame(protectedNoCommand, found);
            Assert.AreEqual(SingleEntryActionProblem.ModifyCommandMissing, SingleEntryActions.CheckModify([protectedNoCommand], true, out _));

            Assert.AreEqual(SingleEntryActionProblem.ModifyCommandMissing, SingleEntryActions.CheckModify([noCommand], false, out _));
            Assert.AreEqual(SingleEntryActionProblem.None, SingleEntryActions.CheckModify([good], false, out var selected));
            Assert.AreSame(good, selected);
        }

        [TestMethod]
        public void CheckMsi_NeedsOneUnprotectedEntryWithAProductCode()
        {
            var msi = Entry("Msi");
            msi.BundleProviderKey = Guid.Parse("{11111111-2222-3333-4444-555555555555}");
            var noGuid = Entry("No guid");
            var protectedMsi = Entry("Protected");
            protectedMsi.BundleProviderKey = msi.BundleProviderKey;
            protectedMsi.IsProtected = true;

            Assert.AreEqual(SingleEntryActionProblem.NotSingleEntry, SingleEntryActions.CheckMsi([msi, noGuid], false, out _));
            Assert.AreEqual(SingleEntryActionProblem.MsiGuidMissing, SingleEntryActions.CheckMsi([noGuid], false, out _));
            Assert.AreEqual(SingleEntryActionProblem.ProtectedEntry, SingleEntryActions.CheckMsi([protectedMsi], false, out _));
            Assert.AreEqual(SingleEntryActionProblem.None, SingleEntryActions.CheckMsi([protectedMsi], true, out _));
            Assert.AreEqual(SingleEntryActionProblem.None, SingleEntryActions.CheckMsi([msi], false, out var selected));
            Assert.AreSame(msi, selected);
        }

        [TestMethod]
        public void GetMsiCommandLine_GivesTheCommandOfEachMode()
        {
            var msi = Entry("Msi");
            msi.BundleProviderKey = Guid.Parse("{11111111-2222-3333-4444-555555555555}");

            var install = SingleEntryActions.GetMsiCommandLine(msi, MsiUninstallModes.InstallModify);
            var uninstall = SingleEntryActions.GetMsiCommandLine(msi, MsiUninstallModes.Uninstall);
            var quiet = SingleEntryActions.GetMsiCommandLine(msi, MsiUninstallModes.QuietUninstall);

            StringAssert.Contains(install, "/I{11111111-2222-3333-4444-555555555555}", StringComparison.OrdinalIgnoreCase);
            StringAssert.Contains(uninstall, "/X{11111111-2222-3333-4444-555555555555}", StringComparison.OrdinalIgnoreCase);
            StringAssert.Contains(quiet, "/X{11111111-2222-3333-4444-555555555555}", StringComparison.OrdinalIgnoreCase);
            StringAssert.Contains(quiet, "/qb", StringComparison.OrdinalIgnoreCase);
            Assert.IsFalse(uninstall.Contains("/qb", StringComparison.OrdinalIgnoreCase));
        }

        [TestMethod]
        public void ToBatchUninstallScript_UsesTheQuietCommandWhenThereIsOne_AndSkipsEntriesWithNoCommand()
        {
            var quiet = Entry("Quiet");
            quiet.UninstallString = @"""C:\A\unins.exe""";
            quiet.QuietUninstallString = @"""C:\A\unins.exe"" /S";
            var loud = Entry("Loud");
            loud.UninstallString = @"""C:\B\unins.exe""";
            var none = Entry("None");

            CollectionAssert.AreEqual(
                new[]
                {
                    "@echo off", "echo BCU Generated batch uninstall script",
                    @"""C:\A\unins.exe"" /S", @"""C:\B\unins.exe""",
                    "pause", "exit"
                },
                UninstallScriptExport.ToBatchUninstallScript([quiet, loud, none]));
        }

        [TestMethod]
        public void ToBatchUninstallScript_NoEntries_KeepsTheFrame()
        {
            CollectionAssert.AreEqual(
                new[] { "@echo off", "echo BCU Generated batch uninstall script", "pause", "exit" },
                UninstallScriptExport.ToBatchUninstallScript([]));
        }

        [TestMethod]
        [DataRow("\"C:\\A\\unins.exe\"\r\nformat D: /y")]
        [DataRow("\"C:\\A\\unins.exe\"\nformat D: /y")]
        [DataRow("\"C:\\A\\unins.exe\"\rformat D: /y")]
        [DataRow("\"C:\\A\\unins.exe\"\u2028format D: /y")]
        [DataRow("\"C:\\A\\unins.exe\"\u001Aformat D: /y")]
        public void ToBatchUninstallScript_CommandWithALineBreak_IsNotWritten_AndARemLineNamesTheApplication(string command)
        {
            var bad = Entry("Bad & |\r\ndel C:\\x ^");
            bad.UninstallString = command;
            var good = Entry("Good");
            good.UninstallString = @"""C:\B\unins.exe""";

            var lines = UninstallScriptExport.ToBatchUninstallScript([bad, good]);

            CollectionAssert.AreEqual(
                new[]
                {
                    "@echo off", "echo BCU Generated batch uninstall script",
                    "REM BCU did not write the command of: Bad del C x (the text has a line break)",
                    @"""C:\B\unins.exe""",
                    "pause", "exit"
                },
                lines);
            Assert.IsTrue(UninstallScriptExport.IsSkippedLine(lines[2]));
            Assert.IsFalse(UninstallScriptExport.IsSkippedLine(lines[3]));
            Assert.IsFalse(lines.Any(UninstallScriptExport.HasLineBreak));
            Assert.IsFalse(lines.Any(x => x.Contains("format")));
        }

        [TestMethod]
        public void ToBatchUninstallScript_QuietCommandWithALineBreak_IsNotReplacedByTheNormalCommand()
        {
            var entry = Entry("App");
            entry.UninstallString = @"""C:\A\unins.exe""";
            entry.QuietUninstallString = "\"C:\\A\\unins.exe\" /S\ncalc";

            var lines = UninstallScriptExport.ToBatchUninstallScript([entry]);

            Assert.AreEqual(5, lines.Length);
            Assert.AreEqual("REM BCU did not write the command of: App (the text has a line break)", lines[2]);
        }

        [TestMethod]
        public void ToPowerShellRemoveCommands_PackageNameWithALineBreak_IsNotWritten_AndACommentLineNamesTheApplication()
        {
            var bad = new ApplicationUninstallerEntry
            {
                DisplayName = "Bad;\n$(calc)", UninstallerKind = UninstallerType.StoreApp, Comment = "Pkg_1.0\nRemove-Item C:\\ -Recurse"
            };
            var good = new ApplicationUninstallerEntry
            {
                DisplayName = "Good", UninstallerKind = UninstallerType.StoreApp, Comment = "Good_1.0.0.0_x64__8wekyb3d8bbwe"
            };

            var lines = UninstallTools.Factory.StoreAppFactory.ToPowerShellRemoveCommands([bad, good]);

            CollectionAssert.AreEqual(
                new[]
                {
                    "# BCU did not write the command of: Bad (calc) (the text has a line break)",
                    "Remove-AppxPackage -package Good_1.0.0.0_x64__8wekyb3d8bbwe -confirm:$false"
                },
                lines);
            Assert.IsTrue(UninstallScriptExport.IsSkippedLine(lines[0]));
        }

        [TestMethod]
        public void HasLineBreak_IsFalseForATab_AndForNull()
        {
            Assert.IsFalse(UninstallScriptExport.HasLineBreak("\"C:\\A\\unins.exe\"\t/S"));
            Assert.IsFalse(UninstallScriptExport.HasLineBreak(null));
            Assert.IsTrue(UninstallScriptExport.HasLineBreak("a\vb"));
        }

        [TestMethod]
        public void NameForComment_KeepsLettersDigitsAndAFewMarks_OnOneLine()
        {
            Assert.AreEqual("Caf\u00e9 3.1 (x64) a b", UninstallScriptExport.NameForComment("Caf\u00e9 3.1 (x64) %a%\t\"b\" &|<>^"));
            Assert.AreEqual(string.Empty, UninstallScriptExport.NameForComment(null));
        }

        private static AppPropertiesText Text()
        {
            return new AppPropertiesText
            {
                Name = "N", Value = "V", Error = "E",
                ErrorNoCertificate = "no certificate",
                ErrorMissingUninstaller = "no uninstaller",
                ErrorMsi = "msi",
                ErrorDoesntExist = "gone",
                ErrorMissingRegistry = "no registry"
            };
        }

        private static Dictionary<string, string> Rows(DataTable table)
        {
            return table.Rows.Cast<DataRow>().ToDictionary(x => (string)x[0], x => (string)x[1]);
        }

        [TestMethod]
        public void GetInfo_Overview_HasTheGivenColumnNamesAndSkipsEmptyValues()
        {
            var entry = Entry("Overview app");
            entry.Publisher = "Publisher X";

            var table = AppPropertiesGatherer.GetInfo(entry, InfoType.Overview, Text());

            Assert.AreEqual("N", table.Columns[0].ColumnName);
            Assert.AreEqual("V", table.Columns[1].ColumnName);
            var rows = Rows(table);
            CollectionAssert.Contains(rows.Values, "Overview app");
            CollectionAssert.Contains(rows.Values, "Publisher X");
            Assert.IsFalse(rows.Values.Any(string.IsNullOrEmpty));
            // The rows are in the order of their names.
            var names = table.Rows.Cast<DataRow>().Select(x => (string)x[0]).ToList();
            CollectionAssert.AreEqual(names.OrderBy(x => x).ToList(), names);
        }

        [TestMethod]
        public void GetInfo_ProblemsBecomeOneErrorRowWithTheGivenText()
        {
            var entry = Entry("No data");

            CollectionAssert.AreEqual(new[] { "no registry" }, Rows(AppPropertiesGatherer.GetInfo(entry, InfoType.Registry, Text())).Values);
            CollectionAssert.AreEqual(new[] { "no uninstaller" }, Rows(AppPropertiesGatherer.GetInfo(entry, InfoType.FileInfo, Text())).Values);
            CollectionAssert.AreEqual(new[] { "no certificate" }, Rows(AppPropertiesGatherer.GetInfo(entry, InfoType.Certificate, Text())).Values);
            CollectionAssert.AreEqual(new[] { "E" }, Rows(AppPropertiesGatherer.GetInfo(entry, InfoType.Invalid, Text())).Keys);

            var missingFile = Entry("Missing file");
            missingFile.UninstallerFullFilename = Path.Combine(_root, "missing", "unins.exe");
            CollectionAssert.AreEqual(new[] { "gone" }, Rows(AppPropertiesGatherer.GetInfo(missingFile, InfoType.FileInfo, Text())).Values);

            missingFile.UninstallerKind = UninstallerType.Msiexec;
            CollectionAssert.AreEqual(new[] { "msi" }, Rows(AppPropertiesGatherer.GetInfo(missingFile, InfoType.FileInfo, Text())).Values);
        }

        [TestMethod]
        public void GetInfo_NullText_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => AppPropertiesGatherer.GetInfo(Entry("x"), InfoType.Overview, null));
        }

        [TestMethod]
        public void OldWindowTexts_GiveEachCertificatePropertyItsResourceName()
        {
            var text = AppPropertiesTexts.Create();

            Assert.AreEqual(BulkCrapUninstaller.Properties.Localisable.PropertiesWindow_Table_Name, text.Name);
            Assert.AreEqual(BulkCrapUninstaller.Properties.Localisable.PropertiesWindow_Table_Value, text.Value);

            // Each property of the certificate has a text in the resources of the old window, as before the move.
            foreach (var property in typeof(CertificateProperties).GetProperties())
            {
                var expected = BulkCrapUninstaller.Properties.Localisable.ResourceManager.GetString(
                    AppPropertiesTexts.CertificateResourcePrefix + property.Name, BulkCrapUninstaller.Properties.Localisable.Culture);
                Assert.IsFalse(string.IsNullOrEmpty(expected), property.Name);
                Assert.AreEqual(expected, text.CertificatePropertyName(property.Name));
            }

            Assert.AreEqual("NotAProperty", text.CertificatePropertyName("NotAProperty"));
        }
    }
}
