using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using BulkCrapUninstaller.Functions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class AppUninstallerProcessTests
    {
        private string _baseDir;
        private string _appDir;
        private Process _process;

        // A copy of a system utility, started from a temp folder, is the only process the filters are meant to select.
        [TestInitialize]
        public void StartProcessInTempDir()
        {
            _baseDir = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            _appDir = Path.Combine(_baseDir, "App2");
            Directory.CreateDirectory(_appDir);

            var exe = Path.Combine(_appDir, "ping.exe");
            File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), exe);

            _process = Process.Start(new ProcessStartInfo(exe, "-n 120 127.0.0.1")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            });
            Assert.IsNotNull(_process);

            // The module list of a new process is empty for a moment.
            Assert.IsTrue(SpinWait.SpinUntil(() => FindIds(_appDir).Contains(_process.Id), TimeSpan.FromSeconds(15)),
                "The test process was not detected by an exact install location filter.");
        }

        [TestCleanup]
        public void StopProcessAndDeleteDir()
        {
            try
            {
                if (_process is { HasExited: false })
                {
                    _process.Kill();
                    _process.WaitForExit(10000);
                }
            }
            finally
            {
                _process?.Dispose();
                try
                {
                    if (Directory.Exists(_baseDir))
                        Directory.Delete(_baseDir, true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // The process may still hold a file open for a moment. A leftover temp folder is harmless.
                }
            }
        }

        private static System.Collections.Generic.List<int> FindIds(string installLocation)
        {
            return AppUninstaller.GetRelatedProcessIds([new ApplicationUninstallerEntry { InstallLocation = installLocation }], false).ToList();
        }

        [TestMethod]
        public void GetRelatedProcessIds_InstallLocationOfProcess_SelectsProcess()
        {
            Assert.Contains(_process.Id, FindIds(_appDir));
        }

        [TestMethod]
        public void GetRelatedProcessIds_UnrelatedInstallLocation_DoesNotSelectProcess()
        {
            Assert.DoesNotContain(_process.Id, FindIds(Path.Combine(_baseDir, "Other")));
        }

        [TestMethod]
        public void GetRelatedProcessIds_EntryWithoutLocations_SelectsNothing()
        {
            var ids = AppUninstaller.GetRelatedProcessIds([new ApplicationUninstallerEntry()], false);

            Assert.IsEmpty(ids);
        }

        [TestMethod]
        public void GetRelatedProcessIds_InstallLocationIsPrefixOfSiblingFolder_DoesNotSelectProcess()
        {
            Assert.DoesNotContain(_process.Id, FindIds(Path.Combine(_baseDir, "App")));
        }

        [TestMethod]
        public void GetRelatedProcessIds_InstallLocationIsDriveRoot_DoesNotSelectProcess()
        {
            Assert.DoesNotContain(_process.Id, FindIds(Path.GetPathRoot(_baseDir)));
        }

        [TestMethod]
        [DataRow(@"C:\App\a.exe", @"C:\App", true)]
        [DataRow(@"c:\app\sub\a.dll", @"C:\App", true)]
        [DataRow(@"C:\App", @"C:\App", true)]
        [DataRow(@"C:\App2\a.exe", @"C:\App", false)]
        [DataRow(@"C:\Application.exe", @"C:\App", false)]
        [DataRow(@"C:\App\a.exe", @"C:\App\a.exe", true)]
        [DataRow(@"C:\App\a.exe", @"C:\App\a", false)]
        [DataRow(null, @"C:\App", false)]
        public void IsPathInsideFilter_MatchesWholePathSegments(string path, string filter, bool expected)
        {
            Assert.AreEqual(expected, AppUninstaller.IsPathInsideFilter(path, filter));
        }

        [TestMethod]
        [DataRow(@"\\server")]
        [DataRow(@"\\server\")]
        [DataRow(@"\\")]
        [DataRow(@"\\server\share")]
        [DataRow(@"\\server\share\")]
        public void PrepareProcessFilters_ServerOrShareRoot_IsDroppedWithoutThrowing(string path)
        {
            Assert.IsEmpty(AppUninstaller.PrepareProcessFilters(new[] { path }));
        }

        [TestMethod]
        public void PrepareProcessFilters_FolderOnShare_IsKept()
        {
            CollectionAssert.AreEqual(new[] { @"\\server\share\App" }, AppUninstaller.PrepareProcessFilters(new[] { @"\\server\share\App\" }));
        }

        [TestMethod]
        public void PrepareProcessFilters_DropsBlankRootsAndKnownFolders_NormalizesRest()
        {
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var filters = AppUninstaller.PrepareProcessFilters(new[]
            {
                null, "", "  ", @"C:\", @"C:", programFiles, Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                @"""D:\Tools\App\""", @"d:\tools\app", @"D:\Tools\Other\"
            });

            CollectionAssert.AreEqual(new[] { @"D:\Tools\App", @"D:\Tools\Other" }, filters);
        }
    }
}
