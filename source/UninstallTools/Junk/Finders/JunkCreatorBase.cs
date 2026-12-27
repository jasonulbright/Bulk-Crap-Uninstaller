/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;

namespace UninstallTools.Junk.Finders
{
    public abstract class JunkCreatorBase : IJunkCreator
    {
        public virtual void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
            AllUninstallers = allUninstallers;
        }

        protected ICollection<ApplicationUninstallerEntry> AllUninstallers { get; private set; }

        /// <summary>
        /// The caller states that no target of the scan is installed, so a target is not asked whether it is still
        /// present. Two callers state it. A target that is made from a name and a folder has no registry key, and
        /// would count as installed. A preview of an uninstall scans applications that are still installed, and
        /// must list what the scan after the uninstall lists. The other applications are still asked.
        /// </summary>
        internal bool TargetsAreNotInstalled { get; set; }

        /// <summary>
        /// All targets of the scan when <see cref="TargetsAreNotInstalled" /> is set. A scanner that asks whether
        /// another application is installed does not ask a target of the same scan.
        /// </summary>
        internal ICollection<ApplicationUninstallerEntry> TargetsOfScan { get; set; }

        /// <summary>
        /// True if the target of the scan counts as installed. Every scanner that offers an item only for an
        /// application that is gone asks here, so that the scanners agree.
        /// </summary>
        protected bool TargetIsInstalled(ApplicationUninstallerEntry target)
        {
            return !TargetsAreNotInstalled && target.IsStillPresent();
        }

        /// <summary>
        /// True if the entry is a target of this scan and the caller states that no target is installed.
        /// </summary>
        protected bool IsTargetStatedAsNotInstalled(ApplicationUninstallerEntry entry)
        {
            return TargetsAreNotInstalled && TargetsOfScan != null && TargetsOfScan.Contains(entry);
        }

        protected IEnumerable<ApplicationUninstallerEntry> GetOtherUninstallers(ApplicationUninstallerEntry exceptThis)
        {
            return AllUninstallers.Where(x => x != exceptThis);
        }

        protected IEnumerable<string> GetOtherInstallLocations(ApplicationUninstallerEntry target)
        {
            return GetOtherUninstallers(target).Select(x => x.InstallLocation).Where(x => !string.IsNullOrEmpty(x));
        }

        public abstract IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target);

        public abstract string CategoryName { get; }

        /// <summary>
        /// Returns true if the dir is still used by other apps and can't be safely deleted.
        /// </summary>
        public static bool CheckIfDirIsStillUsed(string location, IEnumerable<string> otherInstallLocations)
        {
            return !string.IsNullOrWhiteSpace(location)
                   && otherInstallLocations.Any(x => PathTools.IsPathAtOrInside(location, x));
        }

        private static readonly string FullWindowsDirectoryName = PathTools.GetWindowsDirectory().FullName;

        // TODO overhaul
        protected FileSystemJunk GetJunkNodeFromLocation(IEnumerable<string> otherInstallLocations, string directory, ApplicationUninstallerEntry app,
            bool explicitConnection = true)
        {
            try
            {
                var dirInfo = new DirectoryInfo(directory);

                if (dirInfo.FullName.StartsWith(FullWindowsDirectoryName, StringComparison.OrdinalIgnoreCase) || !dirInfo.Exists || dirInfo.Parent == null)
                    return null;

                var newNode = new FileSystemJunk(dirInfo, app, this);
                if (explicitConnection)
                    newNode.Confidence.Add(ConfidenceRecords.ExplicitConnection);

                if (CheckIfDirIsStillUsed(dirInfo.FullName, otherInstallLocations))
                    newNode.Confidence.Add(ConfidenceRecords.DirectoryStillUsed);

                return newNode;
            }
            catch
            {
                return null;
            }
        }
    }
}