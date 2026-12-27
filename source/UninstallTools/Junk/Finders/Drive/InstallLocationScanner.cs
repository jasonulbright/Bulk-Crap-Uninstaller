/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Collections.Generic;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Drive
{
    public class InstallLocationScanner : JunkCreatorBase
    {
        /// <summary>The folders that hold applications. The folders of the running system if null.</summary>
        internal InstallLocationTrustEnvironment TrustEnvironment { get; set; }

        /// <summary>
        /// The local application data folder of the user, where Squirrel installs. The folder of the current user if null.
        /// </summary>
        internal string LocalAppData { get; set; }

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            if (!target.IsInstallLocationValid() || target.GetInstallLocationTrust() == InstallLocationTrust.None) yield break;

            if (target.UninstallerKind == UninstallerType.Squirrel)
            {
                // The folder of a Squirrel application passes the same checks whichever scanner offers it
                var squirrelFolder = SquirrelApplicationFolder.GetOfferableFolder(target,
                    TrustEnvironment ?? InstallLocationTrustEnvironment.Current, LocalAppData, AllUninstallers, TargetIsInstalled);

                // The folder itself is offered by the scanner of the uninstaller kind. Two items for one folder would add up their scores
                if (squirrelFolder == null || PathTools.PathsEqual(squirrelFolder, target.InstallLocation)
                    || !PathTools.IsPathInsideInstallLocation(squirrelFolder, target.InstallLocation))
                    yield break;
            }

            // A weak location is a plausible folder but nothing shows that it belongs to this application alone
            var explicitConnection = target.GetInstallLocationTrust() == InstallLocationTrust.Strong
                                     || InstallLocationTrustClassifier.LocationHasOwnershipEvidence(target);

            var resultNode = GetJunkNodeFromLocation(GetOtherInstallLocations(target), target.InstallLocation, target, explicitConnection);
            if (resultNode != null)
            {
                if (target.UninstallerKind == UninstallerType.StoreApp)
                    resultNode.Confidence.Add(ConfidenceRecords.IsStoreApp);
                yield return resultNode;
            }
        }

        public override string CategoryName => Localisation.Junk_Drive_GroupName;
    }
}