/*
    Copyright (c) 2019 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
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
            else if ((GetChromiumQuietCommand(uninstallString) ?? GetOperaQuietCommand(uninstallString, target.DisplayName)) is { } quietCommand)
                target.QuietUninstallString = quietCommand;
        }

        /// <summary>The exit code of the installer of Chromium after a good uninstall (UNINSTALL_SUCCESSFUL).</summary>
        internal const int ChromiumUninstallSuccessful = 19;

        /// <summary>
        /// The folders, below Program Files or the local application data, of the browsers that use the installer
        /// of Chromium without a change. A product that is not in the list gets no --force-uninstall.
        /// </summary>
        private static readonly string[] ChromiumProductFolders =
        {
            @"Google\Chrome", @"Google\Chrome Beta", @"Google\Chrome Dev", @"Google\Chrome SxS",
            @"BraveSoftware\Brave-Browser", @"BraveSoftware\Brave-Browser-Beta", @"BraveSoftware\Brave-Browser-Dev",
            @"BraveSoftware\Brave-Browser-Nightly", "Chromium"
        };

        /// <summary>
        /// True for the uninstall command of the installer of Chromium in the layout of a known browser:
        /// "...\(product folder)\Application\(version)\Installer\setup.exe" --uninstall.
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

            var parts = (parsed.FileName ?? string.Empty).Trim().Trim('"').Replace('/', '\\')
                .Split('\\', StringSplitOptions.RemoveEmptyEntries);
            var count = parts.Length;
            if (count < 6
                || !parts[count - 1].Equals("setup.exe", StringComparison.OrdinalIgnoreCase)
                || !parts[count - 2].Equals("Installer", StringComparison.OrdinalIgnoreCase)
                || !Version.TryParse(parts[count - 3], out _)
                || !parts[count - 4].Equals("Application", StringComparison.OrdinalIgnoreCase))
                return false;

            var productPath = "\\" + string.Join("\\", parts.Take(count - 4));
            if (!ChromiumProductFolders.Any(x => productPath.EndsWith("\\" + x, StringComparison.OrdinalIgnoreCase)))
                return false;

            arguments = (parsed.Arguments ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return arguments.Contains("--uninstall", StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The uninstall command with --force-uninstall, which stops the confirm window of the installer of Chromium.
        /// The installer deletes the browser profile only with --delete-profile, which is not added.
        /// Null for another command and for Microsoft Edge and its WebView2 runtime.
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
        /// The names of the folders directly below a folder that hold a file with the given name. Tests replace it.
        /// </summary>
        internal static Func<string, string, IEnumerable<string>> SubfoldersWithFile { get; set; } = ListSubfoldersWithFile;

        private static IEnumerable<string> ListSubfoldersWithFile(string folder, string fileName)
        {
            try
            {
                return Directory.GetDirectories(folder).Where(x => File.Exists(Path.Combine(x, fileName)))
                    .Select(Path.GetFileName).ToList();
            }
            catch (SystemException)
            {
                return Enumerable.Empty<string>();
            }
        }

        private const string OperaQuietArguments = "--uninstall --runimmediately --deleteuserprofile=0";

        /// <summary>
        /// The quiet uninstall command of Opera. "(folder)\opera.exe" /uninstall opens a window. Opera: the
        /// installer.exe in the newest version folder next to opera.exe, and no command when there is none.
        /// Opera Air: opera.exe itself. The browser profile is kept. Null for another command and for Opera GX.
        /// </summary>
        internal static string GetOperaQuietCommand(string uninstallString, string displayName)
        {
            if (string.IsNullOrWhiteSpace(uninstallString) || !ProcessStartCommand.TryParse(uninstallString, out var parsed))
                return null;

            string folder;
            try
            {
                if (!string.Equals(Path.GetFileName(parsed.FileName), "opera.exe", StringComparison.OrdinalIgnoreCase))
                    return null;
                folder = Path.GetDirectoryName(parsed.FileName);
            }
            catch (SystemException)
            {
                return null;
            }

            if (string.IsNullOrEmpty(folder) || !string.Equals(parsed.Arguments?.Trim(), "/uninstall", StringComparison.OrdinalIgnoreCase))
                return null;

            var folderName = Path.GetFileName(folder.TrimEnd('\\')) ?? string.Empty;
            var name = displayName?.Trim() ?? string.Empty;
            if (IsProduct("Opera GX"))
                return null;
            if (IsProduct("Opera Air"))
                return $"\"{parsed.FileName}\" {OperaQuietArguments}";

            var newest = (SubfoldersWithFile(folder, "installer.exe") ?? Enumerable.Empty<string>())
                .Select(x => (Name: x, Version: Version.TryParse(x, out var version) ? version : null))
                .Where(x => x.Version != null).OrderByDescending(x => x.Version).Select(x => x.Name).FirstOrDefault();

            return newest == null ? null : $"\"{Path.Combine(folder, newest, "installer.exe")}\" {OperaQuietArguments}";

            bool IsProduct(string product) => folderName.Equals(product, StringComparison.OrdinalIgnoreCase)
                                              || name.StartsWith(product, StringComparison.OrdinalIgnoreCase);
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
