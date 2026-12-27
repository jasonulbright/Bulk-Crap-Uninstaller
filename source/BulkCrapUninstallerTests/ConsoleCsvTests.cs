using System.Collections.Generic;
using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests
{
    /// <summary>"list --format=csv": the parser rules and the text of the table.</summary>
    [TestClass]
    public class ConsoleCsvTests
    {
        private static List<string> Csv(IEnumerable<ApplicationUninstallerEntry> entries, params string[] fields)
        {
            var list = fields.ToList();
            return FieldSelection.ToCsv(FieldSelection.Project(entries, list), list).ToList();
        }

        [TestMethod]
        [DataRow("/F=csv")]
        [DataRow("--format=CSV")]
        public void Parse_CsvForList_IsAccepted(string option)
        {
            var args = new[] { "list", option };

            var result = ArgumentParser.Parse(args);

            Assert.IsTrue(result.IsValid, result.Error);
            Assert.AreEqual(OutputFormat.Csv, result.Format);
            Assert.AreEqual(OutputFormat.Csv, ArgumentParser.PeekFormat(args));
        }

        [TestMethod]
        public void Parse_CsvWithFieldsAndDuplicates_IsAccepted()
        {
            var result = ArgumentParser.Parse(new[] { "list", "--format", "csv", "--fields", "name,size", "--duplicates" });

            Assert.IsTrue(result.IsValid, result.Error);
        }

        [TestMethod]
        [DataRow("export", "out.csv")]
        [DataRow("uninstall", "--name")]
        [DataRow("junk", "scan")]
        public void Parse_CsvForAnotherCommand_IsRefused(string command, string next)
        {
            var args = command == "uninstall"
                ? new[] { command, next, "x", "--format=csv" }
                : new[] { command, next, "--format=csv" };

            var result = ArgumentParser.Parse(args);

            Assert.IsFalse(result.IsValid);
            StringAssert.Contains(result.Error, "valid for list only");
        }

        [TestMethod]
        public void Parse_UnknownFormat_NamesTheThreeFormats()
        {
            var result = ArgumentParser.Parse(new[] { "list", "--format=yaml" });

            StringAssert.Contains(result.Error, "csv");
            StringAssert.Contains(result.Error, "json");
        }

        [TestMethod]
        public void Csv_HasAHeaderAndOneLinePerApplication()
        {
            var lines = Csv(new[]
            {
                new ApplicationUninstallerEntry { DisplayName = "Contoso Editor", Publisher = "Contoso Ltd" },
                new ApplicationUninstallerEntry { DisplayName = "Fabrikam Tool" }
            }, "DisplayName", "Publisher");

            CollectionAssert.AreEqual(new[] { "DisplayName,Publisher", "Contoso Editor,Contoso Ltd", "Fabrikam Tool," }, lines);
        }

        [TestMethod]
        public void Csv_QuotesCommaQuoteAndLineBreak()
        {
            var lines = Csv(new[] { new ApplicationUninstallerEntry { DisplayName = "A, \"B\"\r\nC" } }, "DisplayName");

            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual("\"A, \"\"B\"\"\r\nC\"", lines[1]);
        }

        [TestMethod]
        [DataRow("=1+1", "'=1+1")]
        [DataRow("+cmd", "'+cmd")]
        [DataRow("-x", "'-x")]
        [DataRow("@SUM(A1)", "'@SUM(A1)")]
        [DataRow(" =1+1", "' =1+1")]
        [DataRow("\t=cmd", "'\t=cmd")]
        [DataRow("\r=cmd", "\"'\r=cmd\"")]
        [DataRow("\n+cmd", "\"'\n+cmd\"")]
        [DataRow("  @SUM", "'  @SUM")]
        [DataRow("a=b", "a=b")]
        [DataRow("   ", "   ")]
        [DataRow("Plain", "Plain")]
        public void Csv_TextThatStartsLikeAFormula_GetsALeadingApostrophe(string name, string expected)
        {
            var lines = Csv(new[] { new ApplicationUninstallerEntry { DisplayName = name } }, "DisplayName");

            Assert.AreEqual(expected, lines[1]);
        }

        [TestMethod]
        public void Csv_NumbersAndBooleans_AreWrittenAsTheyAre()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "X", Publisher = "Y" };

            var lines = Csv(new[] { entry }, "EstimatedSizeKb", "IsValid");

            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual("0,false", lines[1]);
        }

        [TestMethod]
        public void DefaultCsvFields_AreFieldsOfTheJsonModel()
        {
            var all = FieldSelection.AllFields();

            foreach (var field in FieldSelection.DefaultCsvFields)
                CollectionAssert.Contains(all.ToList(), field);
        }

        [TestMethod]
        public void Csv_NoApplications_WritesOnlyTheHeader()
        {
            var lines = Csv(new ApplicationUninstallerEntry[0], "DisplayName", "DisplayVersion");

            CollectionAssert.AreEqual(new[] { "DisplayName,DisplayVersion" }, lines);
        }
    }
}
