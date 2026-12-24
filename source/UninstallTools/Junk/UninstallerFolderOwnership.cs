/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.Tools;

namespace UninstallTools.Junk
{
    /// <summary>
    /// Decides if the folder that holds the uninstaller of an application can connect other items to that application.
    /// Pure string rules, no file system access.
    /// </summary>
    internal static class UninstallerFolderOwnership
    {
        /// <summary>
        /// True if the folder can never be the folder of one application: it is not a full path, it is a drive or share root
        /// or a folder directly below one, it holds applications or contains a folder that does, it is in a system tree
        /// (the Windows directory), or its path has a shared folder name (Common Files, Installer).
        /// Below a program folder only the part after that folder is checked for shared names.
        /// </summary>
        internal static bool IsSharedByNature(string folder, InstallLocationTrustEnvironment env)
        {
            var trimmed = folder?.Trim().Trim('"').Trim();
            if (!PathTools.IsUsableInstallLocation(trimmed))
                return true;

            if (InstallLocationTrustClassifier.IsProtectedFolder(trimmed, env)
                || env.ForbiddenTrees.Any(x => PathTools.IsPathAtOrInside(x, trimmed)))
                return true;

            var full = GetFullPath(trimmed);
            var root = Path.GetPathRoot(full) ?? string.Empty;
            if (SplitSegments(full.Substring(Math.Min(root.Length, full.Length))).Length < 2)
                return true;

            var programRoot = env.ProgramRoots.Where(x => PathTools.IsPathAtOrInside(x, full))
                .Select(GetFullPath).OrderByDescending(x => x.Length).FirstOrDefault();
            var checkedPart = programRoot != null && full.Length >= programRoot.Length ? full.Substring(programRoot.Length) : full;

            return SplitSegments(checkedPart).Any(segment => env.ForbiddenNames.Any(x => x.Equals(segment, StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>
        /// True if another entry has its uninstaller or its install location at or inside the folder,
        /// or the folder is at or inside the install location of another entry.
        /// </summary>
        internal static bool IsUsedByOtherEntry(ApplicationUninstallerEntry entry, string folder, IEnumerable<ApplicationUninstallerEntry> allEntries)
        {
            if (allEntries == null) return false;

            foreach (var other in allEntries)
            {
                if (other == null || ReferenceEquals(other, entry)) continue;

                if (PathTools.IsPathInsideInstallLocation(folder, other.UninstallerLocation)
                    || PathTools.IsPathInsideInstallLocation(folder, other.InstallLocation))
                    return true;

                // A location without trust (a program folder, a shared folder) contains the folders of many applications
                if (PathTools.IsPathInsideInstallLocation(other.InstallLocation, folder)
                    && other.GetInstallLocationTrust() != InstallLocationTrust.None)
                    return true;
            }

            return false;
        }

        private static string GetFullPath(string path)
        {
            try { path = Path.GetFullPath(path); }
            catch (SystemException) { }
            return path.TrimEnd('\\', '/');
        }

        private static string[] SplitSegments(string path) => path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
    }
}
