/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Junk;

namespace UninstallTools
{
    /// <summary>
    ///     Finds the listed applications that a running program or a directory belongs to. It only reads.
    /// </summary>
    public static class ApplicationLookup
    {
        public static IEnumerable<ApplicationUninstallerEntry> GetApplicationsFromProcess(
            IEnumerable<ApplicationUninstallerEntry> allApplications, Process targetProcess)
        {
            if (targetProcess == null) throw new ArgumentNullException(nameof(targetProcess));
            if (targetProcess.MainModule?.FileName == null) throw new ArgumentException("MainModule is null");

            return GetApplicationsFromFile(allApplications, targetProcess.MainModule.FileName);
        }

        /// <summary>
        ///     The applications whose install location or uninstaller location is a part of the path of the file.
        /// </summary>
        public static IEnumerable<ApplicationUninstallerEntry> GetApplicationsFromFile(
            IEnumerable<ApplicationUninstallerEntry> allApplications, string mainFilename)
        {
            if (mainFilename == null) throw new ArgumentNullException(nameof(mainFilename));

            return from app in allApplications
                   where
                       (app.IsInstallLocationValid() &&
                        mainFilename.Contains(app.InstallLocation, StringComparison.InvariantCultureIgnoreCase))
                       ||
                       (!string.IsNullOrEmpty(app.UninstallerLocation) &&
                        mainFilename.Contains(app.UninstallerLocation, StringComparison.InvariantCultureIgnoreCase))
                   select app;
        }

        /// <summary>
        ///     The applications that the directories belong to. A directory that belongs to no listed application
        ///     is scanned for an application. A directory inside another one of the collection is not processed.
        /// </summary>
        /// <param name="nothingFound">Receives each directory in which no application was found. Can be null.</param>
        public static ICollection<ApplicationUninstallerEntry> GetApplicationsFromDirectories(
            IEnumerable<ApplicationUninstallerEntry> allUninstallers, ICollection<DirectoryInfo> results,
            Action<DirectoryInfo> nothingFound)
        {
            return GetApplicationsFromDirectories(allUninstallers, results, nothingFound, CancellationToken.None);
        }

        /// <summary>
        ///     The same lookup with a cancel. The token is checked before each directory. The scan of one
        ///     directory is not interrupted.
        /// </summary>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public static ICollection<ApplicationUninstallerEntry> GetApplicationsFromDirectories(
            IEnumerable<ApplicationUninstallerEntry> allUninstallers, ICollection<DirectoryInfo> results,
            Action<DirectoryInfo> nothingFound, CancellationToken cancellationToken)
        {
            var output = new List<ApplicationUninstallerEntry>();
            var processed = new List<DirectoryInfo>();
            foreach (var dir in results.Distinct(PathTools.PathsEqual).OrderBy(x => x.FullName))
            {
                if (processed.Any(x => x.FullName.Contains(dir.FullName, StringComparison.InvariantCultureIgnoreCase)))
                    continue;

                processed.Add(dir);
            }

            var exceptions = allUninstallers.Where(x => x.InstallLocation != null).ToList();

            var infoAdder = new InfoAdderManager();
            foreach (var dir in processed)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var items = FindEntriesForDirectory(exceptions, dir.FullName);

                if (items.Count > 0)
                {
                    output.AddRange(items);
                    continue;
                }

                var res = DirectoryFactory.TryCreateFromDirectory(dir, exceptions).ToList();
                if (res.Count == 0)
                {
                    nothingFound?.Invoke(dir);
                    continue;
                }

                foreach (var result in res)
                {
                    infoAdder.AddMissingInformation(result);
                    output.Add(result);
                }
            }

