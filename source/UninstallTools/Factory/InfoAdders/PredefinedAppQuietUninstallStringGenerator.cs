/*
    Copyright (c) 2019 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Linq;
using Klocman.Tools;

namespace UninstallTools.Factory.InfoAdders
{
    /// <summary>
    /// Hardcoded quiet string generators for specific applications
    /// </summary>
    public class PredefinedAppQuietUninstallStringGenerator : IMissingInfoAdder
    {
        public void AddMissingInformation(ApplicationUninstallerEntry target)
        {
            if (target.QuietUninstallPossible || !target.UninstallPossible)
                return;

            var uninstallString = target.UninstallString;

            // MS Edge developer builds
            if (uninstallString.Contains("--msedge-beta", StringComparison.Ordinal) && uninstallString.Contains("--uninstall", StringComparison.Ordinal))
                target.QuietUninstallString = uninstallString.Replace("--uninstall", "--force-uninstall");
            else if ((GetChromiumQuietCommand(uninstallString) ?? GetOperaQuietCommand(uninstallString)) is { } quietCommand)
                target.QuietUninstallString = quietCommand;
        }

        /// <summary>The exit code of the installer of Chromium after a good uninstall (UNINSTALL_SUCCESSFUL).</summary>
        internal const int ChromiumUninstallSuccessful = 19;

        /// <summary>
        /// True for the uninstall command of the installer that Chromium browsers share (Chrome, Brave, Vivaldi):
        /// "...\Application\(version)\Installer\setup.exe" --uninstall.
        /// </summary>
        internal static bool IsChromiumUninstallCommand(string command)
        {
            return TryParseChromiumUninstall(command, out _);
        }

        private static bool TryParseChromiumUninstall(string command, out string[] arguments)
        {
            arguments = null;
            if (string.IsNullOrWhiteSpace(command) || !ProcessStartCommand.TryParse(command, out var parsed))
                return false;

            try
            {
                if (!string.Equals(Path.GetFileName(parsed.FileName), "setup.exe", StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(Path.GetFileName(Path.GetDirectoryName(parsed.FileName)), "Installer", StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            catch (SystemException)
            {
                return false;
            }

            arguments = (parsed.Arguments ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return arguments.Contains("--uninstall", StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The uninstall command with --force-uninstall, which stops the confirm window of the installer of Chromium
        /// and keeps the browser profile. Null for another command and for Microsoft Edge and its WebView2 runtime.
        /// </summary>
        internal static string GetChromiumQuietCommand(string uninstallString)
        {
            if (!TryParseChromiumUninstall(uninstallString, out var arguments))
                return null;

            if (arguments.Any(x => x.StartsWith("--msedge", StringComparison.OrdinalIgnoreCase)))
                return null;

            return arguments.Contains("--force-uninstall", StringComparer.OrdinalIgnoreCase)
                ? uninstallString.Trim()
                : uninstallString.Trim() + " --force-uninstall";
        }

        /// <summary>
        /// The quiet uninstall command of Opera: "(folder)\opera.exe" /uninstall opens a window, the same program
        /// with --uninstall --runimmediately does not. The browser profile is kept. Null for another command.
        /// </summary>
        internal static string GetOperaQuietCommand(string uninstallString)
        {
            if (string.IsNullOrWhiteSpace(uninstallString) || !ProcessStartCommand.TryParse(uninstallString, out var parsed))
                return null;

            try
            {
                if (!string.Equals(Path.GetFileName(parsed.FileName), "opera.exe", StringComparison.OrdinalIgnoreCase))
                    return null;
            }
            catch (SystemException)
            {
                return null;
            }

            if (!string.Equals(parsed.Arguments?.Trim(), "/uninstall", StringComparison.OrdinalIgnoreCase))
                return null;

            return $"\"{parsed.FileName}\" --uninstall --runimmediately --deleteuserprofile=0";
        }

        public string[] RequiredValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.UninstallString)
        };

        public bool RequiresAllValues { get; } = true;
        public bool AlwaysRun { get; } = false;

        public string[] CanProduceValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.QuietUninstallString)
        };

        public InfoAdderPriority Priority { get; } = InfoAdderPriority.Normal;
    }
}
