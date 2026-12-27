using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Startup;
using UninstallTools.Startup.Service;
using UninstallTools.Startup.Task;

namespace BulkCrapUninstallerTests
{
    /// <summary>The startup items of an application (services, tasks, run keys) in the list output.</summary>
    [TestClass]
    public class ConsoleStartupEntriesTests
    {
        private sealed class FakeEntry : StartupEntryBase
        {
            public FakeEntry()
            {
                ProgramName = "Fake";
                Command = "fake.exe /run";
            }

            public override bool Disabled { get; set; }
            public override void Delete() { }
            public override bool StillExists() => true;
            public override void CreateBackup(string backupPath) { }
        }

        private sealed class FakeTaskEntry : StartupEntryBase, ITaskStartupEntry
        {
            public FakeTaskEntry(string path)
            {
                ProgramName = "Task";
                ParentLongName = "Geplante Aufgabe" + path;
                EntryLongName = "Name";
                TaskPath = path;
            }

            public string TaskPath { get; }
            public int TaskActionCount => 1;
            public string ReadCurrentTaskXml() => null;
            public override bool Disabled { get; set; }
            public override void Delete() { }
            public override bool StillExists() => true;
            public override void CreateBackup(string backupPath) { }
        }

        [TestMethod]
        public void Model_TaskLocation_IsThePathOfTheTask_AlsoInAnotherCulture()
        {
            var culture = System.Globalization.CultureInfo.CurrentUICulture;
            try
            {
                System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("de-DE");
                var json = JsonSerializer.SerializeToElement(
                    ApplicationEntrySerializer.ToStartupModel(new StartupEntryBase[] { new FakeTaskEntry(@"\Contoso\Update") }))[0];

                Assert.AreEqual(@"\Contoso\Update", json.GetProperty("Location").GetString());
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentUICulture = culture;
            }
        }

        private static ApplicationUninstallerEntry App(params StartupEntryBase[] startups) =>
            new() { DisplayName = "Contoso Editor", StartupEntries = startups };

        [TestMethod]
        public void Model_ServiceEntry_HasTypeNameAndCommandAndNoLocation()
        {
            var service = new ServiceEntry("ContosoSvc", "Contoso Service", @"C:\Program Files\Contoso\svc.exe -k run");

            var json = JsonSerializer.SerializeToElement(ApplicationEntrySerializer.ToStartupModel(new[] { service }))[0];

            Assert.AreEqual("Service", json.GetProperty("Type").GetString());
            Assert.AreEqual("ContosoSvc", json.GetProperty("Name").GetString());
            Assert.AreEqual(@"C:\Program Files\Contoso\svc.exe -k run", json.GetProperty("Command").GetString());
            Assert.AreEqual(@"C:\Program Files\Contoso\svc.exe", json.GetProperty("CommandFilePath").GetString());
            Assert.AreEqual(JsonValueKind.Null, json.GetProperty("Location").ValueKind);
        }

        [TestMethod]
        public void Model_UnknownEntryKind_IsOther()
        {
            var json = JsonSerializer.SerializeToElement(ApplicationEntrySerializer.ToStartupModel(new StartupEntryBase[] { new FakeEntry() }))[0];

            Assert.AreEqual("Other", json.GetProperty("Type").GetString());
        }

        [TestMethod]
        public void Model_NoEntriesOrNullItems_IsAnEmptyList()
        {
            Assert.AreEqual(0, ApplicationEntrySerializer.ToStartupModel(null).Count);
            Assert.AreEqual(0, ApplicationEntrySerializer.ToStartupModel(new StartupEntryBase[] { null }).Count);
        }

        [TestMethod]
        public void Model_DoesNotReadTheDisabledState()
        {
            // The Disabled getter of a service asks Windows. A model that read it would fail on a service that does not exist
            var service = new ServiceEntry("NoSuchService", "No such service", @"C:\x\svc.exe");

            var json = JsonSerializer.Serialize(ApplicationEntrySerializer.ToStartupModel(new[] { service }));

            Assert.IsFalse(json.Contains("Disabled"));
        }

        [TestMethod]
        public void ListModel_HasStartupEntries_AndTheFieldCanBeChosen()
        {
            Assert.IsTrue(FieldSelection.AllFields().Contains("StartupEntries"));

            var apps = new[] { App(new ServiceEntry("ContosoSvc", "Contoso Service", @"C:\Contoso\svc.exe")), App() };
            var rows = FieldSelection.Project(apps, new List<string> { "DisplayName", "StartupEntries" });

            Assert.AreEqual(1, rows[0]["StartupEntries"].GetArrayLength());
            Assert.AreEqual(0, rows[1]["StartupEntries"].GetArrayLength());
        }

        [TestMethod]
        public void ListModel_StartupEntriesInCsv_AreOneQuotedJsonCell()
        {
            var apps = new[] { App(new ServiceEntry("ContosoSvc", "Contoso Service", @"C:\Contoso\svc.exe")) };
            var fields = new List<string> { "DisplayName", "StartupEntries" };

            var lines = FieldSelection.ToCsv(FieldSelection.Project(apps, fields), fields).ToList();

            Assert.AreEqual(2, lines.Count);
            StringAssert.StartsWith(lines[1], "Contoso Editor,\"[{\"\"Type\"\":\"\"Service\"\"");
        }
    }
}
