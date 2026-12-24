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

namespace UninstallTools.Junk.Finders.Drive
{
    public class SpecificUninstallerKindScanner : JunkCreatorBase
    {
        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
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