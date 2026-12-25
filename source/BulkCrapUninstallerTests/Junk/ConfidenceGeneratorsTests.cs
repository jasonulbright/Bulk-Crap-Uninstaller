using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Finders.Drive;

namespace BulkCrapUninstallerTests.Junk
{
    [TestClass]
    public class ConfidenceGeneratorsTests
    {
        private static ApplicationUninstallerEntry CreateEntry(string name, string publisher = null)
        {
            return new ApplicationUninstallerEntry { RawDisplayName = name, Publisher = publisher };
        }

        [TestMethod]
        public void MatchStringToProductName_IdenticalName_IsPerfectMatch()
        {
            var result = ConfidenceGenerators.MatchStringToProductName(CreateEntry("Contoso Editor"), "Contoso Editor");

            Assert.AreEqual(0, result);
        }

        [TestMethod]
        public void MatchStringToProductName_IgnoresCaseAndUnderscores()
        {
            var result = ConfidenceGenerators.MatchStringToProductName(CreateEntry("Contoso Editor"), "CONTOSO_editor");

            Assert.AreEqual(0, result);
        }

        [TestMethod]
        public void MatchStringToProductName_FolderNameExtendsProductName_IsDodgyMatch()
        {
            var result = ConfidenceGenerators.MatchStringToProductName(CreateEntry("Contoso Editor"), "Contoso Editor Data Store");

            Assert.AreEqual(2, result);
        }

        [TestMethod]
        public void MatchStringToProductName_UnrelatedName_DoesNotMatch()
        {
            var result = ConfidenceGenerators.MatchStringToProductName(CreateEntry("Contoso Editor"), "Fabrikam Camera Tools");

            Assert.AreEqual(-1, result);
        }

        [TestMethod]
        [DataRow("versions")]
        [DataRow("version")]
        [DataRow("Versions")]
        public void MatchStringToProductName_WordVersionLeftAfterPublisher_DoesNotMatchVersionFolder(string folderName)
        {
            // "Malwarebytes version 5.2.5.158" from "Malwarebytes" leaves only the word "version" as the product name
            var entry = CreateEntry("Malwarebytes version 5.2.5.158", "Malwarebytes");

            Assert.AreEqual(-1, ConfidenceGenerators.MatchStringToProductName(entry, folderName));
        }

        [TestMethod]
        public void MatchStringToProductName_GenericWordLeftAfterPublisher_DoesNotMatchSimilarFolder()
        {
            var result = ConfidenceGenerators.MatchStringToProductName(CreateEntry("Contoso Launcher", "Contoso"), "launchers");

            Assert.AreEqual(-1, result);
        }

        [TestMethod]
        public void MatchStringToProductName_GenericWordLeftAfterPublisher_StillMatchesFullAndPublisherNames()
        {
            var entry = CreateEntry("Malwarebytes version 5.2.5.158", "Malwarebytes");

            Assert.AreEqual(0, ConfidenceGenerators.MatchStringToProductName(entry, "Malwarebytes version"));
            Assert.AreEqual(2, ConfidenceGenerators.MatchStringToProductName(entry, "Malwarebytes"));
        }

        [TestMethod]
        public void DriveScannerConfidence_VersionsFolderOfOtherApplication_IsNotOffered()
        {
            var entry = CreateEntry("Malwarebytes version 5.2.5.158", "Malwarebytes");

            var confidence = CommonDriveJunkScanner.GenerateConfidence("versions", @"C:\Users\tester\AppData\Roaming\.minecraft", entry, 1).ToList();

            Assert.AreEqual(0, confidence.Count);
        }

        [TestMethod]
        [DataRow("Git", "git")]
        [DataRow("Tool", "tool")]
        public void MatchStringToProductName_NamesOfFourCharactersOrLess_DoNotMatch(string productName, string folderName)
        {
            var result = ConfidenceGenerators.MatchStringToProductName(CreateEntry(productName), folderName);

            Assert.AreEqual(-1, result);
        }

