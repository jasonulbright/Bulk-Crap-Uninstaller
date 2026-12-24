using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.Factory
{
    /// <summary>
    /// A Chocolatey or Scoop command that timed out or failed leaves the list of installed applications incomplete.
    /// The scan must record that, so that no leftovers are removed with that list.
    /// </summary>
    [TestClass]
    public class PackageManagerSourceFailureTests
    {
        private static readonly FactoryTools.HelperRunResult NotStarted = new(false, false, -1, null);
        private static readonly FactoryTools.HelperRunResult TimedOut = new(true, false, -1, null);

        private static FactoryTools.HelperRunResult Exited(int exitCode, string output) => new(true, true, exitCode, output);

        private sealed class RecordingReporter : IErrorReporter
        {
            public List<Exception> Reported { get; } = new();
            public void Report(Exception ex) => Reported.Add(ex);
        }

        /// <summary>
        /// Runs the code of a test inside a scan, because a source can only record a failure while a scan runs.
        /// </summary>
        private sealed class DelegateSource : IIndependantUninstallerFactory
        {
            // The scan for installed applications finds every factory type in the process, this one too
            public static Action Body;

            public bool IsEnabled() => Body != null;
            public string DisplayName => nameof(DelegateSource);

            public IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback)
            {
                Body?.Invoke();
                return new List<ApplicationUninstallerEntry>();
            }
        }

        private IErrorReporter _original;
        private RecordingReporter _reporter;

        [TestInitialize]
        public void Initialize()
        {
            _original = UninstallToolsGlobalConfig.ErrorReporter;
            _reporter = new RecordingReporter();
            UninstallToolsGlobalConfig.ErrorReporter = _reporter;
        }

        [TestCleanup]
        public void Cleanup()
        {
            DelegateSource.Body = null;
            UninstallToolsGlobalConfig.ErrorReporter = _original;
        }

        private static List<FactoryFailure> ScanWith(Action body)
        {
            var failures = new List<FactoryFailure>();
            DelegateSource.Body = body;
            try
            {
                ApplicationUninstallerFactory.RunIndependentFactories(new[] { typeof(DelegateSource) }, _ => { }, failures);
            }
            finally
            {
                DelegateSource.Body = null;
            }
            return failures;
        }

        private static Func<string, TimeSpan, FactoryTools.HelperRunResult> Choco(FactoryTools.HelperRunResult version,
            FactoryTools.HelperRunResult list, List<string> calls = null)
        {
            return (args, _) =>
            {
                calls?.Add(args);
                return args == "--version" ? version : list;
            };
        }

        private const string ChocoList = "Chocolatey v2.2.2\r\nchocolatey 2.2.2\r\n Title: Chocolatey | Published: 01.01.2024\r\n\r\n1 packages installed.\r\n";

        [TestMethod]
        public void Chocolatey_VersionCommandThatTimesOut_IsAFailedSource()
        {
            string output = "not run";
            var failures = ScanWith(() => output = ChocolateyFactory.ReadPackageList(Choco(TimedOut, Exited(0, ChocoList))));

            Assert.IsNull(output);
            Assert.HasCount(1, failures);
            Assert.AreEqual(nameof(ChocolateyFactory), failures[0].Source);
            StringAssert.Contains(failures[0].Error.Message, "choco --version did not finish within 30 seconds");
            Assert.IsInstanceOfType<TimeoutException>(_reporter.Reported.Single());
        }

        [TestMethod]
        public void Chocolatey_ListCommandThatTimesOut_IsAFailedSource_AndStopsLeftoverRemoval()
        {
            string output = "not run";
            var failures = ScanWith(() => output = ChocolateyFactory.ReadPackageList(Choco(Exited(0, "2.2.2\r\n"), TimedOut)));

            Assert.IsNull(output);
            Assert.HasCount(1, failures);
            Assert.AreEqual(nameof(ChocolateyFactory), failures[0].Source);
            StringAssert.Contains(failures[0].Error.Message, "choco list did not finish within 180 seconds");
            Assert.IsInstanceOfType<TimeoutException>(_reporter.Reported.Single());

            StringAssert.Contains(JunkExecutor.IncompleteScanProblem(failures), nameof(ChocolateyFactory));
            StringAssert.Contains(JunkExecutor.IncompleteScanProblem(failures), "No leftovers were removed");
        }

        [TestMethod]
        [DataRow(1, ChocoList, "exit code 1")]
        [DataRow(-1, "", "exit code -1")]
        [DataRow(0, "", "returned no output")]
        [DataRow(0, " \r\n", "returned no output")]
        public void Chocolatey_ListCommandThatFails_IsAFailedSource(int exitCode, string listOutput, string expected)
        {
            string output = "not run";
            var failures = ScanWith(() => output = ChocolateyFactory.ReadPackageList(Choco(Exited(0, "2.2.2"), Exited(exitCode, listOutput))));

            Assert.IsNull(output);
            Assert.HasCount(1, failures);
            Assert.AreEqual(nameof(ChocolateyFactory), failures[0].Source);
            StringAssert.Contains(failures[0].Error.Message, expected);
            Assert.IsEmpty(_reporter.Reported, "Only a timeout goes to the error reporter");
        }

        [TestMethod]
        public void Chocolatey_CommandThatDoesNotStart_IsAFailedSource()
        {
            var failures = ScanWith(() => ChocolateyFactory.ReadPackageList(Choco(NotStarted, NotStarted)));

            StringAssert.Contains(failures.Single().Error.Message, "could not be started");
        }

        [TestMethod]
        public void Chocolatey_VersionThatCannotBeParsed_IsAFailedSource()
        {
            var calls = new List<string>();
            string output = "not run";
            var failures = ScanWith(() => output = ChocolateyFactory.ReadPackageList(Choco(Exited(0, "This is try 1/3"), Exited(0, ChocoList), calls)));

            Assert.IsNull(output);
            StringAssert.Contains(failures.Single().Error.Message, "not a version");
            CollectionAssert.AreEqual(new[] { "--version" }, calls);
        }

        [TestMethod]
        [DataRow("2.2.2", 0, "list -nocolor --detail")]
        [DataRow("1.4.0\r\n", 0, "list -lo -nocolor --detail")]
        [DataRow("2.2.2", 2, "list -nocolor --detail")]
        public void Chocolatey_CommandsThatWork_ReturnTheListWithoutAFailure(string version, int listExitCode, string expectedArgs)
        {
            var calls = new List<string>();
            string output = null;
            var failures = ScanWith(() => output = ChocolateyFactory.ReadPackageList(Choco(Exited(0, version), Exited(listExitCode, ChocoList), calls)));

            Assert.AreEqual(ChocoList, output);
            Assert.IsEmpty(failures);
            Assert.IsEmpty(_reporter.Reported);
            CollectionAssert.AreEqual(new[] { "--version", expectedArgs }, calls);
        }

        [TestMethod]
        public void Scoop_ExportThatTimesOut_IsAFailedSource_AndStopsLeftoverRemoval()
        {
            string output = "not run";
            var failures = ScanWith(() => output = ScoopFactory.ReadExport(_ => TimedOut));

            Assert.IsNull(output);
            Assert.HasCount(1, failures);
            Assert.AreEqual(nameof(ScoopFactory), failures[0].Source);
            StringAssert.Contains(failures[0].Error.Message, "scoop export did not finish within 180 seconds");
            Assert.IsInstanceOfType<TimeoutException>(_reporter.Reported.Single());
            StringAssert.Contains(JunkExecutor.IncompleteScanProblem(failures), nameof(ScoopFactory));
        }

        [TestMethod]
        public void Scoop_ExportThatFailsOrDoesNotStart_IsAFailedSource()
        {
            var failed = ScanWith(() => Assert.IsNull(ScoopFactory.ReadExport(_ => Exited(1, "Access is denied"))));
            var notStarted = ScanWith(() => Assert.IsNull(ScoopFactory.ReadExport(_ => NotStarted)));

            Assert.AreEqual(nameof(ScoopFactory), failed.Single().Source);
            StringAssert.Contains(failed.Single().Error.Message, "exit code 1");
            StringAssert.Contains(notStarted.Single().Error.Message, "could not be started");
            Assert.IsEmpty(_reporter.Reported);
        }

        [TestMethod]
        [DataRow("{\"buckets\":[],\"apps\":[]}")]
        [DataRow("")]
        public void Scoop_ExportThatWorks_ReturnsTheOutputWithoutAFailure(string export)
        {
            var args = new List<string>();
            string output = null;
            var failures = ScanWith(() => output = ScoopFactory.ReadExport(a => { args.Add(a); return Exited(0, export); }));

            Assert.AreEqual(export, output);
            Assert.IsEmpty(failures);
            CollectionAssert.AreEqual(new[] { "export" }, args);
        }

        [TestMethod]
        public void ChocolateyCommand_ThatHangsInAScan_IsAFailedSource()
        {
            var cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            var failures = ScanWith(() =>
                Assert.IsNull(ChocolateyFactory.StartProcessAndReadOutput(cmd, "/c ping -n 12 127.0.0.1 >nul", TimeSpan.FromSeconds(1))));

            Assert.AreEqual(nameof(ChocolateyFactory), failures.Single().Source);
            StringAssert.Contains(failures.Single().Error.Message, "cmd.exe did not finish within 1 seconds");
            Assert.IsInstanceOfType<TimeoutException>(_reporter.Reported.Single());
        }

        [TestMethod]
        public void TimeoutWithoutASourceName_IsNotAFailedSource()
        {
            var cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            var failures = ScanWith(() =>
                Assert.IsNull(FactoryTools.ReadOutputOrReportTimeout(cmd, "/c ping -n 12 127.0.0.1 >nul", TimeSpan.FromSeconds(1), Encoding.Default)));

            Assert.IsEmpty(failures);
            Assert.IsInstanceOfType<TimeoutException>(_reporter.Reported.Single());
        }
    }
}
