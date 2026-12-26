using System.Globalization;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Models;
using Klocman.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>The English texts of the engine show in the language of the window. A text that is not known passes through.</summary>
    [TestClass]
    public class EngineTextTests
    {
        private static void InGerman(System.Action test)
        {
            var before = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo("de");
                test();
            }
            finally
            {
                CultureInfo.CurrentUICulture = before;
            }
        }

        private static readonly string[] KnownTexts =
        {
            UninstallManager.NoQuietUninstallerMessage,
            SimpleDeleteGuard.NoFullPathReason, SimpleDeleteGuard.LocalShareReason, SimpleDeleteGuard.StreamReason,
            SimpleDeleteGuard.DriveRootReason, SimpleDeleteGuard.SharedFolderReason, SimpleDeleteGuard.LinkReason,
            SimpleDeleteGuard.UnreadableReason,
            BulkUninstallEntry.ExitCodeFileNotFoundMessage, BulkUninstallEntry.ExitCodePathNotFoundMessage,
            BulkUninstallEntry.ExitCodeAccessDeniedMessage, BulkUninstallEntry.ExitCodeNotRecognizedMessage,
            BulkUninstallEntry.ExitCodePerUserWindowsAppMessage, BulkUninstallEntry.NotStartedMessage
        };

        [TestMethod]
        public void The_exit_code_texts_of_the_engine_are_pinned()
        {
            // The engine throws these texts and the window maps them by the constants. A change of a text is a change here too.
            Assert.AreEqual("The system cannot find the file specified. Indicates that the file can not be found in specified location.", BulkUninstallEntry.ExitCodeFileNotFoundMessage);
            Assert.AreEqual("The system cannot find the path specified. Indicates that the specified path can not be found.", BulkUninstallEntry.ExitCodePathNotFoundMessage);
            Assert.AreEqual("Access is denied. Indicates that user has no access right to specified resource.", BulkUninstallEntry.ExitCodeAccessDeniedMessage);
            Assert.AreEqual("Program is not recognized as an internal or external command, operable program or batch file.", BulkUninstallEntry.ExitCodeNotRecognizedMessage);
            Assert.AreEqual("0x80070032 - This app is part of Windows and cannot be uninstalled on a per-user basis.", BulkUninstallEntry.ExitCodePerUserWindowsAppMessage);
            Assert.AreEqual("The uninstaller did not start.", BulkUninstallEntry.NotStartedMessage);
            Assert.AreEqual("The folder holds other applications ({0}), so it was not deleted. Delete the folder of the single application by hand.", SimpleDeleteGuard.ContainerReasonFormat);
        }

        [TestMethod]
        public void Each_known_text_of_the_engine_shows_in_German()
        {
            InGerman(() =>
            {
                foreach (var text in KnownTexts)
                {
                    var localized = EngineText.Localize(text);
                    Assert.AreNotEqual(text, localized, text);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localized), text);
                }
            });
        }

        [TestMethod]
        public void The_text_of_a_folder_with_other_applications_keeps_the_names()
        {
            InGerman(() =>
            {
                var english = string.Format(CultureInfo.InvariantCulture, SimpleDeleteGuard.ContainerReasonFormat, "Git, Notes");
                var localized = EngineText.Localize(english);
                Assert.AreNotEqual(english, localized);
                StringAssert.Contains(localized, "Git, Notes");
                StringAssert.Contains(localized, "Anwendungen");
            });
        }

        [TestMethod]
        public void A_text_that_is_not_known_passes_through()
        {
            InGerman(() =>
            {
                Assert.AreEqual("The system is not ready.", EngineText.Localize("The system is not ready."));
                Assert.AreEqual(string.Empty, EngineText.Localize(null));
                Assert.AreEqual(string.Empty, EngineText.Localize(string.Empty));
            });
        }

        [TestMethod]
        public void The_known_texts_stay_in_English_in_English()
        {
            var before = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
                foreach (var text in KnownTexts)
                {
                    var localized = EngineText.Localize(text);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localized));
                }
                Assert.AreEqual(Strings.Reason_NoQuietUninstaller, EngineText.Localize(UninstallManager.NoQuietUninstallerMessage));
            }
            finally
            {
                CultureInfo.CurrentUICulture = before;
            }
        }

        [TestMethod]
        public void Each_reason_of_a_failed_item_shows_in_German()
        {
            InGerman(() =>
            {
                foreach (var reason in new[] { DeleteFailureReason.AccessDenied, DeleteFailureReason.InUse, DeleteFailureReason.NotFound, DeleteFailureReason.ReadOnly, DeleteFailureReason.Other })
                {
                    var text = EngineText.DeleteReason(reason);
                    Assert.AreNotEqual(new DeleteFailure(@"C:\x", reason, "").ReasonText.ToLowerInvariant(), text.ToLowerInvariant(), reason.ToString());
                }
            });
        }

        [TestMethod]
        public void The_reason_of_a_skipped_folder_delete_shows_in_German_in_the_result_of_an_item()
        {
            InGerman(() =>
            {
                var entry = new ApplicationUninstallerEntry
                {
                    DisplayName = "Portable", UninstallerKind = UninstallerType.SimpleDelete, InstallLocation = @"C:"
                };
                var bulk = new BulkUninstallEntry(entry, false, UninstallStatus.Skipped);

                var status = EngineUninstallService.Describe(TestData.App("Portable"), bulk, false, false);

                Assert.AreEqual(UninstallOutcome.Skipped, status.Outcome);
                Assert.AreEqual(Strings.Engine_FolderDriveRoot, status.Message);
                Assert.AreNotEqual(SimpleDeleteGuard.DriveRootReason, status.Message);
            });
        }
    }
}
