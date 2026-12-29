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
using UninstallTools.Properties;
using UninstallTools.Uninstaller;

namespace UninstallTools.Junk.Finders.Drive
{
    public class SpecificUninstallerKindScanner : JunkCreatorBase
    {
        /// <summary>
        /// The folders that hold applications. The folders of the running system if null.
        /// </summary>
        internal InstallLocationTrustEnvironment TrustEnvironment { get; set; }

        /// <summary>
        /// The local application data folder of the user, where Squirrel installs. The folder of the current user if null.
        /// </summary>
        internal string LocalAppData { get; set; }

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            // The uninstaller removes itself and leaves other setup files in this folder, so the folder is looked up
            // before the uninstaller file is required to exist.
            var informationFolder = InstallShieldInformationFolder.GetOwnedFolder(target, TrustEnvironment ?? InstallLocationTrustEnvironment.Current);
            if (informationFolder != null)
            {
                // While the uninstall key exists the folder holds the working uninstaller of the application
                if (TargetIsInstalled(target) || UninstallerFolderOwnership.IsUsedByOtherEntry(target, informationFolder, AllUninstallers)
                    || AllUninstallers.Any(other => other != null && !ReferenceEquals(other, target) &&
                        (ProcessPathFilter.CommandLineReferencesFolder(other.UninstallString, informationFolder)
                         || ProcessPathFilter.CommandLineReferencesFolder(other.QuietUninstallString, informationFolder))))
                    yield break;

                // A junction or symbolic link leads to the files of something else
                if (!InstallShieldInformationFolder.IsRealFolder(informationFolder))
                    yield break;

                var informationJunk = GetJunkNodeFromLocation(GetOtherInstallLocations(target), informationFolder, target);
                if (informationJunk == null) yield break;

                informationJunk.Confidence.Add(ConfidenceRecords.FolderNamedAfterUninstallKey);
                yield return informationJunk;
                yield break;
            }

            if (target.UninstallerKind == UninstallerType.Squirrel)
            {
                var squirrelFolder = SquirrelApplicationFolder.GetOfferableFolder(target,
                    TrustEnvironment ?? InstallLocationTrustEnvironment.Current, LocalAppData, AllUninstallers, TargetIsInstalled);
                if (squirrelFolder == null)
                    yield break;

                var squirrelJunk = GetJunkNodeFromLocation(GetOtherInstallLocations(target), squirrelFolder, target);
                if (squirrelJunk != null)
                {
                    squirrelJunk.Confidence.Add(ConfidenceRecords.SquirrelApplicationFolder);
                    yield return squirrelJunk;
                }
                yield break;
            }

            if (!File.Exists(target.UninstallerFullFilename))
                yield break;

            FileSystemJunk result;

            switch (target.UninstallerKind)
            {
                case UninstallerType.InstallShield:
                    var dirPath = Path.GetDirectoryName(target.UninstallerFullFilename);

                    if (dirPath == null) yield break;

                    // The folder of the uninstaller can be a shared one. It is only connected to the application if it is
                    // the trusted install location or inside of it, and other applications that use it lower the confidence.
                    var ownsFolder = target.IsInstallLocationValid()
                                     && FolderBelongsToApplication(target.GetInstallLocationTrust(), target.InstallLocation, dirPath);
                    result = GetJunkNodeFromLocation(GetOtherInstallLocations(target), dirPath, target, ownsFolder);
                    if (result == null) yield break;
                    yield return result;
                    yield break;
                    
                case UninstallerType.InnoSetup:
                case UninstallerType.Nsis:
                    if (IsSharedUninstaller(target))
                        yield break;

                    result = new FileSystemJunk(new FileInfo(target.UninstallerFullFilename), target, this);
                    break;

                case UninstallerType.Msiexec:
                    if(target.UninstallerFullFilename.EndsWith("msiexec.exe", StringComparison.OrdinalIgnoreCase))
                        yield break;

                    var path = new FileInfo(target.UninstallerFullFilename);
                    if ((path.Attributes & FileAttributes.System) == FileAttributes.System)
                        yield break;

                    if (IsSharedUninstaller(target))
                        yield break;

                    result = new FileSystemJunk(path, target, this);
                    break;

                default:
                    yield break;
            }

            result.Confidence.Add(ConfidenceRecords.ExplicitConnection);

            yield return result;
        }

        /// <summary>
        /// True if the uninstaller file is a system file or is the uninstaller of another application as well.
        /// Such a file must stay when one of its applications is removed.
        /// </summary>
        private bool IsSharedUninstaller(ApplicationUninstallerEntry target)
        {
            var file = target.UninstallerFullFilename;
            if (InstallLocationTrustEnvironment.Current.ForbiddenTrees.Any(x => PathTools.IsPathAtOrInside(x, file)))
                return true;

            return AllUninstallers != null
                   && GetOtherUninstallers(target).Any(x => PathTools.PathsEqual(x.UninstallerFullFilename, file));
        }

        internal static bool FolderBelongsToApplication(InstallLocationTrust trust, string installLocation, string folder)
        {
            return trust == InstallLocationTrust.Strong && PathTools.IsPathAtOrInside(installLocation, folder);
        }

        public override string CategoryName => Localisation.Junk_Drive_GroupName;
    }
}