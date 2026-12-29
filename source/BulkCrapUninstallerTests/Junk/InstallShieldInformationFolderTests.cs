using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Drive;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The setup information folder of an uninstalled InstallShield product is offered, and nothing else near it.
    /// The folders are made below a temporary folder that stands in for Program Files.
    /// </summary>
    [TestClass]
    public class InstallShieldInformationFolderTests
    {
        private const string ProductKey = "{E52D7D07-0000-4000-8000-000000000001}";
        private const string OtherKey = "{A1B2C3D4-0000-4000-8000-000000000002}";

        // A key that does not exist: the application was registered there and is uninstalled
        private const string GoneRegistryPath = @"HKEY_CURRENT_USER\Software\BcuFixture-InstallShield-Gone\Uninstall\" + ProductKey;

        private string _dir;
        private string _programFiles;
        private string _container;
        private string _productFolder;
        private string _otherFolder;
        private string _runtimeFolder;
        private InstallLocationTrustEnvironment _env;

        [TestInitialize]
        public void CreateFolders()
        {
            _dir = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            _programFiles = Path.Combine(_dir, "Program Files (x86)");
            _container = Path.Combine(_programFiles, InstallShieldInformationFolder.ContainerName);
            _productFolder = Path.Combine(_container, ProductKey);
            _otherFolder = Path.Combine(_container, OtherKey);
            _runtimeFolder = Path.Combine(_programFiles, "Common Files", "InstallShield");

            // The state after the uninstall: setup.exe is gone, another setup file stays
            Directory.CreateDirectory(_productFolder);
            File.WriteAllText(Path.Combine(_productFolder, "_setup.dll"), "x");
            Directory.CreateDirectory(_otherFolder);
            File.WriteAllText(Path.Combine(_otherFolder, "setup.exe"), "x");
            Directory.CreateDirectory(_runtimeFolder);
            File.WriteAllText(Path.Combine(_runtimeFolder, "runtime.dll"), "x");

            _env = new InstallLocationTrustEnvironment
            {
                ProgramRoots = [_programFiles],
                ForbiddenNames = ["Common Files", InstallShieldInformationFolder.ContainerName]
            };
        }

        [TestCleanup]
        public void DeleteFolders()
        {
            if (!Directory.Exists(_dir)) return;

            // A junction is removed as a link first, so that the folder behind it is not entered
            foreach (var link in new[] { _productFolder, _container })
            {
                if (Directory.Exists(link) && File.GetAttributes(link).HasFlag(FileAttributes.ReparsePoint))
                    Directory.Delete(link);
            }

            Directory.Delete(_dir, true);
        }

        private static string UninstallStringOf(string folder) =>
            $"\"{Path.Combine(folder, "setup.exe")}\" -runfromtemp -l0x0409 -removeonly";

        private ApplicationUninstallerEntry Product(string registryPath = GoneRegistryPath)
        {
            var uninstallString = UninstallStringOf(_productFolder);
            return new ApplicationUninstallerEntry
            {
                DisplayName = "Example Viewer 2019",
                Publisher = "Example Vendor",
                RegistryKeyName = ProductKey,
                RegistryPath = registryPath,
                UninstallString = uninstallString,
                UninstallerKind = UninstallerTypeAdder.GetUninstallerType(uninstallString)
            };
        }

        private List<IJunkResult> Scan(ApplicationUninstallerEntry target, params ApplicationUninstallerEntry[] others)
        {
            var scanner = new SpecificUninstallerKindScanner { TrustEnvironment = _env };
            scanner.Setup(new[] { target }.Concat(others).ToList());
            return JunkManager.CleanUpResults(scanner.FindJunk(target).ToList(), _ => 0, _env).ToList();
        }

        [TestMethod]
        public void InstallScript_OnlyTheRemovedProductsSetupFolderIsOffered()
        {
            var target = Product();
            target.UninstallString = $@"RunDll32 C:\PROGRA~2\COMMON~1\INSTAL~1\PROFES~1\RunTime\09\00\Intel32\Ctor.dll,LaunchSetup ""{_productFolder}\setup.exe"" -l0x9";
            target.UninstallerKind = UninstallerTypeAdder.GetUninstallerType(target.UninstallString);

            var result = (FileSystemJunk)Scan(target).Single();
            Assert.AreEqual(_productFolder, result.Path.FullName);
            Assert.IsTrue(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.FolderNamedAfterUninstallKey));

            var other = Product(@"HKEY_CURRENT_USER\Software");
            other.UninstallString = target.UninstallString;
            Assert.AreEqual(0, Scan(target, other).Count);
            Assert.AreEqual(0, Scan(other).Count);
        }

        [TestMethod]
        public void InstallScript_AliasesCanProtectButCannotEstablishOwnership()
        {
            var target = Product();
            var alias = $@"RunDll32 C:\Shared\Ctor.dll,LaunchSetup ""{_otherFolder}\..\{ProductKey}\setup.exe""";
            var other = new ApplicationUninstallerEntry { QuietUninstallString = alias };
            Assert.AreEqual(0, Scan(target, other).Count);

            // Exercise the ownership guard independently of how the scanner classifies a short path.
            target.UninstallerKind = UninstallerType.InstallShield;
            target.UninstallString = $@"RunDll32 C:\Shared\Ctor.dll,LaunchSetup ""{_programFiles}\INSTAL~1\{ProductKey}\setup.exe""";
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(target, _env));

            target.UninstallString = $@"RunDll32 C:\Shared\Ctor.dll,LaunchSetup ""{_container}\{{E52D7~1\setup.exe""";
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(target, _env));

            target.UninstallString = $@"RunDll32 \\server\share\Ctor.dll,LaunchSetup ""{_productFolder}\setup.exe""";
            target.UninstallerKind = UninstallerTypeAdder.GetUninstallerType(target.UninstallString);
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(target, _env));
        }

        [TestMethod]
        public void InstallScript_DoesNotSearchArbitraryArgumentsForAnOwnedPath()
        {
            var target = Product();
            var setup = Path.Combine(_productFolder, "setup.exe");
            foreach (var command in new[]
            {
                $@"RunDll32 C:\Shared\Ctor.dll,LaunchSetup ""{_otherFolder}\setup.exe"" ""{setup}""",
                $@"RunDll32 C:\Shared\Ctor.dll,LaunchSetup ""{_productFolder}\other.exe""",
                $@"RunDll32 C:\Shared\Ctor.dll,LaunchSetup ""{_otherFolder}\..\{ProductKey}\setup.exe""",
                $@"RunDll32 C:\Shared\Other.dll,LaunchSetup ""{setup}""",
                $@"RunDll32 C:\Shared\Ctor.dll,Other ""{setup}""",
                $@"other.exe C:\Shared\Ctor.dll,LaunchSetup ""{setup}"""
            })
            {
                target.UninstallString = command;
                Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(target, _env), command);
            }
        }

        [TestMethod]
        public void UninstalledProduct_ItsOwnFolderIsOffered_AndNothingElse()
        {
            var target = Product();
            Assert.AreEqual(UninstallerType.InstallShield, target.UninstallerKind);
            Assert.IsFalse(File.Exists(target.UninstallerFullFilename));

            var result = (FileSystemJunk)Scan(target).Single();

            Assert.AreEqual(_productFolder, result.Path.FullName);
            Assert.AreEqual(ConfidenceLevel.VeryGood, result.Confidence.GetConfidence());
            Assert.IsTrue(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
            Assert.IsTrue(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.FolderNamedAfterUninstallKey));
        }

        [TestMethod]
        public void UninstalledProduct_WithUninstallerStillInTheFolder_OnlyItsOwnFolderIsOffered()
        {
            File.WriteAllText(Path.Combine(_productFolder, "setup.exe"), "x");

            var result = (FileSystemJunk)Scan(Product()).Single();

            Assert.AreEqual(_productFolder, result.Path.FullName);
        }

        [TestMethod]
        public void SiblingFolder_Container_AndSharedRuntime_AreNeverOffered()
        {
            var other = new ApplicationUninstallerEntry
            {
                DisplayName = "Other Product",
                RegistryKeyName = OtherKey,
                UninstallString = UninstallStringOf(_otherFolder),
                UninstallerKind = UninstallerType.InstallShield
            };

            var paths = Scan(Product(), other).Cast<FileSystemJunk>().Select(x => x.Path.FullName).ToList();

            CollectionAssert.AreEqual(new[] { _productFolder }, paths);
            Assert.IsTrue(Directory.Exists(_otherFolder));
            Assert.IsTrue(Directory.Exists(_runtimeFolder));
        }

        [TestMethod]
        public void InstalledProduct_CallerStatesThatItIsNotInstalled_GetsTheFolderOfTheScanAfterTheUninstall()
        {
            // A dry run of an uninstall scans the product while its uninstall key exists
            var target = Product(@"HKEY_CURRENT_USER\Software");
            var scanner = new SpecificUninstallerKindScanner { TrustEnvironment = _env, TargetsAreNotInstalled = true };
            scanner.Setup([target]);

            var found = JunkManager.CleanUpResults(scanner.FindJunk(target).ToList(), _ => 0, _env).ToList();

            Assert.AreEqual(_productFolder, ((FileSystemJunk)found.Single()).Path.FullName);
        }

        [TestMethod]
        public void InstalledProduct_GetsNothing()
        {
            File.WriteAllText(Path.Combine(_productFolder, "setup.exe"), "x");

            // The uninstall key exists
            Assert.AreEqual(0, Scan(Product(@"HKEY_CURRENT_USER\Software")).Count);
            // Not registered by a key, so the uninstall can not be shown
            Assert.AreEqual(0, Scan(Product(null)).Count);
        }

        [TestMethod]
        public void FolderUsedByAnotherEntry_GetsNothing()
        {
            var twin = Product(@"HKEY_CURRENT_USER\Software");
            twin.DisplayName = "Example Viewer 2019 (second entry)";

            Assert.AreEqual(0, Scan(Product(), twin).Count);
        }

        [TestMethod]
        public void GetOwnedFolder_NeedsTheFolderOfTheUninstallKeyBelowAProgramFolder()
        {
            Assert.AreEqual(_productFolder, InstallShieldInformationFolder.GetOwnedFolder(Product(), _env));

            // The folder of another product
            var otherFolder = Product();
            otherFolder.UninstallString = UninstallStringOf(_otherFolder);
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(otherFolder, _env));

            // The uninstaller directly in the container, or below the product folder
            var inContainer = Product();
            inContainer.UninstallString = UninstallStringOf(_container);
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(inContainer, _env));
            var deeper = Product();
            deeper.UninstallString = UninstallStringOf(Path.Combine(_productFolder, ProductKey));
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(deeper, _env));

            // A key name that is not a GUID
            var named = Product();
            named.RegistryKeyName = "Example Viewer";
            named.UninstallString = UninstallStringOf(Path.Combine(_container, "Example Viewer"));
            named.UninstallerKind = UninstallerType.InstallShield;
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(named, _env));

            // Another kind of uninstaller
            var otherKind = Product();
            otherKind.UninstallerKind = UninstallerType.Nsis;
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(otherKind, _env));

            // The container is not directly below a program folder
            var noRoots = new InstallLocationTrustEnvironment { ProgramRoots = [_dir] };
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(Product(), noRoots));

            // The shared runtime
            var runtime = Product();
            runtime.UninstallString = UninstallStringOf(_runtimeFolder);
            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(runtime, _env));

            Assert.IsNull(InstallShieldInformationFolder.GetOwnedFolder(null, _env));
        }

        private static void CreateJunction(string link, string target)
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var mklink = System.Diagnostics.Process.Start(startInfo);
            mklink.StandardOutput.ReadToEnd();
            mklink.WaitForExit();
            if (mklink.ExitCode != 0 || !Directory.Exists(link))
                Assert.Inconclusive("A junction can not be created in the temporary folder.");
        }

        [TestMethod]
        public void ProductFolderThatIsAJunction_IsNeitherOfferedNorExcepted()
        {
            Directory.Delete(_productFolder, true);
            CreateJunction(_productFolder, _runtimeFolder);
            var target = Product();

            Assert.AreEqual(_productFolder, InstallShieldInformationFolder.GetOwnedFolder(target, _env));
            Assert.IsFalse(InstallShieldInformationFolder.IsRealFolder(_productFolder));
            Assert.IsFalse(InstallShieldInformationFolder.IsOwnedFolder(target, _productFolder, _env));
            Assert.AreEqual(0, Scan(target).Count);
            Assert.IsTrue(File.Exists(Path.Combine(_runtimeFolder, "runtime.dll")));
        }

        [TestMethod]
        public void ContainerThatIsAJunction_IsNeitherOfferedNorExcepted()
        {
            var realContainer = Path.Combine(_dir, "Elsewhere");
            Directory.CreateDirectory(Path.Combine(realContainer, ProductKey));
            Directory.Delete(_container, true);
            CreateJunction(_container, realContainer);
            var target = Product();

            Assert.IsFalse(InstallShieldInformationFolder.IsOwnedFolder(target, _productFolder, _env));
            Assert.AreEqual(0, Scan(target).Count);
        }

        [TestMethod]
        public void PlainProductFolder_IsExcepted()
        {
            Assert.IsTrue(InstallShieldInformationFolder.IsOwnedFolder(Product(), _productFolder, _env));
            Assert.IsFalse(InstallShieldInformationFolder.IsOwnedFolder(Product(), _otherFolder, _env));
            Assert.IsFalse(InstallShieldInformationFolder.IsOwnedFolder(Product(), _container, _env));
        }

        [TestMethod]
        public void ConsoleGuard_OnlyTheFolderOfTheApplicationItselfIsNotProtected()
        {
            // Paths only: nothing is created below the real program folder
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (string.IsNullOrEmpty(programFiles))
                Assert.Inconclusive("No 32-bit program folder.");

            var container = Path.Combine(programFiles, InstallShieldInformationFolder.ContainerName);
            var productFolder = Path.Combine(container, ProductKey);
            var target = new ApplicationUninstallerEntry
            {
                DisplayName = "Example Viewer 2019",
                RegistryKeyName = ProductKey,
                RegistryPath = GoneRegistryPath,
                UninstallString = UninstallStringOf(productFolder),
                UninstallerKind = UninstallerType.InstallShield
            };

            bool IsProtected(string path) => JunkExecutor.IsProtected(new FileSystemJunk(new DirectoryInfo(path), target, null), out _);

            Assert.IsFalse(IsProtected(productFolder));
            Assert.IsTrue(IsProtected(Path.Combine(container, OtherKey)));
            Assert.IsTrue(IsProtected(container));
            Assert.IsTrue(IsProtected(Path.Combine(productFolder, "sub")));
            // The same folder as an item of another application
            Assert.IsTrue(JunkExecutor.IsProtected(new FileSystemJunk(new DirectoryInfo(productFolder), new ApplicationUninstallerEntry { DisplayName = "Other" }, null), out _));
        }
    }
}
