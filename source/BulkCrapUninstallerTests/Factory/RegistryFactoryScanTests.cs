using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.Factory
{
    /// <summary>
    /// The scan runs over fake keys. No key of the registry of this computer is opened or read.
    /// </summary>
    [TestClass]
    public class RegistryFactoryScanTests
    {
        private sealed class FakeRoot : IUninstallKeyRoot
        {
            public string Name { get; set; } = @"HKEY_FAKE\Uninstall";
            public bool Is64Bit { get; set; }
            public bool Exists { get; set; } = true;
            public Exception OpenError { get; set; }
            public Exception ListError { get; set; }
            public string[] Names { get; set; } = Array.Empty<string>();
            public HashSet<string> Denied { get; } = new();
            public HashSet<string> Gone { get; } = new();
            public bool Closed { get; private set; }

            public bool Open() => OpenError != null ? throw OpenError : Exists;

            public string[] GetSubKeyNames() => ListError != null ? throw ListError : Names;

            public RegistryKey OpenSubKey(string name)
            {
                if (Denied.Contains(name))
                    throw new UnauthorizedAccessException("Access to the registry key is denied.");

                // A predefined key stands in for an opened key. It is never read, and closing it does nothing.
                return Gone.Contains(name) ? null : Registry.CurrentUser;
            }

            public void Close() => Closed = true;
        }

        private static IList<ApplicationUninstallerEntry> Scan(out RegistryFactory factory, IEnumerable<FakeRoot> roots,
            Func<int, Exception> entryError = null)
        {
            var calls = 0;
            factory = new RegistryFactory(Array.Empty<Guid>(), roots, (_, _) =>
            {
                var call = Interlocked.Increment(ref calls);
                var error = entryError?.Invoke(call);
                if (error != null)
                    throw error;
                return new ApplicationUninstallerEntry { DisplayName = "Application " + call };
            });
            return factory.GetUninstallerEntries(_ => { });
        }

        [TestMethod]
        public void ReadableKeys_GiveEveryEntryAndNoProblem()
        {
            var root = new FakeRoot { Names = new[] { "a", "b", "c" } };

            var entries = Scan(out var factory, new[] { root });

            Assert.HasCount(3, entries);
            Assert.IsEmpty(factory.ScanSummary.FailedKeys);
            Assert.AreEqual(0, factory.ScanSummary.UnreadableEntries);
            Assert.IsEmpty(factory.ScanSummary.Messages);
            Assert.IsNull(factory.ScanSummary.UnreadableEntriesWarning);
            Assert.AreSame(factory.ScanSummary, RegistryFactory.LastScan);
            Assert.IsTrue(root.Closed);
        }

        [TestMethod]
        public void KeyThatCanNotBeOpened_IsAFailedKey_AndTheOtherKeysAreStillRead()
        {
            var denied = new FakeRoot { Name = @"HKEY_FAKE\Denied", OpenError = new UnauthorizedAccessException("no access") };
            var readable = new FakeRoot { Names = new[] { "a", "b" } };

            var entries = Scan(out var factory, new[] { denied, readable });

            Assert.HasCount(2, entries);
            Assert.HasCount(1, factory.ScanSummary.FailedKeys);
            StringAssert.Contains(factory.ScanSummary.FailedKeys[0], @"HKEY_FAKE\Denied");
            StringAssert.Contains(factory.ScanSummary.FailedKeys[0], "no access");
            Assert.AreEqual(0, factory.ScanSummary.UnreadableEntries);
            Assert.IsTrue(denied.Closed);
        }

        [TestMethod]
        public void KeyThatCanNotBeListed_IsAFailedKey()
        {
            foreach (var error in new Exception[] { new SecurityException("s"), new UnauthorizedAccessException("u"), new IOException("i") })
            {
                var root = new FakeRoot { ListError = error };

                var entries = Scan(out var factory, new[] { root });

                Assert.IsEmpty(entries);
                Assert.HasCount(1, factory.ScanSummary.FailedKeys, error.GetType().Name);
                Assert.IsTrue(root.Closed);
            }
        }

        [TestMethod]
        public void KeyThatDoesNotExist_IsNotAProblem()
        {
            var entries = Scan(out var factory, new[] { new FakeRoot { Exists = false, Names = new[] { "a" } } });

            Assert.IsEmpty(entries);
            Assert.IsEmpty(factory.ScanSummary.Messages);
        }

        [TestMethod]
        public void ApplicationKeyThatCanNotBeOpened_IsCounted_AndDoesNotFailTheKey()
        {
            var root = new FakeRoot { Names = new[] { "a", "locked", "b", "gone" } };
            root.Denied.Add("locked");
            root.Gone.Add("gone");

            var entries = Scan(out var factory, new[] { root });

            Assert.HasCount(2, entries);
            Assert.IsEmpty(factory.ScanSummary.FailedKeys);
            Assert.AreEqual(1, factory.ScanSummary.UnreadableEntries);
        }

        [TestMethod]
        public void ApplicationKeyThatCanNotBeRead_IsCounted_AndDoesNotFailTheKey()
        {
            var root = new FakeRoot { Names = new[] { "a", "b", "c", "d" } };

            var entries = Scan(out var factory, new[] { root },
                call => call == 2 ? new UnauthorizedAccessException("denied") : call == 3 ? new SecurityException("denied") : null);

            Assert.HasCount(2, entries);
            Assert.IsEmpty(factory.ScanSummary.FailedKeys);
            Assert.AreEqual(2, factory.ScanSummary.UnreadableEntries);
        }

        [TestMethod]
        public void ApplicationKeyWithInvalidData_IsSkippedAndNotCounted()
        {
            var root = new FakeRoot { Names = new[] { "a", "b" } };

            var entries = Scan(out var factory, new[] { root }, call => call == 1 ? new FormatException("bad data") : null);

            Assert.HasCount(1, entries);
            Assert.IsEmpty(factory.ScanSummary.Messages);
        }

        [TestMethod]
        public void FailedKey_IsAFailedSource_AndGivesExitCode6()
        {
            Scan(out var factory, new[] { new FakeRoot { ListError = new UnauthorizedAccessException("no access") } });
            var failures = new List<FactoryFailure>();

            ApplicationUninstallerFactory.AddRegistryFailures(factory.ScanSummary, failures);

            Assert.HasCount(1, failures);
            Assert.AreEqual(nameof(RegistryFactory), failures[0].Source);
            StringAssert.Contains(failures[0].Error.Message, "no access");

            var junkProblem = JunkExecutor.IncompleteScanProblem(failures);
            Assert.IsNotNull(junkProblem);
            Assert.AreEqual(ExitCodes.IncompleteScan, ExitCodes.ForJunkScan(JunkExecutor.ScanWarning(junkProblem)));

            var registryProblem = JunkExecutor.RegistryScanProblem(failures);
            StringAssert.Contains(registryProblem, "no access");
            Assert.AreEqual(ExitCodes.IncompleteScan, ExitCodes.ForList(registryProblem));
            Assert.AreEqual(ExitCodes.IncompleteScan, ExitCodes.WithRegistryProblem(ExitCodes.Success, registryProblem));
            Assert.AreEqual(ExitCodes.IncompleteScan, ExitCodes.WithRegistryProblem(ExitCodes.NoMatch, registryProblem));
        }

        [TestMethod]
        public void FailedKey_DoesNotHideAnotherExitCode()
        {
            const string problem = "the registry could not be read";

            Assert.AreEqual(ExitCodes.SomeFailed, ExitCodes.WithRegistryProblem(ExitCodes.SomeFailed, problem));
            Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.WithRegistryProblem(ExitCodes.AllFailed, problem));
            Assert.AreEqual(ExitCodes.AmbiguousMatch, ExitCodes.WithRegistryProblem(ExitCodes.AmbiguousMatch, problem));
            Assert.AreEqual(ExitCodes.Cancelled, ExitCodes.WithRegistryProblem(ExitCodes.Cancelled, problem));
        }

        [TestMethod]
        public void UnreadableApplicationKeys_AreAWarningOnly()
        {
            var root = new FakeRoot { Names = new[] { "a", "locked1", "locked2" } };
            root.Denied.Add("locked1");
            root.Denied.Add("locked2");
            Scan(out var factory, new[] { root });
            var failures = new List<FactoryFailure>();

            ApplicationUninstallerFactory.AddRegistryFailures(factory.ScanSummary, failures);

            Assert.IsEmpty(failures);
            Assert.IsNull(JunkExecutor.IncompleteScanProblem(failures));
            Assert.IsNull(JunkExecutor.RegistryScanProblem(failures));
            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForList(null));
            Assert.AreEqual(ExitCodes.Success, ExitCodes.WithRegistryProblem(ExitCodes.Success, null));
            Assert.AreEqual(ExitCodes.NoMatch, ExitCodes.WithRegistryProblem(ExitCodes.NoMatch, null));

            StringAssert.Contains(factory.ScanSummary.UnreadableEntriesWarning, "2");
            Assert.HasCount(1, factory.ScanSummary.Messages);
        }

        [TestMethod]
        public void ScanNoticeMessages_HoldTheFailedKeysAndTheWarning()
        {
            var failed = new FakeRoot { Name = @"HKEY_FAKE\Denied", ListError = new IOException("broken") };
            var partly = new FakeRoot { Names = new[] { "a", "locked" } };
            partly.Denied.Add("locked");

            Scan(out var factory, new[] { failed, partly });

            Assert.HasCount(2, factory.ScanSummary.Messages);
            StringAssert.Contains(factory.ScanSummary.Messages[0], @"HKEY_FAKE\Denied");
            Assert.AreEqual(factory.ScanSummary.UnreadableEntriesWarning, factory.ScanSummary.Messages[1]);
        }

        [TestMethod]
        public void RegistryScanProblem_IgnoresTheOtherSources_AndAcceptsNoFailures()
        {
            var failures = new[] { new FactoryFailure("StoreAppFactory", new IOException("helper failed")) };

            Assert.IsNull(JunkExecutor.RegistryScanProblem(failures));
            Assert.IsNull(JunkExecutor.RegistryScanProblem(null));
            Assert.IsNull(JunkExecutor.RegistryScanProblem(new List<FactoryFailure>()));
        }

        [TestMethod]
        public void AddRegistryFailures_AcceptsNoFailureList()
        {
            Scan(out var factory, new[] { new FakeRoot { ListError = new IOException("broken") } });

            ApplicationUninstallerFactory.AddRegistryFailures(factory.ScanSummary, null);
        }
    }
}
