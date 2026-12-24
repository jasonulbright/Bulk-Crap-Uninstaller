using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     A test run never opens a window. The error dialog of the library is replaced for the whole run by a
    ///     recorder, and the run fails when a test reached it: that test needs its own <see cref="IErrorReporter" />.
    /// </summary>
    [TestClass]
    public class ModalDialogGuard
    {
        private static readonly List<Exception> Requested = new();
        private static Action<Exception> _original;

        public static int Count
        {
            get { lock (Requested) return Requested.Count; }
        }

        [AssemblyInitialize]
        public static void ReplaceTheDialog(TestContext context)
        {
            _original = DialogErrorReporter.ShowDialog;
            DialogErrorReporter.ShowDialog = ex =>
            {
                lock (Requested) Requested.Add(ex);
            };
        }

        [AssemblyCleanup]
        public static void FailWhenADialogWasRequested()
        {
            DialogErrorReporter.ShowDialog = _original;

            string[] errors;
            lock (Requested) errors = Requested.Select(x => x?.ToString()).ToArray();
            if (errors.Length > 0)
                Assert.Fail($"{errors.Length} error dialog(s) would have opened during the test run. " +
                            "Give the test a recording error reporter. First error: " + errors[0]);
        }

        [TestMethod]
        public void DefaultReporter_DoesNotOpenAWindowInATestRun()
        {
            var before = Count;
            var error = new InvalidOperationException("guard check");

            // Called directly, so that the run-wide check at the end is not triggered
            DialogErrorReporter.ShowDialog(error);

            lock (Requested)
            {
                Assert.AreEqual(before + 1, Requested.Count);
                Assert.AreSame(error, Requested[Requested.Count - 1]);
                Requested.RemoveAt(Requested.Count - 1);
            }
        }
    }
}
