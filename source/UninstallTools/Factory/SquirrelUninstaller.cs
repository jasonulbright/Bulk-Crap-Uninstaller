/*
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Linq;
using Klocman.Tools;

namespace UninstallTools.Factory
{
    /// <summary>
    /// The uninstall command of an application that was installed with Squirrel.Windows. Squirrel installs an
    /// application into its own folder directly below the local application data folder of the user and registers
    /// "<folder>\Update.exe --uninstall". Pure string rules, no file system access.
    /// </summary>
    public static class SquirrelUninstaller
    {
        public const string UpdateExeName = "Update.exe";
        public const string UninstallSwitch = "--uninstall";

        /// <summary>The switches of Update.exe that turn its windows off.</summary>
        private static readonly string[] SilentSwitches = ["-s", "--silent"];

        private static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        /// <summary>True if the command is the uninstall command of a Squirrel application of the current user.</summary>
        public static bool IsUninstallCommand(string uninstallString) => TryGetApplicationFolder(uninstallString, LocalAppData, out _);

        /// <summary>
        /// The command that uninstalls the application without windows, or null if the command is not the uninstall
        /// command of a Squirrel application of the current user.
        /// </summary>
        public static string GetQuietCommand(string uninstallString) => GetQuietCommand(uninstallString, LocalAppData);

        internal static string GetQuietCommand(string uninstallString, string localAppData)
        {
            return TryGetApplicationFolder(uninstallString, localAppData, out var folder)
                ? $"\"{Path.Combine(folder, UpdateExeName)}\" {UninstallSwitch} {SilentSwitches[0]}"
                : null;
        }

        /// <summary>
        /// Get the folder of the application from its uninstall command. The command must start "Update.exe" in a
        /// folder that is directly below <paramref name="localAppData" />, with the uninstall switch and nothing else
        /// except a silent switch. A command with other arguments has a meaning that is not known.
        /// </summary>
        internal static bool TryGetApplicationFolder(string uninstallString, string localAppData, out string applicationFolder)
        {
            applicationFolder = null;
            if (string.IsNullOrWhiteSpace(uninstallString) || string.IsNullOrWhiteSpace(localAppData))
                return false;

            if (!TrySplit(uninstallString.Trim(), out var program, out var arguments))
                return false;

            var switches = arguments.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (switches.Count(x => x == UninstallSwitch) != 1
                || switches.Any(x => x != UninstallSwitch && !SilentSwitches.Contains(x)))
                return false;

            try
            {
                // A variable is not expanded: it can have another value for the user that owns the key
                if (program.Contains('%') || program.IndexOfAny(Path.GetInvalidPathChars()) >= 0
                    || program.StartsWith(@"\\", StringComparison.Ordinal) || !Path.IsPathFullyQualified(program))
                    return false;

                var full = Path.GetFullPath(program);
                if (!string.Equals(Path.GetFileName(full), UpdateExeName, StringComparison.OrdinalIgnoreCase))
                    return false;

                var folder = Path.GetDirectoryName(full);
                var parent = Path.GetDirectoryName(folder);
                if (string.IsNullOrEmpty(folder) || string.IsNullOrEmpty(parent)
                    || !PathTools.PathsEqual(parent, Path.GetFullPath(localAppData)))
                    return false;

                applicationFolder = folder;
                return true;
            }
            catch (SystemException)
            {
                return false;
            }
        }

        /// <summary>
        /// Split the command into the path of Update.exe and the text after it. The path can be quoted, or not
        /// quoted and hold spaces.
        /// </summary>
        private static bool TrySplit(string command, out string program, out string arguments)
        {
            program = arguments = null;

            if (command.StartsWith('"'))
            {
                var end = command.IndexOf('"', 1);
                if (end < 0) return false;

                program = command.Substring(1, end - 1);
                arguments = command.Substring(end + 1);
                // The arguments start after a space, anything else is a part of another path
                return arguments.Length == 0 || char.IsWhiteSpace(arguments[0]);
            }

            const string marker = @"\" + UpdateExeName;
            var index = command.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index < 0) return false;

            var after = index + marker.Length;
            if (after < command.Length && !char.IsWhiteSpace(command[after]))
                return false;

            program = command.Substring(0, after);
            arguments = command.Substring(after);
            return !program.Contains('"') && !arguments.Contains('"');
        }
    }
}
