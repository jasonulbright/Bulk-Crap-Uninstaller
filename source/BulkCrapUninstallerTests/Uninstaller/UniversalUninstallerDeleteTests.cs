using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Klocman.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UniversalUninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     The delete of the folder delete helper on a file system in memory. No real file is touched, no window
    ///     is shown and no process is started.
    /// </summary>
    [TestClass]
    public class UniversalUninstallerDeleteTests
    {
        private const string App = @"X:\BcuFixture\Contoso Service";
        private const string Held = App + @"\a-held.dll";

        private CultureInfo _culture;
        private string _reportRoot;

        [TestInitialize]
        public void Setup()
        {
            // The reason texts are compared in English
            _culture = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;

            _reportRoot = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "u540", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_reportRoot);
        }

        [TestCleanup]
        public void Cleanup()
        {
            Thread.CurrentThread.CurrentUICulture = _culture;
            Directory.Delete(_reportRoot, true);
        }

        private static FakeDeleteFileSystem CreateApplication()
        {
            return new FakeDeleteFileSystem()
                .AddFile(Held)
                .AddFile(App + @"\b.exe")
                .AddFile(App + @"\data\c.txt")
                .AddFile(App + @"\data\deep\d.txt")
                .AddDirectory(App + @"\empty");
        }

        private static IReadOnlyList<DeleteFailure> Delete(FakeDeleteFileSystem fileSystem, params string[] paths) =>
            new DeleteEngine(fileSystem).Delete(paths);

        private static IEnumerable<object[]> FailureCases()
        {
            yield return new object[] { new UnauthorizedAccessException("Access to the path is denied."), false, DeleteFailureReason.AccessDenied, "access denied" };
            yield return new object[] { new IOException("The process cannot access the file because it is being used by another process.", FakeDeleteFileSystem.SharingViolation), false, DeleteFailureReason.InUse, "in use by another program" };
            yield return new object[] { new FileNotFoundException("Could not find file."), false, DeleteFailureReason.NotFound, "not found" };
            yield return new object[] { new UnauthorizedAccessException("Access to the path is denied."), true, DeleteFailureReason.ReadOnly, "read-only" };
            yield return new object[] { new IOException("The media is write protected.", FakeDeleteFileSystem.WriteProtect), false, DeleteFailureReason.ReadOnly, "read-only" };
            yield return new object[] { new IOException("The device is not ready."), false, DeleteFailureReason.Other, "error" };
        }

        [TestMethod]
        [DynamicData(nameof(FailureCases))]
        public void Delete_ItemThatFails_IsReportedWithPathReasonAndMessage(Exception error, bool attributesFail,
            DeleteFailureReason reason, string reasonText)
        {
            var fileSystem = CreateApplication();
            fileSystem.DeleteErrors[Held] = error;
            if (attributesFail)
            {
                fileSystem.AddFile(Held, FileAttributes.ReadOnly);
                fileSystem.AttributeErrors[Held] = new UnauthorizedAccessException("Access to the path is denied.");
            }

            var failure = Delete(fileSystem, App).Single();

            Assert.AreEqual(Held, failure.Path);
            Assert.AreEqual(reason, failure.Reason);
            Assert.AreEqual(error.Message, failure.Message);
            Assert.AreEqual(reasonText, failure.ReasonText);
            Assert.AreEqual(Held + " (" + reasonText + ")", failure.Describe());
        }

        [TestMethod]
        public void Delete_ItemThatFails_DoesNotStopTheRun()
        {
            var fileSystem = CreateApplication();
            fileSystem.DeleteErrors[Held] = new IOException("in use", FakeDeleteFileSystem.SharingViolation);

            var failures = Delete(fileSystem, App);

            Assert.HasCount(1, failures);
            Assert.IsTrue(fileSystem.Exists(Held));
            Assert.IsFalse(fileSystem.Exists(App + @"\b.exe"));
            Assert.IsFalse(fileSystem.Exists(App + @"\data"));
            Assert.IsFalse(fileSystem.Exists(App + @"\empty"));
            // The folder stays because of the file. It is not a second failure and its delete is not tried.
            Assert.IsTrue(fileSystem.Exists(App));
            CollectionAssert.DoesNotContain(fileSystem.DeleteCalls, App);
            Assert.AreEqual(0, fileSystem.Slept);
        }

        [TestMethod]
        public void Delete_SeveralItemsFail_EveryOneIsReported()
        {
            var fileSystem = CreateApplication();
            fileSystem.DeleteErrors[Held] = new IOException("in use", FakeDeleteFileSystem.SharingViolation);
            fileSystem.DeleteErrors[App + @"\data\deep\d.txt"] = new UnauthorizedAccessException("denied");
            fileSystem.DeleteErrors[App + @"\empty"] = new UnauthorizedAccessException("denied");
            fileSystem.ListErrors[App + @"\locked"] = new UnauthorizedAccessException("no listing");
            fileSystem.AddFile(App + @"\locked\e.txt");

            var failures = Delete(fileSystem, App);

            CollectionAssert.AreEqual(
                new[] { Held, App + @"\data\deep\d.txt", App + @"\empty", App + @"\locked" },
                failures.Select(x => x.Path).ToList());
            CollectionAssert.AreEqual(
                new[] { DeleteFailureReason.InUse, DeleteFailureReason.AccessDenied, DeleteFailureReason.AccessDenied, DeleteFailureReason.AccessDenied },
                failures.Select(x => x.Reason).ToList());
            Assert.IsFalse(fileSystem.Exists(App + @"\b.exe"));
            Assert.IsFalse(fileSystem.Exists(App + @"\data\c.txt"));
            Assert.IsTrue(fileSystem.Exists(App + @"\locked\e.txt"));
        }

        [TestMethod]
        public void Delete_NothingFails_RemovesTheFolderAndReportsNothing()
        {
            var fileSystem = CreateApplication();
            fileSystem.AddFile(App + @"\readonly.ini", FileAttributes.ReadOnly | FileAttributes.Hidden);

            var failures = Delete(fileSystem, App, @"X:\BcuFixture\single.txt");

            Assert.IsEmpty(failures);
            Assert.IsFalse(fileSystem.Exists(App));
            Assert.IsTrue(fileSystem.Exists(@"X:\BcuFixture"));
        }

        [TestMethod]
        public void Delete_SelectedFile_ClearsTheReadOnlyStateFirst()
        {
            var file = @"X:\BcuFixture\readonly.ini";
            var fileSystem = new FakeDeleteFileSystem().AddFile(file, FileAttributes.ReadOnly | FileAttributes.Hidden);
            // The delete fails, so the changed attributes can be read
            fileSystem.DeleteErrors[file] = new IOException("in use", FakeDeleteFileSystem.SharingViolation);

            var failure = Delete(fileSystem, file).Single();

            Assert.AreEqual(FileAttributes.Hidden, fileSystem.AttributesOf(file));
            Assert.AreEqual(DeleteFailureReason.InUse, failure.Reason);
        }

        [TestMethod]
        public void Delete_TargetThatDoesNotExist_IsNotAFailure()
        {
            var fileSystem = new FakeDeleteFileSystem().AddDirectory(@"X:\BcuFixture");

            Assert.IsEmpty(Delete(fileSystem, App, @"X:\Missing\Deeper\App"));
            Assert.IsEmpty(fileSystem.DeleteCalls);
        }

        [TestMethod]
        public void Delete_ItemRemovedByAnotherProgramDuringTheRun_IsNotAFailure()
        {
            var fileSystem = CreateApplication();
            fileSystem.RemovedByOthers.Add(Held);

            Assert.IsEmpty(Delete(fileSystem, App));
            Assert.IsFalse(fileSystem.Exists(App));
        }

        [TestMethod]
        public void Delete_FolderThatDoesNotBecomeEmpty_IsReportedAsInUseAfterALimitedWait()
        {
            var fileSystem = CreateApplication();
            fileSystem.ListedAfterDelete.Add(Held);

            var failure = Delete(fileSystem, App).Single();

            Assert.AreEqual(App, failure.Path);
            Assert.AreEqual(DeleteFailureReason.InUse, failure.Reason);
            Assert.AreEqual(DeleteEngine.EmptyWaitLimit, fileSystem.Slept);
        }

        [TestMethod]
        public void Delete_LinkToAFolder_RemovesTheLinkAndNotTheContentOfItsTarget()
        {
            var link = App + @"\link";
            var fileSystem = CreateApplication()
                .AddDirectory(link, FileAttributes.ReparsePoint)
                // What a listing of the link shows: the content of the folder that the link points to
                .AddFile(link + @"\other-application.exe");

            var failures = Delete(fileSystem, App);

            Assert.IsEmpty(failures);
            Assert.IsFalse(fileSystem.Exists(link));
            Assert.IsFalse(fileSystem.Exists(App));
            Assert.IsTrue(fileSystem.Exists(link + @"\other-application.exe"));
            CollectionAssert.DoesNotContain(fileSystem.DeleteCalls, link + @"\other-application.exe");
        }

        [TestMethod]
        public void RunQuiet_ItemsFail_Returns161AndWritesEveryItemToTheOutputAndTheReport()
        {
            var fileSystem = CreateApplication();
            fileSystem.DeleteErrors[Held] = new IOException("in use", FakeDeleteFileSystem.SharingViolation);
            fileSystem.DeleteErrors[App + @"\b.exe"] = new UnauthorizedAccessException("denied");
            var reportPath = Path.Combine(_reportRoot, "report.txt");
            var output = new StringWriter();

            var exitCode = Program.RunQuiet(App, fileSystem, reportPath, output);

            Assert.AreEqual(161, exitCode);
            var lines = output.ToString().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
            CollectionAssert.AreEqual(new[]
            {
                "Not deleted (InUse): " + Held + " - in use",
                "Not deleted (AccessDenied): " + App + @"\b.exe - denied"
            }, lines);

            var report = DeleteFailureReport.Read(reportPath);
            CollectionAssert.AreEqual(new[] { Held, App + @"\b.exe" }, report.Select(x => x.Path).ToList());
            CollectionAssert.AreEqual(new[] { DeleteFailureReason.InUse, DeleteFailureReason.AccessDenied }, report.Select(x => x.Reason).ToList());
            CollectionAssert.AreEqual(new[] { "in use", "denied" }, report.Select(x => x.Message).ToList());
        }

        [TestMethod]
        public void RunQuiet_NothingFails_ReturnsZeroAndWritesNoReport()
        {
            var reportPath = Path.Combine(_reportRoot, "report.txt");
            var output = new StringWriter();

            var exitCode = Program.RunQuiet(App, CreateApplication(), reportPath, output);

            Assert.AreEqual(0, exitCode);
            Assert.AreEqual(string.Empty, output.ToString());
            Assert.IsFalse(File.Exists(reportPath));
        }

        [TestMethod]
        public void RunQuiet_ReportCannotBeWritten_StillReturns161AndWritesTheItems()
        {
            var fileSystem = CreateApplication();
            fileSystem.DeleteErrors[Held] = new IOException("in use", FakeDeleteFileSystem.SharingViolation);
            // A folder with the name of the report file
            var reportPath = Path.Combine(_reportRoot, "taken");
            Directory.CreateDirectory(reportPath);
            var output = new StringWriter();

            var exitCode = Program.RunQuiet(App, fileSystem, reportPath, output);

            Assert.AreEqual(161, exitCode);
            StringAssert.Contains(output.ToString(), "Not deleted (InUse): " + Held);
        }

        [TestMethod]
        public void BuildFailureMessage_ListsThePathsWithTheReasonsAndTheNumberOfItemsThatAreNotShown()
        {
            var failures = Enumerable.Range(1, Program.ShownFailures + 3)
                .Select(i => new DeleteFailure(App + @"\file" + i + ".dll",
                    i == 1 ? DeleteFailureReason.AccessDenied : DeleteFailureReason.InUse, "system text " + i))
                .ToList();

            var lines = Program.BuildFailureMessage(failures).Split(new[] { Environment.NewLine }, StringSplitOptions.None);

            Assert.AreEqual("18 item(s) could not be deleted:", lines[0]);
            Assert.AreEqual(App + @"\file1.dll (access denied)", lines[1]);
            Assert.AreEqual(App + @"\file2.dll (in use by another program)", lines[2]);
            Assert.AreEqual(App + @"\file15.dll (in use by another program)", lines[15]);
            Assert.AreEqual("and 3 more", lines[16]);
            Assert.AreEqual(string.Empty, lines[17]);
            StringAssert.StartsWith(lines[18], "The other items were deleted.");
            // The text of the window is not a stack trace
            Assert.DoesNotContain("   at ", string.Join("\n", lines));
        }

        [TestMethod]
        public void Report_SamePathInAnotherSpelling_GivesTheSameFile()
        {
            var expected = DeleteFailureReport.GetReportPath(@"C:\BcuFixture\Contoso Service");

            Assert.IsNotNull(expected);
            Assert.AreEqual(expected, DeleteFailureReport.GetReportPath(@"C:\BcuFixture\Contoso Service\"));
            Assert.AreEqual(expected, DeleteFailureReport.GetReportPath("\"C:\\BcuFixture\\Contoso Service\\\""));
            Assert.AreEqual(expected, DeleteFailureReport.GetReportPath(@"c:\bcufixture\Other\..\CONTOSO SERVICE"));
            Assert.AreNotEqual(expected, DeleteFailureReport.GetReportPath(@"C:\BcuFixture\Contoso Service 2"));
            Assert.IsNull(DeleteFailureReport.GetReportPath(null));
            Assert.IsNull(DeleteFailureReport.GetReportPath(" "));
        }

        [TestMethod]
        public void Report_Read_LeavesOutLinesThatAreNotReportLines()
        {
            var reportPath = Path.Combine(_reportRoot, "report.txt");
            File.WriteAllLines(reportPath, new[]
            {
                "InUse\tC:\\a\\b.dll\tin use",
                "not a report line",
                "Unknown\tC:\\a\\c.dll\ttext",
                "7\tC:\\a\\d.dll\ttext",
                "ReadOnly\t\ttext",
                "NotFound\tC:\\a\\e.dll\t"
            });

            var report = DeleteFailureReport.Read(reportPath);

            CollectionAssert.AreEqual(new[] { @"C:\a\b.dll", @"C:\a\e.dll" }, report.Select(x => x.Path).ToList());
            Assert.IsEmpty(DeleteFailureReport.Read(Path.Combine(_reportRoot, "missing.txt")));
            Assert.IsEmpty(DeleteFailureReport.Read(null));
        }

        [TestMethod]
        public void Report_Write_KeepsOneLineForEachItem()
        {
            var reportPath = Path.Combine(_reportRoot, "sub", "report.txt");
            var failures = new[] { new DeleteFailure(@"C:\a\b.dll", DeleteFailureReason.Other, "first line\r\nsecond\tline") };

            DeleteFailureReport.Write(reportPath, failures);
            // A second write replaces the report
            DeleteFailureReport.Write(reportPath, failures);

            Assert.HasCount(1, File.ReadAllLines(reportPath));
            Assert.AreEqual("first line  second line", DeleteFailureReport.Read(reportPath).Single().Message);

            DeleteFailureReport.Clear(reportPath);
            Assert.IsFalse(File.Exists(reportPath));
        }
    }
}
