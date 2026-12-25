using System;
using System.IO;
using Klocman.Tools;
using UninstallTools.Properties;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Decides when an entry is uninstalled with winget, and what to do when winget refuses.
    ///     winget refuses, for example, a package that was installed for a single user when it is started
    ///     from an administrator process, which is always the case for BCU.
    /// </summary>
    public static class WingetFallback
    {
        public const string PortableInstallerType = "portable";

        /// <summary>
        ///     True if the command starts winget, with any arguments and from any folder.
        /// </summary>
        public static bool IsWingetCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) return false;

            // A bare winget followed by arguments
            if (IsWingetFileName(command.Trim().Split(' ', '\t')[0])) return true;

            try
            {
                return IsWingetFileName(ProcessTools.SeparateArgsFromCommand(command).FileName);
            }
            catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
            {
                return false;
            }
        }

        private static bool IsWingetFileName(string path)
        {
            try
            {
                var fileName = Path.GetFileName(path.Trim().Trim('"'));
                return fileName.Equals("winget", StringComparison.OrdinalIgnoreCase) ||
                       fileName.Equals(WingetPathResolver.FileName, StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        /// <summary>
        ///     True if the user asked for winget to uninstall portable packages, winget knows this entry as a portable
        ///     package, and the entry is not already uninstalled through the command that winget registered.
        /// </summary>
        public static bool IsPreferredPortable(ApplicationUninstallerEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            return UninstallToolsGlobalConfig.WingetPreferForPortable
                   && entry.UninstallerKind != UninstallerType.Winget
                   && !string.IsNullOrEmpty(entry.WingetId)
                   && string.Equals(entry.WingetInstallerType, PortableInstallerType, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Kind to use when deciding which uninstallers can run at the same time. An entry that is
        ///     uninstalled with winget behaves like a winget entry, whatever its own kind is.
        /// </summary>
        public static UninstallerType GetCollisionKind(ApplicationUninstallerEntry entry)
        {
            return IsPreferredPortable(entry) ? UninstallerType.Winget : entry.UninstallerKind;
        }

        /// <summary>
        ///     The uninstall command that the entry registered itself and that does not start winget.
        ///     Null if the entry has no such command.
        /// </summary>
        public static string GetOwnUninstallCommand(ApplicationUninstallerEntry entry, bool preferQuiet)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            if (preferQuiet && entry.QuietUninstallPossible && !IsWingetCommand(entry.QuietUninstallString))
                return entry.QuietUninstallString;

            if (entry.UninstallPossible && !IsWingetCommand(entry.UninstallString))
                return entry.UninstallString;

            return null;
        }

        /// <summary>
        ///     True if the entry registered a quiet uninstall command that does not start winget.
        /// </summary>
        public static bool HasOwnQuietUninstallCommand(ApplicationUninstallerEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            return entry.QuietUninstallPossible && !IsWingetCommand(entry.QuietUninstallString);
        }

        /// <summary>
        ///     True if winget did not start any uninstaller, so that running the entry's own uninstaller
        ///     can not collide with work that winget already did.
        /// </summary>
        public static bool CanUseOwnUninstallerAfter(int wingetExitCode)
        {
            var code = WingetExitCodes.Classify(wingetExitCode);
            return WingetExitCodes.AllowsVendorFallback(code) || code == WingetExitCode.MultipleApplicationsFound;
        }

        /// <summary>
        ///     Error text for a winget failure of an entry that has no uninstaller of its own.
        /// </summary>
        public static string DescribeFailureWithoutFallback(ApplicationUninstallerEntry entry, int wingetExitCode)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            var message = string.Format(WingetStrings.Winget_Fallback_NoOtherUninstaller,
                WingetExitCodes.GetMessageWithCode(wingetExitCode));

            if (WingetExitCodes.Classify(wingetExitCode) != WingetExitCode.AdminContextActionProhibited)
                return message;

            string command = null;
            if (!string.IsNullOrEmpty(entry.WingetProductCode))
                command = "winget uninstall --product-code " + entry.WingetProductCode;
            else if (!string.IsNullOrEmpty(entry.WingetId))
                command = "winget uninstall --id " + entry.WingetId + " --exact";

            return command == null
                ? message
                : message + ". " + string.Format(WingetStrings.Winget_Fallback_RunAsUser, command);
        }
    }
}
