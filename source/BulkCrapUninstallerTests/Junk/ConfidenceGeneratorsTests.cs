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
            Assert.IsTrue(records.Sum(x => x.Change) > 0);
        }

        [TestMethod]
        public void DriveScannerConfidence_UnrelatedFolder_IsNotOffered()
        {
            var entry = CreateInstalledEntry("Logitech G HUB", "LGHUB");

            var records = CommonDriveJunkScanner.GenerateConfidence("Fabrikam", Path.GetTempPath(), entry, 0).ToList();

            Assert.IsEmpty(records);
        }
    }
}
