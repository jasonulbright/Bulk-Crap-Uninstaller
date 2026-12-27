using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BCU_console;
using BulkCrapUninstallerTests.Junk;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Finders.Misc;
using UninstallTools.Startup;
using UninstallTools.Startup.Task;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    /// A dry run of "uninstall /J" lists the leftovers that the real run deletes. The applications of a dry run
    /// are still installed, the applications of a real run are gone. The Task Scheduler and the registry are
    /// never opened: the tasks, the startup entries and the answer "is the uninstall key present" are made in code.
    /// </summary>
    [TestClass]
    public class ConsoleDryRunLeftoverTests
    {
        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        private static readonly string AppDir = Path.Combine(ProgramFiles, "BcuTestDryRunApp");
        private static readonly string AppExe = Path.Combine(AppDir, "BcuTestDryRunApp.exe");
        private static readonly string PluginDir = Path.Combine(ProgramFiles, "BcuTestDryRunPlugin");
        private static readonly string PluginExe = Path.Combine(PluginDir, "plugin.exe");
        private static readonly string OtherDir = Path.Combine(ProgramFiles, "BcuTestDryRunOther");
        private static readonly string OtherExe = Path.Combine(OtherDir, "other.exe");

        private const string UninstallKey = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\";
        private const string RootTask = @"\BcuTestDryRunApp Root";
        private const string SubfolderTask = @"\BcuTestDryRunVendor\Updates\Check";
        private const string OtherTask = @"\BcuTestDryRunOther\Check";

        private sealed class FakeTaskEntry : StartupEntryBase, ITaskStartupEntry
        {
            private readonly ScheduledTaskScannerTests.FakeScheduler _scheduler;

            public FakeTaskEntry(ScheduledTaskScannerTests.FakeScheduler scheduler, string taskPath, string program)
            {
                _scheduler = scheduler;
                TaskPath = taskPath;
                ProgramName = Path.GetFileNameWithoutExtension(program);
                Command = "\"" + program + "\"";
                CommandFilePath = program;
            }

            public string TaskPath { get; }
            public int TaskActionCount => 1;
            public string ReadCurrentTaskXml() => _scheduler.ReadTaskXml(TaskPath);

            public override bool Disabled { get; set; }
            public override void Delete() => _scheduler.DeleteTask(TaskPath);
            public override bool StillExists() => _scheduler.ReadTaskXml(TaskPath) != null;
            public override void CreateBackup(string backupPath) { }
        }

        private static ApplicationUninstallerEntry App(string location, string name) => new()
        {
            DisplayName = name,
            InstallLocation = location,
            RegistryPath = UninstallKey + name,
            // The uninstaller inside the folder is what makes the location trusted
            UninstallString = "\"" + Path.Combine(location, "unins000.exe") + "\""
        };

        /// <summary>One computer: an application to uninstall with a root-folder task and a subfolder task, and another application.</summary>
        private sealed class Machine
        {
            public ScheduledTaskScannerTests.FakeScheduler Scheduler { get; } = new();
            public ApplicationUninstallerEntry Target { get; } = App(AppDir, "BcuTestDryRunApp");
            public ApplicationUninstallerEntry Other { get; } = App(OtherDir, "BcuTestDryRunOther");
            public List<ApplicationUninstallerEntry> MoreTargets { get; } = [];

            public Machine()
            {
                Scheduler.Tasks[RootTask] = ScheduledTaskScannerTests.TaskXml(ScheduledTaskScannerTests.Exec(AppExe, "/startup"));
                Scheduler.Tasks[SubfolderTask] = ScheduledTaskScannerTests.TaskXml(ScheduledTaskScannerTests.Exec(AppExe, "/check"));
                Scheduler.Tasks[OtherTask] = ScheduledTaskScannerTests.TaskXml(ScheduledTaskScannerTests.Exec(OtherExe));
                // The scan for installed applications attaches a task of the root folder as a startup entry
                Target.StartupEntries = [new FakeTaskEntry(Scheduler, RootTask, AppExe)];
            }

            /// <summary>The leftover part of "uninstall /J=VeryGood", with or without /N.</summary>
            public List<JunkItemReport> Uninstall(bool dryRun)
            {
                var removed = MoreTargets.Prepend(Target).ToList();
                var installed = removed.Append(Other).ToList();
                // A real run removed the uninstall keys of its applications. A dry run removed nothing
                var present = dryRun ? installed.ToHashSet() : [Other];

                var scanners = new List<IJunkCreator>
                {
                    new StartupJunk(),
                    new ScheduledTaskScanner
                    {
                        Scheduler = Scheduler, IsStillPresent = x => present.Contains(x),
                        ScanningUser = ScheduledTaskScannerTests.ScanningUser
                    }
                };

                var found = JunkExecutor.FindLeftoversOfUninstall(removed, installed, dryRun, scanners);
                var options = new JunkRunOptions
                {
                    MinimumLevel = ConfidenceLevel.VeryGood, DryRun = dryRun, Backup = false,
                    Installed = installed.Where(x => !removed.Contains(x)).ToList()
                };
                return JunkExecutor.Run(found, options, () => false, out _);
            }
        }

        private static string[] Names(IEnumerable<JunkItemReport> items) =>
            items.Select(x => x.Type + " | " + x.Item).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        [TestMethod]
        public void DryRun_ListsTheRootFolderTaskAndTheSubfolderTask_ThatTheRealRunDeletes()
        {
            // Reproduction: "uninstall /N /J=VeryGood" listed the root-folder task only. The real run also deleted the subfolder task
            var dryMachine = new Machine();
            var dry = dryMachine.Uninstall(dryRun: true);
            var realMachine = new Machine();
            var real = realMachine.Uninstall(dryRun: false);

            CollectionAssert.AreEqual(Names(real), Names(dry));
            Assert.AreEqual(2, dry.Count, string.Join("; ", Names(dry)));
            Assert.AreEqual("ScheduledTaskJunk", dry.Single(x => x.Item == "Task Scheduler" + SubfolderTask).Type);
            Assert.AreEqual(1, dry.Count(x => x.Type == "StartupJunkNode"));

            Assert.IsTrue(dry.All(x => x.Status == JunkStatus.WouldDelete), string.Join("; ", dry.Select(x => x.Status + " " + x.Error)));
            Assert.IsTrue(real.All(x => x.Status == JunkStatus.Deleted), string.Join("; ", real.Select(x => x.Status + " " + x.Error)));
        }

        [TestMethod]
        public void DryRun_DeletesNothing_AndTheRealRunDeletesOnlyTheTasksOfTheApplication()
        {
            var dryMachine = new Machine();
            dryMachine.Uninstall(dryRun: true);
            var realMachine = new Machine();
            realMachine.Uninstall(dryRun: false);

            Assert.AreEqual(0, dryMachine.Scheduler.Deleted.Count);
            Assert.AreEqual(3, dryMachine.Scheduler.Tasks.Count);
            CollectionAssert.AreEquivalent(new[] { RootTask, SubfolderTask }, realMachine.Scheduler.Deleted);
            CollectionAssert.AreEquivalent(new[] { OtherTask }, realMachine.Scheduler.Tasks.Keys.ToArray());
        }

        [TestMethod]
        public void DryRun_TaskOfAnApplicationThatStays_IsNotListed()
        {
            var dry = new Machine().Uninstall(dryRun: true);

            Assert.IsFalse(dry.Any(x => x.Item.Contains(OtherTask, StringComparison.OrdinalIgnoreCase)));
        }

        [TestMethod]
        public void DryRun_TwoApplications_TaskThatStartsProgramsOfBoth_IsListedAsInTheRealRun()
        {
            // Each application is "another application" in the scan of the other one. After the real run both are gone
            const string sharedTask = @"\BcuTestDryRunVendor\Both";
            Machine Build()
            {
                var machine = new Machine();
                machine.MoreTargets.Add(App(PluginDir, "BcuTestDryRunPlugin"));
                machine.Scheduler.Tasks[sharedTask] = ScheduledTaskScannerTests.TaskXml(
                    ScheduledTaskScannerTests.Exec(AppExe, null, PluginDir));
                return machine;
            }

            var dry = Build().Uninstall(dryRun: true);
            var real = Build().Uninstall(dryRun: false);

            CollectionAssert.AreEqual(Names(real), Names(dry));
            Assert.IsTrue(real.Any(x => x.Item == "Task Scheduler" + sharedTask), string.Join("; ", Names(real)));
            Assert.IsTrue(dry.All(x => x.Status == JunkStatus.WouldDelete));
        }

        [TestMethod]
        public void RealRunPath_ApplicationThatIsStillInstalled_OffersNoSubfolderTask()
        {
            // The statement "the targets are not installed" is made for a dry run only. A real run whose
            // application kept its uninstall key offers no task of it from a subfolder
            var machine = new Machine();
            var installed = new List<ApplicationUninstallerEntry> { machine.Target, machine.Other };
            var scanners = new List<IJunkCreator>
            {
                new ScheduledTaskScanner { Scheduler = machine.Scheduler, IsStillPresent = _ => true, ScanningUser = ScheduledTaskScannerTests.ScanningUser }
            };

            var found = JunkExecutor.FindLeftoversOfUninstall([machine.Target], installed, false, scanners);

            Assert.AreEqual(0, found.Count);
        }
    }
}
