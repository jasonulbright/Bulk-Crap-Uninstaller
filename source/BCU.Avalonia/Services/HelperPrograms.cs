using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The helper programs that the factories of the engine start. The engine looks for each of them next to
    ///     the program. A folder without one lists fewer applications, so the window names the missing files.
    ///     The project file lists the same programs as references, so that a publish puts them into the folder.
    ///     A test keeps the project file, the workflow and this list equal.
    /// </summary>
    public static class HelperPrograms
    {
        /// <summary>The path of each helper, relative to the folder of the program.</summary>
        public static IReadOnlyList<string> RequiredFiles { get; } = new[]
        {
            "ScriptHelper.exe",
            "StoreAppHelper.exe",
            "SteamHelper.exe",
            "OculusHelper.exe",
            "EpicHelper.exe",
            "WinUpdateHelper.exe",
            "UninstallerAutomatizer.exe",
            "UniversalUninstaller.exe",
            @"WingetHelper\WingetHelper.exe"
        };

        /// <summary>The helpers that are not in <paramref name="directory" />, in the order of <see cref="RequiredFiles" />.</summary>
        public static IReadOnlyList<string> FindMissing(string? directory)
        {
            if (string.IsNullOrEmpty(directory)) return Array.Empty<string>();
            return RequiredFiles.Where(x => !File.Exists(Path.Combine(directory, x))).ToList();
        }
    }
}
