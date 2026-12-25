using System.Collections.Generic;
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

            public override bool Disabled { get; set; }

            public override void Delete()
            {
            }

            public override bool StillExists() => true;

            public override void CreateBackup(string backupPath)
            {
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
