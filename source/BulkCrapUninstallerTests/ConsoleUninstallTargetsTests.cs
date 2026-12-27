using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleUninstallTargetsTests
    {
        private static ApplicationUninstallerEntry App(string name, bool isValid = true, bool isProtected = false) => new()
        {
            DisplayName = name,
            UninstallString = "cmd /c exit 0",
            IsValid = isValid,
            IsProtected = isProtected,
            UninstallerKind = UninstallerType.Unknown
        };

        [TestMethod]
        public void InitialStatus_ValidApplication_Waits()
        {
            Assert.AreEqual(UninstallStatus.Waiting, UninstallTargets.InitialStatus(App("a"), false));
        }

        [TestMethod]
        public void InitialStatus_ProtectedApplication_IsProtected()
        {
            Assert.AreEqual(UninstallStatus.Protected, UninstallTargets.InitialStatus(App("a", isProtected: true), false));
        }

        [TestMethod]
        public void InitialStatus_InvalidApplication_IsInvalid_EvenWhenProtectionIsOff()
        {
            Assert.AreEqual(UninstallStatus.Invalid, UninstallTargets.InitialStatus(App("a", isValid: false), false));
            Assert.AreEqual(UninstallStatus.Invalid, UninstallTargets.InitialStatus(App("a", isValid: false, isProtected: true), true));
        }

        [TestMethod]
        public void InitialStatus_ProtectedApplication_WithIncludeProtected_Waits()
        {
            Assert.AreEqual(UninstallStatus.Waiting, UninstallTargets.InitialStatus(App("a", isProtected: true), true));
        }

        [TestMethod]
        public void InitialStatus_SystemComponent_IsProtected_UnlessIncludeProtected()
        {
            // Reproduction: an MSI package of a bundle (SystemComponent 1) was run without --include-protected
            var component = App("Zq Runtime Host - 8.0 (x64)");
            component.SystemComponent = true;
            component.UninstallerKind = UninstallerType.Msiexec;

            Assert.IsFalse(component.IsProtected);
            Assert.IsTrue(UninstallTargets.IsProtected(component));
            Assert.AreEqual(UninstallStatus.Protected, UninstallTargets.InitialStatus(component, false));
            Assert.AreEqual(UninstallStatus.Protected, UninstallTargets.InitialStatus(component, false, quietOnly: true));
            Assert.AreEqual(UninstallStatus.Waiting, UninstallTargets.InitialStatus(component, true));
            StringAssert.Contains(UninstallTargets.NotRunReason(UninstallStatus.Protected, component), "a system component");
        }

        [TestMethod]
        public void PreRunLines_SystemComponent_IsNamedAsProtected()
        {
            var component = App("Zq Runtime Host - 8.0 (x64)");
            component.SystemComponent = true;

            var notRun = UninstallTargets.PreRunLines(UninstallTargets.Create([component], false)).Single();
            var run = UninstallTargets.PreRunLines(UninstallTargets.Create([component], true)).Single();

            Assert.AreEqual("Will not run, Protected: Zq Runtime Host - 8.0 (x64)", notRun);
            Assert.AreEqual("Protected, will run: Zq Runtime Host - 8.0 (x64)", run);
        }

        private static System.Text.Json.JsonElement Listed(ApplicationUninstallerEntry app) =>
            System.Text.Json.JsonSerializer.SerializeToElement(FieldSelection.Model([app]))[0];

        [TestMethod]
        public void ListAndUninstall_SystemComponent_BothReportIsProtected()
        {
            // Reproduction: "list --format=json" gave IsProtected false for an entry that "uninstall" gave
            // IsProtected true in Matched and did not run
            var component = App("Zq Runtime Host - 8.0 (x64)");
            component.SystemComponent = true;
            component.UninstallerKind = UninstallerType.Msiexec;

            var listed = Listed(component);
            var matched = UninstallTargets.Describe(component, true, true);

            Assert.IsFalse(component.IsProtected);
            Assert.IsTrue(listed.GetProperty("SystemComponent").GetBoolean());
            Assert.IsTrue(listed.GetProperty("IsProtected").GetBoolean());
            Assert.IsTrue(matched.IsProtected);
            Assert.AreEqual(UninstallStatus.Protected, UninstallTargets.InitialStatus(component, false));
        }

        [TestMethod]
        public void ListAndUninstall_GiveTheSameIsProtected_ForEveryKindOfEntry()
        {
            var component = App("component");
            component.SystemComponent = true;
            var both = App("both", isProtected: true);
            both.SystemComponent = true;

            foreach (var app in new[] { App("ordinary"), App("marked", isProtected: true), component, both, App("invalid", isValid: false) })
            {
                var matched = UninstallTargets.Describe(app, false, false);

                Assert.AreEqual(matched.IsProtected, Listed(app).GetProperty("IsProtected").GetBoolean(), app.DisplayName);
                Assert.AreEqual(UninstallTargets.IsProtected(app), matched.IsProtected, app.DisplayName);
            }

            Assert.IsFalse(Listed(App("ordinary")).GetProperty("IsProtected").GetBoolean());
        }

        [TestMethod]
        public void List_FieldsOutput_SystemComponent_IsProtected()
        {
            var component = App("Zq Runtime Host - 8.0 (x64)");
            component.SystemComponent = true;

            var row = FieldSelection.Project([component, App("ordinary")], ["DisplayName", "IsProtected"]);

            Assert.IsTrue(row[0]["IsProtected"].GetBoolean());
            Assert.IsFalse(row[1]["IsProtected"].GetBoolean());
            CollectionAssert.Contains(FieldSelection.AllFields().ToList(), "IsProtected");
        }

        [TestMethod]
        public void Describe_FillsTheFieldsOfMatched()
        {
            var app = App("Zq Tool");
            app.DisplayVersion = "1.2";
            app.Publisher = "Zq Vendor";
            app.RegistryKeyName = "ZqTool";
            app.QuietUninstallString = "cmd /c exit 0 /quiet";

            var matched = UninstallTargets.Describe(app, true, false);

            Assert.AreEqual("Zq Tool", matched.DisplayName);
            Assert.AreEqual("1.2", matched.DisplayVersion);
            Assert.AreEqual("Zq Vendor", matched.Publisher);
            Assert.AreEqual("ZqTool", matched.RegistryKeyName);
            Assert.AreEqual("Unknown", matched.UninstallerKind);
            Assert.IsFalse(matched.IsProtected);
            Assert.IsTrue(matched.IsValid);
            Assert.AreEqual(UninstallTargets.CommandToRun(app, true, false), matched.Command);
        }

        [TestMethod]
        public void ExportModel_KeepsTheValueOfTheScan()
        {
            // The export file is a record of the entries. Only the list command applies the rule of the console
            var component = App("component");
            component.SystemComponent = true;

            var exported = System.Text.Json.JsonSerializer.SerializeToElement(ApplicationEntrySerializer.ToJsonModel([component]))[0];

            Assert.IsFalse(exported.GetProperty("IsProtected").GetBoolean());
            Assert.IsTrue(exported.GetProperty("SystemComponent").GetBoolean());
        }

        [TestMethod]
        public void IsProtected_OrdinaryApplication_IsNot()
        {
            Assert.IsFalse(UninstallTargets.IsProtected(App("a")));
            Assert.IsFalse(UninstallTargets.IsProtected(null));
            Assert.IsTrue(UninstallTargets.IsProtected(App("a", isProtected: true)));
        }

        [TestMethod]
        public void CreateUninstalledTarget_HasNoRegistryKey()
        {
            var target = JunkExecutor.CreateUninstalledTarget("Zq Gone", "Zq Vendor", @"C:\Program Files\Zq Gone");

            Assert.AreEqual("Zq Gone", target.DisplayName);
            Assert.AreEqual("Zq Vendor", target.Publisher);
            Assert.AreEqual(@"C:\Program Files\Zq Gone", target.InstallLocation);
            Assert.IsFalse(target.IsRegistered);
            Assert.IsTrue(string.IsNullOrEmpty(target.RegistryPath));
        }

        [TestMethod]
        public void NotRunReason_ExistsForProtectedAndInvalidOnly()
        {
            StringAssert.Contains(UninstallTargets.NotRunReason(UninstallStatus.Protected, null), "--include-protected");
            Assert.IsNotNull(UninstallTargets.NotRunReason(UninstallStatus.Invalid));
            Assert.IsNull(UninstallTargets.NotRunReason(UninstallStatus.Completed));
            Assert.IsNull(UninstallTargets.NotRunReason(UninstallStatus.Failed));
        }

        private static ApplicationUninstallerEntry ActiveRuntime()
        {
            if (!UninstallTools.Factory.ActiveRuntimeProtection.IsFrameworkDependent(RuntimeEnvironment.GetRuntimeDirectory()))
                Assert.Inconclusive("The test host does not run on a shared .NET runtime.");

            var version = Environment.Version;
            var arch = RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
            var app = App($".NET runtime");
            app.RawDisplayName = $"Microsoft .NET Runtime - {version.Major}.{version.Minor}.{version.Build} ({arch})";
            return app;
        }

        [TestMethod]
        public void OwnRuntime_IsNeverRun_EvenWithIncludeProtected()
        {
            var runtime = ActiveRuntime();

            Assert.AreEqual(UninstallStatus.Protected, UninstallTargets.InitialStatus(runtime, true));
            Assert.AreEqual(UninstallStatus.Protected, UninstallTargets.InitialStatus(runtime, false));
            StringAssert.Contains(UninstallTargets.NotRunReason(UninstallStatus.Protected, runtime), ".NET runtime");
            Assert.IsFalse(UninstallTargets.NotRunReason(UninstallStatus.Protected, runtime).Contains("Pass --include-protected"));
        }

        [TestMethod]
        public void OwnInstallation_IsNeverRun_EvenWithIncludeProtected()
        {
            var root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "own-installation", "BCU");
            var app = App("Bulk Crap Uninstaller");
            app.InstallLocation = root;
            var folder = Path.Combine(root, "win-x64");

            Assert.IsNotNull(UninstallTargets.OwnProcessReason(app, folder));
            Assert.IsNotNull(UninstallTargets.OwnProcessReason(app, root));
            Assert.IsNull(UninstallTargets.OwnProcessReason(app, Path.Combine(Path.GetTempPath(), "bcu-fixtures", "other")));
            Assert.IsNull(UninstallTargets.OwnProcessReason(app, root + "2"));
        }

        [TestMethod]
        public void OwnInstallation_DriveRootAndProgramFilesFolder_AreNotTakenForTheInstallation()
        {
            var app = App("Something");
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

            app.InstallLocation = Path.GetPathRoot(programFiles);
            Assert.IsNull(UninstallTargets.OwnProcessReason(app, Path.Combine(programFiles, "BCU")));
            app.InstallLocation = programFiles;
            Assert.IsNull(UninstallTargets.OwnProcessReason(app, Path.Combine(programFiles, "BCU")));
        }

        [TestMethod]
        public void PreRunLines_NameWhatWillNotRun_AndTheProtectedOnesThatWill()
        {
            var apps = new[]
            {
                App("plain"), App("guarded", isProtected: true), App("broken", isValid: false), App("pinned", isProtected: true)
            };

            var withFlag = UninstallTargets.PreRunLines(UninstallTargets.Create(apps, true)).ToArray();
            var withoutFlag = UninstallTargets.PreRunLines(UninstallTargets.Create(apps, false)).ToArray();

            CollectionAssert.AreEqual(new[]
            {
                "Protected, will run: guarded", "Will not run, Invalid: broken", "Protected, will run: pinned"
            }, withFlag);
            CollectionAssert.AreEqual(new[]
            {
                "Will not run, Protected: guarded", "Will not run, Invalid: broken", "Will not run, Protected: pinned"
            }, withoutFlag);
        }

        [TestMethod]
        public void Parse_IncludeProtected_IsForUninstallOnly()
        {
            Assert.IsTrue(ArgumentParser.Parse(new[] { "uninstall", "--name", "x", "--include-protected" }).IncludeProtected);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "uninstall", "--name", "x" }).IncludeProtected);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list", "--include-protected" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "scan", "--orphans", "--include-protected" }).IsValid);
        }

        // A dry run goes through the same worker as a real run, only the process start is skipped

        private static List<UninstallStatus> Run(bool includeProtected, params ApplicationUninstallerEntry[] apps)
        {
            var delay = UninstallToolsGlobalConfig.SimulationDelay;
            UninstallToolsGlobalConfig.SimulationDelay = 0;
            try
            {
                var targets = UninstallTargets.Create(apps, includeProtected);
                using var task = UninstallManager.CreateBulkUninstallTask(targets,
                    new BulkUninstallConfiguration(includeProtected, false, true, true, true));
                using var done = new ManualResetEventSlim(false);
                task.OnStatusChanged += (_, _) =>
                {
                    if (task.Finished)
                        done.Set();
                };
                task.Start();
                Assert.IsTrue(done.Wait(System.TimeSpan.FromSeconds(30)), "the task did not finish");
                return task.AllUninstallersList.Select(x => x.CurrentStatus).ToList();
            }
            finally
            {
                UninstallToolsGlobalConfig.SimulationDelay = delay;
            }
        }

        [TestMethod]
        public void Task_ProtectedAndInvalidEntries_AreNotRun()
        {
            var statuses = Run(false, App("plain"), App("guarded", isProtected: true), App("broken", isValid: false));

            CollectionAssert.AreEqual(
                new[] { UninstallStatus.Completed, UninstallStatus.Protected, UninstallStatus.Invalid }, statuses);
        }

        [TestMethod]
        public void Task_ProtectedEntry_RunsWithIncludeProtected_InvalidStillDoesNot()
        {
            var statuses = Run(true, App("guarded", isProtected: true), App("broken", isValid: false));

            CollectionAssert.AreEqual(new[] { UninstallStatus.Completed, UninstallStatus.Invalid }, statuses);
        }

        [TestMethod]
        public void Task_OnlyProtectedEntries_FinishesWithoutRunningAnything()
        {
            var statuses = Run(false, App("guarded", isProtected: true));

            CollectionAssert.AreEqual(new[] { UninstallStatus.Protected }, statuses);
            Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.ForUninstall(statuses, false, 0));
        }

        private static ApplicationUninstallerEntry QuietApp(string name)
        {
            var app = App(name);
            app.QuietUninstallString = "cmd /c exit 0";
            return app;
        }

        [TestMethod]
        [DataRow(true, true, false, true)]
        [DataRow(true, false, true, true)]
        [DataRow(true, false, false, false)]
        [DataRow(false, true, true, false)]
        public void IsQuietOnly_NeedsQuietAndNobodyToAnswer(bool preferQuiet, bool unattended, bool inputRedirected, bool expected)
        {
            Assert.AreEqual(expected, UninstallTargets.IsQuietOnly(preferQuiet, unattended, inputRedirected));
        }

        [TestMethod]
        public void InitialStatus_QuietOnly_SkipsAnApplicationWithoutAQuietUninstaller()
        {
            Assert.AreEqual(UninstallStatus.Skipped, UninstallTargets.InitialStatus(App("loud"), false, true));
            Assert.AreEqual(UninstallStatus.Waiting, UninstallTargets.InitialStatus(QuietApp("quiet"), false, true));
            Assert.AreEqual(UninstallStatus.Waiting, UninstallTargets.InitialStatus(App("loud"), false, false));
            // The earlier reasons keep their own status
            Assert.AreEqual(UninstallStatus.Invalid, UninstallTargets.InitialStatus(App("broken", isValid: false), false, true));
            Assert.AreEqual(UninstallStatus.Protected, UninstallTargets.InitialStatus(App("guarded", isProtected: true), false, true));
        }

        [TestMethod]
        public void PreRunLines_QuietOnly_NameTheApplicationWithoutAQuietUninstaller_WithTheReason()
        {
            var apps = new[] { App("loud"), QuietApp("quiet") };

            var quietOnly = UninstallTargets.PreRunLines(UninstallTargets.Create(apps, false, true), true).ToArray();
            var attended = UninstallTargets.PreRunLines(UninstallTargets.Create(apps, false)).ToArray();

            CollectionAssert.AreEqual(new[]
            {
                "Will not run, Skipped: loud (no quiet uninstaller; run without /Q to use its own dialogs)"
            }, quietOnly);
            Assert.IsEmpty(attended);
        }

        [TestMethod]
        public void NotRunReason_Skipped_HasAReasonOnlyForTheMissingQuietUninstaller()
        {
            Assert.AreEqual(UninstallManager.NoQuietUninstallerMessage,
                UninstallTargets.NotRunReason(UninstallStatus.Skipped, App("loud"), true));
            StringAssert.Contains(UninstallManager.NoQuietUninstallerMessage, "Run without /Q");
            // Skipped by Ctrl+C
            Assert.IsNull(UninstallTargets.NotRunReason(UninstallStatus.Skipped, QuietApp("quiet"), true));
            Assert.IsNull(UninstallTargets.NotRunReason(UninstallStatus.Skipped, App("loud"), false));
            Assert.IsNull(UninstallTargets.NotRunReason(UninstallStatus.Skipped));
        }

        [TestMethod]
        public void CommandToRun_IsNullOnlyForTheApplicationThatAQuietOnlyRunSkips()
        {
            Assert.IsNull(UninstallTargets.CommandToRun(App("loud"), true, true));
            Assert.AreEqual("cmd /c exit 0", UninstallTargets.CommandToRun(App("loud"), true, false));
            Assert.AreEqual("cmd /c exit 0", UninstallTargets.CommandToRun(App("loud"), false, false));

            var quiet = QuietApp("quiet");
            quiet.QuietUninstallString = "cmd /c exit 0 /quiet";
            Assert.AreEqual("cmd /c exit 0 /quiet", UninstallTargets.CommandToRun(quiet, true, true));
            Assert.AreEqual("cmd /c exit 0", UninstallTargets.CommandToRun(quiet, false, false));
        }

        [TestMethod]
        public void HelpAndDoc_SayThatUnattendedWithoutQuietStillShowsDialogs()
        {
            var help = typeof(Program).GetField("HelpText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                ?.GetRawConstantValue() as string;
            StringAssert.Contains(help, "/U without /Q still starts the own dialogs of an uninstaller");
            StringAssert.Contains(help, "Use /Q for unattended runs");

            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder != null && !File.Exists(Path.Combine(folder.FullName, "doc", "console.md")))
                folder = folder.Parent;
            if (folder == null)
                Assert.Inconclusive("The doc folder is not beside the test output.");
            var doc = File.ReadAllText(Path.Combine(folder.FullName, "doc", "console.md"));
            StringAssert.Contains(doc, "`/U` without `/Q` still starts the own dialogs of an uninstaller");
            StringAssert.Contains(doc, "Use `/Q` for unattended runs");
        }

        [TestMethod]
        public void QuietOnlyTask_EntryThatReachesTheRun_IsRefusedByTheTask_AndReportsTheReason()
        {
            var started = 0;
            var starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = _ =>
            {
                Interlocked.Increment(ref started);
                return null;
            };
            try
            {
                // Created without the quiet-only check, so the entry waits and the task itself must refuse it
                var targets = UninstallTargets.Create(new[] { App("loud") }, false);
                Assert.AreEqual(UninstallStatus.Waiting, targets[0].CurrentStatus);
                var task = UninstallManager.CreateBulkUninstallTask(targets,
                    new BulkUninstallConfiguration(false, true, false, true, true) { QuietOnly = true });

                task.Start();
                var limit = System.Diagnostics.Stopwatch.StartNew();
                while (!task.Finished)
                {
                    Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The task did not finish.");
                    Thread.Sleep(20);
                }

                Assert.AreEqual(0, started);
                var result = Program.BuildResults(task, Array.Empty<BulkUninstallEntry>(), true)[0];
                Assert.AreEqual("Failed", result.Status);
                Assert.AreEqual(UninstallManager.NoQuietUninstallerMessage, result.Error);
                Assert.AreEqual(ExitCodes.AllFailed,
                    ExitCodes.ForUninstall(task.AllUninstallersList.Select(x => x.CurrentStatus).ToList(), false, 0));
            }
            finally
            {
                UninstallManager.ProcessStarter = starter;
            }
        }

        [TestMethod]
        public void QuietOnlyRun_DoesNotStartTheLoudUninstaller_AndReportsTheReason()
        {
            var started = new List<string>();
            var starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = info =>
            {
                lock (started)
                    started.Add(info.FileName + " " + info.Arguments);
                return null;
            };
            try
            {
                var targets = UninstallTargets.Create(new[] { App("loud"), App("other") }, false, true);
                var task = UninstallManager.CreateBulkUninstallTask(targets,
                    new BulkUninstallConfiguration(false, true, false, true, true) { QuietOnly = true });

                task.Start();
                var limit = System.Diagnostics.Stopwatch.StartNew();
                while (!task.Finished)
                {
                    Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The task did not finish.");
                    Thread.Sleep(20);
                }

                Assert.IsEmpty(started);
                var statuses = task.AllUninstallersList.Select(x => x.CurrentStatus).ToList();
                CollectionAssert.AreEqual(new[] { UninstallStatus.Skipped, UninstallStatus.Skipped }, statuses);
                Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.ForUninstall(statuses, false, 0));
                Assert.AreEqual(ExitCodes.SomeFailed,
                    ExitCodes.ForUninstall(statuses.Append(UninstallStatus.Completed).ToList(), false, 0));

                var report = JsonOutput.Fill(new UninstallEnvelope(), "uninstall", ExitCodes.AllFailed, true);
                report.Results = Program.BuildResults(task, Array.Empty<BulkUninstallEntry>(), true);

                using var json = System.Text.Json.JsonDocument.Parse(JsonOutput.Serialize(report));
                var result = json.RootElement.GetProperty("Results")[0];
                Assert.AreEqual("loud", result.GetProperty("DisplayName").GetString());
                Assert.AreEqual("Skipped", result.GetProperty("Status").GetString());
                Assert.AreEqual(UninstallManager.NoQuietUninstallerMessage, result.GetProperty("Error").GetString());
                Assert.AreEqual("AllFailed", json.RootElement.GetProperty("ExitCodeName").GetString());

                CollectionAssert.Contains(TextReport.Uninstall(report).ToList(),
                    "Skipped: loud - " + UninstallManager.NoQuietUninstallerMessage);
            }
            finally
            {
                UninstallManager.ProcessStarter = starter;
            }
        }
    }
}
