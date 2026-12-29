/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Uninstaller;

namespace UninstallTools.Factory.InfoAdders
{
    public class NsisQuietUninstallStringGenerator : IMissingInfoAdder
    {
        public void AddMissingInformation(ApplicationUninstallerEntry target)
        {
            if (target.QuietUninstallPossible || target.UninstallerKind != UninstallerType.Nsis ||
                string.IsNullOrEmpty(target.UninstallString))
                return;

            if (!UninstallToolsGlobalConfig.QuietAutomatization)
                return;

            var silentCommand = GetSilentCommand(target.UninstallString);
            if (silentCommand != null)
            {
                target.QuietUninstallString = silentCommand;
                return;
            }

            if (!UninstallToolsGlobalConfig.UninstallerAutomatizerExists)
                return;

            var nsisCommandStart = $"\"{UninstallToolsGlobalConfig.UninstallerAutomatizerPath}\" {nameof(UninstallerType.Nsis)} ";

            nsisCommandStart = nsisCommandStart.AppendIf(UninstallToolsGlobalConfig.QuietAutomatizationKillStuck, "/K ");

            target.QuietUninstallString = nsisCommandStart.Append(target.UninstallString);
        }

        /// <summary>
        ///     The silent switch of NSIS. It is case sensitive.
        /// </summary>
        internal const string SilentSwitch = "/S";

        /// <summary>
        ///     Command that runs an NSIS uninstaller with its own silent switch. Null if the registered command
        ///     has arguments, because their meaning is not known, or if the path is not absolute. The window
        ///     automation then handles the entry.
        ///     An uninstaller that can not run from a temporary copy, for example the helper.exe of Firefox,
        ///     also takes the switch. It starts its own copy and exits at once. The run then follows
        ///     that copy (see <see cref="BulkUninstallEntry.RefreshWatchedProcesses" />).
        /// </summary>
        internal static string GetSilentCommand(string uninstallString)
        {
            if (!ProcessStartCommand.TryParse(uninstallString, out var command) ||
                string.IsNullOrWhiteSpace(command.FileName) || !string.IsNullOrWhiteSpace(command.Arguments) ||
                !IsAbsolutePath(command.FileName))
                return null;

            return $"\"{command.FileName}\" {SilentSwitch}";
        }

        private static bool IsAbsolutePath(string fileName)
        {
            try
            {
                return Path.IsPathFullyQualified(fileName);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public string[] RequiredValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.UninstallString),
            nameof(ApplicationUninstallerEntry.UninstallerKind)
        };

        public bool RequiresAllValues { get; } = true;
        public bool AlwaysRun { get; } = false;

        public string[] CanProduceValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.QuietUninstallString)
        };

        public InfoAdderPriority Priority { get; } = InfoAdderPriority.Normal;
    }
}
