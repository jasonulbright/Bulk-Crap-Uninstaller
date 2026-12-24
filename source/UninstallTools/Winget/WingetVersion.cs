using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text.RegularExpressions;

namespace UninstallTools.Winget
{
    public static class WingetVersion
    {
        private static readonly Regex VersionRegex = new(@"^v?(\d+(\.\d+){1,3})", RegexOptions.Compiled);

        /// <summary>
        ///     Read the version from the output of "winget --version", for example "v1.30.320".
        ///     A suffix such as "-preview" is ignored.
        /// </summary>
        public static bool TryParse(string output, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(output)) return false;

            foreach (var line in output.Split('\r', '\n'))
            {
                var match = VersionRegex.Match(line.Trim());
                if (match.Success && Version.TryParse(match.Groups[1].Value, out version))
                    return true;
            }
            version = null;
            return false;
        }

        /// <summary>
        ///     Ask winget for its version. Returns null if winget is missing, fails or does not answer in time. A missing or broken winget gives null.
        /// </summary>
        public static Version GetVersion(IWingetRunner runner, TimeSpan timeout)
        {
            try
            {
                var result = runner.Run(new List<string> { "--version" }, timeout);
                if (result.TimedOut || result.OutputIncomplete || result.ExitCode != 0) return null;
                return TryParse(result.StdOut, out var version) ? version : null;
            }
            catch (Exception ex) when (ex is FileNotFoundException or Win32Exception)
            {
                // Win32Exception: the app execution alias exists but its package is gone
                return null;
            }
        }
    }
}
