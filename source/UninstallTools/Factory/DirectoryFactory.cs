/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Properties;

namespace UninstallTools.Factory
{
    public class DirectoryFactory : IUninstallerFactory
    {
        private readonly IEnumerable<ApplicationUninstallerEntry> _existingUninstallerEntries;

        public DirectoryFactory(IEnumerable<ApplicationUninstallerEntry> existing)
        {
            _existingUninstallerEntries = existing;
        }

        public IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback)
        {
            progressCallback(new ListGenerationProgress(0, -1, Localisation.Progress_DriveScan_Gathering));

            var existingUninstallers = _existingUninstallerEntries.ToList();

            var pfDirs = UninstallToolsGlobalConfig.GetProgramFilesDirectories(true);
            var dirsToSkip = GetDirectoriesToSkip(existingUninstallers, pfDirs).ToList();

            var itemsToScan = GetDirectoriesToScan(existingUninstallers, pfDirs, dirsToSkip).ToList();
            return FactoryThreadedHelpers.DriveApplicationScan(progressCallback, dirsToSkip, itemsToScan);
        }

        /// <summary>
        /// Get directories to scan for applications
        /// </summary>
        private static IEnumerable<DirectoryInfo> GetDirectoriesToScan(IEnumerable<ApplicationUninstallerEntry> existingUninstallers,
            IEnumerable<DirectoryInfo> pfDirs, IEnumerable<string> dirsToSkip)
        {
            var pfDirectories = pfDirs.ToList();

            if (UninstallToolsGlobalConfig.AutoDetectCustomProgramFiles)
            {
                var extraPfDirectories = FindExtraPfDirectories(existingUninstallers)
                  .Where(extraDir => !extraDir.FullName.Contains(@"\Common Files", StringComparison.InvariantCultureIgnoreCase))
                  .Where(extraDir => pfDirectories.All(pfDir => !PathTools.PathsEqual(pfDir.FullName, extraDir.FullName)));

                pfDirectories.AddRange(extraPfDirectories);

                string[] goodNames =
                {
                    "Apps", "App", "Applications", "Programs", "Games", "Game",
                    "Portable", "PortableApplications", "PortablePrograms", "PortableGames",
                    "PortableApps", "LiberKey"
                };

                IEnumerable<DirectoryInfo> FindDirsOnDrive(DriveInfo d)
                {
                    return d.RootDirectory.GetDirectories().Where(x => goodNames.Contains(x.Name, StringComparison.InvariantCultureIgnoreCase));
                }

                var drives = DriveInfo.GetDrives();
                foreach (var driveInfo in drives)
                {
                    if (!driveInfo.IsReady) continue;
                    switch (driveInfo.DriveType)
                    {
                        case DriveType.Fixed:
                            try
                            {
                                pfDirectories.AddRange(RemoveRedundantLinks(FindDirsOnDrive(driveInfo), pfDirectories.Select(x => x.FullName)));
                            }
                            catch (SystemException ex)
                            {
                                Trace.WriteLine(ex);
                            }
                            break;

                        case DriveType.Removable:
                            if (UninstallToolsGlobalConfig.AutoDetectScanRemovable)
                                goto case DriveType.Fixed;
                            break;

                        case DriveType.Network:
                            // Slow and unreliable, might also be buggy
                            break;

                        case DriveType.Unknown:
                        case DriveType.NoRootDirectory:
                        case DriveType.CDRom:
                        case DriveType.Ram:
                            // No point in scanning
                            break;
                    }
                }
            }

            pfDirectories.RemoveAll(x => UninstallToolsGlobalConfig.IsExcludedFromScan(x.FullName));

            var directoriesToSkip = dirsToSkip.ToList();

            // Get sub directories which could contain user programs
            var allSubdirectories = pfDirectories.SelectMany(x =>
            {
                try
                {
                    return x.GetDirectories();
                }
                catch (SystemException ex)
                {
                    Trace.WriteLine($"Could not access a program files directory: {x?.Name} | Reason:{ex.Message}");
                }
                return Enumerable.Empty<DirectoryInfo>();
            }).ToList();

            // A link to a folder that is scanned anyway would list the same application twice
            var scannedPaths = pfDirectories.Select(x => x.FullName)
                .Concat(allSubdirectories.Where(x => !AppExecutablesSearcher.IsLink(x)).Select(x => x.FullName)).ToList();
            var directoriesToCheck = RemoveRedundantLinks(allSubdirectories, scannedPaths);

            // Get directories that can be relatively safely checked
            return directoriesToCheck.Where(check => !directoriesToSkip.Any(skip =>
                check.FullName.StartsWith(skip, StringComparison.InvariantCultureIgnoreCase)))
                .Where(check => !UninstallToolsGlobalConfig.IsExcludedFromScan(check.FullName))
                .Distinct((pair, otherPair) => PathTools.PathsEqual(pair.FullName, otherPair.FullName));
        }

