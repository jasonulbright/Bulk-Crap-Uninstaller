using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     No process runs in these tests. Every process start is recorded and answered with no process.
    /// </summary>
    [TestClass]
    public class QuietOnlyUninstallTests
    {
        private const string LoudCommand = "\"C:\\BcuQuietOnlyFixture\\setup.exe\" -remove";
        private const string QuietCommand = "\"C:\\BcuQuietOnlyFixture\\setup.exe\" -remove -silent";

        private readonly List<ProcessStartInfo> _starts = [];
        private Func<ProcessStartInfo, Process> _starter;
        private Func<string, string> _resolver;

        [TestInitialize]
        public void Setup()
        {
            _starter = UninstallManager.ProcessStarter;
            _resolver = UninstallManager.ExecutableResolver;
            UninstallManager.ProcessStarter = info =>
            {
                lock (_starts)
                    _starts.Add(info);
                return null;
            };
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            UninstallManager.ExecutableResolver = _resolver;
        }

        private static ApplicationUninstallerEntry App(string quietCommand = null,
            UninstallerType kind = UninstallerType.InstallShield) => new()
        {
            RawDisplayName = "BcuQuietOnlyFixture",
            UninstallerKind = kind,
            UninstallString = LoudCommand,
            QuietUninstallString = quietCommand,
            IsValid = true
        };

        private static string CommandLine(ProcessStartInfo info) => "\"" + info.FileName + "\" " + info.Arguments;

        private static void WaitFor(Func<bool> condition, string message)
        {
            var limit = Stopwatch.StartNew();
            while (!condition())
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, message);
                Thread.Sleep(20);
            }
        }

        [TestMethod]
        [DataRow(UninstallerType.InstallShield)]
        [DataRow(UninstallerType.Unknown)]
        [DataRow(UninstallerType.Nsis)]
        public void HasQuietUninstaller_IsFalseWithoutAQuietCommand(UninstallerType kind)
        {
            Assert.IsFalse(UninstallManager.HasQuietUninstaller(App(kind: kind)));
            Assert.IsFalse(UninstallManager.HasQuietUninstaller(App("", kind)));
        }

        [TestMethod]
        public void HasQuietUninstaller_IsTrueForAQuietCommand_AnMsiProduct_AndAWingetPackage()
        {
            Assert.IsTrue(UninstallManager.HasQuietUninstaller(App(QuietCommand)));

            var msi = App(kind: UninstallerType.Msiexec);
            msi.BundleProviderKey = Guid.NewGuid();
            Assert.IsTrue(UninstallManager.HasQuietUninstaller(msi));

            var winget = App(kind: UninstallerType.Winget);
            winget.WingetProductCode = "Fixture.App_Microsoft.Winget.Source_8wekyb3d8bbwe";
            Assert.IsTrue(UninstallManager.HasQuietUninstaller(winget));
        }

        [TestMethod]
        public void QuietOnlyRun_WithoutAQuietCommand_StartsNothingAndGivesTheReason()
        {
            var error = Assert.ThrowsExactly<NoWayToUninstallException>(() =>
                UninstallManager.RunUninstaller(App(), true, false, false, true, out _, true, true));

            Assert.AreEqual(UninstallManager.NoQuietUninstallerMessage, error.Message);
            Assert.IsEmpty(_starts);
        }

        [TestMethod]
        public void QuietOnlyRun_WingetEntryThatMustUseItsOwnLoudUninstaller_StartsNothing()
        {
            var entry = App(kind: UninstallerType.Winget);
            entry.WingetProductCode = "Fixture.App_Microsoft.Winget.Source_8wekyb3d8bbwe";

            // The run after winget refused the entry: winget is not allowed any more
            Assert.ThrowsExactly<NoWayToUninstallException>(() =>
                UninstallManager.RunUninstaller(entry, true, false, false, false, out _, true, true));

            Assert.IsEmpty(_starts);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void QuietRun_WithAQuietCommand_StartsTheQuietCommand(bool quietOnly)
        {
            UninstallManager.RunUninstaller(App(QuietCommand), true, false, false, true, out _, true, quietOnly);

            Assert.HasCount(1, _starts);
            Assert.AreEqual(QuietCommand, CommandLine(_starts[0]));
        }

        [TestMethod]
        public void QuietRun_ThatIsNotQuietOnly_StillFallsBackToTheLoudCommand()
        {
            UninstallManager.RunUninstaller(App(), true, false, false, true, out _, true);

            Assert.HasCount(1, _starts);
            Assert.AreEqual(LoudCommand, CommandLine(_starts[0]));
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void LoudRun_StartsTheLoudCommand_AlsoWhenAQuietCommandExists(bool quietOnly)
        {
            UninstallManager.RunUninstaller(App(QuietCommand), false, false, false, true, out _, true, quietOnly);
            UninstallManager.RunUninstaller(App(), false, false, false, true, out _, true, quietOnly);

            Assert.HasCount(2, _starts);
            Assert.IsTrue(_starts.All(x => CommandLine(x) == LoudCommand));
        }

        [TestMethod]
        public void QuietOnlyEntry_WithoutAQuietCommand_FailsWithTheReasonAndIsNotRetried()
        {
            var entry = new BulkUninstallEntry(App(kind: UninstallerType.Nsis), false, UninstallStatus.Waiting);

            entry.RunUninstaller(new BulkUninstallEntry.RunUninstallerOptions(true, true, true, false, null) { QuietOnly = true });
            WaitFor(() => entry.Finished, "The entry did not finish.");

            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            Assert.AreEqual(UninstallManager.NoQuietUninstallerMessage, entry.CurrentError.Message);
            Assert.IsEmpty(_starts);
        }

        [TestMethod]
        public void QuietOnlyTask_PassesTheSettingToEveryEntry()
        {
            var entries = new[]
            {
                new BulkUninstallEntry(App(), false, UninstallStatus.Waiting),
                new BulkUninstallEntry(App(kind: UninstallerType.Unknown), false, UninstallStatus.Waiting)
            };
            var task = UninstallManager.CreateBulkUninstallTask(entries,
                new BulkUninstallConfiguration(false, true, false, true, true) { QuietOnly = true });

            task.Start();
            WaitFor(() => task.Finished, "The task did not finish.");

            Assert.IsTrue(entries.All(x => x.CurrentStatus == UninstallStatus.Failed));
            Assert.IsTrue(entries.All(x => x.CurrentError.Message == UninstallManager.NoQuietUninstallerMessage));
            Assert.IsEmpty(_starts);
        }
    }
}
