using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

        private const string PackageLines = """
            {"type":"package","package":{"localId":"ARP\\Machine\\X64\\A_is1","name":"A","version":"1","productCodes":["a_is1"]}}
            {"type":"package","package":{"localId":"ARP\\Machine\\X64\\No Source","name":"B","version":"1","productCodes":["no source"]}}
            """;

        private const string SourceLines = """
            {"type":"source","source":{"localId":"arp\\machine\\x64\\a_is1","id":"A.B","source":"winget","availableVersion":"2","updateAvailable":true}}
            {"type":"error","code":"0x1","message":"partial"}
            """;

        [TestMethod]
        public void GetInstalledPackages_QueriesInstalledFirstThenSources_AndMergesById()
        {
            File.WriteAllBytes(_helper, []);
            var calls = new List<(string Args, TimeSpan Timeout)>();
            var catalog = new WingetHelperCatalog(_helper, (_, args, timeout) =>
            {
                calls.Add((args, timeout));
                return args == "/query" ? PackageLines : SourceLines;
            });

            var packages = catalog.GetInstalledPackages();

            CollectionAssert.AreEqual(new[] { "/query", "/sources" }, calls.Select(x => x.Args).ToArray());
            Assert.IsTrue(calls.All(x => x.Timeout > TimeSpan.Zero));
            Assert.HasCount(2, packages);
            Assert.AreEqual("A.B", packages[0].Id);
            Assert.AreEqual("winget", packages[0].Source);
            Assert.AreEqual("2", packages[0].AvailableVersion);
            Assert.IsTrue(packages[0].UpdateAvailable);
            Assert.IsNull(packages[1].Id);
        }

        [TestMethod]
        public void GetInstalledPackages_SourcesSlowOrFailing_KeepsTheInstalledList()
        {
            File.WriteAllBytes(_helper, []);

            foreach (var sourceResult in new Func<string>[] { () => null, () => throw new IOException("gone"), () => "garbage" })
            {
                var catalog = new WingetHelperCatalog(_helper, (_, args, _) => args == "/query" ? PackageLines : sourceResult());

                var packages = catalog.GetInstalledPackages();

                Assert.HasCount(2, packages);
                Assert.IsTrue(packages.All(x => x.Id == null));
            }
        }

        [TestMethod]
        public void GetInstalledPackages_NoInstalledList_DoesNotAskForSources()
        {
            File.WriteAllBytes(_helper, []);
            var calls = new List<string>();
            var catalog = new WingetHelperCatalog(_helper, (_, args, _) => { calls.Add(args); return null; });

            Assert.IsEmpty(catalog.GetInstalledPackages());
            CollectionAssert.AreEqual(new[] { "/query" }, calls);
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
