using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     No process runs in these tests and nothing is deleted by the code under test. Every process start
    ///     is recorded and answered with no process. The folders are fixtures in the temporary folder.
    /// </summary>
    [TestClass]
    public class SimpleDeleteGuardTests
    {
        private readonly List<ProcessStartInfo> _starts = [];
        private Func<ProcessStartInfo, Process> _starter;
        private string _tempDir;

        [TestInitialize]
        public void Setup()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "repro", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);

            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = info =>
            {
                lock (_starts)
                    _starts.Add(info);
                return null;
            };
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }

        private static string CreateFolderWithExecutable(string parent, string folderName, string executableName)
        {
            var path = Path.Combine(parent, folderName);
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path, executableName), [0x4D, 0x5A]);
            return path;
        }

        /// <summary>A folder with Start.exe and two portable applications below it.</summary>
        private string CreatePortableApps()
        {
            var container = CreateFolderWithExecutable(_tempDir, "PortableApps", "Start.exe");
            CreateFolderWithExecutable(container, "WinMd5SumPortable", "x.exe");
            CreateFolderWithExecutable(container, "7-ZipPortable", "y.exe");
            return container;
        }

        private string CreateSingleApplication()
        {
            var application = CreateFolderWithExecutable(_tempDir, "Contoso Editor", "editor.exe");
            CreateFolderWithExecutable(application, "bin", "worker.exe");
            CreateFolderWithExecutable(application, "x64", "editor64.exe");
            CreateFolderWithExecutable(application, "Updater", "update.exe");
            CreateFolderWithExecutable(application, "Tools", "convert.exe");
            Directory.CreateDirectory(Path.Combine(application, "Data"));
            File.WriteAllText(Path.Combine(application, "Data", "settings.ini"), "x");
            return application;
        }

        private static ApplicationUninstallerEntry SimpleDeleteEntry(string installLocation) => new()
        {
            RawDisplayName = "BcuSimpleDeleteFixture",
            UninstallerKind = UninstallerType.SimpleDelete,
            InstallLocation = installLocation,
            UninstallString = "\"C:\\BcuSimpleDeleteFixture\\UniversalUninstaller.exe\" \"" + installLocation + "\\\"",
            QuietUninstallString = "\"C:\\BcuSimpleDeleteFixture\\UniversalUninstaller.exe\" /Q \"" + installLocation + "\\\"",
            IsValid = true
        };

        private static void WaitFor(Func<bool> condition, string message)
        {
            var limit = Stopwatch.StartNew();
            while (!condition())
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, message);
                Thread.Sleep(20);
            }
        }

        [TestMethod]
        public void GetRefusalReason_FolderWithStartExecutableAndTwoPortableApplications_IsRefused()
        {
            var reason = SimpleDeleteGuard.GetRefusalReason(CreatePortableApps());

            Assert.IsNotNull(reason);
            StringAssert.Contains(reason, "WinMd5SumPortable");
            StringAssert.Contains(reason, "7-ZipPortable");
        }

        [TestMethod]
        public void GetRefusalReason_FolderOfApplicationsWithoutOwnExecutable_IsRefused()
        {
            var container = Path.Combine(_tempDir, "Tools");
            CreateFolderWithExecutable(container, "WinMergePortable", "WinMergePortable.exe");
            CreateFolderWithExecutable(container, "Notes", "notes.exe");

            Assert.IsNotNull(SimpleDeleteGuard.GetRefusalReason(container));
        }

        [TestMethod]
        public void GetRefusalReason_PortableApplicationWithOtherPortableApplicationBeside_IsRefused()
        {
            // "App" and "Data" of one portable application, and one more application in the same folder
            var folder = CreateFolderWithExecutable(_tempDir, "Mixed", "MixedPortable.exe");
            CreateFolderWithExecutable(folder, "App", "mixed.exe");
            Directory.CreateDirectory(Path.Combine(folder, "Data"));
            var other = Path.Combine(folder, "OtherPortable");
            Directory.CreateDirectory(Path.Combine(other, "App"));
            Directory.CreateDirectory(Path.Combine(other, "Data"));

            var reason = SimpleDeleteGuard.GetRefusalReason(folder);

            Assert.IsNotNull(reason);
            StringAssert.Contains(reason, "OtherPortable");
        }

        [TestMethod]
        public void GetRefusalReason_SinglePortableApplication_IsNotRefused()
        {
            var folder = CreateFolderWithExecutable(_tempDir, "FirefoxPortable", "FirefoxPortable.exe");
            CreateFolderWithExecutable(Path.Combine(folder, "App"), "Firefox64", "firefox.exe");
            Directory.CreateDirectory(Path.Combine(folder, "Data"));
            Directory.CreateDirectory(Path.Combine(folder, "Other"));

            Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(folder));
        }

        [TestMethod]
        public void GetRefusalReason_SingleApplicationFolder_IsNotRefused()
        {
            Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(CreateSingleApplication()));
        }

        [TestMethod]
        public void GetRefusalReason_SingleApplicationWithOneFolderOfAnotherName_IsNotRefused()
        {
            var application = CreateSingleApplication();
            CreateFolderWithExecutable(application, "Viewer", "viewer.exe");

            Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(application));
        }

        [TestMethod]
        public void GetRefusalReason_FolderThatDoesNotExist_IsNotRefused()
        {
            Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(Path.Combine(_tempDir, "Gone")));
        }

        [TestMethod]
        [DataRow("C:\\")]
        [DataRow("C:")]
        [DataRow("Q:\\")]
        [DataRow("\"C:\\\"")]
        [DataRow("\\")]
        [DataRow("\\\\server\\share")]
        [DataRow("\\\\server\\share\\")]
        public void GetRefusalReason_DriveRoot_IsRefused(string path)
        {
            Assert.AreEqual(SimpleDeleteGuard.DriveRootReason, SimpleDeleteGuard.GetRefusalReason(path));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("  ")]
        [DataRow("Contoso\\Editor")]
        [DataRow("C:Editor")]
        public void GetRefusalReason_PathThatIsNotFull_IsRefused(string path)
        {
            Assert.AreEqual(SimpleDeleteGuard.NoFullPathReason, SimpleDeleteGuard.GetRefusalReason(path));
        }

        [TestMethod]
        public void GetRefusalReason_FolderOfWindowsOrOfTheUser_IsRefused()
        {
            foreach (var folder in new[]
                     {
                         Environment.SpecialFolder.Windows, Environment.SpecialFolder.ProgramFiles,
                         Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.LocalApplicationData
                     })
            {
                var path = Environment.GetFolderPath(folder);
                Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason, SimpleDeleteGuard.GetRefusalReason(path), path);
                Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason, SimpleDeleteGuard.GetRefusalReason(path + "\\"), path);
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern uint GetShortPathName(string lpszLongPath, StringBuilder lpszShortPath, uint cchBuffer);

        private static void MakeJunction(string link, string target)
        {
            // A junction needs no privilege. The command only makes the link in the fixture folder.
            using var mklink = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                "/c mklink /J \"" + link + "\" \"" + target + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
            mklink.WaitForExit();
            Assert.AreEqual(0, mklink.ExitCode);
        }

        private static IEnumerable<string> OtherFormsOf(string folder)
        {
            var name = Path.GetFileName(folder);
            yield return folder + "\\.";
            yield return folder + "\\..\\" + name;
            yield return folder + "\\.\\..\\" + name + "\\";
            yield return folder.Replace('\\', '/');
            yield return folder.Replace('\\', '/') + "/";
            yield return "\\\\?\\" + folder;
            yield return "\\\\.\\" + folder;
            yield return folder + ".";
            yield return folder + " ";
            yield return folder + ". .\\";
            yield return folder.ToUpperInvariant();
            yield return "\"" + folder + "\\.\"";
        }

        [TestMethod]
        public void GetRefusalReason_OtherFormsOfAFolderOfWindowsOrOfTheUser_AreRefused()
        {
            foreach (var special in new[]
                     {
                         Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.ProgramFiles,
                         Environment.SpecialFolder.Windows, Environment.SpecialFolder.LocalApplicationData
                     })
            {
                var folder = Environment.GetFolderPath(special);
                foreach (var form in OtherFormsOf(folder))
                    Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason, SimpleDeleteGuard.GetRefusalReason(form), form);
            }

            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var form in new[]
                     {
                         Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\..",
                         Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) + "\\..",
                         profile + "\\..",
                         profile + "\\AppData\\Local\\Temp\\..\\.."
                     })
                Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason, SimpleDeleteGuard.GetRefusalReason(form), form);
        }

        [TestMethod]
        public void GetRefusalReason_OtherFormsOfADriveRoot_AreRefused()
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            foreach (var form in new[] { windows + "\\..", windows + "\\..\\.", "C:/", "\\\\?\\C:\\", "\\\\?\\C:", "C:\\." })
                Assert.AreEqual(SimpleDeleteGuard.DriveRootReason, SimpleDeleteGuard.GetRefusalReason(form), form);
        }

        private static IEnumerable<string> NamesOfThisComputer()
        {
            yield return "localhost";
            yield return "LOCALHOST";
            yield return "127.0.0.1";
            yield return "::1";
            yield return Environment.MachineName;
            var properties = System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties();
            yield return properties.HostName;
            if (!string.IsNullOrEmpty(properties.DomainName))
                yield return properties.HostName + "." + properties.DomainName;
        }

        private static string AsShare(string server, string folder) =>
            "\\\\" + server + "\\" + folder[0] + "$" + folder.Substring(2);

        [TestMethod]
        public void GetRefusalReason_ShareOfThisComputer_IsCheckedAsTheLocalFolder()
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var container = CreatePortableApps();
            var application = CreateSingleApplication();

            foreach (var server in NamesOfThisComputer())
            {
                Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason, SimpleDeleteGuard.GetRefusalReason(AsShare(server, profile)), server);
                Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason,
                    SimpleDeleteGuard.GetRefusalReason("\\\\?\\UNC\\" + AsShare(server, profile).Substring(2)), server);
                Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason,
                    SimpleDeleteGuard.GetRefusalReason(AsShare(server, profile) + "\\Desktop\\..\\."), server);
                Assert.AreEqual(SimpleDeleteGuard.DriveRootReason, SimpleDeleteGuard.GetRefusalReason("\\\\" + server + "\\C$"), server);
                Assert.AreEqual(SimpleDeleteGuard.DriveRootReason, SimpleDeleteGuard.GetRefusalReason("\\\\" + server + "\\C$\\"), server);
                StringAssert.Contains(SimpleDeleteGuard.GetRefusalReason(AsShare(server, container)), "7-ZipPortable", server);
                Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(AsShare(server, application)), server);
                Assert.AreEqual(SimpleDeleteGuard.LocalShareReason,
                    SimpleDeleteGuard.GetRefusalReason("\\\\" + server + "\\Users\\Public\\Tool"), server);
            }
        }

        [TestMethod]
        public void GetRefusalReason_PathWithADataStreamName_IsRefused()
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var application = CreateSingleApplication();

            foreach (var folder in new[] { profile, application })
            foreach (var form in new[]
                     {
                         folder + "::$DATA", folder + "::$INDEX_ALLOCATION", folder + ":$I30:$INDEX_ALLOCATION",
                         folder + ":stream", "\\\\?\\" + folder + "::$INDEX_ALLOCATION",
                         AsShare("localhost", folder) + "::$INDEX_ALLOCATION",
                         "\\\\server\\share\\Tool::$INDEX_ALLOCATION"
                     })
                Assert.AreEqual(SimpleDeleteGuard.StreamReason, SimpleDeleteGuard.GetRefusalReason(form), form);
        }

        [TestMethod]
        public void GetRefusalReason_ShortNameOfAFolderOfWindows_IsRefused()
        {
            var folder = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var buffer = new StringBuilder(1024);
            var length = GetShortPathName(folder, buffer, (uint)buffer.Capacity);
            var shortName = buffer.ToString();
            if (length == 0 || string.Equals(shortName, folder, StringComparison.OrdinalIgnoreCase))
                Assert.Inconclusive("This volume has no short name for " + folder);

            Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason, SimpleDeleteGuard.GetRefusalReason(shortName), shortName);
        }

        [TestMethod]
        public void GetRefusalReason_OtherFormsOfAFolderOfApplications_AreRefused()
        {
            var container = CreatePortableApps();

            foreach (var form in OtherFormsOf(container))
                StringAssert.Contains(SimpleDeleteGuard.GetRefusalReason(form), "7-ZipPortable", form);
        }

        [TestMethod]
        public void GetRefusalReason_OtherFormsOfASingleApplicationFolder_AreNotRefused()
        {
            var application = CreateSingleApplication();

            foreach (var form in OtherFormsOf(application))
                Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(form), form);
        }

        [TestMethod]
        public void GetRefusalReason_PathThroughAJunctionToAFolderOfTheUser_IsRefused()
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var link = Path.Combine(_tempDir, "Users");
            MakeJunction(link, Path.GetDirectoryName(profile));
            try
            {
                var throughLink = Path.Combine(link, Path.GetFileName(profile));
                Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason, SimpleDeleteGuard.GetRefusalReason(throughLink));
                Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason, SimpleDeleteGuard.GetRefusalReason(throughLink + "\\Desktop\\.."));
            }
            finally
            {
                // Deletes the link only, not the folder that it points to
                Directory.Delete(link);
            }
        }

        [TestMethod]
        public void GetRefusalReason_SingleApplicationBelowAJunction_IsNotRefused()
        {
            var application = CreateSingleApplication();
            var link = Path.Combine(_tempDir, "Link");
            MakeJunction(link, _tempDir);
            try
            {
                Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(Path.Combine(link, Path.GetFileName(application))));
            }
            finally
            {
                Directory.Delete(link);
            }
        }

        [TestMethod]
        [DataRow("Editor32", "Editor64")]
        [DataRow("Editor.Updater", "Editor.Service")]
        [DataRow("Editor x86", "Editor-x64")]
        [DataRow("Editor_Helper", "Editor Tools")]
        public void GetRefusalReason_PartsNamedAfterTheApplication_AreNotCounted(string first, string second)
        {
            var application = CreateFolderWithExecutable(_tempDir, "Editor", "editor.exe");
            CreateFolderWithExecutable(application, first, "a.exe");
            CreateFolderWithExecutable(application, second, "b.exe");

            Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(application));
        }

        [TestMethod]
        public void GetRefusalReason_ApplicationsNamedAfterThePublisherFolder_AreCounted()
        {
            var publisher = Path.Combine(_tempDir, "Contoso");
            CreateFolderWithExecutable(publisher, "Contoso Editor", "editor.exe");
            CreateFolderWithExecutable(publisher, "Contoso Viewer", "viewer.exe");

            Assert.IsNotNull(SimpleDeleteGuard.GetRefusalReason(publisher));
        }

        [TestMethod]
        public void GetRefusalReason_Junction_IsRefused()
        {
            var target = CreateSingleApplication();
            var link = Path.Combine(_tempDir, "Link");
            MakeJunction(link, target);

            try
            {
                Assert.AreEqual(SimpleDeleteGuard.LinkReason, SimpleDeleteGuard.GetRefusalReason(link));
            }
            finally
            {
                // Deletes the link only, not the folder that it points to
                Directory.Delete(link);
            }

            Assert.IsTrue(File.Exists(Path.Combine(target, "editor.exe")));
        }

        [TestMethod]
        public void GetRefusalReason_EntryOfAnotherKind_IsNotChecked()
        {
            var entry = SimpleDeleteEntry("C:\\");
            entry.UninstallerKind = UninstallerType.Nsis;

            Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(entry));
            Assert.IsNull(SimpleDeleteGuard.GetRefusalReason((ApplicationUninstallerEntry)null));
        }

        [TestMethod]
        [DataRow(false, false)]
        [DataRow(true, false)]
        [DataRow(true, true)]
        public void RunUninstaller_FolderOfApplications_ThrowsTheReasonAndStartsNothing(bool quiet, bool simulate)
        {
            var container = CreatePortableApps();

            var error = Assert.ThrowsExactly<NoWayToUninstallException>(
                () => SimpleDeleteEntry(container).RunUninstaller(quiet, simulate));

            Assert.AreEqual(SimpleDeleteGuard.GetRefusalReason(container), error.Message);
            Assert.IsEmpty(_starts);
            Assert.IsTrue(File.Exists(Path.Combine(container, "7-ZipPortable", "y.exe")));
        }

        [TestMethod]
        public void RunUninstaller_WingetRemovesThePortableApplication_FolderIsNotCheckedForTheWingetCommand()
        {
            var resolver = UninstallManager.ExecutableResolver;
            var prefer = UninstallToolsGlobalConfig.WingetPreferForPortable;
            try
            {
                UninstallManager.ExecutableResolver = _ => "C:\\BcuSimpleDeleteFixture\\winget.exe";
                UninstallToolsGlobalConfig.WingetPreferForPortable = true;
                var entry = SimpleDeleteEntry(CreatePortableApps());
                entry.WingetId = "Contoso.Tool";
                entry.WingetSource = "winget";
                entry.WingetInstallerType = "portable";

                UninstallManager.RunUninstaller(entry, true, false, false, true, out var usedWinget, true);

                Assert.IsTrue(usedWinget);
                Assert.AreEqual("C:\\BcuSimpleDeleteFixture\\winget.exe", _starts.Single().FileName);

                // Without winget the folder is the thing that is deleted, so it is checked
                Assert.ThrowsExactly<NoWayToUninstallException>(
                    () => UninstallManager.RunUninstaller(entry, true, false, false, false, out _, true));
                Assert.HasCount(1, _starts);
            }
            finally
            {
                UninstallManager.ExecutableResolver = resolver;
                UninstallToolsGlobalConfig.WingetPreferForPortable = prefer;
            }
        }

        [TestMethod]
        public void RunUninstaller_SingleApplicationFolder_StartsTheDeleteCommand()
        {
            var application = CreateSingleApplication();

            SimpleDeleteEntry(application).RunUninstaller(true, false);

            Assert.HasCount(1, _starts);
            StringAssert.Contains(_starts[0].Arguments, application);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void BulkEntry_FolderOfApplications_IsSkippedWithTheReason(bool quiet)
        {
            var container = CreatePortableApps();
            var entry = new BulkUninstallEntry(SimpleDeleteEntry(container), quiet, UninstallStatus.Waiting);

            entry.RunUninstaller(new BulkUninstallEntry.RunUninstallerOptions(true, true, quiet, false, null));
            WaitFor(() => entry.Finished, "The entry did not finish.");

            Assert.AreEqual(UninstallStatus.Skipped, entry.CurrentStatus);
            Assert.AreEqual(SimpleDeleteGuard.GetRefusalReason(container), entry.CurrentError.Message);
            StringAssert.Contains((string)BulkUninstallTask.StatusAspectGetter(entry), "7-ZipPortable");
            Assert.IsEmpty(_starts);
        }

        [TestMethod]
        public void BulkTask_DriveRootAndFolderOfApplications_AreSkippedAndTheSingleApplicationRuns()
        {
            var application = CreateSingleApplication();
            var root = new BulkUninstallEntry(SimpleDeleteEntry(Path.GetPathRoot(_tempDir)), true, UninstallStatus.Waiting);
            var container = new BulkUninstallEntry(SimpleDeleteEntry(CreatePortableApps()), true, UninstallStatus.Waiting);
            var single = new BulkUninstallEntry(SimpleDeleteEntry(application), true, UninstallStatus.Waiting);
            var task = UninstallManager.CreateBulkUninstallTask(new[] { root, container, single },
                new BulkUninstallConfiguration(false, true, false, true, true));

            task.Start();
            WaitFor(() => task.Finished, "The task did not finish.");

            Assert.AreEqual(UninstallStatus.Skipped, root.CurrentStatus);
            Assert.AreEqual(SimpleDeleteGuard.DriveRootReason, root.CurrentError.Message);
            Assert.AreEqual(UninstallStatus.Skipped, container.CurrentStatus);
            Assert.IsNotEmpty(_starts);
            Assert.IsTrue(_starts.All(x => x.Arguments.Contains(application)));
        }

        [TestMethod]
        public void Console_FolderOfApplications_IsSkippedBeforeTheRunWithTheReason()
        {
            var container = CreatePortableApps();
            var refused = SimpleDeleteEntry(container);
            var allowed = SimpleDeleteEntry(CreateSingleApplication());
            var reason = SimpleDeleteGuard.GetRefusalReason(container);

            Assert.AreEqual(UninstallStatus.Skipped, UninstallTargets.InitialStatus(refused, false));
            Assert.AreEqual(UninstallStatus.Skipped, UninstallTargets.InitialStatus(refused, true));
            Assert.AreEqual(UninstallStatus.Waiting, UninstallTargets.InitialStatus(allowed, false));
            Assert.IsNull(UninstallTargets.CommandToRun(refused, true, false));
            Assert.IsNotNull(UninstallTargets.CommandToRun(allowed, true, false));
            Assert.AreEqual(reason, UninstallTargets.NotRunReason(UninstallStatus.Skipped, refused));
            Assert.IsNull(UninstallTargets.NotRunReason(UninstallStatus.Skipped, allowed));

            var lines = UninstallTargets.PreRunLines(UninstallTargets.Create(new[] { refused, allowed }, false)).ToList();
            Assert.HasCount(1, lines);
            StringAssert.StartsWith(lines[0], "Will not run, Skipped: ");
            StringAssert.Contains(lines[0], reason);
        }
    }
}
