using System;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory.InfoAdders;

namespace BulkCrapUninstallerTests.Factory
{
    [TestClass]
    public class ExecutableAttributeExtractorTests
    {
        [TestMethod]
        [DataRow("GitHub, Inc.", "Electron", true)]
        [DataRow(" github, inc. ", " electron ", true)]
        [DataRow("GitHub, Inc.", "GitHub Desktop", false)]
        [DataRow("Fabrikam Games", "Electron", false)]
        [DataRow("Fabrikam Games", "Fabrikam Quest", false)]
        [DataRow("GitHub, Inc.", null, false)]
        [DataRow(null, "Electron", false)]
        [DataRow("", "", false)]
        public void IsStockRuntimeVersionInfo_MatchesOnlyTheUnchangedRuntime(string company, string product, bool expected)
        {
            Assert.AreEqual(expected, ExecutableAttributeExtractor.IsStockRuntimeVersionInfo(company, product));
        }

        [TestMethod]
        public void FillInformationFromFileAttribs_NormalExecutable_StillSetsThePublisher()
        {
            var file = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            var expected = FileVersionInfo.GetVersionInfo(file).CompanyName?.Trim();
            Assert.IsFalse(string.IsNullOrEmpty(expected), "The test needs a system file with a company name.");

            var entry = new ApplicationUninstallerEntry();
            ExecutableAttributeExtractor.FillInformationFromFileAttribs(entry, file, true);

            Assert.AreEqual(expected, entry.Publisher);
        }
    }
}