        [TestMethod]
        public void MatchStringToProductName_GenericProductName_ScoresLowerThanSpecificName()
        {
            var generic = ConfidenceGenerators.MatchStringToProductName(CreateEntry("Update"), "Update");
            var specific = ConfidenceGenerators.MatchStringToProductName(CreateEntry("Contoso Editor"), "Contoso Editor");

            Assert.IsTrue(generic < specific);
        }

        [TestMethod]
        [DataRow("Update", "Update")]
        [DataRow("Updater", "updater")]
        [DataRow("Setup", "Setup")]
        public void MatchStringToProductName_GenericProductName_DoesNotMatch(string productName, string folderName)
        {
            Assert.AreEqual(-1, ConfidenceGenerators.MatchStringToProductName(CreateEntry(productName), folderName));
        }

        [TestMethod]
        public void MatchStringToProductName_GenericFolderNameInsideLongerProductName_DoesNotMatch()
        {
            Assert.AreEqual(-1, ConfidenceGenerators.MatchStringToProductName(CreateEntry("Contoso Update Tools"), "Update"));
        }

        [TestMethod]
        public void MatchStringToProductName_GenericWordInsideSpecificName_StillMatches()
        {
            Assert.AreEqual(0, ConfidenceGenerators.MatchStringToProductName(CreateEntry("Contoso Update Tools"), "Contoso Update Tools"));
        }

