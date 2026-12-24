using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class UninstallVerifierTests
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "verifier", Guid.NewGuid().ToString("N"));

        private static UninstallVerifier Verifier(bool keyExists = false, bool msiExists = false, params string[] existingFiles) => new()
        {
            RegKeyExists = _ => keyExists,
            MsiProductExists = _ => msiExists,
            FileExists = f => existingFiles.Contains(f, StringComparer.OrdinalIgnoreCase)
        };

        private static BulkUninstallEntry Result(ApplicationUninstallerEntry entry, UninstallStatus status = UninstallStatus.Completed) =>
            new(entry, false, status);

        [TestMethod]
        public void UninstalledEntries_OnlyCompletedOnesHaveRemovableLeftovers()
        {
            var statuses = new[]
            {
                UninstallStatus.Completed, UninstallStatus.Failed, UninstallStatus.Skipped,
                UninstallStatus.Protected, UninstallStatus.Invalid, UninstallStatus.Waiting
            };
            var entries = statuses
                .Select(s => Result(new ApplicationUninstallerEntry { DisplayName = s.ToString(), RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\" + s }, s))
                .ToList();

            var result = UninstallVerifier.UninstalledEntries(entries, Verifier(), out var notVerified);

            CollectionAssert.AreEqual(new[] { "Completed" }, result.Select(x => x.DisplayName).ToArray());
            Assert.AreEqual(5, notVerified.Count);
        }

        [TestMethod]
        public void UninstalledEntries_CompletedButUninstallKeyStillExists_IsNotOffered()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Kept", RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\Kept" };

            var result = UninstallVerifier.UninstalledEntries(new[] { Result(entry) }, Verifier(keyExists: true), out var notVerified);

            Assert.AreEqual(0, result.Count);
            StringAssert.Contains(notVerified.Single(), "uninstall key still exists");
        }

        [TestMethod]
        public void UninstalledEntries_CompletedAndKeyGone_IsOffered()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Gone", RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\Gone" };

            var result = UninstallVerifier.UninstalledEntries(new[] { Result(entry) }, Verifier(keyExists: false), out var notVerified);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(0, notVerified.Count);
        }

        [TestMethod]
        public void UninstalledEntries_EntryWithNoProofAtAll_IsNeverOffered()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Portable" };

            var result = UninstallVerifier.UninstalledEntries(new[] { Result(entry) }, Verifier(keyExists: false), out var notVerified);

            Assert.AreEqual(0, result.Count);
            StringAssert.Contains(notVerified.Single(), "nothing proves");
        }

        [TestMethod]
        public void UninstalledEntries_InstallFolderGone_IsAPositiveSignal()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Portable", InstallLocation = Path.Combine(_dir, "Gone") };
            var verifier = Verifier();
            verifier.DirectoryExists = _ => false;

            Assert.AreEqual(1, UninstallVerifier.UninstalledEntries(new[] { Result(entry) }, verifier, out _).Count);

            verifier.DirectoryExists = _ => true;
            Assert.AreEqual(0, UninstallVerifier.UninstalledEntries(new[] { Result(entry) }, verifier, out _).Count);
        }

        [TestMethod]
        public void UninstalledEntries_MsiProductStillEnumerated_IsNotOffered()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Msi App", BundleProviderKey = Guid.NewGuid() };

            var result = UninstallVerifier.UninstalledEntries(new[] { Result(entry) }, Verifier(msiExists: true), out var notVerified);

            Assert.AreEqual(0, result.Count);
            StringAssert.Contains(notVerified.Single(), "MSI product");
            Assert.AreEqual(1, UninstallVerifier.UninstalledEntries(new[] { Result(entry) }, Verifier(msiExists: false), out _).Count);
        }

        [TestMethod]
        public void UninstalledEntries_UninstallerOrMainExeStillInInstallFolder_IsNotOffered()
        {
            var folder = Path.Combine(_dir, "AppFolder");
            var uninstaller = Path.Combine(folder, "unins000.exe");
            var main = Path.Combine(folder, "app.exe");

            ApplicationUninstallerEntry Make() => new()
            {
                DisplayName = "Left", InstallLocation = folder, UninstallerFullFilename = uninstaller, SortedExecutables = new[] { main }
            };

            var withUninstaller = UninstallVerifier.UninstalledEntries(new[] { Result(Make()) }, Verifier(false, false, uninstaller), out var n1);
            var withMain = UninstallVerifier.UninstalledEntries(new[] { Result(Make()) }, Verifier(false, false, main), out var n2);
            var neither = UninstallVerifier.UninstalledEntries(new[] { Result(Make()) }, Verifier(), out _);

            Assert.AreEqual(0, withUninstaller.Count);
            StringAssert.Contains(n1.Single(), "install folder");
            Assert.AreEqual(0, withMain.Count);
            StringAssert.Contains(n2.Single(), "install folder");
            Assert.AreEqual(1, neither.Count);
        }

        // --- graphical interface leftover targets

        [TestMethod]
        public void LeftoverTargets_CompletedWithUninstallKeyStillThere_IsNotOfferedAndIsReported()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Cancelled", RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\Cancelled" };

            var result = UninstallVerifier.LeftoverTargets(new[] { Result(entry) }, Verifier(keyExists: true), out var notVerified);

            Assert.AreEqual(0, result.Count);
            StringAssert.Contains(notVerified.Single(), "Cancelled");
            StringAssert.Contains(notVerified.Single(), "uninstall key still exists");
        }

        [TestMethod]
        public void LeftoverTargets_CompletedWithNoProofAtAll_IsNotOffered()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Portable" };

            var result = UninstallVerifier.LeftoverTargets(new[] { Result(entry) }, Verifier(), out var notVerified);

            Assert.AreEqual(0, result.Count);
            StringAssert.Contains(notVerified.Single(), "nothing proves");
        }

        [TestMethod]
        public void LeftoverTargets_CompletedAndKeyGone_IsOfferedAndNothingIsReported()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Gone", RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\Gone" };

            var result = UninstallVerifier.LeftoverTargets(new[] { Result(entry) }, Verifier(keyExists: false), out var notVerified);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(0, notVerified.Count);
        }

        [TestMethod]
        public void LeftoverTargets_InvalidAndSkippedWithKeyGone_KeepTheirBehavior()
        {
            var invalid = new ApplicationUninstallerEntry { DisplayName = "Invalid", RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\Invalid" };
            var skippedGone = new ApplicationUninstallerEntry { DisplayName = "SkippedGone", RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\SkippedGone" };
            var skippedPresent = new ApplicationUninstallerEntry { DisplayName = "SkippedPresent" };
            var failed = new ApplicationUninstallerEntry { DisplayName = "Failed" };

            var result = UninstallVerifier.LeftoverTargets(new[]
            {
                Result(invalid, UninstallStatus.Invalid), Result(skippedGone, UninstallStatus.Skipped),
                Result(skippedPresent, UninstallStatus.Skipped), Result(failed, UninstallStatus.Failed)
            }, Verifier(keyExists: true), out var notVerified);

            CollectionAssert.AreEqual(new[] { "Invalid", "SkippedGone" }, result.Select(x => x.DisplayName).ToArray());
            Assert.AreEqual(0, notVerified.Count);
        }

        // --- wiring used by the graphical interface

        [TestMethod]
        public void GuiLeftoverTargets_CancelledUninstallerThatExitedZero_IsNotOfferedAndNoticeListsIt()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Cancelled", RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\Cancelled" };
            List<string> notice = null;

            var result = BulkCrapUninstaller.Functions.AppUninstaller.LeftoverTargets(new[] { Result(entry) }, false,
                Verifier(keyExists: true), x => notice = x);

            Assert.AreEqual(0, result.Count);
            StringAssert.Contains(notice.Single(), "Cancelled");
        }

        [TestMethod]
        public void GuiLeftoverTargets_VerifiedUninstall_IsOfferedWithoutNotice()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Gone", RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\Gone" };
            var notified = false;

            var result = BulkCrapUninstaller.Functions.AppUninstaller.LeftoverTargets(new[] { Result(entry) }, false,
                Verifier(keyExists: false), _ => notified = true);

            Assert.AreEqual(1, result.Count);
            Assert.IsFalse(notified);
        }

        [TestMethod]
        public void GuiLeftoverTargets_Simulation_SkipsVerificationAndNotice()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "Simulated", RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Fake\Simulated" };
            var notified = false;

            var result = BulkCrapUninstaller.Functions.AppUninstaller.LeftoverTargets(new[] { Result(entry) }, true,
                Verifier(keyExists: true), _ => notified = true);

            Assert.AreEqual(1, result.Count);
            Assert.IsFalse(notified);
        }
    }
}
