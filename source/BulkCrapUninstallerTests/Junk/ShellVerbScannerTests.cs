using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Registry;
using ShellVerb = UninstallTools.Junk.Finders.Registry.ShellVerbScanner.ShellVerb;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The tests feed the matching code fixed data and never open the registry.
    /// </summary>
    [TestClass]
    public class ShellVerbScannerTests
    {
        private const string Classes = @"HKEY_CURRENT_USER\SOFTWARE\Classes";

        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        private static readonly string AppDir = Path.Combine(ProgramFiles, "BcuTestHexEditor");
        private static readonly string AppExe = Path.Combine(AppDir, "hexeditor.exe");
        private static readonly string OtherDir = Path.Combine(ProgramFiles, "BcuTestOther");
        private static readonly string OtherExe = Path.Combine(OtherDir, "other.exe");

        private static ApplicationUninstallerEntry Target(string location) =>
            new()
            {
                InstallLocation = location, DisplayName = "Test",
                // The uninstaller inside the folder is what makes the location trusted
                UninstallString = string.IsNullOrEmpty(location) ? null : "\"" + Path.Combine(location, "unins000.exe") + "\""
            };

        private static ShellVerb Verb(string parent, string name, params string[] commandPaths) =>
            new(Classes + "\\" + parent + @"\shell\" + name, name, commandPaths);

        private static List<string> Find(IEnumerable<ShellVerb> verbs, string location = null,
            IEnumerable<string> otherLocations = null)
        {
            var results = new ShellVerbScanner().FindMatches(Target(location ?? AppDir), verbs, otherLocations ?? []).ToList();
            foreach (var result in results)
                Assert.IsTrue(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
            return results.Cast<RegistryKeyJunk>().Select(x => x.FullRegKeyPath).ToList();
        }

        [TestMethod]
        public void FindMatches_VerbOfTheTarget_IsFoundInEverySharedClass()
        {
            var verbs = ShellVerbScanner.SharedShellParents.Select(parent => Verb(parent, "HexEditor", AppExe)).ToList();

            var keys = Find(verbs);

            CollectionAssert.AreEquivalent(verbs.Select(x => x.KeyPath).ToList(), keys);
        }

        [TestMethod]
        public void FindMatches_OffersTheVerbKey_NotTheSharedClass()
        {
            var keys = Find([Verb("*", "HexEditor", AppExe)]);

            CollectionAssert.AreEqual(new[] { Classes + @"\*\shell\HexEditor" }, keys);
        }

        [TestMethod]
        public void FindMatches_KeyBelowTheAsteriskClass_HasAValidNameParentAndBackupFile()
        {
            var results = new ShellVerbScanner().FindMatches(Target(AppDir), [Verb("*", "HexEditor", AppExe)], []).ToList();
            var junk = (RegistryKeyJunk)results.Single();

            Assert.AreEqual("HexEditor", junk.RegKeyName);
            Assert.AreEqual(Classes + @"\*\shell", junk.RegKeyParentPath);
            var backupFile = junk.GetBackupFileName();
            Assert.AreEqual(-1, backupFile.IndexOfAny(Path.GetInvalidFileNameChars()), backupFile);
        }

        [TestMethod]
        public void FindMatches_VerbOfAnotherProgram_IsNotFound()
        {
            Assert.AreEqual(0, Find([Verb("*", "Other", OtherExe)]).Count);
        }

        [TestMethod]
        public void FindMatches_VerbWithACommandOfAnotherProgram_IsNotFound()
        {
            Assert.AreEqual(0, Find([Verb("Directory", "Tools", AppExe, OtherExe)]).Count);
        }

        [TestMethod]
        public void FindMatches_CascadingMenuWithOnlyCommandsOfTheTarget_IsFound()
        {
            var keys = Find([Verb("Directory", "Tools", AppExe, Path.Combine(AppDir, "bin", "helper.exe"))]);

            Assert.AreEqual(1, keys.Count);
        }

        [TestMethod]
        public void FindMatches_VerbWithoutACommandLine_IsNotFound()
        {
            Assert.AreEqual(0, Find([Verb("*", "HandlerOnly")]).Count);
        }

        [TestMethod]
        public void FindMatches_CommandWithoutAFullPath_IsNotFound()
        {
            Assert.AreEqual(0, Find([Verb("*", "HexEditor", "hexeditor.exe \"%1\"")]).Count);
        }

        [TestMethod]
        [DataRow("open")]
        [DataRow("Open")]
        [DataRow("runas")]
        [DataRow("cmd")]
        [DataRow("Powershell")]
        [DataRow("")]
        public void FindMatches_StandardVerb_IsNotFound(string verbName)
        {
            Assert.AreEqual(0, Find([Verb("Directory", verbName, AppExe)]).Count);
        }

        [TestMethod]
        public void FindMatches_ProgramInsideTheLocationOfAnotherApplication_IsNotFound()
        {
            var nested = Path.Combine(AppDir, "Plugin");

            Assert.AreEqual(0, Find([Verb("*", "Plugin", Path.Combine(nested, "plugin.exe"))], otherLocations: [nested]).Count);
        }

        [TestMethod]
        public void FindMatches_FolderWithTheSameNamePrefix_IsNotFound()
        {
            Assert.AreEqual(0, Find([Verb("*", "HexEditor", Path.Combine(AppDir + "2", "hexeditor.exe"))]).Count);
        }

        [TestMethod]
        public void FindMatches_TargetWithoutATrustedLocation_FindsNothing()
        {
            var target = new ApplicationUninstallerEntry { InstallLocation = AppDir, DisplayName = "Test" };

            Assert.AreEqual(0, new ShellVerbScanner().FindMatches(target, [Verb("*", "HexEditor", AppExe)], []).Count());
        }

        [TestMethod]
        public void FindMatches_TargetWithoutALocation_FindsNothing()
        {
            Assert.AreEqual(0, new ShellVerbScanner().FindMatches(Target(null), [Verb("*", "HexEditor", AppExe)], []).Count());
        }

        [TestMethod]
        public void FindMatches_TargetInTheWindowsDirectory_FindsNothing()
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var location = Path.Combine(windows, "BcuTestHexEditor");

            Assert.AreEqual(0, Find([Verb("*", "HexEditor", Path.Combine(location, "hexeditor.exe"))], location).Count);
        }

        [TestMethod]
        public void FindMatches_TargetAtADriveRoot_FindsNothing()
        {
            var root = Path.GetPathRoot(ProgramFiles);

            Assert.AreEqual(0, Find([Verb("*", "HexEditor", Path.Combine(root, "hexeditor.exe"))], root).Count);
        }

        [TestMethod]
        public void FindMatches_SameVerbNameInBothHives_EachKeyIsJudgedByItsOwnCommand()
        {
            var machine = new ShellVerb(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\*\shell\Edit with", "Edit with", [OtherExe]);
            var user = Verb("*", "Edit with", AppExe);

            CollectionAssert.AreEqual(new[] { user.KeyPath }, Find([machine, user]));
        }
    }
}
