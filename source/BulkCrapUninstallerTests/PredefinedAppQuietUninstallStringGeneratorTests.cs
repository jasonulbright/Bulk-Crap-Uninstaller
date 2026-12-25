using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    /// Text rules only: no program is started and no file or folder is read.
    /// </summary>
    [TestClass]
    public class PredefinedAppQuietUninstallStringGeneratorTests
    {
        private const string BraveSetup = @"""C:\Program Files\BraveSoftware\Brave-Browser\Application\143.1.85.111\Installer\setup.exe""";
        private const string OperaArguments = " --uninstall --runimmediately --deleteuserprofile=0";

        private Func<string, string, IEnumerable<string>> _savedLister;
        private readonly Dictionary<string, string[]> _installerFolders = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _listed = new();

        [TestInitialize]
        public void Setup()
        {
            _savedLister = PredefinedAppQuietUninstallStringGenerator.SubfoldersWithFile;
            PredefinedAppQuietUninstallStringGenerator.SubfoldersWithFile = (folder, fileName) =>
            {
                _listed.Add(folder + "|" + fileName);
                return _installerFolders.TryGetValue(folder, out var names) ? names : Array.Empty<string>();
            };
        }

        [TestCleanup]
        public void Cleanup()
        {
            PredefinedAppQuietUninstallStringGenerator.SubfoldersWithFile = _savedLister;
        }

        private static string QuietFor(string uninstallString, string quietUninstallString = null, string displayName = null)
        {
            var entry = new ApplicationUninstallerEntry { UninstallString = uninstallString, QuietUninstallString = quietUninstallString };
            if (displayName != null)
                entry.DisplayName = displayName;
            new PredefinedAppQuietUninstallStringGenerator().AddMissingInformation(entry);
            return entry.QuietUninstallString;
        }

        [TestMethod]
        [DataRow(BraveSetup + " --uninstall --system-level")]
        [DataRow(BraveSetup + " --uninstall")]
        [DataRow(@"""C:\Program Files\BraveSoftware\Brave-Browser-Beta\Application\144.1.86.50\Installer\setup.exe"" --uninstall --system-level")]
        [DataRow(@"""C:\Program Files\Google\Chrome\Application\143.0.7499.41\Installer\setup.exe"" --uninstall --channel=stable --system-level --verbose-logging")]
        [DataRow(@"""C:\Users\Zq\AppData\Local\Google\Chrome SxS\Application\145.0.7600.0\Installer\setup.exe"" --uninstall --channel=canary")]
        [DataRow(@"""C:\Users\Zq\AppData\Local\Chromium\Application\143.0.7499.0\Installer\setup.exe"" --uninstall")]
        public void ChromiumUninstallCommand_GetsForceUninstall(string uninstallString)
        {
            // Reproduction: Brave had no quiet uninstall command, so "uninstall /Q /U" did not run its uninstaller
            Assert.AreEqual(uninstallString + " --force-uninstall", QuietFor(uninstallString));
        }

        [TestMethod]
        public void ChromiumCommand_NeverGetsDeleteProfile()
        {
            StringAssert.DoesNotMatch(QuietFor(BraveSetup + " --uninstall --system-level"), new System.Text.RegularExpressions.Regex("delete-profile"));
        }

        [TestMethod]
        public void ChromiumCommandWithForceUninstall_IsUsedAsItIs()
        {
            const string command = BraveSetup + " --uninstall --force-uninstall --system-level";

            Assert.AreEqual(command, QuietFor(command));
        }

        [TestMethod]
        [DataRow(@"""C:\Program Files (x86)\Microsoft\Edge\Application\143.0.3650.66\Installer\setup.exe"" --uninstall --msedge --channel=stable --system-level --verbose-logging")]
        [DataRow(@"""C:\Program Files (x86)\Microsoft\EdgeWebView\Application\143.0.3650.66\Installer\setup.exe"" --uninstall --msedgewebview --system-level --verbose-logging")]
        [DataRow(BraveSetup + " --rename-chrome-exe")]
        // The installer of Chromium, but not the layout of a known browser
        [DataRow(@"""C:\Program Files\Zq Tool\setup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\Zq Tool\Installer\setup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\Zq Tool\Application\1.2.3.4\Installer\setup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\Zq Tool\Chrome\Application\1.2.3.4\Installer\setup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\NotGoogle\MyChrome\Application\1.2.3.4\Installer\setup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\Google\Chrome\Application\Installer\setup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\Google\Chrome\Application\current\Installer\setup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\Google\Chrome\Tools\143.0.7499.41\Installer\setup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\Google\Chrome\Application\143.0.7499.41\Installer\unsetup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\Google\Chrome\Application\143.0.7499.41\Installer\setup.exe"" /uninstall")]
        [DataRow(@"""C:\Users\Zq\AppData\Local\Vivaldi\Application\7.7.3851.58\Installer\setup.exe"" --uninstall --vivaldi-install-dir=""C:\Users\Zq\AppData\Local\Vivaldi""")]
        [DataRow(@"MsiExec.exe /X{11111111-2222-3333-4444-555555555555}")]
        public void OtherCommand_GetsNoQuietCommand(string uninstallString)
        {
            Assert.IsTrue(string.IsNullOrEmpty(QuietFor(uninstallString)));
            Assert.IsFalse(PredefinedAppQuietUninstallStringGenerator.IsChromiumUninstallCommand(uninstallString)
                           && !uninstallString.Contains("--msedge"));
        }

        [TestMethod]
        public void EdgeBetaCommand_KeepsItsRule()
        {
            const string command = @"""C:\Program Files (x86)\Microsoft\Edge Beta\Application\144.0.1\Installer\setup.exe"" --uninstall --msedge-beta --system-level --verbose-logging";

            Assert.AreEqual(command.Replace("--uninstall", "--force-uninstall"), QuietFor(command));
        }

        [TestMethod]
        public void Opera_GetsTheInstallerOfTheNewestVersionFolder()
        {
            // Reproduction: Opera had no quiet uninstall command (exit code 3, status Skipped)
            _installerFolders[@"C:\Program Files\Opera"] = new[] { "99.0.4788.77", "130.0.5847.92", "129.0.5823.15", "assets", "130.0.5847.9" };

            Assert.AreEqual(@"""C:\Program Files\Opera\130.0.5847.92\installer.exe""" + OperaArguments,
                QuietFor(@"""C:\Program Files\Opera\opera.exe"" /uninstall", displayName: "Opera Stable 130.0.5847.92"));
            CollectionAssert.AreEqual(new[] { @"C:\Program Files\Opera|installer.exe" }, _listed);
        }

        [TestMethod]
        [DataRow(new string[0])]
        [DataRow(new[] { "assets", "localization" })]
        public void OperaWithoutAnInstallerInAVersionFolder_GetsNoQuietCommand(string[] folders)
        {
            // The form with opera.exe is not proven for Opera, so it is not used as a guess
            _installerFolders[@"C:\Program Files\Opera"] = folders;

            Assert.IsTrue(string.IsNullOrEmpty(QuietFor(@"""C:\Program Files\Opera\opera.exe"" /uninstall", displayName: "Opera Stable 130.0.5847.92")));
        }

        [TestMethod]
        [DataRow(@"C:\Program Files\Opera Air\opera.exe", "Opera Air Stable 130.0.5847.92")]
        [DataRow(@"C:\Program Files\Opera Air\opera.exe", null)]
        [DataRow(@"D:\Browsers\Air\opera.exe", "Opera Air Stable 130.0.5847.92")]
        public void OperaAir_GetsOperaExeWithoutAWindow(string program, string displayName)
        {
            // Reproduction: Opera Air had no quiet uninstall command (exit code 3, status Skipped)
            _installerFolders[@"C:\Program Files\Opera Air"] = new[] { "130.0.5847.92" };

            Assert.AreEqual("\"" + program + "\"" + OperaArguments, QuietFor("\"" + program + "\" /UNINSTALL", displayName: displayName));
            Assert.AreEqual(0, _listed.Count);
        }

        [TestMethod]
        [DataRow(@"""C:\Program Files\Opera\opera.exe"" /uninstall /other", "Opera Stable")]
        [DataRow(@"""C:\Program Files\Opera\opera.exe""", "Opera Stable")]
        [DataRow(@"""C:\Program Files\Zq Tool\zqopera.exe"" /uninstall", "Opera Stable")]
        [DataRow(@"""C:\Program Files\Opera GX\opera.exe"" /uninstall", "Opera GX Stable 125.0")]
        [DataRow(@"""D:\Browsers\GX\opera.exe"" /uninstall", "Opera GX Stable 125.0")]
        public void OtherOperaCommand_GetsNoQuietCommand(string uninstallString, string displayName)
        {
            foreach (var folder in new[] { @"C:\Program Files\Opera", @"C:\Program Files\Opera GX", @"D:\Browsers\GX", @"C:\Program Files\Zq Tool" })
                _installerFolders[folder] = new[] { "130.0.5847.92" };

            Assert.IsTrue(string.IsNullOrEmpty(QuietFor(uninstallString, displayName: displayName)));
        }

        [TestMethod]
        public void EntryWithAQuietCommand_IsNotChanged()
        {
            Assert.AreEqual("quiet.exe /S", QuietFor(BraveSetup + " --uninstall --system-level", "quiet.exe /S"));
        }

        private static ApplicationUninstallerEntry Entry(string uninstallString, UninstallerType kind = UninstallerType.Unknown) =>
            new() { DisplayName = "Zq", UninstallString = uninstallString, UninstallerKind = kind };

        [TestMethod]
        [DataRow(BraveSetup + " --uninstall --system-level")]
        [DataRow(BraveSetup + " --uninstall --system-level --force-uninstall")]
        public void ExitCode19_IsASuccessForTheInstallerOfChromium(string uninstallString)
        {
            Assert.AreEqual(19, PredefinedAppQuietUninstallStringGenerator.ChromiumUninstallSuccessful);
            Assert.IsTrue(BulkUninstallEntry.IsSuccessCodeOfOwnUninstaller(Entry(uninstallString), 19, false));
        }

        [TestMethod]
        public void ExitCode19FromWinget_IsNotASuccess()
        {
            // The winget rules come first in the chain: the code is then the code of winget
            Assert.IsFalse(BulkUninstallEntry.IsSuccessCodeOfOwnUninstaller(Entry(BraveSetup + " --uninstall --system-level"), 19, true));
        }

        [TestMethod]
        [DataRow(@"""C:\Program Files\Zq Tool\setup.exe"" --uninstall", UninstallerType.Unknown)]
        [DataRow(@"""C:\Program Files\Zq Tool\Application\1.2.3.4\Installer\setup.exe"" --uninstall", UninstallerType.Unknown)]
        [DataRow(@"""C:\Program Files\Opera\opera.exe"" /uninstall", UninstallerType.Unknown)]
        [DataRow(@"""C:\Program Files\Zq Tool\uninstall.exe"" /S", UninstallerType.Nsis)]
        [DataRow(@"""C:\Program Files\Zq Tool\unins000.exe""", UninstallerType.InnoSetup)]
        [DataRow(@"MsiExec.exe /X{11111111-2222-3333-4444-555555555555}", UninstallerType.Msiexec)]
        [DataRow("", UninstallerType.Unknown)]
        [DataRow(null, UninstallerType.Unknown)]
        public void ExitCode19FromAnotherProduct_IsNotASuccess(string uninstallString, UninstallerType kind)
        {
            Assert.IsFalse(BulkUninstallEntry.IsSuccessCodeOfOwnUninstaller(Entry(uninstallString, kind), 19, false));
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(20)]
        [DataRow(21)]
        [DataRow(1602)]
        [DataRow(1641)]
        [DataRow(3010)]
        [DataRow(161)]
        [DataRow(-1073741510)]
        public void OtherExitCodeOfTheInstallerOfChromium_IsNotASuccess(int exitCode)
        {
            Assert.IsFalse(BulkUninstallEntry.IsSuccessCodeOfOwnUninstaller(Entry(BraveSetup + " --uninstall --system-level"), exitCode, false));
        }

        [TestMethod]
        public void ExitCode19_HasNoRuleBeforeTheRuleOfTheOwnUninstaller()
        {
            // The rules before it in the chain: restart codes, 1602 of msiexec, 1 and 2 of NSIS, 161 and 1 of the folder delete
            Assert.IsNull(BulkUninstallEntry.GetRestartNote(19));
            Assert.AreNotEqual(19, BulkUninstallEntry.SimpleDeleteFailedCode);
        }
    }
}
