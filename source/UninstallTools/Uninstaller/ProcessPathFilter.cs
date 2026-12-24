/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using Klocman.Tools;

namespace UninstallTools.Uninstaller
{
    /// <summary>
    ///     Path rules for deciding which running processes belong to a folder. Paths match by whole path segments,
    ///     so a folder named "App" does not match "AppData" or "App2".
    /// </summary>
    public static class ProcessPathFilter
    {
        /// <summary>
        /// Normalize path filters and drop the ones that would match unrelated processes:
        /// blank values, drive roots and well-known folders.
        /// </summary>
        public static string[] Prepare(IEnumerable<string> filters)
        {
            var result = new List<string>();
            foreach (var raw in filters)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;

                var filter = raw.Trim().Trim('"').Trim().TrimEnd('\\', '/');
                if (filter.Length == 0 || IsServerOnlyPath(filter) || PathTools.IsDriveRoot(filter)
                    || UninstallToolsGlobalConfig.IsKnownFolder(filter))
                    continue;

                result.Add(filter);
            }
            return result.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        // A UNC path with a server name but no share is not a valid path and would otherwise be kept as a filter
        private static bool IsServerOnlyPath(string path)
        {
            return path.StartsWith(@"\\", StringComparison.Ordinal) && path.IndexOf('\\', 2) < 0;
        }

        /// <summary>
        /// True if the path is the filter itself or is located inside of it. Compares whole path segments.
        /// </summary>
        public static bool IsPathInside(string path, string filter)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(filter) || !path.StartsWith(filter, StringComparison.OrdinalIgnoreCase))
                return false;

            return path.Length == filter.Length || path[filter.Length] == '\\' || path[filter.Length] == '/';
        }

        // A space ends the path when an option follows or the text ends. Any other word can be the rest of a folder name.
        private static bool NextTokenIsNotPathContinuation(string commandLine, int spaceIndex)
        {
            var next = spaceIndex;
            while (next < commandLine.Length && char.IsWhiteSpace(commandLine[next]))
                next++;

            return next == commandLine.Length || commandLine[next] == '/' || commandLine[next] == '-';
        }

        /// <summary>
        /// True if the command line holds a path that is the filter or is inside of it. The path must start at the
        /// beginning of the text or after a separator or a quote, and end at a path separator, a quote or the end of the text.
        /// </summary>
        public static bool CommandLineReferencesFolder(string commandLine, string filter)
        {
            if (string.IsNullOrEmpty(commandLine) || string.IsNullOrEmpty(filter))
                return false;

            var index = 0;
            while ((index = commandLine.IndexOf(filter, index, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                var end = index + filter.Length;
                var startsOk = index == 0 || " \t\"'=,;(:".Contains(commandLine[index - 1]);
                var endsOk = end == commandLine.Length || "\\/\"';,)".Contains(commandLine[end])
                             || (char.IsWhiteSpace(commandLine[end]) && NextTokenIsNotPathContinuation(commandLine, end));
                if (startsOk && endsOk)
                    return true;
                index++;
            }
            return false;
        }
    }
}
