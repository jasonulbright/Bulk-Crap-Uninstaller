using System;
using System.Collections.Generic;
using System.Globalization;
using BCU.AvaloniaUI.Properties;
using Klocman.IO;
using UninstallTools.Uninstaller;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The texts that the uninstall engine writes in English only (a reason that a folder is not deleted, the
    ///     text of a known exit code, the reason that an item could not be deleted), in the language of the window.
    ///     The engine text is the key: a case that is not known passes through unchanged.
    /// </summary>
    internal static class EngineText
    {
        private const string FolderContainerPrefix = "The folder holds other applications (";
        private const string FolderContainerSuffix = "), so it was not deleted. Delete the folder of the single application by hand.";

        private static readonly Dictionary<string, Func<string>> Known = new(StringComparer.Ordinal)
        {
            [UninstallManager.NoQuietUninstallerMessage] = () => Strings.Reason_NoQuietUninstaller,
            [SimpleDeleteGuard.NoFullPathReason] = () => Strings.Engine_FolderNoFullPath,
            [SimpleDeleteGuard.LocalShareReason] = () => Strings.Engine_FolderLocalShare,
            [SimpleDeleteGuard.StreamReason] = () => Strings.Engine_FolderStream,
            [SimpleDeleteGuard.DriveRootReason] = () => Strings.Engine_FolderDriveRoot,
            [SimpleDeleteGuard.SharedFolderReason] = () => Strings.Engine_FolderShared,
            [SimpleDeleteGuard.LinkReason] = () => Strings.Engine_FolderLink,
            [SimpleDeleteGuard.UnreadableReason] = () => Strings.Engine_FolderUnreadable,
            ["The system cannot find the file specified. Indicates that the file can not be found in specified location."] = () => Strings.Engine_ExitFileNotFound,
            ["The system cannot find the path specified. Indicates that the specified path can not be found."] = () => Strings.Engine_ExitPathNotFound,
            ["Access is denied. Indicates that user has no access right to specified resource."] = () => Strings.Engine_ExitAccessDenied,
            ["Program is not recognized as an internal or external command, operable program or batch file."] = () => Strings.Engine_ExitNotRecognized,
            ["0x80070032 - This app is part of Windows and cannot be uninstalled on a per-user basis."] = () => Strings.Engine_ExitPerUserWindowsApp,
            ["The uninstaller did not start."] = () => Strings.Engine_NotStarted
        };

        /// <summary>The text in the language of the window, or the text itself when the case is not known.</summary>
        public static string Localize(string? text)
        {
            if (string.IsNullOrEmpty(text)) return text ?? string.Empty;
            if (Known.TryGetValue(text, out var map)) return map();

            // The text that names the other applications in the folder
            if (text.StartsWith(FolderContainerPrefix, StringComparison.Ordinal) && text.EndsWith(FolderContainerSuffix, StringComparison.Ordinal))
            {
                var names = text.Substring(FolderContainerPrefix.Length, text.Length - FolderContainerPrefix.Length - FolderContainerSuffix.Length);
                return string.Format(CultureInfo.CurrentCulture, Strings.Engine_FolderContainer, names);
            }

            return text;
        }

        /// <summary>The reason that an item could not be deleted, in the language of the window.</summary>
        public static string DeleteReason(DeleteFailureReason reason)
        {
            return reason switch
            {
                DeleteFailureReason.AccessDenied => Strings.Engine_DeleteAccessDenied,
                DeleteFailureReason.InUse => Strings.Engine_DeleteInUse,
                DeleteFailureReason.NotFound => Strings.Engine_DeleteNotFound,
                DeleteFailureReason.ReadOnly => Strings.Engine_DeleteReadOnly,
                _ => Strings.Engine_DeleteOther
            };
        }
    }
}
