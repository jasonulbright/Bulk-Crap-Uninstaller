using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    ///     Fake scanners only. No real scanner looks at the machine in these tests.
    /// </summary>
    [TestClass]
    public class JunkScanErrorReportTests
    {
        private sealed class RecordingReporter : IErrorReporter
        {
            public List<Exception> Reported { get; } = [];
            public void Report(Exception ex) => Reported.Add(ex);
        }

        private sealed class FailingScanner(Func<ApplicationUninstallerEntry, Exception> error) : IJunkCreator
        {
            public void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers) { }
            public IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target) => throw error(target);
            public string CategoryName => "Failing";
        }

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

        private static List<ApplicationUninstallerEntry> Entries(int count) =>
            Enumerable.Range(0, count).Select(i => new ApplicationUninstallerEntry { RawDisplayName = "Fixture " + i }).ToList();

        [TestMethod]
        public void ManyFailures_AreReportedOnceForTheScan()
        {
            var entries = Entries(25);
            IList<IJunkCreator> scanners =
            [
                new FailingScanner(t => new UnauthorizedAccessException("Access denied for " + t.RawDisplayName)),
                new FailingScanner(_ => new System.IO.IOException("The device is not ready."))
            ];

            var results = JunkManager.FindJunk(entries, entries, _ => { }, scanners).ToList();

            Assert.IsEmpty(results);
            Assert.HasCount(1, _reporter.Reported);
            var summary = Assert.IsInstanceOfType<AggregateException>(_reporter.Reported[0]);
            StringAssert.Contains(summary.Message, "50 errors");
            Assert.HasCount(JunkManager.MaxListedScanErrors, summary.InnerExceptions);
        }

        [TestMethod]
        public void EqualErrors_AreListedOnce()
        {
            var entries = Entries(30);
            IList<IJunkCreator> scanners = [new FailingScanner(_ => new System.IO.IOException("The device is not ready."))];

            JunkManager.FindJunk(entries, entries, _ => { }, scanners).ToList();

            var summary = (AggregateException)_reporter.Reported.Single();
            Assert.HasCount(1, summary.InnerExceptions);
            StringAssert.Contains(summary.Message, "30 errors");
        }

        [TestMethod]
        public void NoFailure_ReportsNothing()
        {
            var entries = Entries(3);

            JunkManager.FindJunk(entries, entries, _ => { }, new List<IJunkCreator>()).ToList();

            Assert.IsEmpty(_reporter.Reported);
        }
    }
}
