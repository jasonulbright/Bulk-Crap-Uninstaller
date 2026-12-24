using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    [TestClass]
    public class WingetScanTests
    {
        private string _root;
        private string _helper;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "sweepgui", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _helper = Path.Combine(_root, "WingetHelper.exe");
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        private sealed class ThrowingCatalog : IWingetCatalog
        {
            public IReadOnlyList<WingetPackageInfo> GetInstalledPackages() => throw new InvalidOperationException("winget broke");
        }

        private const string PackageLine =
            """{"type":"package","package":{"localId":"ARP\\Machine\\X64\\A_is1","name":"A","version":"1","productCodes":["a_is1"]}}""";

        [TestMethod]
        public void Apply_FailingCatalog_ReportsAMessageAndKeepsTheEntries()
        {
            var entry = new ApplicationUninstallerEntry { RawDisplayName = "A" };

            var messages = WingetScan.Apply([entry], new ThrowingCatalog());

            Assert.HasCount(1, messages);
            StringAssert.Contains(messages[0], "winget broke");
            CollectionAssert.AreEqual(messages.ToList(), WingetScan.LastScanMessages.ToList());
            Assert.IsNull(entry.WingetId);
        }

        private const string SourceLine =
            """{"type":"source","source":{"localId":"arp\\machine\\x64\\a_is1","id":"A.B","source":"winget","availableVersion":"2","updateAvailable":true}}""";

        [TestMethod]
        public void Apply_GoodScan_ClearsTheMessagesOfTheEarlierScan()
        {
            WingetScan.Apply([], new ThrowingCatalog());
            Assert.IsNotEmpty(WingetScan.LastScanMessages);
            File.WriteAllBytes(_helper, []);

            WingetScan.Apply([], new WingetHelperCatalog(_helper, (_, args, _) => args == "/query" ? PackageLine : SourceLine));

            Assert.IsEmpty(WingetScan.LastScanMessages);
        }

        [TestMethod]
        public void HelperCatalog_HelperMissing_SaysTheScanWasSkipped()
        {
            var catalog = new WingetHelperCatalog(_helper, (_, _, _) => "");

            Assert.IsEmpty(catalog.GetInstalledPackages());
            Assert.HasCount(1, catalog.LastMessages);
            StringAssert.Contains(catalog.LastMessages[0], "skipped");
        }

        [TestMethod]
        public void HelperCatalog_QueryFailsOrTimesOut_ReportsIt()
        {
            File.WriteAllBytes(_helper, []);

            foreach (var run in new Func<string>[] { () => null, () => throw new IOException("gone") })
            {
                var catalog = new WingetHelperCatalog(_helper, (_, _, _) => run());

                Assert.IsEmpty(catalog.GetInstalledPackages());
                Assert.HasCount(1, catalog.LastMessages);
                StringAssert.Contains(catalog.LastMessages[0], "failed");
            }
        }

        [TestMethod]
        public void HelperCatalog_SourcesFail_KeepsThePackagesAndReportsIt()
        {
            File.WriteAllBytes(_helper, []);
            var catalog = new WingetHelperCatalog(_helper, (_, args, _) => args == "/query" ? PackageLine : null);

            Assert.HasCount(1, catalog.GetInstalledPackages());
            Assert.HasCount(1, catalog.LastMessages);
            StringAssert.Contains(catalog.LastMessages[0], "package sources");
        }

        [TestMethod]
        public void HelperCatalog_GoodScan_HasNoMessages_AndTheMessagesResetOnTheNextCall()
        {
            File.WriteAllBytes(_helper, []);
            var fail = true;
            var catalog = new WingetHelperCatalog(_helper, (_, args, _) =>
                fail ? null : args == "/query" ? PackageLine : SourceLine);

            catalog.GetInstalledPackages();
            Assert.HasCount(1, catalog.LastMessages);

            fail = false;
            Assert.HasCount(1, catalog.GetInstalledPackages());
            Assert.IsEmpty(catalog.LastMessages);
        }

        [TestMethod]
        public void Notice_ShowsWingetMessagesWithoutADialog()
        {
            using var strip = new System.Windows.Forms.StatusStrip();
            var notice = new BulkCrapUninstaller.Functions.ApplicationList.StoreScanNotice(strip);

            notice.Update(WingetScan.Apply([], new ThrowingCatalog()));

            Assert.IsTrue(notice.Label.Available);
            StringAssert.Contains(notice.Label.ToolTipText, "winget");
            Assert.IsEmpty(System.Windows.Forms.Application.OpenForms);
        }
    }
}
