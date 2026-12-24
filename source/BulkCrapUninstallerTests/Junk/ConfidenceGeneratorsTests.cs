using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;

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
    }
}
