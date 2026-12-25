using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Klocman.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     The only processes started here are copies of the command prompt that wait briefly. No uninstaller runs.
    /// </summary>
    [TestClass]
    public class BulkUninstallEntryProcessWatchTests
    {
        private string _root;
        private readonly List<Process> _started = [];
        private Func<ProcessStartInfo, Process> _starter;
        private Func<Process[]> _msiexecLister;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "process-watch", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _starter = UninstallManager.ProcessStarter;
            _msiexecLister = BulkUninstallEntry.MsiexecProcessLister;
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            BulkUninstallEntry.MsiexecProcessLister = _msiexecLister;
            foreach (var process in _started)
            {
                try
                {
                    if (!process.HasExited)
                        process.Kill(true);
                    process.WaitForExit(5000);
                }
                catch (InvalidOperationException)
                {
                }
                process.Dispose();
            }
            Directory.Delete(_root, true);
        }

        private Process StartCopyOfCmd(string folderName, string fileName)
        {
            var folder = Path.Combine(_root, folderName);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, fileName);
            File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), path);

            var process = Process.Start(new ProcessStartInfo(path, "/c ping -n 20 127.0.0.1 >nul")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
            _started.Add(process);
            return process;
        }

        private static ApplicationUninstallerEntry EntryAt(string installLocation) => new()
        {
            RawDisplayName = "BcuWatchFixture",
            InstallLocation = installLocation
        };

        private static int[] AllProcessIdsExcept(Process process)
        {
            return Process.GetProcesses().Select(x => x.Id).Where(x => x != process.Id).ToArray();
        }

        private static List<Process> Find(string installLocation, Process expected)
        {
            var entry = new BulkUninstallEntry(EntryAt(installLocation), false, UninstallStatus.Waiting);
            var watched = new List<Process>();
            entry.FindAndAddProcessesToWatch(watched, AllProcessIdsExcept(expected));
            return watched;
        }

        [TestMethod]
        public void FindAndAddProcessesToWatch_FindsProcessInsideInstallLocation()
        {
            var process = StartCopyOfCmd(Path.Combine("apps", "app"), "worker.exe");

            var watched = Find(Path.Combine(_root, "apps", "app"), process);

            CollectionAssert.AreEqual(new[] { process.Id }, watched.Select(x => x.Id).ToArray());
        }

        [TestMethod]
        public void FindAndAddProcessesToWatch_IgnoresSiblingFolderWithTheSamePrefix()
        {
            var process = StartCopyOfCmd(Path.Combine("apps", "app2"), "worker.exe");

            var watched = Find(Path.Combine(_root, "apps", "app"), process);

            Assert.IsEmpty(watched);
        }

        [TestMethod]
        public void FindAndAddProcessesToWatch_IgnoresPartOfAFolderName()
        {
            var process = StartCopyOfCmd(Path.Combine("apps", "myapp"), "worker.exe");

            var watched = Find(Path.Combine(_root, "apps", "my"), process);

            Assert.IsEmpty(watched);
        }

        [TestMethod]
        public void FindAndAddProcessesToWatch_DoesNothingWithoutInstallLocation()
        {
            var process = StartCopyOfCmd("app", "worker.exe");

            Assert.IsEmpty(Find("", process));
            Assert.IsEmpty(Find(null, process));
        }

        [TestMethod]
        public void GetProcessFilters_SkipsLocationsThatAreNotTheFolderOfOneApplication()
        {
            Assert.IsEmpty(BulkUninstallEntry.GetProcessFilters(EntryAt(null)));
            Assert.IsEmpty(BulkUninstallEntry.GetProcessFilters(EntryAt(Path.GetPathRoot(_root))));
            Assert.IsEmpty(BulkUninstallEntry.GetProcessFilters(EntryAt(Environment.GetFolderPath(Environment.SpecialFolder.Windows))));
            Assert.IsEmpty(BulkUninstallEntry.GetProcessFilters(EntryAt(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles))));
        }

        // --- the application runs while its uninstaller waits

        private static BulkUninstallEntry.RunningProcess Running(int id, string path) => new(id, Path.GetFileNameWithoutExtension(path), path);

        [TestMethod]
        public void GetRunningApplicationNote_NamesTheProgramsThatRanBeforeTheUninstaller()
        {
            // Reproduction: the quiet uninstaller of a browser does not end while the browser runs. The result was
            // "Uninstaller timed out" with no cause
            var folder = Path.Combine(_root, "apps", "Zq Browser");
            var processes = new[]
            {
                Running(10, Path.Combine(folder, "zqbrowser.exe")), Running(11, Path.Combine(folder, "zqbrowser.exe")),
                Running(12, Path.Combine(folder, @"1.2.3\zq_crashreporter.exe")),
                // The uninstaller itself and what it started
                Running(20, Path.Combine(folder, @"1.2.3\installer.exe")),
                // The same file name in another folder is another installation
                Running(13, Path.Combine(_root, "apps", "Zq Browser Beta", "zqbrowser.exe")),
                Running(14, Path.Combine(_root, "elsewhere", "zqbrowser.exe")),
                new BulkUninstallEntry.RunningProcess(15, "protected", null)
            };

            var note = BulkUninstallEntry.GetRunningApplicationNote(EntryAt(folder + "\\"), processes, new[] { 10, 11, 12, 13, 14, 15 });

            Assert.AreEqual("The application is still running from \"" + folder + "\": zqbrowser.exe (2 processes), zq_crashreporter.exe. " +
                            "Close the application and run the uninstall again. BCU does not stop the processes of an application.", note);
        }

        [TestMethod]
        public void GetRunningApplicationNote_IsNull_WhenNothingOfTheApplicationRuns()
        {
            var folder = Path.Combine(_root, "apps", "Zq Browser");
            var inFolder = Running(10, Path.Combine(folder, "zqbrowser.exe"));

            // Started by the uninstaller, not before it
            Assert.IsNull(BulkUninstallEntry.GetRunningApplicationNote(EntryAt(folder), [inFolder], Array.Empty<int>()));
            // Another folder
            Assert.IsNull(BulkUninstallEntry.GetRunningApplicationNote(EntryAt(folder),
                [Running(10, Path.Combine(_root, "elsewhere", "zqbrowser.exe"))], new[] { 10 }));
            // An install location that is not the folder of one application names no process
            Assert.IsNull(BulkUninstallEntry.GetRunningApplicationNote(EntryAt(null), [inFolder], new[] { 10 }));
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            Assert.IsNull(BulkUninstallEntry.GetRunningApplicationNote(EntryAt(windows),
                [Running(10, Path.Combine(windows, "explorer.exe"))], new[] { 10 }));
            Assert.IsNull(BulkUninstallEntry.GetRunningApplicationNote(EntryAt(folder), null, new[] { 10 }));
        }

        [TestMethod]
        public void GetTimedOutMessage_AddsTheRunningApplication_AndStopsNoProcess()
        {
            var folder = Path.Combine(_root, "apps", "Zq Browser");
            var lister = BulkUninstallEntry.RunningProcessLister;
            var bystander = StartCopyOfCmd(@"apps\Zq Browser", "zqbrowser.exe");
            try
            {
                BulkUninstallEntry.RunningProcessLister = () => [Running(bystander.Id, Path.Combine(folder, "zqbrowser.exe"))];

                var running = BulkUninstallEntry.GetTimedOutMessage(EntryAt(folder), new[] { bystander.Id });
                var notRunning = BulkUninstallEntry.GetTimedOutMessage(EntryAt(folder), Array.Empty<int>());

                StringAssert.StartsWith(running, "Uninstaller timed out. The application is still running from");
                StringAssert.Contains(running, "zqbrowser.exe");
                Assert.AreEqual("Uninstaller timed out", notRunning);
                Assert.IsFalse(bystander.HasExited, "The process of the application was stopped.");

                BulkUninstallEntry.RunningProcessLister = () => throw new InvalidOperationException("no list");
                Assert.AreEqual("Uninstaller timed out", BulkUninstallEntry.GetTimedOutMessage(EntryAt(folder), new[] { bystander.Id }));
            }
            finally
            {
                BulkUninstallEntry.RunningProcessLister = lister;
            }
        }

        [TestMethod]
        public void GetProcessFilters_KeepsFolderOfOneApplication()
        {
            var folder = Path.Combine(_root, "apps", "app");

            CollectionAssert.AreEqual(new[] { folder }, BulkUninstallEntry.GetProcessFilters(EntryAt(folder + "\\")));
        }

        [TestMethod]
        [DataRow(@"""C:\App\run.exe"" /s", @"C:\App", true)]
        [DataRow(@"C:\App\run.exe /s", @"C:\App", true)]
        [DataRow(@"run.exe --dir=C:\App", @"C:\App", true)]
        [DataRow(@"run.exe ""C:\App""", @"C:\App", true)]
        [DataRow(@"run.exe -c C:\app\sub\x.cfg", @"C:\App", true)]
        [DataRow(@"run.exe --dir C:\App /s", @"C:\App", true)]
        [DataRow(@"run.exe ""C:\App"" /s", @"C:\App", true)]
        [DataRow(@"run.exe C:\App", @"C:\App", true)]
        [DataRow(@"run.exe -d C:\App -v", @"C:\App", true)]
        [DataRow(@"C:\App Files\x.exe", @"C:\App", false)]
        [DataRow(@"run.exe C:\App Files", @"C:\App", false)]
        [DataRow(@"run.exe /D:C:\App", @"C:\App", true)]
        [DataRow(@"run.exe a;C:\App;b", @"C:\App", true)]
        [DataRow(@"run.exe C:\App,x", @"C:\App", true)]
        [DataRow(@"run.exe (C:\App)", @"C:\App", true)]
        [DataRow(@"C:\AppX\run.exe /s", @"C:\App", false)]
        [DataRow(@"run.exe --dir C:\AppX /s", @"C:\App", false)]
        [DataRow(@"C:\Apple\run.exe /s", @"C:\App", false)]
        [DataRow(@"C:\AppData\run.exe /s", @"C:\App", false)]
        [DataRow(@"run.exe D:\C:\App\x", @"C:\App", false)]
        [DataRow(@"run.exe /s", @"C:\App", false)]
        [DataRow("", @"C:\App", false)]
        public void CommandLineReferencesFolder_MatchesWholePathSegments(string commandLine, string filter, bool expected)
        {
            Assert.AreEqual(expected, ProcessPathFilter.CommandLineReferencesFolder(commandLine, filter));
        }

        [TestMethod]
        public void Terminate_DoesNotStopChildrenOfOtherMsiexecProcesses()
        {
            // The stand-in for a foreign msiexec starts after the run began, so its child is new to the run.
            Process foreign = null;
            BulkUninstallEntry.MsiexecProcessLister = () => foreign == null ? [] : [foreign];

            var worker = StartCopyOfCmd("run", "setup.exe");
            UninstallManager.ProcessStarter = _ => Process.GetProcessById(worker.Id);
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuWatchFixture",
                UninstallerKind = UninstallerType.Msiexec,
                UninstallString = "\"" + worker.StartInfo.FileName + "\""
            }, false, UninstallStatus.Waiting);
            entry.RunUninstaller(new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null));
            Thread.Sleep(1500);

            foreign = StartCopyOfCmd("other", "msiexec.exe");
            var limit = Stopwatch.StartNew();
            Process child;
            while ((child = foreign.GetChildProcesses().FirstOrDefault()) == null)
            {
                Assert.IsLessThan(10, limit.Elapsed.TotalSeconds, "The stand-in did not start a child.");
                Thread.Sleep(50);
            }
            Thread.Sleep(2500);

            entry.SkipWaiting(true);
            limit.Restart();
            while (entry.IsRunning)
            {
                Assert.IsLessThan(30, limit.Elapsed.TotalSeconds, "The uninstall did not end.");
                Thread.Sleep(50);
            }

            Assert.IsTrue(worker.WaitForExit(5000), "The started process should be stopped.");
            Assert.IsFalse(child.HasExited, "A child of a foreign msiexec must stay.");
            Assert.IsFalse(foreign.HasExited);
        }

        [TestMethod]
        public void Terminate_DoesNotStopOtherMsiexecProcesses()
        {
            // A copy of the command prompt named like msiexec stands in for an unrelated installer that was already running.
            var unrelated = StartCopyOfCmd("other", "msiexec.exe");
            BulkUninstallEntry.MsiexecProcessLister = () => [unrelated];

            var worker = StartCopyOfCmd("run", "setup.exe");
            UninstallManager.ProcessStarter = _ => Process.GetProcessById(worker.Id);

            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuWatchFixture",
                UninstallerKind = UninstallerType.Msiexec,
                UninstallString = "\"" + worker.StartInfo.FileName + "\""
            }, false, UninstallStatus.Waiting);
            entry.RunUninstaller(new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null));

            Thread.Sleep(1500);
            entry.SkipWaiting(true);

            var limit = Stopwatch.StartNew();
            while (entry.IsRunning)
            {
                Assert.IsLessThan(30, limit.Elapsed.TotalSeconds, "The uninstall did not end.");
                Thread.Sleep(50);
            }

            Assert.AreEqual(UninstallStatus.Skipped, entry.CurrentStatus);
            Assert.IsTrue(worker.WaitForExit(5000), "The started process should be stopped.");
            Assert.IsFalse(unrelated.HasExited, "A process that was not started by this run must stay.");
        }
    }
}
