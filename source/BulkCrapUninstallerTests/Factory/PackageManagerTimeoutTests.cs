using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.Factory
{
    /// <summary>
    ///     Stand-in commands only: the command prompt waits with ping or echoes text. No package manager runs.
    /// </summary>
    [TestClass]
    public class PackageManagerTimeoutTests
    {
        private sealed class RecordingReporter : IErrorReporter
        {
            public List<Exception> Reported { get; } = [];
            public void Report(Exception ex) => Reported.Add(ex);
        }

        private static readonly string Cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        private IErrorReporter _original;
        private RecordingReporter _reporter;

        [TestInitialize]
        public void Setup()
        {
            _original = UninstallToolsGlobalConfig.ErrorReporter;
            _reporter = new RecordingReporter();
            UninstallToolsGlobalConfig.ErrorReporter = _reporter;
        }

        [TestCleanup]
        public void Cleanup() => UninstallToolsGlobalConfig.ErrorReporter = _original;

        [TestMethod]
        public void ChocolateyCommand_ThatHangs_IsStoppedAndReported()
        {
            var sw = Stopwatch.StartNew();
            var output = ChocolateyFactory.StartProcessAndReadOutput(Cmd, "/c ping -n 12 127.0.0.1 >nul", TimeSpan.FromSeconds(1));
            sw.Stop();

            Assert.IsNull(output);
            Assert.IsLessThan(8, sw.Elapsed.TotalSeconds, "The command must be stopped at the timeout.");
            Assert.HasCount(1, _reporter.Reported);
            Assert.IsInstanceOfType<TimeoutException>(_reporter.Reported[0]);
        }

        [TestMethod]
        public void ChocolateyCommand_ThatFinishes_ReturnsItsOutput()
        {
            var output = ChocolateyFactory.StartProcessAndReadOutput(Cmd, "/c echo Chocolatey v2.2.2", TimeSpan.FromSeconds(30));

            StringAssert.StartsWith(output, "Chocolatey v2.2.2");
            Assert.IsEmpty(_reporter.Reported);
        }

        [TestMethod]
        public void NonZeroExitCode_StillReturnsTheOutput()
        {
            var output = FactoryTools.ReadOutputOrReportTimeout(Cmd, "/c echo partial & exit 3", TimeSpan.FromSeconds(30), Encoding.Default);

            StringAssert.StartsWith(output, "partial");
            Assert.IsEmpty(_reporter.Reported);
        }

        [TestMethod]
        public void MissingProgram_ReturnsNullWithoutAReport()
        {
            var output = FactoryTools.ReadOutputOrReportTimeout(Path.Combine(Path.GetTempPath(), "bcu-fixtures", "no-such-program.exe"),
                "", TimeSpan.FromSeconds(1), Encoding.Default);

            Assert.IsNull(output);
            Assert.IsEmpty(_reporter.Reported);
        }
    }
}
