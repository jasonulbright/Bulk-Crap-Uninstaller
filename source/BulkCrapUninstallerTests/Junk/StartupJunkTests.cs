using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Misc;
using UninstallTools.Startup;
using UninstallTools.Startup.Task;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The Task Scheduler is never opened: the startup entries are made in code.
    /// </summary>
    [TestClass]
    public class StartupJunkTests
    {
        private const string AppExe = @"C:\BcuFixtureApps\ZqStartup\zqstartup.exe";

        private class FakeEntry : StartupEntryBase
        {
            public FakeEntry(string program)
            {
                ProgramName = "ZqStartup";
                Command = "\"" + program + "\"";
                CommandFilePath = program;
            }

            public int Deleted { get; private set; }
            public int BackedUp { get; private set; }

            public override bool Disabled { get; set; }

            public override void Delete()
            {
                Deleted++;
            }

            public override bool StillExists() => true;

            public override void CreateBackup(string backupPath)
            {
                BackedUp++;
            }
        }

        private sealed class FakeTaskEntry : FakeEntry, ITaskStartupEntry
        {
            public FakeTaskEntry(string taskPath, int taskActionCount, string program = AppExe) : base(program)
            {
                TaskPath = taskPath;
                TaskActionCount = taskActionCount;
            }

            public string TaskPath { get; }
            public int TaskActionCount { get; }

            /// <summary>The XML that the Task Scheduler returns now. A test changes it after the scan.</summary>
            public string CurrentXml { get; set; }

            public string ReadCurrentTaskXml() => CurrentXml;
        }

        private const string HelperExe = @"C:\BcuFixtureApps\ZqStartup\helper.exe";
        private const string ComAction = "<ComHandler><ClassId>{11111111-2222-3333-4444-555555555555}</ClassId></ComHandler>";

        private static string Xml(params string[] actions) => ScheduledTaskScannerTests.TaskXml(actions);
        private static string Exec(string program, string arguments = null) => ScheduledTaskScannerTests.Exec(program, arguments);

        /// <summary>The leftover items of a scan, one for each entry.</summary>
        private static List<StartupJunkNode> Scan(params StartupEntryBase[] entries)
        {
            var target = new ApplicationUninstallerEntry { DisplayName = "Zq Startup", StartupEntries = entries };
            return new StartupJunk().FindJunk(target).Cast<StartupJunkNode>().ToList();
        }

        private static string NewBackupFolder() => Path.Combine(Path.GetTempPath(), "BcuStartupJunkTests-" + Guid.NewGuid().ToString("N"));

        [TestMethod]
        public void Delete_TaskThatDidNotChange_IsDeleted()
        {
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1) { CurrentXml = Xml(Exec(AppExe, "/update")) };

            Scan(entry).Single().Delete();

            Assert.AreEqual(1, entry.Deleted);
        }

        [TestMethod]
        public void Delete_TaskWithTwoActionsOfTheApplication_IsDeleted()
        {
            var first = new FakeTaskEntry(@"\ZqStartup Two", 2) { CurrentXml = Xml(Exec(AppExe), Exec(HelperExe)) };
            var second = new FakeTaskEntry(@"\ZqStartup Two", 2, HelperExe) { CurrentXml = first.CurrentXml };

            Scan(first, second)[0].Delete();

            Assert.AreEqual(1, first.Deleted);
        }

        [TestMethod]
        public void Delete_ActionAddedAfterTheScan_KeepsTheTask()
        {
            // The uninstaller runs between the scan and the delete, and the task is deleted as a whole
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1) { CurrentXml = Xml(Exec(AppExe)) };
            var node = Scan(entry).Single();
            entry.CurrentXml = Xml(Exec(AppExe), Exec(@"C:\Windows\System32\cmd.exe", "/c ver"));

            var error = Assert.ThrowsExactly<InvalidOperationException>(node.Delete);

            StringAssert.Contains(error.Message, @"""\ZqStartup Updater"" is not removed");
            StringAssert.Contains(error.Message, "had 1 action(s) at the scan and has 2 now");
            Assert.AreEqual(0, entry.Deleted);
        }

        [TestMethod]
        public void Delete_ActionRemovedAfterTheScan_KeepsTheTask()
        {
            var first = new FakeTaskEntry(@"\ZqStartup Two", 2) { CurrentXml = Xml(Exec(AppExe), Exec(HelperExe)) };
            var second = new FakeTaskEntry(@"\ZqStartup Two", 2, HelperExe) { CurrentXml = first.CurrentXml };
            var node = Scan(first, second)[0];
            first.CurrentXml = Xml(Exec(AppExe));

            Assert.ThrowsExactly<InvalidOperationException>(node.Delete);
            Assert.AreEqual(0, first.Deleted);
        }

        [TestMethod]
        [DataRow("", "no action that can be checked")]
        [DataRow("not xml", "no action that can be checked")]
        public void Delete_TaskWithoutAnActionThatCanBeRead_KeepsTheTask(string actionsOrText, string expected)
        {
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1) { CurrentXml = Xml(Exec(AppExe)) };
            var node = Scan(entry).Single();
            entry.CurrentXml = actionsOrText.Length == 0 ? Xml() : actionsOrText;

            var error = Assert.ThrowsExactly<InvalidOperationException>(node.Delete);

            StringAssert.Contains(error.Message, expected);
            Assert.AreEqual(0, entry.Deleted);
        }

        [TestMethod]
        public void Delete_ActionReplacedByASharedProgram_KeepsTheTask()
        {
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1) { CurrentXml = Xml(Exec(AppExe)) };
            var node = Scan(entry).Single();
            entry.CurrentXml = Xml(Exec(@"C:\Windows\System32\cmd.exe", "/c \"" + AppExe + "\""));

            var error = Assert.ThrowsExactly<InvalidOperationException>(node.Delete);

            StringAssert.Contains(error.Message, "shared program");
            Assert.AreEqual(0, entry.Deleted);
        }

        [TestMethod]
        public void Delete_ActionReplacedByAComHandler_KeepsTheTask()
        {
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1) { CurrentXml = Xml(Exec(AppExe)) };
            var node = Scan(entry).Single();
            entry.CurrentXml = Xml(ComAction);

            var error = Assert.ThrowsExactly<InvalidOperationException>(node.Delete);

            StringAssert.Contains(error.Message, "starts no program by a command line");
            Assert.AreEqual(0, entry.Deleted);
        }

        [TestMethod]
        [DataRow(@"C:\BcuFixtureOther\other.exe")]
        [DataRow(@"C:\BcuFixtureApps\ZqStartup\helper.exe")]
        [DataRow(@"zqstartup.exe")]
        public void Delete_ActionReplacedByAProgramThatTheScanDidNotMatch_KeepsTheTask(string program)
        {
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1) { CurrentXml = Xml(Exec(AppExe)) };
            var node = Scan(entry).Single();
            entry.CurrentXml = Xml(Exec(program));

            var error = Assert.ThrowsExactly<InvalidOperationException>(node.Delete);

            StringAssert.Contains(error.Message, "which the scan did not match to the application");
            Assert.AreEqual(0, entry.Deleted);
        }

        private const string PerUserCommand = @"%LOCALAPPDATA%\ZqStartup\app.exe";

        /// <summary>The user of the test process, as the Task Scheduler writes it for a task of that user.</summary>
        private static readonly string CurrentUser = System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value;

        /// <summary>The XML of a task that runs as the user of the test process.</summary>
        private static string XmlOfCurrentUser(params string[] actions) =>
            ScheduledTaskScannerTests.TaskXmlWithPrincipal(ScheduledTaskScannerTests.UserId(CurrentUser), actions);

        /// <summary>An entry as the scan makes it: the variables of the command are expanded for the current user.</summary>
        private static FakeTaskEntry PerUserEntry() =>
            new(@"\ZqStartup Updater", 1, Environment.ExpandEnvironmentVariables(PerUserCommand)) { CurrentXml = XmlOfCurrentUser(Exec(PerUserCommand)) };

        [TestMethod]
        [DataRow(PerUserCommand)]
        [DataRow("\"" + PerUserCommand + "\"")]
        [DataRow(@"%localappdata%\ZqStartup\APP.exe")]
        public void Delete_TaskWithAPerUserVariableThatDidNotChange_IsDeleted(string registeredCommand)
        {
            // Reproduction: the task of an application in the user profile was refused at the delete
            var entry = PerUserEntry();
            entry.CurrentXml = XmlOfCurrentUser(Exec(registeredCommand, "--update"));

            Scan(entry).Single().Delete();

            Assert.AreEqual(1, entry.Deleted);
        }

        [TestMethod]
        [DataRow("<UserId>S-1-5-18</UserId>")]
        [DataRow("<GroupId>S-1-5-32-545</GroupId>")]
        [DataRow("")]
        public void Delete_TaskWithAPerUserVariableThatNowRunsAsAnotherAccount_KeepsTheTask(string principal)
        {
            // For another account the variable names another folder than the one that the scan matched
            var entry = PerUserEntry();
            var node = Scan(entry).Single();
            entry.CurrentXml = ScheduledTaskScannerTests.TaskXmlWithPrincipal(principal, Exec(PerUserCommand));

            var error = Assert.ThrowsExactly<InvalidOperationException>(node.Delete);

            StringAssert.Contains(error.Message, "which the scan did not match to the application");
            Assert.AreEqual(0, entry.Deleted);
        }

        [TestMethod]
        public void ReadStartupActions_PerUserVariable_IsExpandedOnlyForATaskOfTheCurrentUser()
        {
            // Reproduction: a root-folder task of SYSTEM with %LOCALAPPDATA%\app\app.exe was attached to the
            // application in the local application data of the scanning user, and deleted with it
            var user = ScheduledTaskScannerTests.ScanningUser;
            var expanded = Environment.ExpandEnvironmentVariables(PerUserCommand);

            var ofUser = TaskEntryFactory.ReadStartupActions(
                ScheduledTaskScannerTests.TaskXmlWithPrincipal(ScheduledTaskScannerTests.UserId(ScheduledTaskScannerTests.ScanningUserSid),
                    Exec(PerUserCommand, "--update")), user).Single();
            Assert.AreEqual(expanded, ofUser.CommandFile);
            Assert.AreEqual(1, ofUser.TaskActionCount);

            foreach (var principal in new[] { "<UserId>S-1-5-18</UserId>", "<UserId>SYSTEM</UserId>", "<GroupId>S-1-5-32-545</GroupId>", "" })
            {
                var ofOther = TaskEntryFactory.ReadStartupActions(
                    ScheduledTaskScannerTests.TaskXmlWithPrincipal(principal, Exec("\"" + PerUserCommand + "\"", "--update")), user).Single();

                Assert.AreEqual(PerUserCommand, ofOther.CommandFile, principal);
                Assert.IsFalse(ofOther.CommandFile.StartsWith(Path.GetDirectoryName(expanded)!, StringComparison.OrdinalIgnoreCase));
            }
        }

        [TestMethod]
        public void ReadStartupActions_FullPath_IsTheSameForEveryAccount()
        {
            var xml = ScheduledTaskScannerTests.TaskXmlWithPrincipal("<UserId>S-1-5-18</UserId>", Exec(AppExe, "/update"), ComAction);

            var action = TaskEntryFactory.ReadStartupActions(xml, ScheduledTaskScannerTests.ScanningUser).Single();

            Assert.AreEqual(AppExe, action.CommandFile);
            Assert.AreEqual(2, action.TaskActionCount);
            Assert.AreEqual(0, TaskEntryFactory.ReadStartupActions("not xml", ScheduledTaskScannerTests.ScanningUser).Count);
        }

        [TestMethod]
        [DataRow(@"%LOCALAPPDATA%\ZqStartup\other.exe")]
        [DataRow(@"%APPDATA%\ZqStartup\app.exe")]
        [DataRow(@"%ZQ_NOT_DEFINED%\ZqStartup\app.exe")]
        public void Delete_TaskWithAPerUserVariableThatChanged_KeepsTheTask(string registeredCommand)
        {
            var entry = PerUserEntry();
            var node = Scan(entry).Single();
            entry.CurrentXml = XmlOfCurrentUser(Exec(registeredCommand));

            var error = Assert.ThrowsExactly<InvalidOperationException>(node.Delete);

            StringAssert.Contains(error.Message, "which the scan did not match to the application");
            Assert.AreEqual(0, entry.Deleted);
        }

        [TestMethod]
        public void Delete_PerUserTaskThatGotASharedProgram_KeepsTheTask()
        {
            var entry = PerUserEntry();
            var node = Scan(entry).Single();
            entry.CurrentXml = Xml(Exec(@"%SystemRoot%\System32\cmd.exe", "/c ver"));

            Assert.ThrowsExactly<InvalidOperationException>(node.Delete);
            Assert.AreEqual(0, entry.Deleted);
        }

        [TestMethod]
        public void Delete_TaskWithARelativeCommandThatDidNotChange_IsDeleted()
        {
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1, "zqstartup.exe") { CurrentXml = Xml(Exec("zqstartup.exe")) };

            Scan(entry).Single().Delete();

            Assert.AreEqual(1, entry.Deleted);
        }

        [TestMethod]
        public void Delete_TaskThatIsGone_DoesNothing()
        {
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1) { CurrentXml = Xml(Exec(AppExe)) };
            var node = Scan(entry).Single();
            entry.CurrentXml = null;

            node.Delete();

            Assert.AreEqual(0, entry.Deleted);
        }

        [TestMethod]
        public void Backup_TaskThatChangedAfterTheScan_WritesNothing()
        {
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1) { CurrentXml = Xml(Exec(AppExe)) };
            var node = Scan(entry).Single();
            entry.CurrentXml = Xml(Exec(AppExe), Exec(@"C:\Windows\System32\cmd.exe", "/c ver"));
            var folder = NewBackupFolder();

            Assert.ThrowsExactly<InvalidOperationException>(() => node.Backup(folder));

            Assert.AreEqual(0, entry.BackedUp);
            Assert.IsFalse(Directory.Exists(folder));
        }

        [TestMethod]
        public void Delete_EntryThatIsNotATask_IsDeletedWithoutACheck()
        {
            var entry = new FakeEntry(AppExe);

            Scan(entry).Single().Delete();

            Assert.AreEqual(1, entry.Deleted);
        }

        private static List<StartupEntryBase> Offered(params StartupEntryBase[] entries)
        {
            var target = new ApplicationUninstallerEntry { DisplayName = "Zq Startup", StartupEntries = entries };
            return new StartupJunk().FindJunk(target).Cast<StartupJunkNode>().Select(x => x.Entry).ToList();
        }

        [TestMethod]
        public void TaskWithOneActionOfTheApplication_IsOffered()
        {
            var entry = new FakeTaskEntry(@"\ZqStartup Updater", 1);

            CollectionAssert.AreEqual(new[] { entry }, Offered(entry));
        }

        [TestMethod]
        public void TaskWithAnActionThatIsNotOfTheApplication_IsNotOffered()
        {
            // Reproduction: a task with the actions "application" and "cmd.exe /c ver" was deleted with the application
            var entry = new FakeTaskEntry(@"\ZqStartup And More", 2);

            Assert.AreEqual(0, Offered(entry).Count);
        }

        [TestMethod]
        public void TaskWithAllActionsOfTheApplication_IsOffered()
        {
            var first = new FakeTaskEntry(@"\ZqStartup Two", 2);
            var second = new FakeTaskEntry(@"\zqstartup two", 2, @"C:\BcuFixtureApps\ZqStartup\helper.exe");

            CollectionAssert.AreEqual(new[] { first, second }, Offered(first, second));
        }

        [TestMethod]
        public void EntryThatIsAttachedTwoTimes_IsOneAction()
        {
            var entry = new FakeTaskEntry(@"\ZqStartup And More", 2);

            Assert.AreEqual(0, Offered(entry, entry).Count);
        }

        [TestMethod]
        public void ActionsOfTwoTasks_AreCountedForEachTask()
        {
            var whole = new FakeTaskEntry(@"\ZqStartup Updater", 1);
            var part = new FakeTaskEntry(@"\ZqStartup And More", 2);

            CollectionAssert.AreEqual(new[] { whole }, Offered(whole, part));
        }

        [TestMethod]
        [DataRow(@"C:\Windows\System32\cmd.exe")]
        [DataRow(@"C:\BcuFixtureApps\ZqStartup\powershell.exe")]
        [DataRow("")]
        public void TaskThatStartsASharedProgram_IsNotOffered(string program)
        {
            Assert.AreEqual(0, Offered(new FakeTaskEntry(@"\ZqStartup Script", 1, program)).Count);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        public void TaskWithoutAPath_IsNotOffered(string taskPath)
        {
            Assert.AreEqual(0, Offered(new FakeTaskEntry(taskPath, 1)).Count);
        }

        [TestMethod]
        public void EntryThatIsNotATask_IsOffered()
        {
            var entry = new FakeEntry(AppExe);

            CollectionAssert.AreEqual(new[] { entry }, Offered(entry));
        }
    }
}
