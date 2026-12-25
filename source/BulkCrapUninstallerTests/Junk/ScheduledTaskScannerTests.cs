using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Misc;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The tests feed the scanner tasks that are built in code. The Task Scheduler and the registry are never opened.
    /// </summary>
    [TestClass]
    public class ScheduledTaskScannerTests
    {
        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        private static readonly string Windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        private static readonly string System32 = Path.Combine(Windows, "System32");
        private static readonly string AppDir = Path.Combine(ProgramFiles, "BcuTestSchedApp");
        private static readonly string AppExe = Path.Combine(AppDir, "updater.exe");
        private static readonly string UninstallerDir = Path.Combine(ProgramFiles, "BcuTestSchedSetup");
        private static readonly string OtherDir = Path.Combine(ProgramFiles, "BcuTestSchedOther");
        private static readonly string OtherExe = Path.Combine(OtherDir, "other.exe");

        private const string UninstallKey = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\";

        internal sealed class FakeScheduler : ITaskSchedulerSource
        {
            public Dictionary<string, string> Tasks { get; } = new(StringComparer.OrdinalIgnoreCase);
            public List<string> Deleted { get; } = [];
            public int ReadCount { get; private set; }

            public IReadOnlyList<ScheduledTaskData> ReadTasks()
            {
                ReadCount++;
                return Tasks.Select(x => new ScheduledTaskData(x.Key, x.Value)).ToList();
            }

            public string ReadTaskXml(string taskPath) => Tasks.TryGetValue(taskPath, out var xml) ? xml : null;

            public void DeleteTask(string taskPath)
            {
                Deleted.Add(taskPath);
                Tasks.Remove(taskPath);
            }
        }

        internal static string Exec(string command, string arguments = null, string workingDirectory = null)
        {
            var xml = "<Exec><Command>" + SecurityElement.Escape(command) + "</Command>";
            if (arguments != null) xml += "<Arguments>" + SecurityElement.Escape(arguments) + "</Arguments>";
            if (workingDirectory != null) xml += "<WorkingDirectory>" + SecurityElement.Escape(workingDirectory) + "</WorkingDirectory>";
            return xml + "</Exec>";
        }

        internal static string TaskXml(params string[] actions) =>
            "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
            "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
            "<RegistrationInfo><Author>Test</Author></RegistrationInfo><Triggers><LogonTrigger><Enabled>true</Enabled></LogonTrigger></Triggers>" +
            "<Actions Context=\"Author\">" + string.Concat(actions) + "</Actions></Task>";

        private static ScheduledTaskData Task(string path, params string[] actions) => new(path, TaskXml(actions));

        /// <summary>An application with a trusted install location and an uninstall key.</summary>
        private static ApplicationUninstallerEntry App(string location, string name = "BcuTestSchedApp") => new()
        {
            DisplayName = name,
            InstallLocation = location,
            RegistryPath = UninstallKey + name,
            // The uninstaller inside the folder is what makes the location trusted
            UninstallString = string.IsNullOrEmpty(location) ? null : "\"" + Path.Combine(location, "unins000.exe") + "\""
        };

        private sealed class Scan
        {
            public ApplicationUninstallerEntry Target { get; set; } = App(AppDir);
            public List<ApplicationUninstallerEntry> Others { get; } = [];
            /// <summary>The applications whose uninstall key exists.</summary>
            public HashSet<ApplicationUninstallerEntry> Present { get; } = [];
            public FakeScheduler Scheduler { get; } = new();

            public List<ScheduledTaskJunk> Find(params ScheduledTaskData[] tasks)
            {
                var scanner = new ScheduledTaskScanner { Scheduler = Scheduler, IsStillPresent = x => Present.Contains(x) };
                scanner.Setup(Others.Append(Target).ToList());
                return scanner.FindMatches(Target, tasks).Cast<ScheduledTaskJunk>().ToList();
            }
        }

        private static List<ScheduledTaskJunk> Find(params ScheduledTaskData[] tasks) => new Scan().Find(tasks);

        [TestMethod]
        public void TaskThatStartsAProgramOfTheUninstalledApplication_IsOffered()
        {
            var found = Find(Task(@"\BcuTest Updater", Exec(AppExe, "/silent")));

            Assert.AreEqual(@"\BcuTest Updater", found.Single().TaskPath);
        }

        [TestMethod]
        public void TaskInASubfolderOfTheLibrary_IsOffered()
        {
            var found = Find(Task(@"\BcuTestVendor\Updates\Check", Exec("\"" + AppExe + "\"")));

            Assert.AreEqual(@"\BcuTestVendor\Updates\Check", found.Single().TaskPath);
        }

        [TestMethod]
        public void ProgramInTheInstallLocation_KeyGone_IsVeryGood()
        {
            var junk = Find(Task(@"\BcuTestVendor\Check", Exec(AppExe))).Single();

            Assert.IsTrue(junk.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
            Assert.AreEqual(ConfidenceLevel.VeryGood, junk.Confidence.GetConfidence());
        }

        [TestMethod]
        public void ProgramInTheUninstallerFolderOnly_IsGoodAtMost()
        {
            var scan = new Scan
            {
                Target = new ApplicationUninstallerEntry
                {
                    DisplayName = "BcuTestSchedApp", RegistryPath = UninstallKey + "BcuTestSchedApp",
                    UninstallString = "\"" + Path.Combine(UninstallerDir, "setup.exe") + "\" /uninstall"
                }
            };

            var junk = scan.Find(Task(@"\BcuTestVendor\Check", Exec(Path.Combine(UninstallerDir, "helper.exe")))).Single();

            Assert.AreEqual(ConfidenceLevel.Good, junk.Confidence.GetConfidence());
        }

        [TestMethod]
        public void OneActionInTheInstallLocationAndOneInTheUninstallerFolder_IsGoodAtMost()
        {
            // The uninstaller is outside of the install location. The folder is named like the product, which is its proof
            var scan = new Scan();
            scan.Target.UninstallString = "\"" + Path.Combine(UninstallerDir, "setup.exe") + "\"";

            var junk = scan.Find(Task(@"\BcuTestVendor\Check", Exec(AppExe), Exec(Path.Combine(UninstallerDir, "helper.exe")))).Single();

            Assert.AreEqual(ConfidenceLevel.Good, junk.Confidence.GetConfidence());
            Assert.AreEqual(ConfidenceLevel.VeryGood, scan.Find(Task(@"\BcuTestVendor\Own", Exec(AppExe))).Single().Confidence.GetConfidence());
        }

        [TestMethod]
        public void ApplicationThatIsStillInstalled_OffersNothing()
        {
            var scan = new Scan();
            scan.Present.Add(scan.Target);

            Assert.AreEqual(0, scan.Find(Task(@"\BcuTest Updater", Exec(AppExe))).Count);
        }

        [TestMethod]
        public void ApplicationThatIsStillInstalled_DoesNotReadTheLibrary()
        {
            var scan = new Scan();
            scan.Present.Add(scan.Target);
            scan.Scheduler.Tasks[@"\BcuTest Updater"] = TaskXml(Exec(AppExe));
            var scanner = new ScheduledTaskScanner { Scheduler = scan.Scheduler, IsStillPresent = x => scan.Present.Contains(x) };
            scanner.Setup([scan.Target]);

            Assert.AreEqual(0, scanner.FindJunk(scan.Target).Count());
            Assert.AreEqual(0, scan.Scheduler.ReadCount);
        }

        [TestMethod]
        public void FindJunk_ReadsTheLibraryOnceForAllTargets()
        {
            var scheduler = new FakeScheduler();
            scheduler.Tasks[@"\BcuTestVendor\Check"] = TaskXml(Exec(AppExe));
            var first = App(AppDir);
            var second = App(OtherDir, "BcuTestSchedOther");
            var scanner = new ScheduledTaskScanner { Scheduler = scheduler, IsStillPresent = _ => false };
            scanner.Setup([first, second]);

            Assert.AreEqual(1, scanner.FindJunk(first).Count());
            Assert.AreEqual(0, scanner.FindJunk(second).Count());
            Assert.AreEqual(1, scheduler.ReadCount);
        }

        [TestMethod]
        public void ApplicationWithoutAnUninstallKey_OffersNothing()
        {
            // An entry that the registry cannot confirm as removed counts as installed
            var target = App(AppDir);
            target.RegistryPath = null;
            var scanner = new ScheduledTaskScanner { Scheduler = new FakeScheduler() };
            scanner.Setup([target]);

            Assert.AreEqual(0, scanner.FindMatches(target, [Task(@"\BcuTest Updater", Exec(AppExe))]).Count());
        }

        [TestMethod]
        [DataRow("cmd.exe")]
        [DataRow("powershell.exe")]
        [DataRow("pwsh.exe")]
        [DataRow("rundll32.exe")]
        [DataRow("wscript.exe")]
        [DataRow("cscript.exe")]
        [DataRow("msiexec.exe")]
        [DataRow("explorer.exe")]
        [DataRow("schtasks.exe")]
        [DataRow("mshta.exe")]
        [DataRow("regsvr32.exe")]
        public void SharedSystemProgramWithAnApplicationPathAsArgument_IsNeverOffered(string program)
        {
            var arguments = "/c \"" + AppExe + "\"";

            Assert.AreEqual(0, Find(Task(@"\A", Exec(Path.Combine(System32, program), arguments, AppDir))).Count, "full path");
            Assert.AreEqual(0, Find(Task(@"\B", Exec(program, arguments, AppDir))).Count, "name only");
            Assert.AreEqual(0, Find(Task(@"\C", Exec(Path.GetFileNameWithoutExtension(program), arguments, AppDir))).Count, "no extension");
            Assert.AreEqual(0, Find(Task(@"\D", Exec(@"%SystemRoot%\System32\" + program, arguments, AppDir))).Count, "variable");
            Assert.AreEqual(0, Find(Task(@"\E", Exec(Path.Combine(AppDir, program), arguments))).Count, "copy in the install location");
        }

        [TestMethod]
        public void AnyProgramInTheWindowsDirectory_IsNeverOffered()
        {
            Assert.AreEqual(0, Find(Task(@"\A", Exec(Path.Combine(System32, "bcutest-tool.exe"), "\"" + AppExe + "\"", AppDir))).Count);
        }

        [TestMethod]
        public void TaskWithOneSharedProgramAction_IsNotOffered()
        {
            Assert.AreEqual(0, Find(Task(@"\A", Exec(AppExe), Exec(Path.Combine(System32, "cmd.exe"), "/c echo"))).Count);
        }

        [TestMethod]
        [DataRow(@"\Microsoft\Windows\BcuTest\Check")]
        [DataRow(@"\Microsoft\Windows\Check")]
        [DataRow(@"\microsoft\WINDOWS\Sub\Deeper\Check")]
        [DataRow(@"Microsoft\Windows\Check")]
        [DataRow(@"\Microsoft\Windows\..\Check")]
        [DataRow(@"\")]
        [DataRow("")]
        public void TaskOfWindows_IsNeverOffered(string taskPath)
        {
            Assert.AreEqual(0, Find(Task(taskPath, Exec(AppExe))).Count);
        }

        [TestMethod]
        public void TaskInAnotherMicrosoftFolder_IsOffered()
        {
            Assert.AreEqual(1, Find(Task(@"\Microsoft\BcuTestProduct\Check", Exec(AppExe))).Count);
        }

        [TestMethod]
        public void TaskOfAnotherProgram_IsNotOffered()
        {
            Assert.AreEqual(0, Find(Task(@"\Other", Exec(OtherExe))).Count);
        }

        [TestMethod]
        public void TaskWithAnActionOfAnotherProgram_IsNotOffered()
        {
            Assert.AreEqual(0, Find(Task(@"\Mixed", Exec(AppExe), Exec(OtherExe))).Count);
        }

        [TestMethod]
        public void ProgramInsideTheLocationOfAnotherInstalledApplication_IsNotOffered()
        {
            var nested = Path.Combine(AppDir, "Plugin");
            var scan = new Scan();
            var plugin = App(nested, "BcuTestSchedPlugin");
            scan.Others.Add(plugin);
            scan.Present.Add(plugin);

            Assert.AreEqual(0, scan.Find(Task(@"\Plugin", Exec(Path.Combine(nested, "plugin.exe")))).Count);
        }

        [TestMethod]
        public void WorkingDirectoryInsideTheLocationOfAnotherInstalledApplication_IsNotOffered()
        {
            var scan = new Scan();
            var other = App(OtherDir, "BcuTestSchedOther");
            scan.Others.Add(other);
            scan.Present.Add(other);

            Assert.AreEqual(0, scan.Find(Task(@"\Shared", Exec(AppExe, null, OtherDir))).Count);
        }

        [TestMethod]
        public void ProgramInsideTheLocationOfAnotherApplicationThatIsAlsoUninstalled_IsOffered()
        {
            var nested = Path.Combine(AppDir, "Plugin");
            var scan = new Scan();
            scan.Others.Add(App(nested, "BcuTestSchedPlugin"));

            Assert.AreEqual(1, scan.Find(Task(@"\Plugin", Exec(Path.Combine(nested, "plugin.exe")))).Count);
        }

        [TestMethod]
        public void FolderWithTheSameNamePrefix_IsNotOffered()
        {
            Assert.AreEqual(0, Find(Task(@"\A", Exec(Path.Combine(AppDir + "2", "updater.exe")))).Count);
        }

        [TestMethod]
        public void PathThatLeavesTheInstallLocation_IsNotOffered()
        {
            Assert.AreEqual(0, Find(Task(@"\A", Exec(Path.Combine(AppDir, "..", "BcuTestSchedOther", "other.exe")))).Count);
        }

        [TestMethod]
        public void RelativeProgramWithoutAWorkingDirectoryOfTheApplication_IsNotOffered()
        {
            Assert.AreEqual(0, Find(Task(@"\A", Exec("updater.exe"))).Count);
            Assert.AreEqual(0, Find(Task(@"\B", Exec("updater.exe", null, OtherDir))).Count);
        }

        [TestMethod]
        public void OnlyTheWorkingDirectoryInTheInstallLocation_IsQuestionable()
        {
            var junk = Find(Task(@"\Elsewhere", Exec(Path.Combine(ProgramFiles, "BcuTestSchedUnknown", "tool.exe"), null, AppDir))).Single();

            Assert.IsFalse(junk.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
            Assert.AreEqual(ConfidenceLevel.Questionable, junk.Confidence.GetConfidence());
        }

        [TestMethod]
        [DataRow("updater.exe")]
        [DataRow("notepad.exe")]
        [DataRow("notepad")]
        [DataRow(@"bin\tool.exe")]
        [DataRow(@"%LOCALAPPDATA%\BcuTestSchedUnknown\tool.exe")]
        public void WorkingDirectoryMatchWithAProgramThatHasNoKnownFullPath_IsNotOffered(string command)
        {
            // The Task Scheduler looks for such a program in the system folders and in the search path
            Assert.AreEqual(0, Find(Task(@"\A", Exec(command, null, AppDir))).Count);
        }

        [TestMethod]
        public void WorkingDirectoryMatchWithAProgramOfWindows_IsNotOffered()
        {
            Assert.AreEqual(0, Find(Task(@"\A", Exec(Path.Combine(Windows, "notepad.exe"), null, AppDir))).Count);
            Assert.AreEqual(0, Find(Task(@"\B", Exec(Path.Combine(System32, "bcutest-tool.exe"), null, AppDir))).Count);
            Assert.AreEqual(0, Find(Task(@"\C", Exec(Path.Combine(Windows, "SysWOW64", "bcutest-tool.exe"), null, AppDir))).Count);
            Assert.AreEqual(0, Find(Task(@"\D", Exec(@"%SystemRoot%\bcutest-tool.exe", null, AppDir))).Count);
            Assert.AreEqual(0, Find(Task(@"\E", Exec(Path.Combine(ProgramFiles, "BcuTestSchedUnknown", "powershell.exe"), null, AppDir))).Count);
        }

        [TestMethod]
        public void WorkingDirectoryMatchWithAProgramOfAnotherInstalledApplication_IsNotOffered()
        {
            var scan = new Scan();
            var other = App(OtherDir, "BcuTestSchedOther");
            scan.Others.Add(other);
            scan.Present.Add(other);

            Assert.AreEqual(0, scan.Find(Task(@"\A", Exec(OtherExe, null, AppDir))).Count);
        }

        [TestMethod]
        [DataRow(@"%LOCALAPPDATA%\BcuTestSchedApp\updater.exe")]
        [DataRow(@"%AppData%\BcuTestSchedApp\updater.exe")]
        [DataRow(@"%USERPROFILE%\BcuTestSchedApp\updater.exe")]
        [DataRow(@"%BcuTestNoSuchVariable%\updater.exe")]
        public void ProgramWithAPerUserOrUnknownVariable_IsNotOffered(string command)
        {
            var location = Path.GetDirectoryName(Environment.ExpandEnvironmentVariables(command));
            var scan = new Scan { Target = App(location) };

            Assert.AreEqual(0, scan.Find(Task(@"\A", Exec(command))).Count);
        }

        [TestMethod]
        public void ProgramWithAMachineVariable_IsOffered()
        {
            Assert.AreEqual(1, Find(Task(@"\A", Exec(@"%ProgramFiles%\BcuTestSchedApp\updater.exe"))).Count);
        }

        [TestMethod]
        public void TaskWithAnActionThatIsNotACommandLine_IsNotOffered()
        {
            const string handler = "<ComHandler><ClassId>{11111111-2222-3333-4444-555555555555}</ClassId></ComHandler>";

            Assert.AreEqual(0, Find(Task(@"\Handler", handler)).Count);
            Assert.AreEqual(0, Find(Task(@"\Mixed", Exec(AppExe), handler)).Count);
        }

        [TestMethod]
        public void TaskWithoutActionsOrWithBrokenXml_IsNotOffered()
        {
            Assert.AreEqual(0, Find(Task(@"\NoActions")).Count);
            Assert.AreEqual(0, Find(new ScheduledTaskData(@"\Broken", "<Task><Actions>")).Count);
            Assert.AreEqual(0, Find(new ScheduledTaskData(@"\Empty", null)).Count);
            Assert.AreEqual(0, Find(new ScheduledTaskData(@"\NotATask", "<Other><Actions>" + Exec(AppExe) + "</Actions></Other>")).Count);
        }

        [TestMethod]
        public void TargetWithoutATrustedLocation_OffersNothing()
        {
            var target = new ApplicationUninstallerEntry
            {
                DisplayName = "Test", InstallLocation = AppDir, RegistryPath = UninstallKey + "Test"
            };

            Assert.AreEqual(0, new Scan { Target = target }.Find(Task(@"\A", Exec(AppExe))).Count);
        }

        [TestMethod]
        public void TargetInTheWindowsDirectory_OffersNothing()
        {
            var location = Path.Combine(Windows, "BcuTestSchedApp");

            Assert.AreEqual(0, new Scan { Target = App(location) }.Find(Task(@"\A", Exec(Path.Combine(location, "updater.exe")))).Count);
        }

        [TestMethod]
        public void TargetAtADriveRootOrAProgramFolder_OffersNothing()
        {
            var root = Path.GetPathRoot(ProgramFiles);

            Assert.AreEqual(0, new Scan { Target = App(root) }.Find(Task(@"\A", Exec(Path.Combine(root, "updater.exe")))).Count);
            Assert.AreEqual(0, new Scan { Target = App(ProgramFiles) }.Find(Task(@"\B", Exec(AppExe))).Count);
        }

        [TestMethod]
        public void UninstallerInASystemFolder_ConnectsNothing()
        {
            var target = new ApplicationUninstallerEntry
            {
                DisplayName = "BcuTestMsi", RegistryPath = UninstallKey + "{11111111-2222-3333-4444-555555555555}",
                UninstallString = "\"" + Path.Combine(System32, "MsiExec.exe") + "\" /X{11111111-2222-3333-4444-555555555555}"
            };

            Assert.AreEqual(0, new Scan { Target = target }.Find(Task(@"\A", Exec(Path.Combine(System32, "bcutest.exe")))).Count);
        }

        [TestMethod]
        public void UninstallerFolderThatAnotherApplicationUses_ConnectsNothing()
        {
            var scan = new Scan
            {
                Target = new ApplicationUninstallerEntry
                {
                    DisplayName = "BcuTestSchedApp", RegistryPath = UninstallKey + "BcuTestSchedApp",
                    UninstallString = "\"" + Path.Combine(UninstallerDir, "setup.exe") + "\" /uninstall app"
                }
            };
            scan.Others.Add(new ApplicationUninstallerEntry
            {
                DisplayName = "BcuTestSchedSuite", RegistryPath = UninstallKey + "BcuTestSchedSuite",
                UninstallString = "\"" + Path.Combine(UninstallerDir, "setup.exe") + "\" /uninstall suite"
            });

            Assert.AreEqual(0, scan.Find(Task(@"\A", Exec(Path.Combine(UninstallerDir, "helper.exe")))).Count);
        }
    }
}