        /// <summary>
        /// Remove symbolic links and junctions that point to a folder that is already scanned, to a drive root, or to a protected folder.
        /// Links to other folders are kept, so an application installed elsewhere and linked into Program Files is still found.
        /// </summary>
        internal static List<DirectoryInfo> RemoveRedundantLinks(IEnumerable<DirectoryInfo> directories, IEnumerable<string> scannedPaths)
        {
            var scanned = scannedPaths.ToList();
            var result = new List<DirectoryInfo>();
            foreach (var directory in directories)
            {
                if (IsRedundantLink(directory, scanned, out var keptTarget))
                    continue;

                // A kept link makes its target scanned, so a second link to the same folder is redundant
                if (keptTarget != null)
                    scanned.Add(keptTarget);
                result.Add(directory);
            }
            return result;
        }

        private static bool IsRedundantLink(DirectoryInfo directory, ICollection<string> scannedPaths, out string keptTarget)
        {
            keptTarget = null;
            if (!AppExecutablesSearcher.IsLink(directory))
                return false;

            string target;
            try
            {
                target = directory.ResolveLinkTarget(true)?.FullName;
            }
            catch (IOException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }

            // Broken or unresolvable link
            if (string.IsNullOrEmpty(target) || !Directory.Exists(target))
                return true;

            if (string.Equals(Path.GetPathRoot(target)?.TrimEnd('\\'), target.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) || UninstallToolsGlobalConfig.IsKnownFolder(target)
                || UninstallToolsGlobalConfig.IsSystemDirectory(target))
                return true;

            if (scannedPaths.Any(scanned => PathTools.SubPathIsInsideBasePath(scanned, target, true, true)))
                return true;

            keptTarget = target;
            return false;
        }

        /// <summary>
        /// Get directories which are already used and should be skipped
        /// </summary>
        private static IEnumerable<string> GetDirectoriesToSkip(IEnumerable<ApplicationUninstallerEntry> existingUninstallers,
            IEnumerable<DirectoryInfo> pfDirectories)
        {
            var dirs = new List<string>();
            foreach (var x in existingUninstallers)
            {
                dirs.Add(x.InstallLocation);
                dirs.Add(x.UninstallerLocation);

                if (string.IsNullOrEmpty(x.DisplayIcon)) continue;
                try
                {
                    var iconFilename = x.DisplayIcon.Contains('.')
                        ? ProcessTools.SeparateArgsFromCommand(x.DisplayIcon).FileName
                        : x.DisplayIcon;

                    dirs.Add(PathTools.GetDirectory(iconFilename));
                }
                catch
                {
                    // Ignore invalid DisplayIcon paths
                }
            }

            return dirs.Where(x => !string.IsNullOrEmpty(x)).Distinct()
                .Where(x => !pfDirectories.Any(pfd => pfd.FullName.Contains(x, StringComparison.InvariantCultureIgnoreCase)));
        }

        private static IEnumerable<DirectoryInfo> FindExtraPfDirectories(IEnumerable<ApplicationUninstallerEntry> existingUninstallers)
        {
            var extraSearchLocations = existingUninstallers
                .Select(x => x.InstallLocation)
                .Where(x => !string.IsNullOrEmpty(x))
                .Select(s =>
                {
                    try
                    {
                        return Path.GetDirectoryName(s);
                    }
                    catch (ArgumentException)
                    {
                        return null;
                    }
                }).Where(x => x != null)
                // A drive root holding several applications is not a program files folder
                .Where(x => !PathTools.IsDriveRoot(x))
                .GroupBy(x => x.ToLowerInvariant())
                // Select only groups with 2 or more hits
                .Where(g => g.Take(2).Count() == 2)
                .Select(g => g.Key);

            return extraSearchLocations.Select(x =>
            {
                try
                {
                    var directoryInfo = new DirectoryInfo(PathTools.PathToNormalCase(x).TrimEnd('\\'));
                    return directoryInfo.Exists ? directoryInfo : null;
                }
                catch
                {
                    return null;
                }
            }).Where(x => x != null);
        }


        /// <summary>
        /// True if the folder holds several applications in subfolders instead of being one application.
        /// A subfolder whose name only starts like a folder for binaries, like "WinMergePortable" in a folder of
        /// portable applications, would otherwise turn the whole folder into one application. Removing that
        /// application removes every application in the folder.
        /// </summary>
        private static bool IsApplicationContainer(DirectoryInfo directory, AppExecutablesSearcher.ScanDirectoryResult scan)
        {
            bool HoldsScannedExecutable(DirectoryInfo dir) =>
                scan.ExecutableFiles.Any(x => PathTools.PathsEqual(x.DirectoryName, dir.FullName));

            // An executable in the folder itself, or in a real folder for binaries, makes it one application
            if (HoldsScannedExecutable(directory))
                return false;

            var binSubdirs = scan.BinSubdirs.Where(HoldsScannedExecutable).ToList();
            if (binSubdirs.Count == 0 || !binSubdirs.All(x => AppExecutablesSearcher.IsSeparateApplicationName(x.Name)))
                return false;

            if (binSubdirs.Count >= 2)
                return true;

            return scan.OtherSubdirs.Any(x =>
            {
                try
                {
                    return x.EnumerateFiles("*.exe", SearchOption.TopDirectoryOnly).Any();
                }
                catch (IOException)
                {
                    return false;
                }
                catch (UnauthorizedAccessException)
                {
                    return false;
                }
            });
        }

