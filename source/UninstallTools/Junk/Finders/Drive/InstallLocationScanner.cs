/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Collections.Generic;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Drive
{
    public class InstallLocationScanner : JunkCreatorBase
    {
        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            if (!target.IsInstallLocationValid() || target.GetInstallLocationTrust() == InstallLocationTrust.None) yield break;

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