using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     No uninstaller runs in these tests. Every process start is replaced by a command prompt that only
    ///     returns the scripted exit code. The "uninstaller" is an empty file in a temporary folder.
    /// </summary>
    [TestClass]
    public class NsisQuietRunTests
    {
        private Func<ProcessStartInfo, Process> _starter;
        private bool _quietAutomatization;
        private readonly List<ProcessStartInfo> _started = [];
        private readonly Queue<int> _exitCodes = new();
        private string _root;
        private string _uninstaller;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "nsis-quiet", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _uninstaller = Path.Combine(_root, "uninstall.exe");
            File.WriteAllBytes(_uninstaller, []);

            _quietAutomatization = UninstallToolsGlobalConfig.QuietAutomatization;
            UninstallToolsGlobalConfig.QuietAutomatization = true;

            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = startInfo =>
            {
                int exitCode;
                lock (_started)
                {
                    _started.Add(startInfo);
                    exitCode = _exitCodes.Count > 0 ? _exitCodes.Dequeue() : 0;
                }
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
            UninstallToolsGlobalConfig.QuietAutomatization = _quietAutomatization;

            Directory.Delete(_root, true);
        }

        /// <summary>An entry as the registry gives it: an NSIS uninstaller and no quiet command.</summary>
        private ApplicationUninstallerEntry RegisteredNsisEntry(string uninstallString = null)
        {
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuNsisQuietFixture",
                UninstallerKind = UninstallerType.Nsis,
                UninstallString = uninstallString ?? "\"" + _uninstaller + "\""
            };
            new NsisQuietUninstallStringGenerator().AddMissingInformation(entry);
            return entry;
        }

        private static BulkUninstallEntry RunQuiet(ApplicationUninstallerEntry entry, bool retryFailedQuiet = false)
        {
            var bulkEntry = new BulkUninstallEntry(entry, false, UninstallStatus.Waiting);
            var options = new BulkUninstallEntry.RunUninstallerOptions(false, retryFailedQuiet, true, false, null);

            var limit = Stopwatch.StartNew();
            while (!bulkEntry.Finished)
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The uninstall did not finish.");
                if (!bulkEntry.IsRunning && bulkEntry.CurrentStatus == UninstallStatus.Waiting)
                    bulkEntry.RunUninstaller(options);
                Thread.Sleep(50);
            }
            return bulkEntry;
        }

        [TestMethod]
        public void Generator_UsesTheSilentSwitchOfTheUninstaller()
        {
            var entry = RegisteredNsisEntry();

            Assert.AreEqual("\"" + _uninstaller + "\" /S", entry.QuietUninstallString);
        }

        [TestMethod]
        public void Generator_AcceptsACommandWithoutQuotes()
        {
            Assert.AreEqual("\"" + _uninstaller + "\" /S", NsisQuietUninstallStringGenerator.GetSilentCommand(_uninstaller));
        }

        [TestMethod]
        public void Generator_DoesNotAddTheSilentSwitchToACommandWithArguments()
        {
            Assert.IsNull(NsisQuietUninstallStringGenerator.GetSilentCommand("\"" + _uninstaller + "\" /currentuser"));
        }

        [TestMethod]
        public void Generator_KeepsARegisteredQuietCommand()
        {
            var entry = new ApplicationUninstallerEntry
            {
                UninstallerKind = UninstallerType.Nsis,
                UninstallString = "\"" + _uninstaller + "\"",
                QuietUninstallString = "\"" + _uninstaller + "\" /S /x"
            };

            new NsisQuietUninstallStringGenerator().AddMissingInformation(entry);

            Assert.AreEqual("\"" + _uninstaller + "\" /S /x", entry.QuietUninstallString);
        }

        [TestMethod]
        public void Generator_DoesNothingWithoutQuietAutomatization()
        {
            UninstallToolsGlobalConfig.QuietAutomatization = false;

            Assert.IsFalse(RegisteredNsisEntry().QuietUninstallPossible);
        }

        [TestMethod]
        public void QuietRun_StartsACopyThatStaysUntilTheUninstallEnds()
        {
            var result = RunQuiet(RegisteredNsisEntry());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            var only = _started.Single();
            // "_?=" stops NSIS from starting another copy and exiting at once. It is the last argument, without quotes.
            Assert.AreEqual("/S _?=" + _root, only.Arguments);
            // The registered uninstaller does not run, so the uninstall can delete it
            Assert.AreNotEqual(_uninstaller, only.FileName, true);
            StringAssert.EndsWith(only.FileName, "uninstall.exe");
        }

        [TestMethod]
        public void QuietRun_DeletesTheCopyAfterTheRun()
        {
            RunQuiet(RegisteredNsisEntry());

            var copyFolder = Path.GetDirectoryName(_started.Single().FileName);
            var limit = Stopwatch.StartNew();
            while (Directory.Exists(copyFolder) && limit.Elapsed.TotalSeconds < 10)
                Thread.Sleep(50);
            Assert.IsFalse(Directory.Exists(copyFolder));
        }

        [TestMethod]
        public void QuietRun_ARegisteredSilentCommandAlsoRunsFromACopy()
        {
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuNsisQuietFixture",
                UninstallerKind = UninstallerType.Nsis,
                UninstallString = "\"" + _uninstaller + "\"",
                QuietUninstallString = "\"" + _uninstaller + "\" /S"
            };

            RunQuiet(entry);

            Assert.AreEqual("/S _?=" + _root, _started.Single().Arguments);
        }

        [TestMethod]
        public void QuietRun_OtherArgumentsRunUnchanged()
        {
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuNsisQuietFixture",
                UninstallerKind = UninstallerType.Nsis,
                UninstallString = "\"" + _uninstaller + "\"",
                QuietUninstallString = "\"" + _uninstaller + "\" /S /x"
            };

            RunQuiet(entry);

            var only = _started.Single();
            Assert.AreEqual(_uninstaller, only.FileName, true);
            Assert.AreEqual("/S /x", only.Arguments);
        }

        [TestMethod]
        public void QuietRun_AbortCodeOfTheCopyIsAFailure()
        {
            _exitCodes.Enqueue(2);

            var result = RunQuiet(RegisteredNsisEntry());

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            Assert.HasCount(1, _started);
        }

        [TestMethod]
        public void QuietRun_TheRetryAlsoRunsACopy()
        {
            _exitCodes.Enqueue(2);
            _exitCodes.Enqueue(0);

            var result = RunQuiet(RegisteredNsisEntry(), true);

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            Assert.HasCount(2, _started);
            foreach (var start in _started)
            {
                // The plain silent command exits at once with code 0 and would hide the failure
                Assert.AreEqual("/S _?=" + _root, start.Arguments);
                Assert.AreNotEqual(_uninstaller, start.FileName, true);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void QuietRun_CopyFails_IsFailedAndNothingStarts(bool retryFailedQuiet)
        {
            var entry = RegisteredNsisEntry();
            // The copy fails because the file is missing. The start of the command is faked.
            File.Delete(_uninstaller);

            var result = RunQuiet(entry, retryFailedQuiet);

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            StringAssert.Contains(result.CurrentError.Message, "could not be copied to the temporary folder");
            Assert.IsEmpty(_started);
        }

        private string FixtureUninstaller(string folderName, string fileName)
        {
            var folder = Path.Combine(_root, folderName);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, fileName);
            File.WriteAllBytes(path, []);
            return path;
        }

        private static void AssertNoSilentCommand(ApplicationUninstallerEntry entry)
        {
            // Without the window automation program there is no quiet command at all
            if (!entry.QuietUninstallPossible)
                return;

            StringAssert.StartsWith(entry.QuietUninstallString, "\"" + UninstallToolsGlobalConfig.UninstallerAutomatizerPath + "\" Nsis ");
            StringAssert.EndsWith(entry.QuietUninstallString, entry.UninstallString);
        }

        [TestMethod]
        [DataRow("App", "remove.exe", DisplayName = "File name without uninst")]
        [DataRow("uninstall", "helper.exe", DisplayName = "Folder named uninstall, as in Firefox")]
        [DataRow("Uninstall", "uninstall.exe", DisplayName = "Folder named Uninstall")]
        public void NoCopyPossible_TheGeneratorUsesTheSilentSwitchAndTheRunStaysInPlace(string folderName, string fileName)
        {
            var uninstaller = FixtureUninstaller(folderName, fileName);
            Assert.IsFalse(UninstallManager.CanRunNsisFromCopy(uninstaller));
            Assert.AreEqual("\"" + uninstaller + "\" /S", NsisQuietUninstallStringGenerator.GetSilentCommand("\"" + uninstaller + "\""));

            var entry = RegisteredNsisEntry("\"" + uninstaller + "\"");
            // The window automation does not run. It cannot answer the wizard of such an uninstaller, and the
            // uninstaller already takes the silent switch
            Assert.AreEqual("\"" + uninstaller + "\" /S", entry.QuietUninstallString);

            var result = RunQuiet(entry);

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            var only = _started.Single();
            // A copy would find another install folder: the uninstaller of Firefox takes it from its own location
            Assert.AreEqual(uninstaller, only.FileName, true);
            Assert.AreEqual("/S", only.Arguments);
        }

        [TestMethod]
        [DataRow("uninstall.exe", DisplayName = "No directory")]
        [DataRow("app\\uninstall.exe", DisplayName = "Relative directory")]
        [DataRow("\\app\\uninstall.exe", DisplayName = "No drive")]
        public void RelativePath_TheGeneratorKeepsTheWindowAutomation(string uninstallString)
        {
            Assert.IsFalse(UninstallManager.CanRunNsisFromCopy(uninstallString));
            Assert.IsNull(NsisQuietUninstallStringGenerator.GetSilentCommand(uninstallString));

            AssertNoSilentCommand(RegisteredNsisEntry(uninstallString));
        }

        [TestMethod]
        public void RelativePath_NoCopyIsMade()
        {
            var startInfo = new ProcessStartInfo("app\\uninstall.exe", "/S");

            Assert.IsNull(UninstallManager.UpdateNsisStartInfo(startInfo));
            Assert.AreEqual("app\\uninstall.exe", startInfo.FileName);
            Assert.AreEqual("/S", startInfo.Arguments);
        }

        [TestMethod]
        public void CopyRule_AcceptsAnUninstallerInADriveRootAndInANormalFolder()
        {
            Assert.IsTrue(UninstallManager.CanRunNsisFromCopy(_uninstaller));
            Assert.IsTrue(UninstallManager.CanRunNsisFromCopy("C:\\uninst.exe"));
            Assert.IsFalse(UninstallManager.CanRunNsisFromCopy(null));
            Assert.IsFalse(UninstallManager.CanRunNsisFromCopy(" "));
        }

        [TestMethod]
        public void SilentSwitchIsCaseSensitive()
        {
            Assert.IsTrue(UninstallManager.IsNsisSilentSwitchOnly(" /S "));
            Assert.IsFalse(UninstallManager.IsNsisSilentSwitchOnly("/s"));
            Assert.IsFalse(UninstallManager.IsNsisSilentSwitchOnly("/S /x"));
            Assert.IsFalse(UninstallManager.IsNsisSilentSwitchOnly(null));
        }
    }
}
