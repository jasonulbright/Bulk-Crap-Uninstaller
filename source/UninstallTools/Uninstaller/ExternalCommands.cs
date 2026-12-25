using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UninstallTools.Uninstaller
{
    /// <summary>
    ///     The commands that the user sets to run before and after an uninstall.
    /// </summary>
    public static class ExternalCommands
    {
        /// <summary>
        /// Get the full path of the program of an external command, or null if there is no such file.
        /// A full path must exist. A bare file name is searched in the system directory, the Windows directory and the
        /// fully qualified entries of PATH, in that order, with the extensions from PATHEXT when the name has none.
        /// The current directory and relative entries of PATH are never searched, and a relative path is not accepted:
        /// the commands run elevated, and a file planted in a working directory must not be started in place of a system program.
        /// </summary>
        /// <param name="searchDirectories">Directories to search in place of the system directories and PATH.</param>
        /// <param name="extensions">Extension list in place of PATHEXT.</param>
        public static string ResolveFile(string fileName, IEnumerable<string> searchDirectories = null, string extensions = null)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;

            fileName = Environment.ExpandEnvironmentVariables(fileName.Trim().Trim('"').Trim());
            if (fileName.Length == 0) return null;

            try
            {
                if (Path.IsPathFullyQualified(fileName))
                    return File.Exists(fileName) ? Path.GetFullPath(fileName) : null;

                if (fileName.IndexOfAny(new[] { '\\', '/', ':' }) >= 0 || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    return null;

                var names = new List<string>();
                if (Path.HasExtension(fileName))
                    names.Add(fileName);
                else
                {
                    extensions ??= Environment.GetEnvironmentVariable("PATHEXT");
                    if (string.IsNullOrWhiteSpace(extensions)) extensions = ".COM;.EXE;.BAT;.CMD";
                    names.AddRange(extensions.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Where(x => x.StartsWith('.') && x.IndexOfAny(Path.GetInvalidFileNameChars()) < 0)
                        .Select(x => fileName + x));
                }

                // Directories first, then extensions: an early directory wins over an early extension, like in the command prompt
                foreach (var directory in GetSearchDirectories(searchDirectories))
                {
                    foreach (var name in names)
                    {
                        var candidate = Path.Combine(directory, name);
                        if (File.Exists(candidate))
                            return Path.GetFullPath(candidate);
                    }
                }
            }
            catch (ArgumentException)
            {
                // Not a usable file name
            }

            return null;
        }

        private static IEnumerable<string> GetSearchDirectories(IEnumerable<string> searchDirectories)
        {
            if (searchDirectories == null)
            {
                var defaults = new List<string>
                {
                    Environment.SystemDirectory,
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows)
                };
                defaults.AddRange((Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(';'));
                searchDirectories = defaults;
            }

            foreach (var entry in searchDirectories)
            {
                if (string.IsNullOrWhiteSpace(entry)) continue;

                var directory = Environment.ExpandEnvironmentVariables(entry.Trim().Trim('"').Trim());
                bool usable;
                try { usable = directory.Length > 0 && Path.IsPathFullyQualified(directory); }
                catch (ArgumentException) { usable = false; }

                if (usable)
                    yield return directory;
            }
        }
    }
}
