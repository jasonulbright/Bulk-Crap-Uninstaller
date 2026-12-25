using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using BCU_console;
using Klocman.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     An application that is removed by deleting its folder, when the folder delete helper leaves items
    ///     behind. The helper program does not run: the process start is replaced by the quiet run of the helper on
    ///     a file system in memory, and by a command prompt that only returns the exit code of that run. The real
    ///     fixture folder is never deleted by the code under test.
    /// </summary>
    [TestClass]
    public class SimpleDeleteFailedItemsTests
    {
        private CultureInfo _culture;
        private Func<ProcessStartInfo, Process> _starter;
        private string _root;
        private string _location;
        private string _reportPath;
        private int _starts;

        // One file system for each start of the helper. The last one is used for every later start.
        private readonly List<FakeDeleteFileSystem> _runs = new();
        private bool _writeReport;

        [TestInitialize]
        public void Setup()
        {
            _culture = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;

            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "u540", Guid.NewGuid().ToString("N"));
            _location = Path.Combine(_root, "Contoso Service");
            Directory.CreateDirectory(_location);
            File.WriteAllBytes(Path.Combine(_location, "service.exe"), []);
            _reportPath = DeleteFailureReport.GetReportPath(_location);

            _starts = 0;
            _runs.Clear();
            _writeReport = true;
            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = info =>
            {
                var run = Interlocked.Increment(ref _starts);
                StringAssert.Contains(info.Arguments, _location);

                // What the helper does with its folder argument
                var target = Path.TrimEndingDirectorySeparator(new DirectoryInfo(_location + "\\").FullName);
                var reportPath = DeleteFailureReport.GetReportPath(target);
                DeleteFailureReport.Clear(reportPath);
                var exitCode = UniversalUninstaller.Program.RunQuiet(target, _runs[Math.Min(run, _runs.Count) - 1],
                    _writeReport ? reportPath : null, TextWriter.Null);

                return Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c exit " + exitCode)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            };
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            Thread.CurrentThread.CurrentUICulture = _culture;
            DeleteFailureReport.Clear(_reportPath);
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        private string Item(string name) => Path.Combine(_location, name);

        private FakeDeleteFileSystem Application(params string[] files)
        {
            var fileSystem = new FakeDeleteFileSystem().AddDirectory(_location);
            foreach (var file in files)
                fileSystem.AddFile(Item(file));
            return fileSystem;
        }

        private (BulkUninstallTask Task, BulkUninstallEntry Entry) Uninstall(bool retry)
        {
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry
            {
                RawDisplayName = "Contoso Service",
                UninstallerKind = UninstallerType.SimpleDelete,
                InstallLocation = _location,
                UninstallString = "\"C:\\BcuSimpleDeleteFixture\\UniversalUninstaller.exe\" \"" + _location + "\\\"",
                QuietUninstallString = "\"C:\\BcuSimpleDeleteFixture\\UniversalUninstaller.exe\" /Q \"" + _location + "\\\"",
                IsValid = true
            }, false, UninstallStatus.Waiting);
            var task = UninstallManager.CreateBulkUninstallTask(new[] { entry },
                new BulkUninstallConfiguration(false, true, false, false, retry));

            task.Start();
            var limit = Stopwatch.StartNew();
            while (!task.Finished)
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The task did not finish.");
                Thread.Sleep(20);
            }
            return (task, entry);
        }

        private FakeDeleteFileSystem FourFailures()
        {
            var fileSystem = Application("denied.dll", "held.dll", "missing.dll", "readonly.dll", "ok.txt");
            fileSystem.DeleteErrors[Item("denied.dll")] = new UnauthorizedAccessException("Access to the path is denied.");
            fileSystem.DeleteErrors[Item("held.dll")] = new IOException("The file is being used by another process.", FakeDeleteFileSystem.SharingViolation);
            fileSystem.DeleteErrors[Item("missing.dll")] = new FileNotFoundException("Could not find file.");
            fileSystem.AddFile(Item("readonly.dll"), FileAttributes.ReadOnly);
            fileSystem.AttributeErrors[Item("readonly.dll")] = new UnauthorizedAccessException("Access to the path is denied.");
            fileSystem.DeleteErrors[Item("readonly.dll")] = new UnauthorizedAccessException("Access to the path is denied.");
            return fileSystem;
        }

        [TestMethod]
        public void HelperLeavesItems_EntryFailsWithThePathAndTheReasonOfEveryItem()
        {
            _runs.Add(FourFailures());

            var (_, entry) = Uninstall(false);

            Assert.AreEqual(1, _starts);
            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            CollectionAssert.AreEqual(
                new[] { Item("denied.dll"), Item("held.dll"), Item("missing.dll"), Item("readonly.dll") },
                entry.FailedItems.Select(x => x.Path).ToList());
            CollectionAssert.AreEqual(
                new[] { DeleteFailureReason.AccessDenied, DeleteFailureReason.InUse, DeleteFailureReason.NotFound, DeleteFailureReason.ReadOnly },
                entry.FailedItems.Select(x => x.Reason).ToList());
            Assert.AreEqual("The file is being used by another process.", entry.FailedItems[1].Message);

            var expected = "4 item(s) could not be deleted: " +
                           Item("denied.dll") + " (access denied); " +
                           Item("held.dll") + " (in use by another program); " +
                           Item("missing.dll") + " (not found); " +
                           Item("readonly.dll") + " (read-only)";
            Assert.AreEqual(expected, entry.CurrentError.Message);

            // The status column of the uninstall progress window
            StringAssert.EndsWith((string)BulkUninstallTask.StatusAspectGetter(entry), " - " + expected);

            // The report is used once
            Assert.IsFalse(File.Exists(_reportPath));
            // The delete ran on the file system in memory only
            Assert.IsTrue(File.Exists(Item("service.exe")));
        }

        [TestMethod]
        public void HelperLeavesItems_ConsoleResultHasEveryItemAndTheExitCodeOfAFailure()
        {
            _runs.Add(FourFailures());

            var (task, _) = Uninstall(false);

            var statuses = task.AllUninstallersList.Select(x => x.CurrentStatus).ToList();
            Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.ForUninstall(statuses, false, 0));
            Assert.AreEqual(ExitCodes.SomeFailed,
                ExitCodes.ForUninstall(statuses.Append(UninstallStatus.Completed).ToList(), false, 0));

            var report = JsonOutput.Fill(new UninstallEnvelope(), "uninstall", ExitCodes.AllFailed, true);
            report.Results = BCU_console.Program.BuildResults(task, Array.Empty<BulkUninstallEntry>());

            using var json = JsonDocument.Parse(JsonOutput.Serialize(report));
            Assert.AreEqual(3, json.RootElement.GetProperty("ExitCode").GetInt32());
            var result = json.RootElement.GetProperty("Results")[0];
            Assert.AreEqual("Failed", result.GetProperty("Status").GetString());
            StringAssert.Contains(result.GetProperty("Error").GetString(), Item("held.dll") + " (in use by another program)");

            var items = result.GetProperty("FailedItems").EnumerateArray().ToList();
            CollectionAssert.AreEqual(
                new[] { Item("denied.dll"), Item("held.dll"), Item("missing.dll"), Item("readonly.dll") },
                items.Select(x => x.GetProperty("Path").GetString()).ToList());
            CollectionAssert.AreEqual(
                new[] { "AccessDenied", "InUse", "NotFound", "ReadOnly" },
                items.Select(x => x.GetProperty("Reason").GetString()).ToList());
            Assert.AreEqual("Could not find file.", items[2].GetProperty("Error").GetString());

            var text = TextReport.Uninstall(report).ToList();
            StringAssert.StartsWith(text[0], "Failed: Contoso Service - 4 item(s) could not be deleted: ");
            CollectionAssert.AreEqual(new[]
            {
                "  Not deleted (AccessDenied): " + Item("denied.dll") + " - Access to the path is denied.",
                "  Not deleted (InUse): " + Item("held.dll") + " - The file is being used by another process.",
                "  Not deleted (NotFound): " + Item("missing.dll") + " - Could not find file.",
                "  Not deleted (ReadOnly): " + Item("readonly.dll") + " - Access to the path is denied."
            }, text.Skip(1).ToList());
        }

        [TestMethod]
        public void HelperLeavesMoreItemsThanTheStatusTextShows_TheTextCountsTheRestAndTheListHasAll()
        {
            var names = Enumerable.Range(1, BulkUninstallEntry.ShownFailedItems + 4).Select(i => "file" + i.ToString("00") + ".dll").ToArray();
            var fileSystem = Application(names);
            foreach (var name in names)
                fileSystem.DeleteErrors[Item(name)] = new IOException("in use", FakeDeleteFileSystem.SharingViolation);
            _runs.Add(fileSystem);

            var (task, entry) = Uninstall(false);

            Assert.HasCount(names.Length, entry.FailedItems);
            StringAssert.StartsWith(entry.CurrentError.Message, "9 item(s) could not be deleted: " + Item("file01.dll"));
            StringAssert.EndsWith(entry.CurrentError.Message, Item("file05.dll") + " (in use by another program); and 4 more");
            Assert.HasCount(names.Length, BCU_console.Program.BuildResults(task, Array.Empty<BulkUninstallEntry>())[0].FailedItems);
        }

        [TestMethod]
        public void HelperLeavesItemsOnTheFirstRunOnly_TheRetryCompletesAndNoItemIsReported()
        {
            _runs.Add(FourFailures());
            _runs.Add(Application("ok.txt"));

            var (task, entry) = Uninstall(true);

            Assert.AreEqual(2, _starts);
            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
            Assert.IsNull(entry.CurrentError);
            Assert.IsEmpty(entry.FailedItems);
            Assert.IsEmpty(BCU_console.Program.BuildResults(task, Array.Empty<BulkUninstallEntry>())[0].FailedItems);
            Assert.IsFalse(File.Exists(_reportPath));
        }

        [TestMethod]
        public void HelperLeavesItemsOnBothRuns_TheItemsOfTheLastRunAreReported()
        {
            _runs.Add(FourFailures());
            var second = Application("held.dll");
            second.DeleteErrors[Item("held.dll")] = new IOException("still in use", FakeDeleteFileSystem.SharingViolation);
            _runs.Add(second);

            var (_, entry) = Uninstall(true);

            Assert.AreEqual(2, _starts);
            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            Assert.AreEqual("still in use", entry.FailedItems.Single().Message);
            Assert.AreEqual("1 item(s) could not be deleted: " + Item("held.dll") + " (in use by another program)",
                entry.CurrentError.Message);
        }

        [TestMethod]
        public void HelperFailsWithoutAReport_EntryFailsWithTheExitCode()
        {
            _runs.Add(FourFailures());
            _writeReport = false;

            var (_, entry) = Uninstall(false);

            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            StringAssert.Contains(entry.CurrentError.Message, "161");
            Assert.IsEmpty(entry.FailedItems);
        }

        [TestMethod]
        public void HelperDeletesEverything_EntryCompletesWithoutItems()
        {
            _runs.Add(Application("ok.txt"));

            var (_, entry) = Uninstall(false);

            Assert.AreEqual(1, _starts);
            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
            Assert.IsEmpty(entry.FailedItems);
        }
    }
}