        private const int DeepestScanLevel = 2;

        private static void CreateFromDirectoryHelper(ICollection<ApplicationUninstallerEntry> results,
            DirectoryInfo directory, int level, ICollection<string> dirsToSkip, bool isSeparateApplication = false,
            int deepestLevel = DeepestScanLevel)
        {
            // Level 0 is for the pf folder itself. First subfolder is level 1.
            if (level > deepestLevel || dirsToSkip.Any(x => directory.FullName.Contains(x, StringComparison.InvariantCultureIgnoreCase)))
                return;

            // The folder that the caller asks for is always read. Excluded folders below it are not.
            if (level > 0 && UninstallToolsGlobalConfig.IsExcludedFromScan(directory.FullName))
                return;

            // Get contents of this installDir
            AppExecutablesSearcher.ScanDirectoryResult result;

            try
            {
                result = AppExecutablesSearcher.ScanDirectory(directory);
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }

            // Check if it is potentially dangerous to process this installDir.
            if (result.ExecutableFiles.Count > 40)
                return;

            var anyFiles = result.ExecutableFiles.Any();
            if (anyFiles && IsApplicationContainer(directory, result))
            {
                // The applications of a container at the deepest level are one level below it. They are
                // read as well, because the container itself is not listed and they would be lost.
                var containerDepth = Math.Max(deepestLevel, Math.Min(level + 1, DeepestScanLevel + 1));
                foreach (var dir in result.BinSubdirs)
                    CreateFromDirectoryHelper(results, dir, level + 1, dirsToSkip, true, containerDepth);
                foreach (var dir in result.OtherSubdirs)
                    CreateFromDirectoryHelper(results, dir, level + 1, dirsToSkip, false, containerDepth);
            }
            else if (UninstallToolsGlobalConfig.IsKnownFolder(directory) || !anyFiles && !result.BinSubdirs.Any())
            {
                foreach (var dir in result.OtherSubdirs)
                    CreateFromDirectoryHelper(results, dir, level + 1, dirsToSkip, false, deepestLevel);
            }
            else if (anyFiles)
            {
                var entry = new ApplicationUninstallerEntry();

                // Parse directories into useful information
                if (level > 0 && !isSeparateApplication && directory.Name.StartsWithAny(AppExecutablesSearcher.BinaryDirectoryNames, StringComparison.OrdinalIgnoreCase))
                {
                    entry.InstallLocation = directory.Parent?.FullName;
                    entry.RawDisplayName = directory.Parent?.Name;
                }
                else
                {
                    entry.InstallLocation = directory.FullName;
                    entry.RawDisplayName = directory.Name;

                    if (level > 0)
                        entry.Publisher = directory.Parent?.Name;
                }

                var sorted = AppExecutablesSearcher.SortListExecutables(result.ExecutableFiles, entry.DisplayNameTrimmed).ToArray();
                entry.SortedExecutables = sorted.Select(x => x.FullName).ToArray();

                entry.InstallDate = directory.CreationTime;
                //entry.IconBitmap = TryExtractAssociatedIcon(compareBestMatchFile.FullName);

                // Extract info from file metadata and overwrite old values
                var compareBestMatchFile = sorted.First();
                ExecutableAttributeExtractor.FillInformationFromFileAttribs(entry, compareBestMatchFile.FullName, false);

                results.Add(entry);
            }
        }

        /// <summary>
        /// Try to get the main executable from the filtered folders. If no executables are present check subfolders.
        /// </summary>
        public static IEnumerable<ApplicationUninstallerEntry> TryCreateFromDirectory(
            DirectoryInfo directory, ICollection<string> dirsToSkip)
        {
            if (directory == null)
                throw new ArgumentNullException(nameof(directory));

            var results = new List<ApplicationUninstallerEntry>();

            CreateFromDirectoryHelper(results, directory, 0, dirsToSkip);

            foreach (var tempEntry in results)
            {
                if (tempEntry.Is64Bit == MachineType.Unknown)
                    tempEntry.Is64Bit = UninstallToolsGlobalConfig.IsPathInsideProgramFiles(directory.FullName);

                tempEntry.IsRegistered = false;
                tempEntry.IsOrphaned = true;
            }

            return results;
        }

        public static IEnumerable<ApplicationUninstallerEntry> TryCreateFromDirectory(
            DirectoryInfo directoryToScan, IEnumerable<ApplicationUninstallerEntry> existingUninstallers)
        {
            var pfDirs = UninstallToolsGlobalConfig.GetProgramFilesDirectories(true);
            var dirsToSkip = GetDirectoriesToSkip(existingUninstallers, pfDirs).ToList();

            if (UninstallToolsGlobalConfig.IsSystemDirectory(directoryToScan) ||
                directoryToScan.Name.StartsWith("Windows", StringComparison.InvariantCultureIgnoreCase))
                return Enumerable.Empty<ApplicationUninstallerEntry>();

            return TryCreateFromDirectory(directoryToScan, dirsToSkip);
        }
    }
}
