using System;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    [TestClass]
    public class WingetUninstallCommandTests
    {
        private const string FakeWingetPath = @"C:\Users\test\AppData\Local\Microsoft\WindowsApps\winget.exe";
        private const string CommunityCode = "Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe";

        private bool _originalConsent;

        [TestInitialize]
        public void SaveConsent() => _originalConsent = UninstallToolsGlobalConfig.WingetAcceptSourceAgreements;

        [TestCleanup]
        public void RestoreConsent() => UninstallToolsGlobalConfig.WingetAcceptSourceAgreements = _originalConsent;

        [TestMethod]
        public void Build_ProductCodeFromCommunitySource_UsesWingetSourceAndStaysNonInteractive()
        {
            var args = WingetUninstallCommand.Build(new WingetUninstallOptions { ProductCode = CommunityCode });

            CollectionAssert.AreEqual(new[]
            {
                "uninstall", "--product-code", CommunityCode, "--source", "winget", "--disable-interactivity"
            }, (System.Collections.ICollection)args);
        }

        [TestMethod]
        public void Build_ProductCodeFromOtherSource_DoesNotForceASource()
        {
            var args = WingetUninstallCommand.Build(new WingetUninstallOptions { ProductCode = "{GUID-LIKE-CODE}" });

            CollectionAssert.DoesNotContain((System.Collections.ICollection)args, "--source");
        }

        [TestMethod]
        public void Build_IdUsesExactMatch()
        {
            var args = WingetUninstallCommand.Build(new WingetUninstallOptions { Id = "Publisher.App" });

            CollectionAssert.AreEqual(new[]
            {
                "uninstall", "--id", "Publisher.App", "--exact", "--disable-interactivity"
            }, (System.Collections.ICollection)args);
        }

        [TestMethod]
        public void Build_AllOptions_AreEmittedInOrder()
        {
            var args = WingetUninstallCommand.Build(new WingetUninstallOptions
            {
                Id = "Publisher.App",
                Source = "winget",
                Scope = WingetScope.Machine,
                Silent = true,
                Purge = true,
                AcceptSourceAgreements = true,
                LogPath = @"C:\Temp\my log.txt"
            });

            CollectionAssert.AreEqual(new[]
            {
                "uninstall", "--id", "Publisher.App", "--exact", "--source", "winget", "--scope", "machine",
                "--silent", "--purge", "--disable-interactivity", "--accept-source-agreements",
                "--log", @"C:\Temp\my log.txt"
            }, (System.Collections.ICollection)args);
        }

        [TestMethod]
        public void Build_UserScope_UsesUserValue()
        {
            var args = WingetUninstallCommand.Build(new WingetUninstallOptions { Id = "A.B", Scope = WingetScope.User });

            CollectionAssert.Contains((System.Collections.ICollection)args, "user");
        }

        [TestMethod]
        public void Build_ByDefault_NeverAcceptsSourceAgreementsOrPurges()
        {
            var args = WingetUninstallCommand.Build(new WingetUninstallOptions { ProductCode = CommunityCode, Silent = true });

            CollectionAssert.DoesNotContain((System.Collections.ICollection)args, "--accept-source-agreements");
            CollectionAssert.DoesNotContain((System.Collections.ICollection)args, "--purge");
            CollectionAssert.DoesNotContain((System.Collections.ICollection)args, "--force");
        }

        [TestMethod]
        public void Build_NeitherOrBothIdentifiers_Throws()
        {
            Assert.ThrowsExactly<ArgumentException>(() => WingetUninstallCommand.Build(new WingetUninstallOptions()));
            Assert.ThrowsExactly<ArgumentException>(() =>
                WingetUninstallCommand.Build(new WingetUninstallOptions { Id = "A.B", ProductCode = "C.D" }));
            Assert.ThrowsExactly<ArgumentNullException>(() => WingetUninstallCommand.Build(null));
        }

        [TestMethod]
        [DataRow("--force")]
        [DataRow("-h")]
        [DataRow("A.B\"")]
        [DataRow("A.B\r\n--force")]
        public void Build_ValueThatLooksLikeASwitchOrBreaksQuoting_Throws(string value)
        {
            Assert.ThrowsExactly<ArgumentException>(() => WingetUninstallCommand.Build(new WingetUninstallOptions { Id = value }));
            Assert.ThrowsExactly<ArgumentException>(() => WingetUninstallCommand.Build(new WingetUninstallOptions { ProductCode = value }));
            Assert.ThrowsExactly<ArgumentException>(() => WingetUninstallCommand.Build(new WingetUninstallOptions { Id = "A.B", Source = value }));
        }

        [TestMethod]
        [DataRow("plain", "plain")]
        [DataRow("with space", "\"with space\"")]
        [DataRow("", "\"\"")]
        [DataRow("say \"hi\"", "\"say \\\"hi\\\"\"")]
        [DataRow(@"C:\dir with space\", "\"C:\\dir with space\\\\\"")]
        [DataRow(@"C:\plain\path", @"C:\plain\path")]
        public void ToCommandLine_QuotesArgumentsLikeTheWindowsParserExpects(string arg, string expected)
        {
            Assert.AreEqual(expected, WingetUninstallCommand.ToCommandLine([arg]));
        }

        [TestMethod]
        public void ToCommandLine_JoinsWithSingleSpaces()
        {
            Assert.AreEqual("uninstall --id A.B --log \"a b.txt\"",
                WingetUninstallCommand.ToCommandLine(["uninstall", "--id", "A.B", "--log", "a b.txt"]));
        }

        [TestMethod]
        public void CreateWingetStartInfo_UsesResolvedPathAndBuiltArguments()
        {
            var entry = new ApplicationUninstallerEntry { WingetProductCode = CommunityCode };

            var startInfo = UninstallManager.CreateWingetStartInfo(entry, false, () => FakeWingetPath);

            Assert.AreEqual(FakeWingetPath, startInfo.FileName);
            Assert.AreEqual("uninstall --product-code " + CommunityCode + " --source winget --disable-interactivity",
                startInfo.Arguments);
            Assert.AreEqual(ProcessWindowStyle.Normal, startInfo.WindowStyle);
        }

        [TestMethod]
        public void CreateWingetStartInfo_Silent_AddsSilentAndMinimizesTheWindow()
        {
            var entry = new ApplicationUninstallerEntry { WingetProductCode = CommunityCode };

            var startInfo = UninstallManager.CreateWingetStartInfo(entry, true, () => FakeWingetPath);

            StringAssert.Contains(startInfo.Arguments, " --silent ");
            Assert.AreEqual(ProcessWindowStyle.Minimized, startInfo.WindowStyle);
        }

        [TestMethod]
        public void CreateWingetStartInfo_ConsentSettingControlsSourceAgreements()
        {
            var entry = new ApplicationUninstallerEntry { WingetProductCode = CommunityCode };

            UninstallToolsGlobalConfig.WingetAcceptSourceAgreements = false;
            Assert.IsFalse(UninstallManager.CreateWingetStartInfo(entry, false, () => FakeWingetPath)
                .Arguments.Contains("--accept-source-agreements"));

            UninstallToolsGlobalConfig.WingetAcceptSourceAgreements = true;
            Assert.IsTrue(UninstallManager.CreateWingetStartInfo(entry, false, () => FakeWingetPath)
                .Arguments.Contains("--accept-source-agreements"));
        }

        [TestMethod]
        public void CreateWingetStartInfo_WingetMissing_ThrowsNoWayToUninstall()
        {
            var entry = new ApplicationUninstallerEntry { WingetProductCode = CommunityCode };

            Assert.ThrowsExactly<NoWayToUninstallException>(
                () => UninstallManager.CreateWingetStartInfo(entry, false, () => null));
        }

        [TestMethod]
        public void RunUninstaller_WingetEntryAndWingetMissing_ThrowsNoWayToUninstall()
        {
            var original = UninstallManager.ExecutableResolver;
            UninstallManager.ExecutableResolver = _ => null;
            try
            {
                var entry = new ApplicationUninstallerEntry
                {
                    DisplayName = "Exiv2",
                    UninstallerKind = UninstallerType.Winget,
                    WingetProductCode = CommunityCode,
                    UninstallString = "winget uninstall --product-code " + CommunityCode
                };

                Assert.ThrowsExactly<NoWayToUninstallException>(() => entry.RunUninstaller(true, true));
            }
            finally
            {
                UninstallManager.ExecutableResolver = original;
            }
        }

        [TestMethod]
        public void ThrowIfWingetFailed_Success_HasNoNote()
        {
            Assert.IsNull(BulkUninstallEntry.ThrowIfWingetFailed(0));
        }

        [TestMethod]
        public void ThrowIfWingetFailed_RestartRequired_IsSuccessWithRestartNote()
        {
            // 0x8A150109: winget finished the uninstall but a restart is needed to complete it
            var note = BulkUninstallEntry.ThrowIfWingetFailed(unchecked((int)0x8A150109u));

            StringAssert.Contains(note, "restart", StringComparison.OrdinalIgnoreCase);
            StringAssert.Contains(note, "0x8A150109");
            Assert.IsTrue(WingetExitCodes.IsSuccess(-1978334967));
        }

        [TestMethod]
        public void StatusAspectGetter_ShowsTheRestartNoteOfACompletedUninstall()
        {
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry(), true, UninstallStatus.Completed)
            {
                CompletionNote = BulkUninstallEntry.ThrowIfWingetFailed(unchecked((int)0x8A150109u))
            };

            var text = (string)BulkUninstallTask.StatusAspectGetter(entry);

            StringAssert.Contains(text, "restart", StringComparison.OrdinalIgnoreCase);
        }

        [TestMethod]
        public void StatusAspectGetter_NoNote_ShowsOnlyTheStatus()
        {
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry(), true, UninstallStatus.Completed);

            Assert.DoesNotContain(" - ", (string)BulkUninstallTask.StatusAspectGetter(entry));
        }

        [TestMethod]
        public void ThrowIfWingetFailed_UserScopePackageFromAdminProcess_ExplainsTheCause()
        {
            var ex = Assert.ThrowsExactly<IOException>(() => BulkUninstallEntry.ThrowIfWingetFailed(-1978335107));

            StringAssert.Contains(ex.Message, "administrator");
            StringAssert.Contains(ex.Message, "0x8A15007D");
        }

        [TestMethod]
        public void ThrowIfWingetFailed_UnknownCode_ShowsHexValue()
        {
            var ex = Assert.ThrowsExactly<IOException>(() => BulkUninstallEntry.ThrowIfWingetFailed(1603));

            StringAssert.Contains(ex.Message, "0x00000643");
        }

        [TestMethod]
        public void IsSuccess_OnlyZeroAndRestartRequired()
        {
            Assert.IsTrue(WingetExitCodes.IsSuccess(0));
            Assert.IsTrue(WingetExitCodes.IsSuccess(unchecked((int)0x8A150109u)));
            Assert.IsFalse(WingetExitCodes.IsSuccess(1));
            Assert.IsFalse(WingetExitCodes.IsSuccess(unchecked((int)0x8A150016u)));
        }
    }
}
