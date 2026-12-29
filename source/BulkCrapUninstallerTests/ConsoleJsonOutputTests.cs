using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleJsonOutputTests
    {
        private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement;

        [TestMethod]
        public void StatusEnvelope_CarriesCommonFields()
        {
            var json = JsonOutput.Serialize(JsonOutput.Fill(new StatusEnvelope(), "uninstall", ExitCodes.NotElevated,
                false, "needs admin"));

            var root = Parse(json);
            Assert.AreEqual(1, root.GetProperty("SchemaVersion").GetInt32());
            Assert.AreEqual("uninstall", root.GetProperty("Command").GetString());
            Assert.IsFalse(root.GetProperty("Success").GetBoolean());
            Assert.AreEqual(740, root.GetProperty("ExitCode").GetInt32());
            Assert.AreEqual("NotElevated", root.GetProperty("ExitCodeName").GetString());
            Assert.IsFalse(root.GetProperty("Elevated").GetBoolean());
            Assert.AreEqual("needs admin", root.GetProperty("Error").GetString());
        }

        [TestMethod]
        public void Success_HasNullError()
        {
            var root = Parse(JsonOutput.Serialize(JsonOutput.Fill(new StatusEnvelope(), "list", 0, true)));

            Assert.IsTrue(root.GetProperty("Success").GetBoolean());
            Assert.AreEqual(JsonValueKind.Null, root.GetProperty("Error").ValueKind);
        }

        [TestMethod]
        public void ListEnvelope_HasCountAndApplicationFields()
        {
            var entries = new[]
            {
                new ApplicationUninstallerEntry { DisplayName = "First \u00e9", DisplayVersion = "1.0", Publisher = "Pub" },
                new ApplicationUninstallerEntry { DisplayName = "Second" }
            };

            var json = JsonOutput.Serialize(JsonOutput.Fill(new ListEnvelope
            {
                Count = entries.Length,
                Applications = ApplicationEntrySerializer.ToJsonModel(entries)
            }, "list", 0, true));

            var root = Parse(json);
            Assert.AreEqual(2, root.GetProperty("Count").GetInt32());
            var apps = root.GetProperty("Applications");
            Assert.AreEqual(2, apps.GetArrayLength());
            Assert.AreEqual("First \u00e9", apps[0].GetProperty("DisplayName").GetString());
            Assert.AreEqual("Pub", apps[0].GetProperty("Publisher").GetString());
            // Readable text, not \u escapes
            StringAssert.Contains(json, "\u00e9");
        }

        [TestMethod]
        public void UninstallEnvelope_DryRunWithJunk_HasAllSections()
        {
            var report = JsonOutput.Fill(new UninstallEnvelope { DryRun = true }, "uninstall", ExitCodes.Success, true);
            report.Matched.Add(new MatchedApplication
            {
                DisplayName = "App", DisplayVersion = "2", Publisher = "P", RegistryKeyName = "{GUID}",
                UninstallerKind = "Msiexec", Command = "msiexec /x {GUID}"
            });
            report.Results.Add(new UninstallResult { DisplayName = "App", Status = "Completed" });
            report.Junk = new JunkReport { Level = "Good" };
            report.Junk.Items.Add(new JunkItemReport
            {
                Application = "App", Item = @"C:\x\leftover", Type = "FileSystemJunk", Confidence = "Good",
                Status = JunkStatus.WouldDelete
            });

            var root = Parse(JsonOutput.Serialize(report));

            Assert.IsTrue(root.GetProperty("DryRun").GetBoolean());
            Assert.IsFalse(root.GetProperty("Cancelled").GetBoolean());
            Assert.AreEqual("msiexec /x {GUID}", root.GetProperty("Matched")[0].GetProperty("Command").GetString());
            Assert.AreEqual("Completed", root.GetProperty("Results")[0].GetProperty("Status").GetString());
            var junk = root.GetProperty("Junk");
            Assert.AreEqual("Good", junk.GetProperty("Level").GetString());
            Assert.AreEqual("WouldDelete", junk.GetProperty("Items")[0].GetProperty("Status").GetString());
            Assert.AreEqual(0, junk.GetProperty("Deleted").GetInt32());
        }

        [TestMethod]
        public void UninstallEnvelope_WithoutJunkRequest_JunkIsNull()
        {
            var report = JsonOutput.Fill(new UninstallEnvelope(), "uninstall", ExitCodes.SomeFailed, true);
            report.Results.Add(new UninstallResult { DisplayName = "A", Status = "Failed", Error = "exit code 5" });

            var root = Parse(JsonOutput.Serialize(report));

            Assert.AreEqual(JsonValueKind.Null, root.GetProperty("Junk").ValueKind);
            Assert.AreEqual("exit code 5", root.GetProperty("Results")[0].GetProperty("Error").GetString());
            Assert.AreEqual("SomeFailed", root.GetProperty("ExitCodeName").GetString());
        }

        [TestMethod]
        public void JunkReport_CountsDeletedAndFailed()
        {
            var junk = new JunkReport();
            junk.Items.Add(new JunkItemReport { Status = JunkStatus.Deleted });
            junk.Items.Add(new JunkItemReport { Status = JunkStatus.Deleted });
            junk.Items.Add(new JunkItemReport { Status = JunkStatus.Failed });

            Assert.AreEqual(2, junk.Deleted);
            Assert.AreEqual(1, junk.Failed);
        }

        [TestMethod]
        public void ExportEnvelope_HasFileAndCount()
        {
            var root = Parse(JsonOutput.Serialize(JsonOutput.Fill(
                new ExportEnvelope { File = @"C:\out.json", FileFormat = "json", Count = 3 }, "export", 0, true)));

            Assert.AreEqual(@"C:\out.json", root.GetProperty("File").GetString());
            Assert.AreEqual(3, root.GetProperty("Count").GetInt32());
        }

        [TestMethod]
        public void TextReport_ListsResultsJunkAndDryRunNotice()
        {
            var report = JsonOutput.Fill(new UninstallEnvelope { DryRun = true }, "uninstall", 0, true);
            report.Results.Add(new UninstallResult { DisplayName = "A", Status = "Completed" });
            report.Results.Add(new UninstallResult { DisplayName = "B", Status = "Failed", Error = "boom" });
            report.Junk = new JunkReport { Level = "Good" };
            report.Junk.Items.Add(new JunkItemReport
            {
                Application = "A", Item = "item", Confidence = "Good", Status = JunkStatus.WouldDelete
            });

            var lines = TextReport.Uninstall(report).ToList();

            CollectionAssert.AreEqual(new[]
            {
                "Completed: A",
                "Failed: B - boom",
                "Junk WouldDelete (Good): A - item",
                "Dry run finished. No changes were made."
            }, lines);
        }

        [TestMethod]
        [DataRow(ExitCodes.AmbiguousMatch)]
        [DataRow(ExitCodes.NoMatch)]
        public void TextReport_DryRunThatStoppedOnTheSelection_DoesNotSayItFinished(int exitCode)
        {
            // The selection matched several applications, or none, so nothing was simulated
            var report = JsonOutput.Fill(new UninstallEnvelope { DryRun = true }, "uninstall", exitCode, true);

            CollectionAssert.DoesNotContain(TextReport.Uninstall(report).ToList(), "Dry run finished. No changes were made.");
        }

        [TestMethod]
        public void TextReport_Cancelled_SaysSo()
        {
            var report = JsonOutput.Fill(new UninstallEnvelope { Cancelled = true }, "uninstall", ExitCodes.Cancelled, true);

            StringAssert.StartsWith(TextReport.Uninstall(report).First(), "Cancelled");
        }
    }
}
