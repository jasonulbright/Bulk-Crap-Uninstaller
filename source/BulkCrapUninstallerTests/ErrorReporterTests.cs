using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using Klocman.Tools;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ErrorReporterTests
    {
        private sealed class RecordingReporter : IErrorReporter
        {
            public List<Exception> Reported { get; } = new();
            public void Report(Exception ex) => Reported.Add(ex);
        }

        private sealed class ThrowingReporter : IErrorReporter
        {
            public void Report(Exception ex) => throw new InvalidOperationException("reporter failed");
        }

        private IErrorReporter _original;
        private string _tempDir;

        [TestInitialize]
        public void SaveReporter()
        {
            _original = UninstallToolsGlobalConfig.ErrorReporter;
            _tempDir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "cli", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TestCleanup]
        public void RestoreReporter()
        {
            UninstallToolsGlobalConfig.ErrorReporter = _original;
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }

        [TestMethod]
        public void DefaultReporter_IsDialog()
        {
            Assert.IsInstanceOfType<DialogErrorReporter>(_original);
        }

        [TestMethod]
        public void ReportError_PassesExceptionToConfiguredReporter()
        {
            var recorder = new RecordingReporter();
            UninstallToolsGlobalConfig.ErrorReporter = recorder;
            var error = new IOException("boom");

            UninstallToolsGlobalConfig.ReportError(error);

            Assert.AreEqual(1, recorder.Reported.Count);
            Assert.AreSame(error, recorder.Reported[0]);
        }

        [TestMethod]
        public void ReportError_NullException_IsIgnored()
        {
            var recorder = new RecordingReporter();
            UninstallToolsGlobalConfig.ErrorReporter = recorder;

            UninstallToolsGlobalConfig.ReportError(null);

            Assert.AreEqual(0, recorder.Reported.Count);
        }

        [TestMethod]
        public void ReportError_NullReporter_DoesNotThrow()
        {
            UninstallToolsGlobalConfig.ErrorReporter = null;

            UninstallToolsGlobalConfig.ReportError(new IOException("boom"));
        }

        [TestMethod]
        public void ReportError_FailingReporter_DoesNotPropagate()
        {
            UninstallToolsGlobalConfig.ErrorReporter = new ThrowingReporter();

            UninstallToolsGlobalConfig.ReportError(new IOException("boom"));
        }

        [TestMethod]
        public void TextWriterReporter_WritesTypeAndMessageOnOneLine()
        {
            var writer = new StringWriter();

            new TextWriterErrorReporter(writer).Report(new IOException("disk gone"));

            Assert.AreEqual("Warning: IOException: disk gone" + Environment.NewLine, writer.ToString());
        }

        [TestMethod]
        public void TextWriterReporter_WithDetails_IncludesInnerException()
        {
            var writer = new StringWriter();
            var error = new InvalidOperationException("outer", new IOException("inner cause"));

            new TextWriterErrorReporter(writer, includeDetails: true).Report(error);

            StringAssert.Contains(writer.ToString(), "outer");
            StringAssert.Contains(writer.ToString(), "inner cause");
        }

        [TestMethod]
        public void TextWriterReporter_NullException_WritesNothing()
        {
            var writer = new StringWriter();

            new TextWriterErrorReporter(writer).Report(null);

            Assert.AreEqual(string.Empty, writer.ToString());
        }

        [TestMethod]
        public void LibraryCallSite_ReportsToConfiguredReporter()
        {
            var command = new ProcessStartCommand("explorer.exe") { FileName = null };
            var junk = new RunProcessJunk(null, null, command, "test");
            var recorder = new RecordingReporter();
            UninstallToolsGlobalConfig.ErrorReporter = recorder;

            junk.Open();

            Assert.AreEqual(1, recorder.Reported.Count);
            Assert.IsInstanceOfType<ArgumentNullException>(recorder.Reported[0]);
        }
    }
}
