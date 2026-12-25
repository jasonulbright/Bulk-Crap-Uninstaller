using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    /// <summary>
    ///     No test starts winget or an uninstaller. Every start request is recorded and replaced by a
    ///     command prompt that only returns the scripted exit code.
    /// </summary>
    [TestClass]
    public class WingetFallbackTests
    {
        private const int AdminContextProhibited = unchecked((int)0x8A15007Du);
        private const int NoApplicationsFound = unchecked((int)0x8A150014u);
        private const int ExecUninstallCommandFailed = unchecked((int)0x8A150030u);
        private const int MultipleApplicationsFound = unchecked((int)0x8A150016u);

        private const string FakeWinget = @"C:\bcu-test-not-present\winget.exe";
        private const string OwnUninstaller = @"C:\bcu-test-not-present\uninst.exe";
        private const string ProductCode = "Contoso.Tool_Microsoft.Winget.Source_8wekyb3d8bbwe";

        private Func<string, string> _resolver;
        private Func<ProcessStartInfo, Process> _starter;
        private bool _prefer;
        private bool _agreements;

        private readonly List<ProcessStartInfo> _started = [];
        private int _wingetExitCode;
        private int _ownExitCode;

        [TestInitialize]
        public void ReplaceProcessStart()
        {
            _resolver = UninstallManager.ExecutableResolver;
            _starter = UninstallManager.ProcessStarter;
            _prefer = UninstallToolsGlobalConfig.WingetPreferForPortable;
            _agreements = UninstallToolsGlobalConfig.WingetAcceptSourceAgreements;

            UninstallToolsGlobalConfig.WingetPreferForPortable = false;
            UninstallToolsGlobalConfig.WingetAcceptSourceAgreements = false;
            UninstallManager.ExecutableResolver = _ => FakeWinget;
            UninstallManager.ProcessStarter = startInfo =>
            {
                lock (_started) _started.Add(startInfo);
                var exitCode = startInfo.FileName == FakeWinget ? _wingetExitCode : _ownExitCode;
                return Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c exit " + exitCode)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            };
        }

        [TestCleanup]
        public void RestoreProcessStart()
        {
            UninstallManager.ExecutableResolver = _resolver;
            UninstallManager.ProcessStarter = _starter;
            UninstallToolsGlobalConfig.WingetPreferForPortable = _prefer;
            UninstallToolsGlobalConfig.WingetAcceptSourceAgreements = _agreements;
        }

        private static ApplicationUninstallerEntry RegisteredByWinget() => new()
        {
            RawDisplayName = "Contoso Tool",
            UninstallerKind = UninstallerType.Winget,
            UninstallString = "winget uninstall --product-code " + ProductCode,
            WingetProductCode = ProductCode
        };

        private static ApplicationUninstallerEntry PortableWithOwnUninstaller() => new()
        {
            RawDisplayName = "Contoso Tool",
            UninstallerKind = UninstallerType.Unknown,
            UninstallString = OwnUninstaller + " /S",
            WingetId = "Contoso.Tool",
            WingetSource = "winget",
            WingetInstallerType = "portable"
        };

        /// <summary>
        ///     Run the entry the way the bulk task does: start it while it waits, until it is finished.
        /// </summary>
        private static BulkUninstallEntry Run(ApplicationUninstallerEntry entry)
        {
            var bulkEntry = new BulkUninstallEntry(entry, false, UninstallStatus.Waiting);
            var options = new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null);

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
        public void UserScopePackage_WithoutOwnUninstaller_FailsWithTheCauseAndTheCommandToRun()
        {
            _wingetExitCode = AdminContextProhibited;

            var result = Run(RegisteredByWinget());

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            Assert.IsNull(result.CompletionNote);
            Assert.HasCount(1, _started);
            Assert.AreEqual(FakeWinget, _started[0].FileName);
            StringAssert.Contains(result.CurrentError.Message, "0x8A15007D");
            StringAssert.Contains(result.CurrentError.Message, "no other uninstaller");
            StringAssert.Contains(result.CurrentError.Message, "winget uninstall --product-code " + ProductCode);
            StringAssert.Contains(result.CurrentError.Message, "not started as administrator");
        }

        [TestMethod]
        [DataRow(true, 1)]
        [DataRow(false, 2)]
        public void WingetRefusal_OnlyALoudOwnUninstallerLeft_QuietOnlyRunKeepsTheWingetErrorAndDoesNotStartIt(
            bool quietOnly, int expectedStarts)
        {
            _wingetExitCode = NoApplicationsFound;
            var entry = RegisteredByWinget();
            entry.UninstallString = OwnUninstaller + " /remove";
            var bulkEntry = new BulkUninstallEntry(entry, false, UninstallStatus.Waiting);
            var options = new BulkUninstallEntry.RunUninstallerOptions(false, false, true, false, null) { QuietOnly = quietOnly };

            var limit = Stopwatch.StartNew();
            while (!bulkEntry.Finished)
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The uninstall did not finish.");
                if (!bulkEntry.IsRunning && bulkEntry.CurrentStatus == UninstallStatus.Waiting)
                    bulkEntry.RunUninstaller(options);
                Thread.Sleep(50);
            }

            Assert.HasCount(expectedStarts, _started);
            Assert.AreEqual(FakeWinget, _started[0].FileName);
            if (quietOnly)
            {
                Assert.AreEqual(UninstallStatus.Failed, bulkEntry.CurrentStatus);
                StringAssert.Contains(bulkEntry.CurrentError.Message, "0x8A150014");
                StringAssert.Contains(bulkEntry.CurrentError.Message, UninstallManager.NoQuietUninstallerMessage);
            }
            else
            {
                Assert.AreEqual(UninstallStatus.Completed, bulkEntry.CurrentStatus);
                Assert.AreEqual(OwnUninstaller, _started[1].FileName);
            }
        }

        [TestMethod]
        public void PackageNotFound_WithoutOwnUninstaller_FailsAndDoesNotSuggestACommand()
        {
            _wingetExitCode = NoApplicationsFound;

            var result = Run(RegisteredByWinget());

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            Assert.HasCount(1, _started);
            StringAssert.Contains(result.CurrentError.Message, "0x8A150014");
            StringAssert.Contains(result.CurrentError.Message, "no other uninstaller");
            Assert.DoesNotContain("winget uninstall", result.CurrentError.Message);
        }

        [TestMethod]
        public void RegisteredByWinget_Success_IsCompletedWithOneStart()
        {
            _wingetExitCode = 0;

            var result = Run(RegisteredByWinget());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            Assert.IsNull(result.CurrentError);
            Assert.IsNull(result.CompletionNote);
            Assert.HasCount(1, _started);
        }

        [TestMethod]
        public void PreferWinget_UserScopePackage_FallsBackToTheOwnUninstallerOnce()
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            _wingetExitCode = AdminContextProhibited;
            _ownExitCode = 0;

            var result = Run(PortableWithOwnUninstaller());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            Assert.IsNull(result.CurrentError);
            Assert.HasCount(2, _started);
            Assert.AreEqual(FakeWinget, _started[0].FileName);
            Assert.AreEqual("uninstall --id Contoso.Tool --exact --source winget --disable-interactivity", _started[0].Arguments);
            Assert.AreEqual(OwnUninstaller, _started[1].FileName);
            Assert.AreEqual("/S", _started[1].Arguments);
            StringAssert.Contains(result.CompletionNote, "0x8A15007D");
            StringAssert.Contains(result.CompletionNote, "uninstaller of the application was used");
        }

        [TestMethod]
        public void PreferWinget_FallbackThatFails_IsFailedNotCompleted()
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            _wingetExitCode = AdminContextProhibited;
            _ownExitCode = 3;

            var result = Run(PortableWithOwnUninstaller());

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            Assert.IsNotNull(result.CurrentError);
            Assert.IsNull(result.CompletionNote);
            Assert.HasCount(2, _started);
        }

        [TestMethod]
        public void PreferWinget_Success_DoesNotStartTheOwnUninstaller()
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            _wingetExitCode = 0;
            _ownExitCode = 3;

            var result = Run(PortableWithOwnUninstaller());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            Assert.IsNull(result.CompletionNote);
            Assert.HasCount(1, _started);
            Assert.AreEqual(FakeWinget, _started[0].FileName);
        }

        [TestMethod]
        public void PreferWinget_UninstallerStartedByWingetFailed_DoesNotFallBack()
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            _wingetExitCode = ExecUninstallCommandFailed;
            _ownExitCode = 0;

            var result = Run(PortableWithOwnUninstaller());

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            Assert.HasCount(1, _started);
            StringAssert.Contains(result.CurrentError.Message, "0x8A150030");
        }

        [TestMethod]
        public void PreferWinget_AcceptSourceAgreements_IsOnlyPassedWhenTurnedOn()
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            _wingetExitCode = 0;

            Run(PortableWithOwnUninstaller());
            UninstallToolsGlobalConfig.WingetAcceptSourceAgreements = true;
            Run(PortableWithOwnUninstaller());

            Assert.DoesNotContain("--accept-source-agreements", _started[0].Arguments);
            StringAssert.Contains(_started[1].Arguments, "--accept-source-agreements");
        }

        [TestMethod]
        public void PreferWinget_WingetMissing_UsesTheOwnUninstaller()
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            UninstallManager.ExecutableResolver = _ => null;
            _ownExitCode = 0;

            var result = Run(PortableWithOwnUninstaller());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            Assert.HasCount(1, _started);
            Assert.AreEqual(OwnUninstaller, _started[0].FileName);
        }

        [TestMethod]
        public void PreferOff_PortablePackage_UsesTheOwnUninstaller()
        {
            _ownExitCode = 0;

            var result = Run(PortableWithOwnUninstaller());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            Assert.IsNull(result.CompletionNote);
            Assert.HasCount(1, _started);
            Assert.AreEqual(OwnUninstaller, _started[0].FileName);
        }

        [TestMethod]
        [DataRow("exe")]
        [DataRow("msi")]
        [DataRow("")]
        [DataRow(null)]
        public void PreferOn_OtherInstallerTypes_UseTheOwnUninstaller(string installerType)
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            var entry = PortableWithOwnUninstaller();
            entry.WingetInstallerType = installerType;

            Run(entry);

            Assert.HasCount(1, _started);
            Assert.AreEqual(OwnUninstaller, _started[0].FileName);
        }

        [TestMethod]
        public void PreferOn_EntryWithoutWingetId_UsesTheOwnUninstaller()
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            var entry = PortableWithOwnUninstaller();
            entry.WingetId = null;

            Assert.IsFalse(WingetFallback.IsPreferredPortable(entry));
            Run(entry);

            Assert.AreEqual(OwnUninstaller, _started.Single().FileName);
        }

        [TestMethod]
        public void PublicRunUninstaller_PreferOn_StartsTheRegisteredCommand()
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            var entry = PortableWithOwnUninstaller();
            Assert.IsTrue(WingetFallback.IsPreferredPortable(entry));

            using (var process = entry.RunUninstaller(false, false))
                process.WaitForExit();
            using (var process = entry.RunUninstaller())
                process.WaitForExit();
            using (var process = UninstallManager.RunUninstaller(entry, false, false, false, true, out var usedWinget))
            {
                process.WaitForExit();
                Assert.IsFalse(usedWinget);
            }

            Assert.HasCount(3, _started);
            Assert.IsTrue(_started.All(x => x.FileName == OwnUninstaller));
        }

        [TestMethod]
        [DataRow(UninstallerType.Nsis, 1627)]
        [DataRow(UninstallerType.Nsis, 1)]
        [DataRow(UninstallerType.Nsis, 2)]
        [DataRow(UninstallerType.Msiexec, 1602)]
        [DataRow(UninstallerType.SimpleDelete, 1)]
        public void PreferWinget_WingetExitCode_IsNotReadWithTheRulesOfTheEntryKind(UninstallerType kind, int exitCode)
        {
            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            _wingetExitCode = exitCode;
            var entry = PortableWithOwnUninstaller();
            entry.UninstallerKind = kind;

            var result = Run(entry);

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            Assert.AreEqual(FakeWinget, _started.Single().FileName);
        }

        [TestMethod]
        public void RunUninstaller_WingetNotAllowed_NeverStartsAWingetCommand()
        {
            var entry = RegisteredByWinget();

            Assert.ThrowsExactly<NoWayToUninstallException>(() =>
                UninstallManager.RunUninstaller(entry, false, false, false, false, out _));
            Assert.IsEmpty(_started);

            // The quiet command is winget, the other one is not
            entry.QuietUninstallString = entry.UninstallString;
            entry.UninstallString = OwnUninstaller + " /remove";
            using var process = UninstallManager.RunUninstaller(entry, true, false, false, false, out var usedWinget);
            process.WaitForExit();

            Assert.IsFalse(usedWinget);
            Assert.AreEqual(OwnUninstaller, _started.Single().FileName);
        }

        [TestMethod]
        [DataRow("winget uninstall --product-code A.B_Microsoft.Winget.Source_8wekyb3d8bbwe", true)]
        [DataRow("winget.exe uninstall --id A.B --silent", true)]
        [DataRow("WINGET uninstall X", true)]
        [DataRow("\"C:\\Users\\a\\AppData\\Local\\Microsoft\\WindowsApps\\winget.exe\" uninstall --id A.B", true)]
        [DataRow("C:\\Tools\\winget.exe uninstall --id A.B", true)]
        [DataRow("C:\\Program Files\\WingetUI\\unins000.exe /S", false)]
        [DataRow("\"C:\\Program Files\\Winget Tool\\uninstall.exe\"", false)]
        [DataRow("wingetui.exe /uninstall", false)]
        [DataRow("MsiExec.exe /X{11111111-2222-3333-4444-555555555555}", false)]
        [DataRow("cmd /c winget uninstall X", false)]
        [DataRow("", false)]
        [DataRow(null, false)]
        public void IsWingetCommand_OnlyMatchesCommandsThatStartWinget(string command, bool expected)
        {
            Assert.AreEqual(expected, WingetFallback.IsWingetCommand(command));
        }

        [TestMethod]
        public void GetOwnUninstallCommand_SkipsWingetCommands()
        {
            var registered = RegisteredByWinget();
            Assert.IsNull(WingetFallback.GetOwnUninstallCommand(registered, false));
            Assert.IsNull(WingetFallback.GetOwnUninstallCommand(registered, true));

            var own = PortableWithOwnUninstaller();
            own.QuietUninstallString = "winget uninstall --id Contoso.Tool";
            Assert.AreEqual(own.UninstallString, WingetFallback.GetOwnUninstallCommand(own, true));

            own.QuietUninstallString = OwnUninstaller + " /quiet";
            Assert.AreEqual(own.QuietUninstallString, WingetFallback.GetOwnUninstallCommand(own, true));
            Assert.AreEqual(own.UninstallString, WingetFallback.GetOwnUninstallCommand(own, false));
        }

        [TestMethod]
        [DataRow(AdminContextProhibited, true)]
        [DataRow(NoApplicationsFound, true)]
        [DataRow(MultipleApplicationsFound, true)]
        [DataRow(ExecUninstallCommandFailed, false)]
        [DataRow(unchecked((int)0x8A150057u), false)]
        [DataRow(unchecked((int)0x8A150101u), false)]
        [DataRow(1603, false)]
        [DataRow(0, false)]
        public void CanUseOwnUninstallerAfter_OnlyWhenWingetStartedNothing(int exitCode, bool expected)
        {
            Assert.AreEqual(expected, WingetFallback.CanUseOwnUninstallerAfter(exitCode));
        }

        [TestMethod]
        public void GetCollisionKind_PreferredPortableEntry_RunsInTheWingetGroup()
        {
            var entry = PortableWithOwnUninstaller();
            Assert.AreEqual(UninstallerType.Unknown, WingetFallback.GetCollisionKind(entry));

            UninstallToolsGlobalConfig.WingetPreferForPortable = true;
            Assert.AreEqual(UninstallerType.Winget, WingetFallback.GetCollisionKind(entry));
            Assert.AreEqual(UninstallerType.Winget, WingetFallback.GetCollisionKind(RegisteredByWinget()));
        }

        [TestMethod]
        public void Matcher_SetsAndClearsTheInstallerType_AndItIsNotWrittenToTheCache()
        {
            var entry = new ApplicationUninstallerEntry { RawDisplayName = "Contoso Tool", RegistryKeyName = "contoso.tool" };
            var package = new WingetPackageInfo
            {
                Id = "Contoso.Tool", Source = "winget", InstallerType = "portable", ProductCodes = ["Contoso.Tool"]
            };

            Assert.AreEqual(1, WingetPackageMatcher.Apply([entry], [package]));
            Assert.AreEqual("portable", entry.WingetInstallerType);

            using var writer = new StringWriter();
            new System.Xml.Serialization.XmlSerializer(typeof(ApplicationUninstallerEntry)).Serialize(writer, entry);
            Assert.DoesNotContain("WingetInstallerType", writer.ToString());

            WingetPackageMatcher.Clear([entry]);
            Assert.IsNull(entry.WingetInstallerType);
        }

        [TestMethod]
        public void PreferWinget_IsOffByDefault()
        {
            var attribute = (DefaultSettingValueAttribute)typeof(Settings).GetProperty(nameof(Settings.WingetPreferForPortable))!
                .GetCustomAttributes(typeof(DefaultSettingValueAttribute), false).Single();
            Assert.AreEqual("False", attribute.Value);
            // TestInitialize stores the value the process started with
            Assert.IsFalse(_prefer);
        }

        [TestMethod]
        public void SettingsWindow_HasThePreferWingetCheckBoxWithItsExplanation()
        {
            using var window = new SettingsWindow();
            window.CreateWingetUninstallSettings();
            window.CreateWingetUninstallSettings();

            var page = window.groupBoxWingetUninstall.Parent;
            Assert.IsInstanceOfType<TabPage>(page);
            Assert.AreEqual(1, page.Controls.OfType<GroupBox>().Count(x => x == window.groupBoxWingetUninstall));
            Assert.IsFalse(window.checkBoxWingetPreferForPortable.Checked);
            Assert.IsFalse(string.IsNullOrWhiteSpace(window.checkBoxWingetPreferForPortable.Text));
            StringAssert.Contains(window.labelWingetPreferForPortableInfo.Text, "Off by default");
            Assert.AreEqual(window.labelWingetPreferForPortableInfo.Text, window.checkBoxWingetPreferForPortable.AccessibleDescription);

            // The check box is above its explanation
            CollectionAssert.AreEqual(
                new Control[] { window.checkBoxWingetPreferForPortable, window.labelWingetPreferForPortableInfo },
                window.groupBoxWingetUninstall.Controls.Cast<Control>().Reverse().ToArray());
        }
    }
}
