using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory.InfoAdders;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    /// Text rules only: no program is started and no file is read.
    /// </summary>
    [TestClass]
    public class PredefinedAppQuietUninstallStringGeneratorTests
    {
        private const string BraveSetup = @"""C:\Program Files\BraveSoftware\Brave-Browser\Application\143.1.85.111\Installer\setup.exe""";

        private static string QuietFor(string uninstallString, string quietUninstallString = null)
        {
            var entry = new ApplicationUninstallerEntry { UninstallString = uninstallString, QuietUninstallString = quietUninstallString };
            new PredefinedAppQuietUninstallStringGenerator().AddMissingInformation(entry);
            return entry.QuietUninstallString;
        }

        [TestMethod]
        [DataRow(BraveSetup + " --uninstall --system-level")]
        [DataRow(BraveSetup + " --uninstall")]
        [DataRow(@"""C:\Program Files\Google\Chrome\Application\143.0.7499.41\Installer\setup.exe"" --uninstall --channel=stable --system-level --verbose-logging")]
        [DataRow(@"""C:\Users\Zq\AppData\Local\Vivaldi\Application\7.7.3851.58\Installer\setup.exe"" --uninstall --vivaldi-install-dir=""C:\Users\Zq\AppData\Local\Vivaldi""")]
        public void ChromiumUninstallCommand_GetsForceUninstall(string uninstallString)
        {
            // Reproduction: Brave had no quiet uninstall command, so "uninstall /Q /U" did not run its uninstaller
            Assert.AreEqual(uninstallString + " --force-uninstall", QuietFor(uninstallString));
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
        [DataRow(@"""C:\Program Files\Zq Tool\setup.exe"" --uninstall")]
        [DataRow(@"""C:\Program Files\Zq Tool\Installer\setup.exe"" /uninstall")]
        [DataRow(@"""C:\Program Files\Zq Tool\Installer\unsetup.exe"" --uninstall")]
        [DataRow(@"MsiExec.exe /X{11111111-2222-3333-4444-555555555555}")]
        public void OtherCommand_GetsNoQuietCommand(string uninstallString)
        {
            Assert.IsTrue(string.IsNullOrEmpty(QuietFor(uninstallString)));
        }

        [TestMethod]
        public void EdgeBetaCommand_KeepsItsRule()
        {
            const string command = @"""C:\Program Files (x86)\Microsoft\Edge Beta\Application\144.0.1\Installer\setup.exe"" --uninstall --msedge-beta --system-level --verbose-logging";

            Assert.AreEqual(command.Replace("--uninstall", "--force-uninstall"), QuietFor(command));
        }

        [TestMethod]
        [DataRow(@"""C:\Program Files\Opera\opera.exe"" /uninstall", @"""C:\Program Files\Opera\opera.exe"" --uninstall --runimmediately --deleteuserprofile=0")]
        [DataRow(@"""C:\Program Files\Opera Air\opera.exe"" /UNINSTALL", @"""C:\Program Files\Opera Air\opera.exe"" --uninstall --runimmediately --deleteuserprofile=0")]
        public void OperaUninstallCommand_GetsTheCommandWithoutAWindow(string uninstallString, string expected)
        {
            // Reproduction: Opera and Opera Air had no quiet uninstall command (exit code 3, status Skipped)
            Assert.AreEqual(expected, QuietFor(uninstallString));
        }

        [TestMethod]
        [DataRow(@"""C:\Program Files\Opera\opera.exe"" /uninstall /other")]
        [DataRow(@"""C:\Program Files\Opera\opera.exe""")]
        [DataRow(@"""C:\Program Files\Zq Tool\zqopera.exe"" /uninstall")]
        public void OtherOperaCommand_GetsNoQuietCommand(string uninstallString)
        {
            Assert.IsTrue(string.IsNullOrEmpty(QuietFor(uninstallString)));
        }

        [TestMethod]
        public void EntryWithAQuietCommand_IsNotChanged()
        {
            Assert.AreEqual("quiet.exe /S", QuietFor(BraveSetup + " --uninstall --system-level", "quiet.exe /S"));
        }

        [TestMethod]
        [DataRow(BraveSetup + " --uninstall --system-level", true)]
        [DataRow(BraveSetup + " --uninstall --system-level --force-uninstall", true)]
        [DataRow(@"""C:\Program Files\Zq Tool\setup.exe"" --uninstall", false)]
        [DataRow(@"""C:\Program Files\Opera\opera.exe"" /uninstall", false)]
        [DataRow("", false)]
        [DataRow(null, false)]
        public void ExitCode19_IsASuccessOnlyForTheInstallerOfChromium(string uninstallString, bool expected)
        {
            Assert.AreEqual(19, PredefinedAppQuietUninstallStringGenerator.ChromiumUninstallSuccessful);
            Assert.AreEqual(expected, PredefinedAppQuietUninstallStringGenerator.IsChromiumUninstallCommand(uninstallString));
        }
    }
}