            return output;
        }

        /// <summary>
        /// Find the listed applications that a directory belongs to. Only whole path segments match.
        /// Applications installed in the directory or below it are returned first. If there are none, the directory can be
        /// a subfolder of an application (for example "bin\64bit"), and the application with the closest install location is returned.
        /// A drive root matches nothing. An install location counts as containing the directory only if it is the folder of
        /// that application alone: not a system or shared folder, and not a folder that holds other listed applications.
        /// </summary>
        public static List<ApplicationUninstallerEntry> FindEntriesForDirectory(
            IEnumerable<ApplicationUninstallerEntry> entries, string directory)
        {
            if (!PathTools.IsUsableInstallLocation(directory))
                return new List<ApplicationUninstallerEntry>();

            var candidates = entries.Where(x => PathTools.IsUsableInstallLocation(x.InstallLocation)).ToList();

            var inside = FindEntriesBelowDirectory(candidates, directory);
            if (inside.Count > 0)
                return inside;

            return FindEntriesContainingDirectory(candidates, directory);
        }

        /// <summary>
        /// The listed applications whose install location is the directory or is below it. A folder that holds
        /// several applications gives several entries.
        /// </summary>
        public static List<ApplicationUninstallerEntry> FindEntriesBelowDirectory(
            IEnumerable<ApplicationUninstallerEntry> entries, string directory)
        {
            if (!PathTools.IsUsableInstallLocation(directory))
                return new List<ApplicationUninstallerEntry>();

            return entries
                .Where(x => PathTools.IsUsableInstallLocation(x.InstallLocation)
                            && PathTools.SubPathIsInsideBasePath(directory, x.InstallLocation, true, true))
                .ToList();
        }

        /// <summary>
        /// The listed applications whose install location is the directory or contains it (the directory is a
        /// subfolder of the application, for example "bin\64bit"). The install location must be a folder of that
        /// application alone. A system folder, a shared folder or a folder that holds other listed applications says
        /// nothing about which application owns the directory. Of several matches the closest install location wins.
        /// More than one entry is returned only when several applications share the closest install location.
        /// </summary>
        public static List<ApplicationUninstallerEntry> FindEntriesContainingDirectory(
            IEnumerable<ApplicationUninstallerEntry> entries, string directory)
        {
            if (!PathTools.IsUsableInstallLocation(directory))
                return new List<ApplicationUninstallerEntry>();

            var candidates = entries.Where(x => PathTools.IsUsableInstallLocation(x.InstallLocation)).ToList();
            var containing = candidates
                .Where(x => PathTools.IsPathInsideInstallLocation(x.InstallLocation, directory) && IsOwnFolderOfEntry(x, candidates))
                .ToList();
            if (containing.Count <= 1)
                return containing;

            var closest = containing.Max(x => PathTools.NormalizePath(x.InstallLocation).Length);
            return containing.Where(x => PathTools.NormalizePath(x.InstallLocation).Length == closest).ToList();
        }

        private static bool IsOwnFolderOfEntry(ApplicationUninstallerEntry entry, IEnumerable<ApplicationUninstallerEntry> allEntries)
        {
            if (!entry.IsInstallLocationValid()
                || !Directory.Exists(entry.InstallLocation)
                || UninstallToolsGlobalConfig.IsSystemDirectory(entry.InstallLocation)
                || entry.GetInstallLocationTrust() == InstallLocationTrust.None)
                return false;

            // The remembered trust knows the other entries only after a leftover scan, so check for a container here too
            return !allEntries.Any(x => !ReferenceEquals(x, entry)
                                        && PathTools.SubPathIsInsideBasePath(entry.InstallLocation, x.InstallLocation, true, false));
        }

        /// <summary>
        ///     The applications whose folders are kept out of the leftover results. Entries without a registry key that are
        ///     being removed now cannot be told apart from installed ones, so they do not protect anything.
        /// </summary>
        public static List<ApplicationUninstallerEntry> GetEntriesThatProtectFolders(
            IEnumerable<ApplicationUninstallerEntry> allUninstallers, IEnumerable<ApplicationUninstallerEntry> selectedUninstallers)
        {
            var removedNow = new HashSet<ApplicationUninstallerEntry>(selectedUninstallers);
            return allUninstallers.Where(y => y.IsStillPresent()
                                              && !(string.IsNullOrEmpty(y.RegistryPath) && removedNow.Contains(y))).ToList();
        }
    }
}
