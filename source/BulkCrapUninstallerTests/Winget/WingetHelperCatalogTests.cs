using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    [TestClass]
    public class WingetHelperCatalogTests
    {
        private string _root;
        private string _helper;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "winget", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _helper = Path.Combine(_root, "WingetHelper.exe");
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        [TestMethod]
        public void GetInstalledPackages_HelperMissing_GivesNothingAndRunsNothing()
        {
            var called = false;
            var catalog = new WingetHelperCatalog(_helper, (_, _, _) => { called = true; return ""; });

            Assert.IsEmpty(catalog.GetInstalledPackages());
            Assert.IsFalse(called);
        }

        [TestMethod]
        public void GetInstalledPackages_ParsesHelperOutputAndAsksForSourceData()
        {
            File.WriteAllBytes(_helper, []);
            string seenArgs = null;
            TimeSpan seenTimeout = default;
            var catalog = new WingetHelperCatalog(_helper, (_, args, timeout) =>
            {
                seenArgs = args;
                seenTimeout = timeout;
                return "{\"type\":\"package\",\"package\":{\"id\":\"A.B\",\"productCodes\":[\"x\"]}}\r\n";
            });

            var packages = catalog.GetInstalledPackages();

            Assert.HasCount(1, packages);
            Assert.AreEqual("A.B", packages[0].Id);
            Assert.AreEqual("/query /available", seenArgs);
            Assert.IsGreaterThan(TimeSpan.Zero, seenTimeout);
        }

        [TestMethod]
        public void GetInstalledPackages_HelperFailsOrTimesOut_GivesNothing()
        {
            File.WriteAllBytes(_helper, []);

            Assert.IsEmpty(new WingetHelperCatalog(_helper, (_, _, _) => null).GetInstalledPackages());
            Assert.IsEmpty(new WingetHelperCatalog(_helper, (_, _, _) => throw new IOException("gone")).GetInstalledPackages());
        }
    }
}