        private static ApplicationUninstallerEntry CreateInstalledEntry(string name, string folderName)
        {
            var entry = CreateEntry(name);
            entry.InstallLocation = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), folderName);
            return entry;
        }

        [TestMethod]
        public void MatchesInstallFolderName_SameAsInstallFolder_ReturnsTrue()
        {
            var entry = CreateInstalledEntry("Logitech G HUB", "LGHUB");

            Assert.IsTrue(ConfidenceGenerators.MatchesInstallFolderName(entry, "LGHUB"));
            Assert.IsTrue(ConfidenceGenerators.MatchesInstallFolderName(entry, "lghub"));
        }

        [TestMethod]
        public void MatchesInstallFolderName_OtherNameShortNameOrGenericFolder_ReturnsFalse()
        {
            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(CreateInstalledEntry("Logitech G HUB", "LGHUB"), "Other"));
            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(CreateInstalledEntry("Short", "Tool"), "Tool"));
            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(CreateInstalledEntry("Contoso", "Update"), "Update"));
            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(CreateEntry("Contoso Editor"), "Contoso"));
        }

        [TestMethod]
        public void MatchesInstallFolderName_InstallLocationIsProgramFilesRoot_ReturnsFalse()
        {
            var entry = CreateEntry("Contoso Editor");
            entry.InstallLocation = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, "Program Files"));
        }

        [TestMethod]
        public void DriveScannerConfidence_FolderNamedLikeInstallFolder_IsOffered()
        {
            var entry = CreateInstalledEntry("Logitech G HUB", "LGHUB");
            var parent = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

            var records = CommonDriveJunkScanner.GenerateConfidence("LGHUB", parent, entry, 0).ToList();

            Assert.Contains(ConfidenceRecords.InstallFolderNameMatch, records);
            Assert.IsLessThan(2, records.Sum(x => x.Change), "The rule alone must stay below the Good level.");
        }

        private static string ProgramFiles => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

        [TestMethod]
        public void MatchesInstallFolderName_FolderNamedAfterPublisher_ReturnsFalse()
        {
            var entry = CreateEntry("GeForce Experience", "NVIDIA Corporation");
            entry.InstallLocation = Path.Combine(ProgramFiles, "NVIDIA Corporation");

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, "NVIDIA Corporation"));
        }

        [TestMethod]
        public void MatchesInstallFolderName_FolderContainedInPublisher_ReturnsFalse()
        {
            var entry = CreateEntry("Contoso Editor", "The Contoso Software Company");
            entry.InstallLocation = Path.Combine(ProgramFiles, "Contoso Software");

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, "Contoso Software"));
        }

        [TestMethod]
        public void MatchesInstallFolderName_OtherApplicationInsideFolder_ReturnsFalse()
        {
            var entry = CreateInstalledEntry("Suite Launcher", "ContosoSuite");
            var others = new[] { Path.Combine(ProgramFiles, "ContosoSuite", "Module") };

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, "ContosoSuite", others));
        }

        [TestMethod]
        public void MatchesInstallFolderName_OtherApplicationInSameOrParentFolder_ReturnsFalse()
        {
            var entry = CreateInstalledEntry("Suite Launcher", "ContosoSuite");

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, "ContosoSuite", new[] { entry.InstallLocation + @"" }));
            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, "ContosoSuite", new[] { ProgramFiles }));
        }

        [TestMethod]
        public void MatchesInstallFolderName_UnrelatedOtherApplications_ReturnsTrue()
        {
            var entry = CreateInstalledEntry("Logitech G HUB", "LGHUB");
            var others = new[] { Path.Combine(ProgramFiles, "Fabrikam"), Path.Combine(ProgramFiles, "LGHUB2") };

            Assert.IsTrue(ConfidenceGenerators.MatchesInstallFolderName(entry, "LGHUB", others));
        }

        [TestMethod]
        public void DriveScannerConfidence_PublisherFolder_IsNotOffered()
        {
            var entry = CreateEntry("GeForce Experience", "NVIDIA Corporation");
            entry.InstallLocation = Path.Combine(ProgramFiles, "NVIDIA Corporation");
            var parent = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            Assert.IsEmpty(CommonDriveJunkScanner.GenerateConfidence("NVIDIA Corporation", parent, entry, 0).ToList());
        }

        [TestMethod]
        public void DriveScannerConfidence_UnrelatedFolder_IsNotOffered()
        {
            var entry = CreateInstalledEntry("Logitech G HUB", "LGHUB");

            var records = CommonDriveJunkScanner.GenerateConfidence("Fabrikam", Path.GetTempPath(), entry, 0).ToList();

            Assert.IsEmpty(records);
        }

        [TestMethod]
        [DataRow("Games")]
        [DataRow("Apps")]
        [DataRow("Files")]
        [DataRow("Utilities")]
        public void MatchesInstallFolderName_AddedGenericFolderNames_ReturnFalse(string folder)
        {
            var entry = CreateInstalledEntry("Contoso Editor", folder);
            entry.RawDisplayName = "Contoso Editor";

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, folder));
        }

        [TestMethod]
        public void MatchesInstallFolderName_FolderStartsWithPublisher_ReturnsFalse()
        {
            var entry = CreateEntry("Contoso Editor", "Contoso Inc");
            entry.InstallLocation = Path.Combine(ProgramFiles, "Contoso Shared Data");

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, "Contoso Shared Data"));
        }

        [TestMethod]
        public void MatchesInstallFolderName_PublisherStartsWithFolder_ReturnsFalse()
        {
            var entry = CreateEntry("Contoso Editor", "Contoso Software Group");
            entry.InstallLocation = Path.Combine(ProgramFiles, "Contoso Soft");

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, "Contoso Soft"));
        }

        [TestMethod]
        public void MatchesInstallFolderName_OtherEntryWithoutLocationFromSamePublisher_ReturnsFalse()
        {
            var entry = CreateEntry("Suite Launcher", "Fabrikam Inc");
            entry.InstallLocation = Path.Combine(ProgramFiles, "SuiteHome");

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(entry, "SuiteHome", null, new[] { "Fabrikam" }));
        }

        [TestMethod]
        public void MatchesInstallFolderName_OtherEntryWithoutLocationFromOtherPublisher_ReturnsTrue()
        {
            var entry = CreateEntry("Suite Launcher", "Fabrikam Inc");
            entry.InstallLocation = Path.Combine(ProgramFiles, "SuiteHome");

            Assert.IsTrue(ConfidenceGenerators.MatchesInstallFolderName(entry, "SuiteHome", null, new[] { "Contoso" }));
        }
    }
}
