using System.Collections.Generic;
using System.Linq;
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
            StringAssert.Contains(UninstallTargets.NotRunReason(UninstallStatus.Protected), "--include-protected");
            Assert.IsNotNull(UninstallTargets.NotRunReason(UninstallStatus.Invalid));
            Assert.IsNull(UninstallTargets.NotRunReason(UninstallStatus.Completed));
            Assert.IsNull(UninstallTargets.NotRunReason(UninstallStatus.Failed));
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
    }
}
