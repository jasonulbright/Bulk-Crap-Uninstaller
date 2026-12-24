using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Startup;
using UninstallTools.Startup.Service;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class StartupOpenLocationTests
    {
        private string _dir;
        private string _file;

        [TestInitialize]
        public void CreateFixture()
        {
            _dir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "backlog2", "startup-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _file = Path.Combine(_dir, "service host.exe");
            File.WriteAllBytes(_file, new byte[] { 0 });
        }

        [TestCleanup]
        public void RemoveFixture()
        {
            try { Directory.Delete(_dir, true); }
            catch (IOException) { }
        }

        [TestMethod]
        public void Service_ShowsItsExecutableAndNotItsName()
        {
            var entry = new ServiceEntry("BcuTestService", "BCU test service", "\"" + _file + "\" -k test");
            Assert.IsFalse(File.Exists(entry.FullLongName), "The long name of a service is not a path on disk.");

            Assert.AreEqual(_file, StartupManager.GetExplorerTarget(entry), true);
        }

        [TestMethod]
        public void ServiceWithMissingExecutable_ShowsNothing()
        {
            var entry = new ServiceEntry("BcuTestService", "BCU test service", "\"" + Path.Combine(_dir, "missing.exe") + "\"");

            Assert.IsNull(StartupManager.GetExplorerTarget(entry));
        }

        [TestMethod]
        public void ServiceWithoutCommand_ShowsNothing()
        {
            Assert.IsNull(StartupManager.GetExplorerTarget(new ServiceEntry("BcuTestService", "BCU test service", "")));
        }

        [TestMethod]
        public void NoEntry_ShowsNothing()
        {
            Assert.IsNull(StartupManager.GetExplorerTarget(null));
        }
    }
}
