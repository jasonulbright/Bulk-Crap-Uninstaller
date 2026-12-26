/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Collections.Generic;
using System.Linq;

namespace UninstallTools
{
    /// <summary>Writes the uninstall commands of applications as the lines of a script. It runs nothing.</summary>
    public static class UninstallScriptExport
    {
        /// <summary>
        ///     The lines of a batch file that runs the uninstall command of each application: the quiet command
        ///     when the application has one, else the normal command. An application with no command adds no line.
        /// </summary>
        public static string[] ToBatchUninstallScript(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            return new[] { "@echo off", "echo BCU Generated batch uninstall script" }.Concat(
                entries
                    .Select(x => x.QuietUninstallPossible ? x.QuietUninstallString : x.UninstallString)
                    .Where(x => !string.IsNullOrEmpty(x))
                ).Concat(new[] { "pause", "exit" }).ToArray();
        }
    }
}
