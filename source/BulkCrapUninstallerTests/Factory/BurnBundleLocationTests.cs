using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;

namespace BulkCrapUninstallerTests.Factory
{
    /// <summary>
    ///     A WiX Burn bundle, for example the installer of Python, has no install location in its uninstall key.
    ///     The packages of the bundle have one. Folders are in a temporary folder and the registry is a test key.
    /// </summary>
    [TestClass]
    public class BurnBundleLocationTests
    {
        private static readonly Guid BundleId = Guid.Parse("9b3415f5-afcc-46ea-9954-a8000df10f86");
        private string _root;
        private string _registryPath;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "burn", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _registryPath = @"Software\BcuTests\Burn\" + Guid.NewGuid().ToString("N");
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_root, true);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\BcuTests\Burn", false);
        }

        private string Folder(params string[] parts)
        {
            var path = Path.Combine(new[] { _root }.Concat(parts).ToArray());
            Directory.CreateDirectory(path);
            return path;
        }

        private static ApplicationUninstallerEntry Bundle(Guid? id = null, string installLocation = null)
        {
            var key = (id ?? BundleId).ToString("B");
            return new ApplicationUninstallerEntry
            {
                DisplayName = "Python 3.13.17 (64-bit)",
                IsRegistered = true,
                RegistryKeyName = key,
                BundleProviderKey = id ?? BundleId,
                InstallLocation = installLocation,
                UninstallString = "\"C:\\Users\\Someone\\AppData\\Local\\Package Cache\\" + key + "\\python-3.13.17-amd64.exe\"  /uninstall"
            };
        }

        private static ApplicationUninstallerEntry Package(Guid productCode, string installLocation) => new()
        {
            DisplayName = "Package " + productCode,
            IsRegistered = true,
            RegistryKeyName = productCode.ToString("B"),
            BundleProviderKey = productCode,
            InstallLocation = installLocation,
            UninstallString = "MsiExec.exe /I" + productCode.ToString("B")
        };

        private static Func<ILookup<Guid, BurnBundleLocation.PackageLink>> Packages(params Guid[] ids) =>
            () => ids.ToLookup(_ => BundleId, id => new BurnBundleLocation.PackageLink(id, true));

        private static Func<ILookup<Guid, BurnBundleLocation.PackageLink>> Links(params (Guid Id, bool Own)[] links) =>
            () => links.ToLookup(_ => BundleId, x => new BurnBundleLocation.PackageLink(x.Id, x.Own));

        [TestMethod]
        public void Apply_TheBundleGetsTheFolderThatHoldsMostPackages_AndTheSharedLauncherDoesNotCount()
        {
            var python = Folder("Programs", "Python", "Python313");
            var launcher = Folder("Programs", "Python", "Launcher");
            var core = Guid.NewGuid();
            var executables = Guid.NewGuid();
            var tests = Guid.NewGuid();
            var docs = Guid.NewGuid();
            var shared = Guid.NewGuid();
            var bundle = Bundle();

            BurnBundleLocation.Apply(
            [
                bundle, Package(core, python), Package(executables, python),
                Package(tests, Folder("Programs", "Python", "Python313", "Lib", "test")),
                Package(docs, Folder("Programs", "Python", "Python313", "Doc", "html")),
                Package(shared, launcher), Package(Guid.NewGuid(), null)
            ], Packages(core, executables, tests, docs, shared));

            Assert.AreEqual(python, bundle.InstallLocation);
        }

        [TestMethod]
        public void Apply_APackageThatBurnDidNotRecordForTheBundleDoesNotCount()
        {
            var own = Folder("Programs", "Python", "Python313");
            var other = Folder("Programs", "Other");
            var ownId = Guid.NewGuid();
            var bundle = Bundle();

            // The two packages of the other product have a location but are not dependencies of this bundle
            BurnBundleLocation.Apply([bundle, Package(ownId, own), Package(Guid.NewGuid(), other), Package(Guid.NewGuid(), other)],
                Packages(ownId));

            Assert.AreEqual(own, bundle.InstallLocation);
        }

        [TestMethod]
        public void Apply_PackagesInUnrelatedFoldersGiveNoLocation()
        {
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();
            var bundle = Bundle();

            BurnBundleLocation.Apply([bundle, Package(first, Folder("One")), Package(second, Folder("Two"))],
                Packages(first, second));

            Assert.IsTrue(string.IsNullOrEmpty(bundle.InstallLocation));
        }

        [TestMethod]
        public void Apply_NoPackagesGiveNoLocation()
        {
            var bundle = Bundle();

            BurnBundleLocation.Apply([bundle, Package(Guid.NewGuid(), Folder("One"))], Packages());

            Assert.IsTrue(string.IsNullOrEmpty(bundle.InstallLocation));
        }

        [TestMethod]
        public void Apply_ALocationThatIsAlreadySetIsKept()
        {
            var id = Guid.NewGuid();
            var bundle = Bundle(installLocation: Folder("Own"));

            BurnBundleLocation.Apply([bundle, Package(id, Folder("Package"))], Packages(id));

            Assert.AreEqual(Folder("Own"), bundle.InstallLocation);
        }

        [TestMethod]
        public void Apply_AFolderThatIsNotThereIsNotUsed()
        {
            var id = Guid.NewGuid();
            var bundle = Bundle();

            BurnBundleLocation.Apply([bundle, Package(id, Path.Combine(_root, "Gone"))], Packages(id));

            Assert.IsTrue(string.IsNullOrEmpty(bundle.InstallLocation));
        }

        [TestMethod]
        public void Apply_ADriveRootIsNotUsed()
        {
            var id = Guid.NewGuid();
            var bundle = Bundle();

            BurnBundleLocation.Apply([bundle, Package(id, Path.GetPathRoot(_root))], Packages(id));

            Assert.IsTrue(string.IsNullOrEmpty(bundle.InstallLocation));
        }

        [TestMethod]
        public void Apply_OtherEntriesAreNotChanged()
        {
            var id = Guid.NewGuid();
            var package = Package(id, Folder("Package"));
            var plain = new ApplicationUninstallerEntry
            {
                DisplayName = "Plain", IsRegistered = true, UninstallString = "\"C:\\Tool\\unins000.exe\""
            };

            BurnBundleLocation.Apply([plain, package], Packages(id));

            Assert.IsTrue(string.IsNullOrEmpty(plain.InstallLocation));
            Assert.AreEqual(Folder("Package"), package.InstallLocation);
        }

        [TestMethod]
        public void TryGetBundleId_NeedsTheIdOfTheKeyInThePackageCache()
        {
            Assert.IsTrue(BurnBundleLocation.TryGetBundleId(Bundle(), out var id));
            Assert.AreEqual(BundleId, id);

            var otherKey = Bundle();
            otherKey.RegistryKeyName = Guid.NewGuid().ToString("B");
            Assert.IsFalse(BurnBundleLocation.TryGetBundleId(otherKey, out _), "The key is not the bundle in the folder");

            var notCached = Bundle();
            notCached.UninstallString = "\"C:\\Program Files\\Tool\\" + BundleId.ToString("B") + "\\setup.exe\" /uninstall";
            Assert.IsFalse(BurnBundleLocation.TryGetBundleId(notCached, out _), "The program is not in a package cache");

            var notRegistered = Bundle();
            notRegistered.IsRegistered = false;
            Assert.IsFalse(BurnBundleLocation.TryGetBundleId(notRegistered, out _));

            var msi = Package(Guid.NewGuid(), null);
            Assert.IsFalse(BurnBundleLocation.TryGetBundleId(msi, out _), "A package has no program in the package cache");
        }

        [TestMethod]
        public void GetPackagesRemovedWith_ADryRunTakesThePackagesOfTheBundleAsGone_ButNotTheSharedOnes()
        {
            var own = Guid.NewGuid();
            var shared = Guid.NewGuid();
            var bundle = Bundle();
            var ownPackage = Package(own, Folder("Own"));
            var sharedPackage = Package(shared, Folder("Shared"));
            BurnBundleLocation.Apply([bundle, ownPackage, sharedPackage], Links((own, true), (shared, false)));

            var gone = BurnBundleLocation.GetPackagesRemovedWith([bundle], true);

            Assert.HasCount(1, gone);
            Assert.AreSame(ownPackage, gone[0]);
        }

        [TestMethod]
        public void GetPackagesRemovedWith_AfterTheUninstallOnlyAPackageThatIsVerifiedGoneCounts()
        {
            var removed = Guid.NewGuid();
            var stays = Guid.NewGuid();
            var bundle = Bundle();
            var removedPackage = Package(removed, Folder("Removed"));
            var stayingPackage = Package(stays, Folder("Stays"));
            BurnBundleLocation.Apply([bundle, removedPackage, stayingPackage], Links((removed, true), (stays, true)));
            // The registry key of the package is gone, as are its files. The other package is still in the registry.
            var verifier = new UninstallVerifier
            {
                RegKeyExists = entry => entry == stayingPackage,
                MsiProductExists = product => product == stays,
                FileExists = _ => false,
                DirectoryExists = _ => false
            };
            removedPackage.RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Test\" + removed;
            stayingPackage.RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Test\" + stays;

            var gone = BurnBundleLocation.GetPackagesRemovedWith([bundle], false, verifier);

            Assert.HasCount(1, gone);
            Assert.AreSame(removedPackage, gone[0]);
        }

        [TestMethod]
        public void GetPackagesRemovedWith_AnEntryThatIsNotABundleHasNoPackages()
        {
            var package = Package(Guid.NewGuid(), Folder("Own"));

            Assert.IsEmpty(BurnBundleLocation.GetPackagesRemovedWith([package], true));
        }

        [TestMethod]
        public void ReadPackageLinks_ListsTheKeysThatNameTheBundleAsDependent_AndTellsTheSharedOnes()
        {
            var own = Guid.NewGuid();
            var shared = Guid.NewGuid();
            var other = Guid.NewGuid();
            var otherBundle = Guid.NewGuid();
            var path = _registryPath + @"\Dependencies";
            using (var dependencies = Registry.CurrentUser.CreateSubKey(path))
            {
                dependencies.CreateSubKey(own.ToString("B") + @"\Dependents\" + BundleId.ToString("B")).Dispose();
                dependencies.CreateSubKey(shared.ToString("B") + @"\Dependents\" + BundleId.ToString("B")).Dispose();
                dependencies.CreateSubKey(shared.ToString("B") + @"\Dependents\" + otherBundle.ToString("B")).Dispose();
                dependencies.CreateSubKey(other.ToString("B") + @"\Dependents\" + otherBundle.ToString("B")).Dispose();
                // The key of the bundle itself and a key without dependents
                dependencies.CreateSubKey("CPython-3.13" + @"\Dependents\" + BundleId.ToString("B")).Dispose();
                dependencies.CreateSubKey(Guid.NewGuid().ToString("B")).Dispose();
            }

            var links = BurnBundleLocation.ReadPackageLinks(RegistryHive.CurrentUser, RegistryView.Default, path)
                .ToLookup(x => x.Bundle, x => x.Link);

            CollectionAssert.AreEquivalent(
                new[] { new BurnBundleLocation.PackageLink(own, true), new BurnBundleLocation.PackageLink(shared, false) },
                links[BundleId].ToArray());
            CollectionAssert.AreEquivalent(
                new[] { new BurnBundleLocation.PackageLink(shared, false), new BurnBundleLocation.PackageLink(other, true) },
                links[otherBundle].ToArray());
        }

        [TestMethod]
        public void GetCommonLocation_AProgramFolderThatWinsTheMajority_IsNotUsed()
        {
            var programFiles = Folder("Program Files");
            var env = new InstallLocationTrustEnvironment { ProgramRoots = [programFiles] };

            // Most packages are in the program folder or directly below it: the folder that wins is the program folder itself
            var winner = BurnBundleLocation.GetCommonLocation(
                [programFiles, Path.Combine(programFiles, "A"), Path.Combine(programFiles, "B")], env);

            Assert.IsNull(winner);
        }

        [TestMethod]
        public void GetCommonLocation_AFolderThatHoldsAProtectedFolder_IsNotUsed()
        {
            var vendor = Folder("Vendor");
            var env = new InstallLocationTrustEnvironment { ForbiddenFolders = [Path.Combine(vendor, "Shared")] };

            Assert.IsNull(BurnBundleLocation.GetCommonLocation([vendor, Path.Combine(vendor, "A")], env));
        }

        [TestMethod]
        public void GetCommonLocation_AFolderOfThePackagesThatIsNotProtected_IsUsed()
        {
            var vendor = Folder("Vendor");
            var env = new InstallLocationTrustEnvironment { ProgramRoots = [Folder("Program Files")] };

            Assert.AreEqual(vendor, BurnBundleLocation.GetCommonLocation([vendor, Path.Combine(vendor, "A")], env));
        }

        // The temporary folder is under a profile, so it already gives a weak location. The test makes the folder of the
        // fixture a program folder, so that a registered location in it is strong and only the cap can make it weak.
        private void WithProgramFolder(string folder, Action test)
        {
            var old = UninstallToolsGlobalConfig.CustomProgramFiles;
            try
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = [folder];
                test();
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = old;
            }
        }

        [TestMethod]
        public void Apply_ADerivedLocation_IsMarkedAndIsNeverStrong()
        {
            var programs = Folder("Programs");
            var python = Folder("Programs", "Python 3.13.17 (64-bit)");
            var core = Guid.NewGuid();
            var bundle = Bundle();
            BurnBundleLocation.Apply([bundle, Package(core, python)], Packages(core));
            // The folder is named like the bundle: a registered location of that name is strong
            var registered = Bundle(Guid.NewGuid(), python);

            WithProgramFolder(programs, () =>
            {
                Assert.IsTrue(bundle.InstallLocationDerived);
                Assert.AreEqual(python, bundle.InstallLocation);
                Assert.AreEqual(InstallLocationTrust.Strong, registered.GetInstallLocationTrust());
                Assert.AreEqual(InstallLocationTrust.Weak, bundle.GetInstallLocationTrust());

                // The same through Prepare, which the scan uses
                var other = Bundle();
                BurnBundleLocation.Apply([other, Package(core, python)], Packages(core));
                InstallLocationTrustClassifier.Prepare([other], [other]);
                Assert.AreEqual(InstallLocationTrust.Weak, other.GetInstallLocationTrust());
            });
        }

        [TestMethod]
        public void ADerivedLocation_HasNoOwnershipEvidence_AndNoProcessFilter()
        {
            var programs = Folder("Programs");
            var python = Folder("Programs", "Python 3.13.17 (64-bit)");
            var core = Guid.NewGuid();
            var bundle = Bundle();
            BurnBundleLocation.Apply([bundle, Package(core, python)], Packages(core));
            var registered = Bundle(Guid.NewGuid(), python);

            WithProgramFolder(programs, () =>
            {
                var env = new InstallLocationTrustEnvironment { ProgramRoots = [programs] };
                Assert.IsTrue(InstallLocationTrustClassifier.LocationHasOwnershipEvidence(registered, env));
                Assert.IsFalse(InstallLocationTrustClassifier.LocationHasOwnershipEvidence(bundle, env));
                Assert.IsNotEmpty(UninstallTools.Uninstaller.BulkUninstallEntry.GetProcessFilters(registered));
                Assert.IsEmpty(UninstallTools.Uninstaller.BulkUninstallEntry.GetProcessFilters(bundle));
            });
        }

        // What the console offers for a Python-like bundle: the folder that the packages left behind.
        private List<string> OfferedAt(ApplicationUninstallerEntry bundle, ConfidenceLevel level, params ApplicationUninstallerEntry[] packages)
        {
            var scanner = new UninstallTools.Junk.Finders.Drive.InstallLocationScanner();
            scanner.Setup(new[] { bundle }.Concat(packages).ToList());
            var found = scanner.FindJunk(bundle).ToList();
            return BCU_console.JunkExecutor.Scan(found, level, []).Where(x => x.Status != BCU_console.JunkStatus.Protected)
                .Select(x => x.Item).ToList();
        }

        [TestMethod]
        public void LeftoverFolderOfADerivedLocation_IsOfferedAtBadAndNotAtGood_ButARegisteredOneIsOfferedAtGood()
        {
            var programs = Folder("Programs");
            var python = Folder("Programs", "Python 3.13.17 (64-bit)");
            Folder("Programs", "Python 3.13.17 (64-bit)", "Lib", "site-packages");
            var core = Guid.NewGuid();
            var bundle = Bundle();
            // The packages of the bundle are still in the list of the scan: the folder is "still used" by them
            var package = Package(core, python);
            BurnBundleLocation.Apply([bundle, package], Packages(core));
            var registered = Bundle(Guid.NewGuid(), python);

            WithProgramFolder(programs, () =>
            {
                CollectionAssert.Contains(OfferedAt(registered, ConfidenceLevel.Good), python);

                // Derived: weak, no ownership evidence, and the stale packages keep the folder in use
                Assert.AreEqual(InstallLocationTrust.Weak, bundle.GetInstallLocationTrust());
                CollectionAssert.DoesNotContain(OfferedAt(bundle, ConfidenceLevel.Good, package), python);
                CollectionAssert.Contains(OfferedAt(bundle, ConfidenceLevel.Bad, package), python);
            });
        }

        [TestMethod]
        public void Apply_ALocationThatTheBundleRegistered_IsNotMarkedAsDerived()
        {
            var bundle = Bundle(installLocation: Folder("Registered"));

            BurnBundleLocation.Apply([bundle], Packages());

            Assert.IsFalse(bundle.InstallLocationDerived);
        }

        [TestMethod]
        public void MergeLinks_TheSameDependencyFromSeveralHives_IsOneLink()
        {
            var package = Guid.NewGuid();
            var links = BurnBundleLocation.MergeLinks(
            [
                (BundleId, new BurnBundleLocation.PackageLink(package, true)),
                (BundleId, new BurnBundleLocation.PackageLink(package, true)),
                (BundleId, new BurnBundleLocation.PackageLink(package, true))
            ]);

            Assert.AreEqual(1, links[BundleId].Count());
            Assert.IsTrue(links[BundleId].Single().OnlyThisBundle);
        }

        [TestMethod]
        public void MergeLinks_AnotherBundleInAnotherHive_MakesThePackageShared()
        {
            var package = Guid.NewGuid();
            var other = Guid.NewGuid();
            var links = BurnBundleLocation.MergeLinks(
            [
                (BundleId, new BurnBundleLocation.PackageLink(package, true)),
                (other, new BurnBundleLocation.PackageLink(package, true))
            ]);

            Assert.IsFalse(links[BundleId].Single().OnlyThisBundle);
            Assert.IsFalse(links[other].Single().OnlyThisBundle);
        }

        [TestMethod]
        public void ReadPackageLinks_AMissingKeyGivesNothing()
        {
            Assert.IsEmpty(BurnBundleLocation.ReadPackageLinks(RegistryHive.CurrentUser, RegistryView.Default,
                _registryPath + @"\Missing"));
        }
    }
}
