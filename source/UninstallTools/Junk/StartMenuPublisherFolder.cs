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
    ///     removed. It is offered when it is named like the publisher of the target, is not a folder of Windows, is not
    ///     a link, and holds no file or only the shortcuts that were found for the target. The folder gets the
    ///     lowest confidence of the shortcuts that it holds, so a shortcut that is below the chosen level, or that
    ///     is protected, keeps the folder.
    /// </summary>
    public sealed class StartMenuPublisherFolder : IJunkCreator
    {
        /// <summary>Folders that Windows or every installation of Windows has in the Start Menu. They never belong to a publisher.</summary>
        private static readonly HashSet<string> FoldersOfWindows = new(StringComparer.OrdinalIgnoreCase)
        {
            "Programs", "Startup", "Accessories", "Administrative Tools", "System Tools", "Windows PowerShell", "Maintenance",
            "Windows Kits", "Windows Accessories", "Windows Administrative Tools", "Windows Ease of Access", "Windows System",
            "Windows Tools", "Ease of Access", "Games", "Microsoft Office Tools", "Microsoft Office", "Windows Terminal",
            "Windows Security", "Windows Defender", "Windows Update", "Windows Media", "Windows Store"
        };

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

            var own = found.OfType<FileSystemJunk>().Where(x => x.Path != null && ReferenceEquals(x.Application, target)).ToList();

            var results = new List<IJunkResult>();
            foreach (var menu in menus)
            {
                try
                {
                    foreach (var folder in new DirectoryInfo(menu).GetDirectories())
                    {
                        if (!publishers.Contains(Letters(folder.Name)) || FoldersOfWindows.Contains(folder.Name) || IsSpecialFolder(folder) || IsLink(folder))
                            continue;
                        if (own.Any(x => PathTools.PathsEqual(x.Path.FullName, folder.FullName)))
                            continue;

                        // A link below the folder is checked first, so that no file of its target is listed
                        if (HasLinkBelow(folder))
                            continue;

                        var held = new List<FileSystemJunk>();
                        var onlyOwnFiles = true;
                        foreach (var file in folder.EnumerateFiles("*", SearchOption.AllDirectories))
                        {
                            var shortcut = own.FirstOrDefault(x => PathTools.PathsEqual(x.Path.FullName, file.FullName));
                            if (shortcut == null)
                            {
                                onlyOwnFiles = false;
                                break;
                            }
                            held.Add(shortcut);
                        }
                        if (!onlyOwnFiles)
                            continue;

                        var junk = new FileSystemJunk(folder, target, this);
                        // The folder is as sure as the least sure shortcut in it
                        var lowest = held.OrderBy(x => x.Confidence.GetRawConfidence()).FirstOrDefault();
                        if (lowest != null)
                            junk.Confidence.AddRange(lowest.Confidence.ConfidenceParts);
                        else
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

        /// <summary>The Startup folder and the Programs folders are never the folder of a publisher, whatever their names are.</summary>
        private static bool IsSpecialFolder(DirectoryInfo folder)
        {
            foreach (var special in new[]
                     {
                         Environment.SpecialFolder.Startup, Environment.SpecialFolder.CommonStartup,
                         Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms
                     })
            {
                var path = Environment.GetFolderPath(special);
                if (!string.IsNullOrEmpty(path) && PathTools.PathsEqual(path, folder.FullName))
                    return true;
            }
            return false;
        }

        private static bool IsLink(FileSystemInfo info) => info.Attributes.HasFlag(FileAttributes.ReparsePoint);

        private static bool HasLinkBelow(DirectoryInfo folder) =>
            folder.EnumerateDirectories("*", SearchOption.AllDirectories).Any(IsLink);

        /// <summary>
        ///     The first file in the folder that is not removed together with it, or null. A file is removed when its path
        ///     is one of the given paths (the items that were deleted, or in a dry run would be deleted). The check is made
        ///     when the folder is deleted, because the folder can have changed since the scan.
        /// </summary>
        public static string FindBlockingFile(string folder, IReadOnlyCollection<string> removedPaths)
        {
            try
            {
                var info = new DirectoryInfo(folder);
                if (!info.Exists)
                    return null;
                if (IsLink(info) || HasLinkBelow(info))
                    return folder;
                return info.EnumerateFiles("*", SearchOption.AllDirectories).Select(x => x.FullName)
                    .FirstOrDefault(file => !removedPaths.Any(p => PathTools.PathsEqual(p, file)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A folder that can not be read is not known to be empty
                return folder;
            }
        }
    }
}
