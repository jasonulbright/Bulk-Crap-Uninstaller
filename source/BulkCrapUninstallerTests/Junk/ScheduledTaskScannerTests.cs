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

        internal const string ScanningUserSid = "S-1-5-21-1111111111-2222222222-3333333333-1001";
        internal const string ScanningUserName = @"BCUTEST\scanner";
        internal const string OtherUserSid = "S-1-5-21-1111111111-2222222222-3333333333-1002";
        internal const string SystemSid = "S-1-5-18";

        /// <summary>The user that runs the scan in these tests. "scanner" is another spelling of its account name.</summary>
        internal static readonly TaskUserIdentity ScanningUser = new(ScanningUserSid, ScanningUserName,
            name => name.Equals("scanner", StringComparison.OrdinalIgnoreCase) ? ScanningUserSid : null);

        /// <summary>A task with one principal, as the Task Scheduler returns it.</summary>
        /// <param name="principal">The content of the Principal element, for example a UserId element.</param>
        internal static string TaskXmlWithPrincipal(string principal, params string[] actions) =>
            TaskXml(actions).Replace("<Actions ", "<Principals><Principal id=\"Author\">" + principal + "</Principal></Principals><Actions ");

        internal static string UserId(string userId) => "<UserId>" + SecurityElement.Escape(userId) + "</UserId><LogonType>InteractiveToken</LogonType>";

        private static ScheduledTaskData Task(string path, params string[] actions) => new(path, TaskXml(actions));

        private static ScheduledTaskData TaskAs(string path, string principal, params string[] actions) =>
            new(path, TaskXmlWithPrincipal(principal, actions));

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
            public bool TargetsAreNotInstalled { get; set; }

            public List<ScheduledTaskJunk> Find(params ScheduledTaskData[] tasks)
            {
                var scanner = new ScheduledTaskScanner
                {
                    Scheduler = Scheduler, IsStillPresent = x => Present.Contains(x), ScanningUser = ScanningUser,
                    TargetsAreNotInstalled = TargetsAreNotInstalled
                };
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

        // --- the account that runs the task

        private static readonly string LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        private static readonly string UserAppDir = Path.Combine(LocalAppData, "BcuTestSchedUserApp");
        private const string UserAppCommand = @"%LOCALAPPDATA%\BcuTestSchedUserApp\app.exe";

        private static Scan UserAppScan() => new() { Target = App(UserAppDir, "BcuTestSchedUserApp") };

        [TestMethod]
        [DataRow(ScanningUserSid)]
        [DataRow(ScanningUserName)]
        [DataRow(@"bcutest\SCANNER")]
        [DataRow("scanner")]
        public void PerUserVariable_TaskOfTheScanningUserInASubfolder_IsOffered(string userId)
        {
            // Reproduction: \Folder\Task with %LOCALAPPDATA%\app\app.exe was not offered, the same task with the full path was
            var found = UserAppScan().Find(TaskAs(@"\BcuTestVendor\Check", UserId(userId), Exec(UserAppCommand, "--update")));

            var junk = found.Single();
            Assert.AreEqual(Path.Combine(UserAppDir, "app.exe"), junk.Actions.Single().ProgramPath);
            Assert.AreEqual(ConfidenceLevel.VeryGood, junk.Confidence.GetConfidence());
        }

        [TestMethod]
        public void PerUserVariable_QuotedCommandAndWorkingDirectory_AreExpandedForTheScanningUser()
        {
            var found = UserAppScan().Find(TaskAs(@"\BcuTestVendor\Check", UserId(ScanningUserSid),
                Exec("\"" + UserAppCommand + "\"", null, @"%LOCALAPPDATA%\BcuTestSchedUserApp")));

            Assert.AreEqual(UserAppDir, found.Single().Actions.Single().WorkingDirectory);
        }

        [TestMethod]
        [DataRow("<UserId>" + SystemSid + "</UserId>")]
        [DataRow("<UserId>SYSTEM</UserId>")]
        [DataRow(@"<UserId>NT AUTHORITY\SYSTEM</UserId>")]
        [DataRow("<UserId>S-1-5-19</UserId>")]
        [DataRow("<UserId>" + OtherUserSid + "</UserId>")]
        [DataRow(@"<UserId>BCUTEST\other</UserId>")]
        [DataRow("<GroupId>S-1-5-32-545</GroupId>")]
        [DataRow("<GroupId>" + ScanningUserSid + "</GroupId>")]
        [DataRow("<UserId></UserId>")]
        [DataRow("")]
        public void PerUserVariable_TaskOfAnotherAccount_IsNotOffered(string principal)
        {
            // Reproduction: a task of SYSTEM with %LOCALAPPDATA%\app\app.exe was deleted as a leftover of the
            // application of the scanning user. For SYSTEM the variable names the system profile
            var found = UserAppScan().Find(
                TaskAs(@"\BcuTest System", principal, Exec(UserAppCommand)),
                TaskAs(@"\BcuTestVendor\System", principal, Exec(UserAppCommand)));

            Assert.AreEqual(0, found.Count);
        }

        [TestMethod]
        public void PerUserVariable_TaskWithoutAPrincipal_IsNotOffered()
        {
            Assert.AreEqual(0, UserAppScan().Find(Task(@"\BcuTestVendor\Check", Exec(UserAppCommand))).Count);
        }

        [TestMethod]
        public void PerUserVariable_FolderOfAnotherApplicationOfTheUser_IsNotOffered()
        {
            var found = UserAppScan().Find(TaskAs(@"\BcuTestVendor\Check", UserId(ScanningUserSid),
                Exec(@"%LOCALAPPDATA%\BcuTestSchedDecoy\other.exe")));

            Assert.AreEqual(0, found.Count);
        }

        [TestMethod]
        public void FullPath_TaskOfSystem_IsStillOffered()
        {
            // A full path names the same file for every account
            var found = Find(TaskAs(@"\BcuTestVendor\Check", UserId(SystemSid), Exec(AppExe)));

            Assert.AreEqual(1, found.Count);
        }

        [TestMethod]
        public void RunsAsUser_TwoPrincipals_TheOneOfTheActionsDecides()
        {
            const string principals = "<Principals><Principal id=\"Other\"><UserId>" + SystemSid + "</UserId></Principal>" +
                                      "<Principal id=\"Author\"><UserId>" + ScanningUserSid + "</UserId></Principal></Principals>";
            var ofUser = TaskXml(Exec(UserAppCommand)).Replace("<Actions ", principals + "<Actions ");
            var ofSystem = ofUser.Replace("Context=\"Author\"", "Context=\"Other\"");
            var noContext = ofUser.Replace(" Context=\"Author\"", string.Empty);

            Assert.IsTrue(ScheduledTaskRules.RunsAsUser(ofUser, ScanningUser));
            Assert.IsFalse(ScheduledTaskRules.RunsAsUser(ofSystem, ScanningUser));
            Assert.IsFalse(ScheduledTaskRules.RunsAsUser(noContext, ScanningUser));
            Assert.IsFalse(ScheduledTaskRules.RunsAsUser("not xml", ScanningUser));
            Assert.IsFalse(ScheduledTaskRules.RunsAsUser(ofUser, new TaskUserIdentity(null, null)));
        }

        // --- a target that the caller made from a name and a folder

        [TestMethod]
        public void TargetWithoutRegistryKey_CountsAsInstalled_UnlessTheCallerStatesThatItIsNot()
        {
            // Reproduction: "junk scan --app-name X --app-location <folder>" listed no task that starts a program in the folder
            var gone = Path.Combine(ProgramFiles, "BcuTestSchedGone");
            var target = new ApplicationUninstallerEntry { DisplayName = "BcuTestSchedGone", InstallLocation = gone, IsRegistered = false };
            var tasks = new[]
            {
                Task(@"\BcuTestGone Root", Exec(Path.Combine(gone, "app.exe"))),
                Task(@"\BcuTestVendor\Gone", Exec(Path.Combine(gone, @"bin\helper.exe"), "/run")),
                Task(@"\BcuTestVendor\Elsewhere", Exec(OtherExe)),
                Task(@"\BcuTestVendor\Mixed", Exec(Path.Combine(gone, "app.exe")), Exec(Path.Combine(System32, "cmd.exe"), "/c ver"))
            };

            // The registry is not asked for a target without a key: it counts as present
            var asInstalled = new Scan { Target = target };
            asInstalled.Present.Add(target);
            Assert.AreEqual(0, asInstalled.Find(tasks).Count);

            var stated = new Scan { Target = target, TargetsAreNotInstalled = true };
            stated.Present.Add(target);
            var found = stated.Find(tasks);

            CollectionAssert.AreEquivalent(new[] { @"\BcuTestGone Root", @"\BcuTestVendor\Gone" }, found.Select(x => x.TaskPath).ToArray());
        }

        [TestMethod]
        public void TargetsAreNotInstalled_FolderOfAnInstalledApplication_IsStillNotOffered()
        {
            var gone = Path.Combine(ProgramFiles, "BcuTestSchedGone");
            var target = new ApplicationUninstallerEntry { DisplayName = "BcuTestSchedGone", InstallLocation = gone, IsRegistered = false };
            var scan = new Scan { Target = target, TargetsAreNotInstalled = true };
            scan.Present.Add(target);
            var other = App(Path.Combine(gone, "Plugin"), "BcuTestSchedPlugin");
            scan.Others.Add(other);
            scan.Present.Add(other);

            Assert.AreEqual(0, scan.Find(Task(@"\A", Exec(Path.Combine(gone, @"Plugin\plugin.exe")))).Count);
        }

        [TestMethod]
        public void MarkTargetsAsNotInstalled_SetsTheScheduledTaskScanner()
        {
            var scanner = new ScheduledTaskScanner();

            JunkManager.MarkTargetsAsNotInstalled([scanner], true);
            Assert.IsTrue(scanner.TargetsAreNotInstalled);

            JunkManager.MarkTargetsAsNotInstalled([scanner], false);
            Assert.IsFalse(scanner.TargetsAreNotInstalled);
        }

        [TestMethod]
        public void MarkTargetsAsNotInstalled_SetsEveryScannerThatAsksWhetherTheTargetIsInstalled()
        {
            var target = App(AppDir);
            var scanners = new List<UninstallTools.Junk.Finders.JunkCreatorBase>
            {
                new ScheduledTaskScanner(), new UninstallTools.Junk.Finders.Drive.SpecificUninstallerKindScanner(),
                new UninstallTools.Junk.Finders.Drive.InstallLocationScanner()
            };

            JunkManager.MarkTargetsAsNotInstalled(scanners, true, [target]);
            Assert.IsTrue(scanners.All(x => x.TargetsAreNotInstalled && x.TargetsOfScan.Single() == target));

            JunkManager.MarkTargetsAsNotInstalled(scanners, false, [target]);
            Assert.IsTrue(scanners.All(x => !x.TargetsAreNotInstalled && x.TargetsOfScan == null));
        }

        [TestMethod]
        public void TargetsAreNotInstalled_ProgramInTheFolderOfAnotherTargetOfTheScan_IsOffered()
        {
            // Both applications are uninstalled in the same run. The other one is still installed only in a dry run
            var other = App(OtherDir, "BcuTestSchedOther");
            var task = Task(@"\BcuTestVendor\Both", Exec(AppExe, null, OtherDir));
            ScheduledTaskScanner Scanner(params ApplicationUninstallerEntry[] targetsOfScan)
            {
                var scanner = new ScheduledTaskScanner
                {
                    Scheduler = new FakeScheduler(), IsStillPresent = _ => true, ScanningUser = ScanningUser,
                    TargetsAreNotInstalled = true, TargetsOfScan = targetsOfScan
                };
                scanner.Setup([other]);
                return scanner;
            }
            var target = App(AppDir);

            Assert.AreEqual(1, Scanner(target, other).FindMatches(target, [task]).Count());
            // An application that is not a target of the scan is still asked, and it is installed
            Assert.AreEqual(0, Scanner(target).FindMatches(target, [task]).Count());
        }
    }
}
