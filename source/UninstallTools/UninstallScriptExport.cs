/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace UninstallTools
{
    /// <summary>Writes the uninstall commands of applications as the lines of a script. It runs nothing.</summary>
    public static class UninstallScriptExport
    {
        /// <summary>
        ///     The start of the line that a batch script has in the place of a command that was not written.
        /// </summary>
        public const string BatchSkippedPrefix = "REM BCU did not write the command of: ";

        /// <summary>
        ///     The start of the line that a PowerShell script has in the place of a command that was not written.
        /// </summary>
        public const string PowerShellSkippedPrefix = "# BCU did not write the command of: ";

        private const string LineBreakReason = " (the text has a line break)";

        /// <summary>
        ///     The lines of a batch file that runs the uninstall command of each application: the quiet command
        ///     when the application has one, else the normal command. An application with no command adds no line.
        ///     A command with a line break would be more than one command in the script, so it is not written:
        ///     a REM line names the application in its place.
        /// </summary>
        public static string[] ToBatchUninstallScript(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            var lines = new List<string> { "@echo off", "echo BCU Generated batch uninstall script" };
            foreach (var entry in entries)
            {
                var command = entry.QuietUninstallPossible ? entry.QuietUninstallString : entry.UninstallString;
                if (string.IsNullOrEmpty(command)) continue;

                lines.Add(HasLineBreak(command)
                    ? BatchSkippedPrefix + NameForComment(entry.DisplayName) + LineBreakReason
                    : command);
            }

            lines.Add("pause");
            lines.Add("exit");
            return lines.ToArray();
        }

        /// <summary>
        ///     The line of a PowerShell script for the text, or a comment line that names the application when the
        ///     text has a line break and so would be more than one line of the script.
        /// </summary>
        public static string PowerShellLineOrSkip(string scriptLine, string text, string displayName)
        {
            return HasLineBreak(text)
                ? PowerShellSkippedPrefix + NameForComment(displayName) + LineBreakReason
                : scriptLine;
        }

        /// <summary>True when the line is in the place of a command that was not written.</summary>
        public static bool IsSkippedLine(string line)
        {
            return line != null && (line.StartsWith(BatchSkippedPrefix, System.StringComparison.Ordinal) ||
                                    line.StartsWith(PowerShellSkippedPrefix, System.StringComparison.Ordinal));
        }

        /// <summary>
        ///     True when the text has a character that can end a line in a script file: a control character such
        ///     as CR or LF, but not a tab, or a line or paragraph separator.
        /// </summary>
        public static bool HasLineBreak(string text)
        {
            return text != null && text.Any(x => (char.IsControl(x) && x != '\t') || x == '\u2028' || x == '\u2029');
        }

        /// <summary>
        ///     The name of an application for a comment line of a script: letters, digits, spaces and a few
        ///     marks. Each other character becomes a space, so the name is one line and has no character with
        ///     a meaning for the command prompt or for PowerShell.
        /// </summary>
        public static string NameForComment(string displayName)
        {
            if (string.IsNullOrEmpty(displayName)) return string.Empty;

            var result = new StringBuilder(displayName.Length);
            foreach (var c in displayName)
                result.Append(char.IsLetterOrDigit(c) || " ._-+,()".IndexOf(c) >= 0 ? c : ' ');
            return string.Join(" ", result.ToString().Split(' ', System.StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
