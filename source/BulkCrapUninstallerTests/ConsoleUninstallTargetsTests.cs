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
