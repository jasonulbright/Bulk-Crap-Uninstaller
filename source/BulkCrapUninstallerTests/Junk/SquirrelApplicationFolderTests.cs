using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders;
using UninstallTools.Junk.Finders.Drive;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The folder of an uninstalled Squirrel application is offered, and nothing else near it.
    /// The folders are made below a temporary folder that stands in for the local application data folder.
    /// </summary>
    [TestClass]
    public class SquirrelApplicationFolderTests
    {
        // A key that does not exist: the application was registered there and is uninstalled
        private const string GoneRegistryPath = @"HKEY_CURRENT_USER\Software\BcuFixture-Squirrel-Gone\Uninstall\ExampleChat";
        private const string ExistingRegistryPath = @"HKEY_CURRENT_USER\Software";

        private string _dir;
        private string _local;
        private string _appFolder;
        private string _siblingFolder;
        private InstallLocationTrustEnvironment _env;

        [TestInitialize]
        public void CreateFolders()
        {
            _dir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "squirrel", Guid.NewGuid().ToString("N"));
            _local = Path.Combine(_dir, "Local");
            _appFolder = Path.Combine(_local, "ExampleChat");
            _siblingFolder = Path.Combine(_local, "OtherProduct");

            // The state after the uninstall: the version folder is gone, Update.exe, the packages and a log stay
            Directory.CreateDirectory(Path.Combine(_appFolder, "packages"));
            File.WriteAllText(Path.Combine(_appFolder, "Update.exe"), "x");
            File.WriteAllText(Path.Combine(_appFolder, "SquirrelSetup.log"), "x");
            File.WriteAllText(Path.Combine(_appFolder, "packages", "RELEASES"), "x");
            Directory.CreateDirectory(_siblingFolder);
            File.WriteAllText(Path.Combine(_siblingFolder, "data.db"), "x");

            _env = new InstallLocationTrustEnvironment
            {
                ProgramRoots = [Path.Combine(_local, "Programs")],
                ForbiddenFolders = [_local],
                ForbiddenNames = ["Common Files", "Microsoft", "Temp"]
            };
        }

        [TestCleanup]
        public void DeleteFolders()
        {
            if (!Directory.Exists(_dir)) return;

            // A junction is removed as a link first, so that the folder behind it is not entered
            if (Directory.Exists(_appFolder) && File.GetAttributes(_appFolder).HasFlag(FileAttributes.ReparsePoint))
                Directory.Delete(_appFolder);

            Directory.Delete(_dir, true);
        }

        private static string UninstallStringOf(string folder) => $"\"{Path.Combine(folder, "Update.exe")}\" --uninstall";

        private ApplicationUninstallerEntry App(string folder = null, string registryPath = GoneRegistryPath) => new()
        {
            DisplayName = "Example Chat",
            Publisher = "Example Vendor",
            RegistryKeyName = "ExampleChat",
            RegistryPath = registryPath,
            UninstallString = UninstallStringOf(folder ?? _appFolder),
            UninstallerKind = UninstallerType.Squirrel
        };

        private List<IJunkResult> Scan(ApplicationUninstallerEntry target, params ApplicationUninstallerEntry[] others)
        {
            var scanner = new SpecificUninstallerKindScanner { TrustEnvironment = _env, LocalAppData = _local };
            scanner.Setup(new[] { target }.Concat(others).ToList());
            return JunkManager.CleanUpResults(scanner.FindJunk(target).ToList(), _ => 0, _env).ToList();
        }

        /// <summary>
        /// The scan of both scanners that can offer the folder, merged as a real scan merges them. Squirrel writes
        /// the folder of the application as the install location, so the install location scanner sees it too.
        /// </summary>
        private List<IJunkResult> ScanWithInstallLocation(ApplicationUninstallerEntry target, params ApplicationUninstallerEntry[] others)
        {
            target.InstallLocation ??= _appFolder;
            var all = new[] { target }.Concat(others).ToList();
            InstallLocationTrustClassifier.Prepare(all, all);
            var results = new List<IJunkResult>();
            foreach (var scanner in new JunkCreatorBase[]
                     {
                         new InstallLocationScanner { TrustEnvironment = _env, LocalAppData = _local },
                         new SpecificUninstallerKindScanner { TrustEnvironment = _env, LocalAppData = _local }
                     })
            {
                scanner.Setup(all);
                results.AddRange(scanner.FindJunk(target));
            }

            return JunkManager.CleanUpResults(results, _ => 0, _env).ToList();
        }

        /// <summary>
        /// A scan through the junk manager with every scanner that can offer a folder of the application: by its
        /// install location, by its uninstaller kind, by the folder of its uninstaller and by a name match in the
        /// data folders. The name of the folder matches the product name.
        /// </summary>
        private List<FileSystemJunk> FullScan(ApplicationUninstallerEntry target, params ApplicationUninstallerEntry[] others)
        {
            target.DisplayName = "ExampleChat";
            target.InstallLocation ??= _appFolder;
            var all = new[] { target }.Concat(others).ToList();
            var scanners = new List<IJunkCreator>
            {
                new InstallLocationScanner { TrustEnvironment = _env, LocalAppData = _local },
                new SpecificUninstallerKindScanner { TrustEnvironment = _env, LocalAppData = _local },
                new UninstallerLocationScanner(),
                new CommonDriveJunkScanner { SearchDirs = [_local], TrustEnvironment = _env, LocalAppData = _local }
            };

            return JunkManager.FindJunk([target], all, _ => { }, scanners).Cast<FileSystemJunk>().ToList();
        }

        [TestMethod]
        public void FullScan_NameMatchOfTheFolder_DoesNotRaiseTheItemAboveGood()
        {
            var result = FullScan(App()).Single();

            Assert.AreEqual(_appFolder, result.Path.FullName);
            Assert.AreEqual(ConfidenceLevel.Good, result.Confidence.GetConfidence());
        }

        [TestMethod]
        public void FullScan_FolderThatIsAJunction_IsNotOffered()
        {
            Directory.Delete(_appFolder, true);
            CreateJunction(_appFolder, _siblingFolder);

            Assert.AreEqual(0, FullScan(App()).Count);
            Assert.IsTrue(File.Exists(Path.Combine(_siblingFolder, "data.db")));
        }

        [TestMethod]
        public void FullScan_FolderThatHoldsAnotherSquirrelApplication_IsNotOffered()
        {
            var other = Path.Combine(_appFolder, "OtherChat");
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(other, "Update.exe"), "x");

            Assert.AreEqual(0, FullScan(App()).Count);
        }

        [TestMethod]
        public void FullScan_NothingInsideAFolderThatFailsTheChecks_IsOffered()
        {
            // A folder inside with the name of the product would match by name
            Directory.CreateDirectory(Path.Combine(_appFolder, "ExampleChat"));
            var other = Path.Combine(_appFolder, "OtherChat");
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(other, "Update.exe"), "x");

            Assert.AreEqual(0, FullScan(App()).Count);
        }

        [TestMethod]
        public void FullScan_ApplicationThatIsStillInstalled_GetsNothing()
        {
            Assert.AreEqual(0, FullScan(App(registryPath: ExistingRegistryPath)).Count);
        }

        /// <summary>The scan of <see cref="FullScan" /> for a caller that states that the target is not installed.</summary>
        private List<string> PreviewScan(ApplicationUninstallerEntry target, params ApplicationUninstallerEntry[] others)
        {
            target.DisplayName = "ExampleChat";
            target.InstallLocation ??= _appFolder;
            var all = new[] { target }.Concat(others).ToList();
            var scanners = new List<IJunkCreator>
            {
                new InstallLocationScanner { TrustEnvironment = _env, LocalAppData = _local },
                new SpecificUninstallerKindScanner { TrustEnvironment = _env, LocalAppData = _local },
                new UninstallerLocationScanner(),
                new CommonDriveJunkScanner { SearchDirs = [_local], TrustEnvironment = _env, LocalAppData = _local }
            };

            return JunkManager.FindJunk([target], all, _ => { }, scanners, true).Cast<FileSystemJunk>()
                .Select(x => x.Path.FullName + " | " + x.Confidence.GetConfidence()).OrderBy(x => x).ToList();
        }

        [TestMethod]
        public void PreviewScan_ApplicationThatIsStillInstalled_GetsWhatTheScanAfterTheUninstallGets()
        {
            // A dry run of an uninstall scans the application while its uninstall key exists
            var afterUninstall = FullScan(App()).Select(x => x.Path.FullName + " | " + x.Confidence.GetConfidence()).OrderBy(x => x).ToList();

            var preview = PreviewScan(App(registryPath: ExistingRegistryPath));

            Assert.AreEqual(1, afterUninstall.Count);
            CollectionAssert.AreEqual(afterUninstall, preview);
        }

        [TestMethod]
        public void PreviewScan_FolderThatAnotherEntryUses_GetsNothing()
        {
            var other = new ApplicationUninstallerEntry
            {
                DisplayName = "Example Plugin", RegistryPath = ExistingRegistryPath,
                InstallLocation = Path.Combine(_appFolder, "plugin")
            };

            Assert.AreEqual(0, PreviewScan(App(registryPath: ExistingRegistryPath), other).Count);
        }

        [TestMethod]
        public void FullScan_FolderOfAnotherKindWithTheSameName_IsStillFoundByName()
        {
            // The rule is for Squirrel entries only: the name match of other entries is not changed
            var target = App();
            target.UninstallerKind = UninstallerType.Unknown;
            target.UninstallString = "\"" + Path.Combine(_dir, "Elsewhere", "uninstall.exe") + "\"";
            target.InstallLocation = Path.Combine(_dir, "Elsewhere");

            Assert.IsTrue(FullScan(target).Any(x => x.Path.FullName == _appFolder));
        }

        [TestMethod]
        public void CapAtGood_AppliesOnlyToTheMarkedFolder()
        {
            var marked = new FileSystemJunk(new DirectoryInfo(_appFolder), App(), null);
            marked.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            marked.Confidence.Add(ConfidenceRecords.SquirrelApplicationFolder);
            marked.Confidence.Add(ConfidenceRecords.ProductNamePerfectMatch);
            var plain = new FileSystemJunk(new DirectoryInfo(_siblingFolder), App(), null);
            plain.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            plain.Confidence.Add(ConfidenceRecords.ProductNamePerfectMatch);

            var cleaned = JunkManager.CleanUpResults([marked, plain], _ => 0, _env).ToList();

            Assert.AreEqual(ConfidenceLevel.Good, cleaned[0].Confidence.GetConfidence());
            Assert.AreEqual(ConfidenceLevel.VeryGood, cleaned[1].Confidence.GetConfidence());
        }

        [TestMethod]
        public void CapAtGood_KeepsALowerLevel()
        {
            var marked = new FileSystemJunk(new DirectoryInfo(_appFolder), App(), null);
            marked.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            marked.Confidence.Add(ConfidenceRecords.SquirrelApplicationFolder);
            marked.Confidence.Add(ConfidenceRecords.DirectoryStillUsed);

            var cleaned = JunkManager.CleanUpResults([marked], _ => 0, _env).Single();

            Assert.AreEqual(ConfidenceLevel.Bad, cleaned.Confidence.GetConfidence());
            Assert.AreEqual(-3, cleaned.Confidence.GetRawConfidence());
        }

        [TestMethod]
        public void WithInstallLocation_TheFolderIsOfferedOnce_AndIsGood()
        {
            var result = (FileSystemJunk)ScanWithInstallLocation(App()).Single();

            Assert.AreEqual(_appFolder, result.Path.FullName);
            Assert.AreEqual(1, result.Confidence.ConfidenceParts.Count(x => x == ConfidenceRecords.ExplicitConnection));
            Assert.AreEqual(ConfidenceLevel.Good, result.Confidence.GetConfidence());
        }

        [TestMethod]
        public void WithInstallLocation_FolderThatIsAJunction_IsNotOffered()
        {
            Directory.Delete(_appFolder, true);
            CreateJunction(_appFolder, _siblingFolder);

            Assert.AreEqual(0, ScanWithInstallLocation(App()).Count);
        }

        [TestMethod]
        public void WithInstallLocation_FolderThatHoldsAnotherSquirrelApplication_IsNotOffered()
        {
            var other = Path.Combine(_appFolder, "OtherChat");
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(other, "Update.exe"), "x");

            Assert.AreEqual(0, ScanWithInstallLocation(App()).Count);
        }

        [TestMethod]
        public void WithInstallLocation_ApplicationThatIsStillInstalled_GetsNothing()
        {
            Assert.AreEqual(0, ScanWithInstallLocation(App(registryPath: ExistingRegistryPath)).Count);
        }

        [TestMethod]
        public void WithInstallLocation_FolderThatAnotherEntryUses_GetsNothing()
        {
            var inside = new ApplicationUninstallerEntry
            {
                DisplayName = "Example Plugin", RegistryPath = ExistingRegistryPath,
                InstallLocation = Path.Combine(_appFolder, "plugin")
            };

            Assert.AreEqual(0, ScanWithInstallLocation(App(), inside).Count);
        }

        [TestMethod]
        public void WithInstallLocation_VersionFolderAsInstallLocation_IsOfferedOnlyWhenTheChecksPass()
        {
            var version = Path.Combine(_appFolder, "app-1.2.3");
            Directory.CreateDirectory(version);
            var target = App();
            target.InstallLocation = version;

            var paths = ScanWithInstallLocation(target).Cast<FileSystemJunk>().Select(x => x.Path.FullName).ToList();
            CollectionAssert.Contains(paths, _appFolder);
            Assert.IsTrue(paths.All(x => x == _appFolder || x == version));

            var other = Path.Combine(_appFolder, "OtherChat");
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(other, "Update.exe"), "x");
            var second = App();
            second.InstallLocation = version;
            Assert.AreEqual(0, ScanWithInstallLocation(second).Count);
        }

        [TestMethod]
        public void WithInstallLocation_OutsideTheFolderOfTheCommand_IsNotOffered()
        {
            var target = App();
            target.InstallLocation = _siblingFolder;

            var paths = ScanWithInstallLocation(target).Cast<FileSystemJunk>().Select(x => x.Path.FullName).ToList();

            CollectionAssert.DoesNotContain(paths, _siblingFolder);
        }

        [TestMethod]
        public void UninstalledApplication_ItsOwnFolderIsOffered_AndNothingElse()
        {
            var result = (FileSystemJunk)Scan(App()).Single();

            Assert.AreEqual(_appFolder, result.Path.FullName);
            Assert.IsTrue(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
            Assert.AreEqual(ConfidenceLevel.Good, result.Confidence.GetConfidence());
        }

        [TestMethod]
        public void UpdateExeAlreadyGone_TheFolderOfTheKeyIsStillOffered()
        {
            File.Delete(Path.Combine(_appFolder, "Update.exe"));

            Assert.AreEqual(_appFolder, ((FileSystemJunk)Scan(App()).Single()).Path.FullName);
        }

        [TestMethod]
        public void QuietCommandOnly_TheFolderIsOffered()
        {
            var target = App();
            target.QuietUninstallString = target.UninstallString + " -s";
            target.UninstallString = null;

            Assert.AreEqual(_appFolder, ((FileSystemJunk)Scan(target).Single()).Path.FullName);
        }

        [TestMethod]
        public void ApplicationThatIsStillInstalled_GetsNothing()
        {
            // The uninstall key exists
            Assert.AreEqual(0, Scan(App(registryPath: ExistingRegistryPath)).Count);
            // Not registered by a key, so the uninstall can not be shown
            Assert.AreEqual(0, Scan(App(registryPath: null)).Count);
        }

        [TestMethod]
        public void LocalAppDataItself_IsNeverOffered()
        {
            // Update.exe directly in the local application data folder
            File.WriteAllText(Path.Combine(_local, "Update.exe"), "x");
            var target = App(_local);

            Assert.IsNull(SquirrelApplicationFolder.GetOwnedFolder(target, _env, _local));
            Assert.AreEqual(0, Scan(target).Count);
        }

        [TestMethod]
        public void ParentOfLocalAppData_IsNeverOffered()
        {
            var target = App(_dir);

            Assert.IsNull(SquirrelApplicationFolder.GetOwnedFolder(target, _env, _local));
            Assert.AreEqual(0, Scan(target).Count);
        }

        [TestMethod]
        public void SiblingFolder_IsNeverOffered()
        {
            // The command leaves the folder of the application through ".."
            var target = App();
            target.UninstallString = $"\"{Path.Combine(_appFolder, "..", "OtherProduct", "..", "ExampleChat", "Update.exe")}\" --uninstall";

            var paths = Scan(target).Cast<FileSystemJunk>().Select(x => x.Path.FullName).ToList();

            CollectionAssert.AreEqual(new[] { _appFolder }, paths);
        }

        [TestMethod]
        public void FolderBelowAVendorFolder_IsNotOffered()
        {
            var nested = Path.Combine(_local, "ExampleVendor", "ExampleChat");
            Directory.CreateDirectory(nested);
            File.WriteAllText(Path.Combine(nested, "Update.exe"), "x");
            var target = App(nested);

            Assert.IsNull(SquirrelApplicationFolder.GetOwnedFolder(target, _env, _local));
            Assert.AreEqual(0, Scan(target).Count);
        }

        [TestMethod]
        [DataRow("Microsoft")]
        [DataRow("Programs")]
        [DataRow("Packages")]
        [DataRow("Temp")]
        [DataRow("SquirrelTemp")]
        [DataRow("temp")]
        // A shared name that only the environment lists
        [DataRow("Common Files")]
        public void SharedFolderOfLocalAppData_IsNeverOffered(string name)
        {
            var folder = Path.Combine(_local, name);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "Update.exe"), "x");
            var target = App(folder);

            Assert.IsNull(SquirrelApplicationFolder.GetOwnedFolder(target, _env, _local));
            Assert.AreEqual(0, Scan(target).Count);
        }

        [TestMethod]
        public void FolderThatAnotherEntryUses_GetsNothing()
        {
            var inside = new ApplicationUninstallerEntry
            {
                DisplayName = "Example Plugin", RegistryPath = ExistingRegistryPath,
                InstallLocation = Path.Combine(_appFolder, "plugin")
            };
            var twin = App(registryPath: ExistingRegistryPath);
            twin.DisplayName = "Example Chat (second entry)";

            Assert.AreEqual(0, Scan(App(), inside).Count);
            Assert.AreEqual(0, Scan(App(), twin).Count);
        }

        [TestMethod]
        public void FolderThatHoldsAnotherSquirrelApplication_GetsNothing()
        {
            var other = Path.Combine(_appFolder, "OtherChat");
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(other, "Update.exe"), "x");

            Assert.IsTrue(SquirrelApplicationFolder.HoldsAnotherApplication(_appFolder));
            Assert.AreEqual(0, Scan(App()).Count);
        }

        [TestMethod]
        public void OwnVersionAndPackageFolders_DoNotCountAsAnotherApplication()
        {
            var version = Path.Combine(_appFolder, "app-1.2.3");
            Directory.CreateDirectory(version);
            File.WriteAllText(Path.Combine(version, "Update.exe"), "x");
            File.WriteAllText(Path.Combine(_appFolder, "packages", "Update.exe"), "x");

            Assert.IsFalse(SquirrelApplicationFolder.HoldsAnotherApplication(_appFolder));
            Assert.AreEqual(1, Scan(App()).Count);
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
        public void FolderThatIsAJunction_IsNotOffered()
        {
            Directory.Delete(_appFolder, true);
            CreateJunction(_appFolder, _siblingFolder);
            var target = App();

            Assert.AreEqual(_appFolder, SquirrelApplicationFolder.GetOwnedFolder(target, _env, _local));
            Assert.IsFalse(SquirrelApplicationFolder.IsRealFolder(_appFolder));
            Assert.AreEqual(0, Scan(target).Count);
            Assert.IsTrue(File.Exists(Path.Combine(_siblingFolder, "data.db")));
        }

        [TestMethod]
        public void PlainFolder_IsReal()
        {
            Assert.IsTrue(SquirrelApplicationFolder.IsRealFolder(_appFolder));
            Assert.IsFalse(SquirrelApplicationFolder.IsRealFolder(Path.Combine(_local, "Missing")));
        }

        [TestMethod]
        public void EntryOfAnotherKind_IsNotHandledAsSquirrel()
        {
            var target = App();
            target.UninstallerKind = UninstallerType.Unknown;

            Assert.IsNull(SquirrelApplicationFolder.GetOwnedFolder(target, _env, _local));
            Assert.AreEqual(0, Scan(target).Count);
        }

        [TestMethod]
        public void QuietCommandThatNamesAnotherFolder_GetsNothing()
        {
            var target = App();
            target.QuietUninstallString = UninstallStringOf(_siblingFolder) + " -s";

            Assert.IsNull(SquirrelApplicationFolder.GetOwnedFolder(target, _env, _local));
            Assert.AreEqual(0, Scan(target).Count);
        }

        [TestMethod]
        public void CommandWithOtherArguments_GetsNothing()
        {
            var target = App();
            target.UninstallString = UninstallStringOf(_appFolder) + " --processStart other.exe";

            Assert.AreEqual(0, Scan(target).Count);
        }

        [TestMethod]
        public void ConsoleGuard_KeepsLocalAppDataAndAllowsTheFolderOfTheApplication()
        {
            var target = App();
            bool IsProtected(string path) => JunkExecutor.IsProtected(new FileSystemJunk(new DirectoryInfo(path), target, null), out _);

            Assert.IsFalse(IsProtected(_appFolder));
            Assert.IsTrue(IsProtected(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)));
        }

        [TestMethod]
        public void CleanUpResults_NeverOffersLocalAppDataItself()
        {
            var junk = new FileSystemJunk(new DirectoryInfo(_local), App(), null);
            junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);

            Assert.AreEqual(0, JunkManager.CleanUpResults([junk], _ => 0, _env).Count());
        }
    }

    /// <summary>Text rules only: no file and no registry key is read.</summary>
    [TestClass]
    public class SquirrelUninstallerTests
    {
        private const string Local = @"C:\Users\tester\AppData\Local";
        private const string AppFolder = Local + @"\ExampleChat";

        [TestMethod]
        [DataRow("\"" + AppFolder + "\\Update.exe\" --uninstall")]
        [DataRow("\"" + AppFolder + "\\Update.exe\" --uninstall -s")]
        [DataRow("\"" + AppFolder + "\\Update.exe\" --uninstall --silent")]
        [DataRow("\"" + AppFolder + "\\Update.exe\"  -s   --uninstall ")]
        [DataRow(AppFolder + "\\Update.exe --uninstall")]
        [DataRow(AppFolder + "\\update.EXE --uninstall -s")]
        [DataRow(@"C:\Users\tester\AppData\Local\Other\..\ExampleChat\Update.exe --uninstall")]
        public void UninstallCommandOfASquirrelApplication_GivesItsFolder(string command)
        {
            Assert.IsTrue(SquirrelUninstaller.TryGetApplicationFolder(command, Local, out var folder), command);
            Assert.AreEqual(AppFolder, folder);
        }

        [TestMethod]
        public void FolderNameWithSpaces_IsReadFromAnUnquotedCommand()
        {
            Assert.IsTrue(SquirrelUninstaller.TryGetApplicationFolder(Local + @"\Example Chat\Update.exe --uninstall", Local, out var folder));
            Assert.AreEqual(Local + @"\Example Chat", folder);
        }

        [TestMethod]
        [DataRow("\"" + AppFolder + "\\Update.exe\"")]
        [DataRow("\"" + AppFolder + "\\Update.exe\" --install .")]
        [DataRow("\"" + AppFolder + "\\Update.exe\" --uninstall --processStart app.exe")]
        [DataRow("\"" + AppFolder + "\\Update.exe\" --uninstall \"" + Local + "\"")]
        [DataRow("\"" + AppFolder + "\\Update.exe\" --uninstall --uninstall")]
        [DataRow("\"" + AppFolder + "\\Update.exe\" --UNINSTALL")]
        [DataRow("\"" + AppFolder + "\\Update.exe\" /uninstall")]
        [DataRow("\"" + AppFolder + "\\Update.exe\"--uninstall")]
        [DataRow("\"" + AppFolder + "\\Uninstall.exe\" --uninstall")]
        [DataRow("\"" + AppFolder + "\\Update.exe.bak\" --uninstall")]
        [DataRow("\"" + AppFolder + "\\Update.exe --uninstall")]
        [DataRow("\"" + Local + "\\Update.exe\" --uninstall")]
        [DataRow("\"" + Local + "\\ExampleVendor\\ExampleChat\\Update.exe\" --uninstall")]
        [DataRow("\"" + AppFolder + "\\..\\Update.exe\" --uninstall")]
        [DataRow("\"" + AppFolder + "\\..\\..\\Roaming\\ExampleChat\\Update.exe\" --uninstall")]
        [DataRow("\"C:\\Program Files\\ExampleChat\\Update.exe\" --uninstall")]
        [DataRow("\"C:\\Users\\other\\AppData\\Local\\ExampleChat\\Update.exe\" --uninstall")]
        [DataRow("\"%LocalAppData%\\ExampleChat\\Update.exe\" --uninstall")]
        [DataRow("\"\\\\server\\share\\ExampleChat\\Update.exe\" --uninstall")]
        [DataRow("ExampleChat\\Update.exe --uninstall")]
        [DataRow("cmd.exe /c \"" + AppFolder + "\\Update.exe\" --uninstall")]
        [DataRow("")]
        [DataRow(null)]
        public void OtherCommand_IsNotASquirrelUninstallCommand(string command)
        {
            Assert.IsFalse(SquirrelUninstaller.TryGetApplicationFolder(command, Local, out var folder), command);
            Assert.IsNull(folder);
        }

        [TestMethod]
        public void QuietCommand_IsUpdateExeWithTheUninstallAndSilentSwitches()
        {
            Assert.AreEqual("\"" + AppFolder + "\\Update.exe\" --uninstall -s",
                SquirrelUninstaller.GetQuietCommand(AppFolder + @"\Update.exe --uninstall", Local));
            Assert.IsNull(SquirrelUninstaller.GetQuietCommand("\"" + AppFolder + "\\Update.exe\" --install .", Local));
        }

        private static string RealCommand(string switches = "--uninstall") =>
            "\"" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BcuFixtureSquirrelApp", "Update.exe") + "\" " + switches;

        [TestMethod]
        public void GetUninstallerType_DetectsTheSquirrelCommandOfTheCurrentUser()
        {
            Assert.AreEqual(UninstallerType.Squirrel, UninstallerTypeAdder.GetUninstallerType(RealCommand()));
            Assert.AreEqual(UninstallerType.Squirrel, UninstallerTypeAdder.GetUninstallerType(RealCommand("--uninstall -s")));
            Assert.AreNotEqual(UninstallerType.Squirrel, UninstallerTypeAdder.GetUninstallerType(RealCommand("--install .")));
            Assert.AreNotEqual(UninstallerType.Squirrel,
                UninstallerTypeAdder.GetUninstallerType("\"C:\\Program Files\\BcuFixtureSquirrelApp\\Update.exe\" --uninstall"));
        }

        [TestMethod]
        public void TypeAdder_SetsTheKindFromTheQuietCommandWhenThereIsNoOtherCommand()
        {
            var entry = new ApplicationUninstallerEntry { QuietUninstallString = RealCommand("--uninstall -s") };

            new UninstallerTypeAdder().AddMissingInformation(entry);

            Assert.AreEqual(UninstallerType.Squirrel, entry.UninstallerKind);
        }

        [TestMethod]
        public void QuietGenerator_AddsTheSilentCommand_OnlyWhenNoneIsRegistered()
        {
            var before = UninstallToolsGlobalConfig.QuietAutomatization;
            try
            {
                var generator = new SquirrelQuietUninstallStringGenerator();
                var entry = new ApplicationUninstallerEntry { UninstallString = RealCommand(), UninstallerKind = UninstallerType.Squirrel };

                UninstallToolsGlobalConfig.QuietAutomatization = false;
                generator.AddMissingInformation(entry);
                Assert.IsFalse(entry.QuietUninstallPossible);

                UninstallToolsGlobalConfig.QuietAutomatization = true;
                generator.AddMissingInformation(entry);
                Assert.AreEqual(RealCommand("--uninstall -s"), entry.QuietUninstallString);

                var registered = new ApplicationUninstallerEntry
                {
                    UninstallString = RealCommand(), QuietUninstallString = "registered", UninstallerKind = UninstallerType.Squirrel
                };
                generator.AddMissingInformation(registered);
                Assert.AreEqual("registered", registered.QuietUninstallString);

                var otherKind = new ApplicationUninstallerEntry { UninstallString = RealCommand(), UninstallerKind = UninstallerType.Unknown };
                generator.AddMissingInformation(otherKind);
                Assert.IsFalse(otherKind.QuietUninstallPossible);
            }
            finally
            {
                UninstallToolsGlobalConfig.QuietAutomatization = before;
            }
        }

        [TestMethod]
        public void TypeCollisions_SquirrelDoesNotRunBesideAnotherInstaller()
        {
            Assert.IsTrue(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Squirrel, [UninstallerType.Msiexec]));
            Assert.IsTrue(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Msiexec, [UninstallerType.Squirrel]));
            Assert.IsTrue(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Squirrel, [UninstallerType.Squirrel]));
            Assert.IsFalse(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Squirrel, [UninstallerType.Nsis]));
        }
    }
}
