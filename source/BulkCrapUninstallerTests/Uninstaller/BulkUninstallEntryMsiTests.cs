using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     No uninstaller and no msiexec runs in these tests. Every process start is replaced by a command prompt
    ///     that only returns 0, and the product list and the msiexec process list are scripted.
    /// </summary>
    [TestClass]
    public class BulkUninstallEntryMsiTests
    {
        private static readonly Guid Product = new("{6f1c3a52-9d0e-4b7a-8c11-0a5e2d3b4c5d}");
        private static readonly Guid OtherProduct = new("{0b9d8e7f-1a2b-4c3d-9e8f-7a6b5c4d3e2f}");

        private Func<ProcessStartInfo, Process> _starter;
        private Func<IReadOnlyCollection<Guid>> _productLister;
        private Func<Process[]> _msiexecLister;
        private int _starts;
        private string _root;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "uninstall-msi", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);

            _starts = 0;
            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = _ =>
            {
                Interlocked.Increment(ref _starts);
                return Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c exit 0")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            };

            _productLister = BulkUninstallEntry.MsiProductLister;
            _msiexecLister = BulkUninstallEntry.MsiexecProcessLister;
            BulkUninstallEntry.MsiexecProcessLister = () => [];
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            BulkUninstallEntry.MsiProductLister = _productLister;
            BulkUninstallEntry.MsiexecProcessLister = _msiexecLister;
            Directory.Delete(_root, true);
        }

        private BulkUninstallEntry Run(Guid productCode, string uninstallString, IReadOnlyCollection<Guid> installedProducts)
        {
            BulkUninstallEntry.MsiProductLister = () => installedProducts;
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuMsiFixture",
                UninstallerKind = UninstallerType.Msiexec,
                BundleProviderKey = productCode,
                UninstallString = uninstallString
            }, false, UninstallStatus.Waiting);

            entry.RunUninstaller(new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null));

            var limit = Stopwatch.StartNew();
            while (!entry.Finished)
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The uninstall did not finish.");
                Thread.Sleep(50);
            }
            return entry;
        }

        private string MsiFileCommand() => "MsiExec.exe /x \"" + Path.Combine(_root, "x.msi") + "\"";

        private static string ProductCommand(Guid productCode) => "MsiExec.exe /X" + productCode.ToString("B");

        [TestMethod]
        public void EntryWithoutProductCode_RunsItsUninstaller()
        {
            var entry = Run(Guid.Empty, MsiFileCommand(), [OtherProduct]);

            Assert.AreEqual(1, _starts);
            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
        }

        [TestMethod]
        public void EntryWithoutProductCode_RunsItsUninstallerWhenNoProductIsListed()
        {
            Run(Guid.Empty, MsiFileCommand(), []);

            Assert.AreEqual(1, _starts);
        }

        [TestMethod]
        public void ProductListCouldNotBeRead_RunsTheUninstaller()
        {
            Run(Product, ProductCommand(Product), null);

            Assert.AreEqual(1, _starts);
        }

        [TestMethod]
        public void ProductListIsEmpty_RunsTheUninstaller()
        {
            Run(Product, ProductCommand(Product), []);

            Assert.AreEqual(1, _starts);
        }

        [TestMethod]
        public void ProductIsListed_RunsTheUninstaller()
        {
            Run(Product, ProductCommand(Product), [OtherProduct, Product]);

            Assert.AreEqual(1, _starts);
        }

        [TestMethod]
        public void ProductIsMissingFromACompleteList_CompletesWithoutAStart()
        {
            var entry = Run(Product, ProductCommand(Product), [OtherProduct]);

            Assert.AreEqual(0, _starts);
            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
            Assert.IsNull(entry.CurrentError);
        }

        // --- an uninstall that returns 0 and removes nothing

        private BulkUninstallEntry RunWithProductLists(params IReadOnlyCollection<Guid>[] lists)
        {
            var calls = 0;
            BulkUninstallEntry.MsiProductLister = () => lists[Math.Min(Interlocked.Increment(ref calls) - 1, lists.Length - 1)];
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuMsiFixture",
                UninstallerKind = UninstallerType.Msiexec,
                BundleProviderKey = Product,
                UninstallString = ProductCommand(Product)
            }, false, UninstallStatus.Waiting);

            entry.RunUninstaller(new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null));

            var limit = Stopwatch.StartNew();
            while (!entry.Finished)
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The uninstall did not finish.");
                Thread.Sleep(50);
            }
            return entry;
        }

        [TestMethod]
        public void ExitCodeZero_ProductStillListed_IsFailed()
        {
            // Reproduction: an MSI package that a bundle still needs. msiexec /X returns 0, a dependency check of
            // the package skips the removal, and the entry was reported as Completed
            var entry = RunWithProductLists([OtherProduct, Product]);

            Assert.AreEqual(1, _starts);
            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            Assert.AreEqual(BulkUninstallEntry.MsiStillInstalledMessage, entry.CurrentError.Message);
            StringAssert.Contains(entry.CurrentError.Message, "still installed");
            StringAssert.Contains(entry.CurrentError.Message, "Uninstall that product first");
        }

        [TestMethod]
        public void ExitCodeZero_ProductGoneAfterTheRun_IsCompleted()
        {
            var entry = RunWithProductLists([OtherProduct, Product], [OtherProduct]);

            Assert.AreEqual(1, _starts);
            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
            Assert.IsNull(entry.CurrentError);
        }

        [TestMethod]
        public void ExitCodeZero_ProductListNotReadableAfterTheRun_IsCompleted()
        {
            // The entry has no uninstall key, so nothing shows that the product is still installed
            var entry = RunWithProductLists([OtherProduct, Product], null);

            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
        }

        private static ApplicationUninstallerEntry MsiEntry(Guid productCode, bool registered = false) => new()
        {
            RawDisplayName = "BcuMsiFixture",
            UninstallerKind = UninstallerType.Msiexec,
            BundleProviderKey = productCode,
            IsRegistered = registered,
            RegistryPath = registered ? @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + productCode.ToString("B") : null
        };

        [TestMethod]
        public void GetMsiNotRemovedError_TheProductListDecides()
        {
            var command = ProductCommand(Product);

            Assert.IsNotNull(BulkUninstallEntry.GetMsiNotRemovedError(MsiEntry(Product), command, false, [Product]));
            Assert.IsNotNull(BulkUninstallEntry.GetMsiNotRemovedError(MsiEntry(Product), null, false, [Product]));
            Assert.IsNull(BulkUninstallEntry.GetMsiNotRemovedError(MsiEntry(Product), command, false, [OtherProduct]));
            // The exit code of winget is not the code of msiexec
            Assert.IsNull(BulkUninstallEntry.GetMsiNotRemovedError(MsiEntry(Product), command, true, [Product]));
            // No product code, another kind of uninstaller, a command that is not msiexec
            Assert.IsNull(BulkUninstallEntry.GetMsiNotRemovedError(MsiEntry(Guid.Empty), MsiFileCommand(), false, [Product]));
            Assert.IsNull(BulkUninstallEntry.GetMsiNotRemovedError(MsiEntry(Product), "\"C:\\BcuFixture\\setup.exe\" /uninstall", false, [Product]));
            var inno = MsiEntry(Product);
            inno.UninstallerKind = UninstallerType.InnoSetup;
            Assert.IsNull(BulkUninstallEntry.GetMsiNotRemovedError(inno, command, false, [Product]));
            Assert.IsNull(BulkUninstallEntry.GetMsiNotRemovedError(null, command, false, [Product]));
        }

        [TestMethod]
        [DataRow(true, true, true)]
        [DataRow(true, false, false)]
        [DataRow(false, true, false)]
        public void GetMsiNotRemovedError_WithoutAUsableProductList_TheUninstallKeyDecides(bool registered, bool keyExists, bool expectError)
        {
            var checker = BulkUninstallEntry.UninstallKeyChecker;
            try
            {
                BulkUninstallEntry.UninstallKeyChecker = _ => keyExists;
                var command = ProductCommand(Product);

                Assert.AreEqual(expectError, BulkUninstallEntry.GetMsiNotRemovedError(MsiEntry(Product, registered), command, false, null) != null);
                Assert.AreEqual(expectError, BulkUninstallEntry.GetMsiNotRemovedError(MsiEntry(Product, registered), command, false, []) != null);
            }
            finally
            {
                BulkUninstallEntry.UninstallKeyChecker = checker;
            }
        }

        [TestMethod]
        public void IsMsiProductKnownAbsent_NeedsAProductCodeAndAUsableList()
        {
            Assert.IsFalse(BulkUninstallEntry.IsMsiProductKnownAbsent(Guid.Empty, [OtherProduct]));
            Assert.IsFalse(BulkUninstallEntry.IsMsiProductKnownAbsent(Product, null));
            Assert.IsFalse(BulkUninstallEntry.IsMsiProductKnownAbsent(Product, []));
            Assert.IsFalse(BulkUninstallEntry.IsMsiProductKnownAbsent(Product, [Product]));
            Assert.IsTrue(BulkUninstallEntry.IsMsiProductKnownAbsent(Product, [OtherProduct]));
        }
    }
}
