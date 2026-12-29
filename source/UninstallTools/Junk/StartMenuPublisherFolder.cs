using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk
{
    /// <summary>
    ///     The Start Menu folder of a publisher ("GitHub, Inc") stays behind when the shortcut of the application is
    ///     removed. It is offered when it is named like the publisher of the target and holds no file, or only
    ///     the shortcuts that were found for the target.
    /// </summary>
    internal sealed class StartMenuPublisherFolder : IJunkCreator
    {
        public void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
        }

        public IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target) => Enumerable.Empty<IJunkResult>();

        public string CategoryName => Localisation.Junk_Drive_GroupName;

        private static string Letters(string text) =>
            new string((text ?? string.Empty).Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

        /// <param name="found">The items found so far.</param>
        /// <param name="startMenuDirs">The Start Menu program folders. The folders of the running system if null.</param>
        public IEnumerable<IJunkResult> Find(ApplicationUninstallerEntry target, IReadOnlyCollection<IJunkResult> found,
            IEnumerable<string> startMenuDirs = null)
        {
            var publishers = new[] { Letters(target.Publisher), Letters(target.PublisherTrimmed) }
                .Where(x => x.Length >= 3).Distinct().ToList();
            if (publishers.Count == 0)
                return Enumerable.Empty<IJunkResult>();

            var menus = (startMenuDirs ?? new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)
            }).Where(x => !string.IsNullOrEmpty(x) && Directory.Exists(x)).ToList();

            var ownPaths = found.OfType<FileSystemJunk>().Where(x => x.Path != null && ReferenceEquals(x.Application, target))
                .Select(x => x.Path.FullName).ToList();

            var results = new List<IJunkResult>();
            foreach (var menu in menus)
            {
                try
                {
                    foreach (var folder in new DirectoryInfo(menu).GetDirectories())
                    {
                        if (!publishers.Contains(Letters(folder.Name)))
                            continue;
                        if (found.OfType<FileSystemJunk>().Any(x => x.Path != null && PathTools.PathsEqual(x.Path.FullName, folder.FullName)))
                            continue;

                        var onlyOwnFiles = folder.EnumerateFiles("*", SearchOption.AllDirectories).All(file =>
                            ownPaths.Any(p => PathTools.PathsEqual(p, file.FullName)));
                        if (!onlyOwnFiles)
                            continue;

                        var junk = new FileSystemJunk(folder, target, this);
                        junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
                        results.Add(junk);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    System.Diagnostics.Trace.WriteLine(ex);
                }
            }
            return results;
        }
    }
}
