using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class BulkUninstallDaemonTests
    {
        private static List<BulkUninstallEntry> Targets(bool silent) => new()
        {
            new BulkUninstallEntry(new ApplicationUninstallerEntry { DisplayName = "App" }, silent, UninstallStatus.Waiting)
        };

        private bool _previous;

        [TestInitialize]
        public void Save() => _previous = UninstallToolsGlobalConfig.UseQuietUninstallDaemon;

        [TestCleanup]
        public void Restore() => UninstallToolsGlobalConfig.UseQuietUninstallDaemon = _previous;

        [TestMethod]
        public void Daemon_IsStartedForARealQuietRun()
        {
            UninstallToolsGlobalConfig.UseQuietUninstallDaemon = true;
            var config = new BulkUninstallConfiguration(false, true, false, true, true);

            Assert.IsTrue(BulkUninstallTask.ShouldStartAutomationDaemon(config, Targets(true)));
        }

        [TestMethod]
        public void Daemon_IsNotStartedForASimulation()
        {
            UninstallToolsGlobalConfig.UseQuietUninstallDaemon = true;
            var config = new BulkUninstallConfiguration(false, true, true, true, true);

            Assert.IsFalse(BulkUninstallTask.ShouldStartAutomationDaemon(config, Targets(true)));
        }

        [TestMethod]
        public void Daemon_IsNotStartedWithoutQuietUninstallers_OrWhenDisabled()
        {
            UninstallToolsGlobalConfig.UseQuietUninstallDaemon = true;
            Assert.IsFalse(BulkUninstallTask.ShouldStartAutomationDaemon(
                new BulkUninstallConfiguration(false, true, false, true, true), Targets(false)));
            Assert.IsFalse(BulkUninstallTask.ShouldStartAutomationDaemon(
                new BulkUninstallConfiguration(false, false, false, true, true), Targets(true)));

            UninstallToolsGlobalConfig.UseQuietUninstallDaemon = false;
            Assert.IsFalse(BulkUninstallTask.ShouldStartAutomationDaemon(
                new BulkUninstallConfiguration(false, true, false, true, true), Targets(true)));
        }
    }
}
