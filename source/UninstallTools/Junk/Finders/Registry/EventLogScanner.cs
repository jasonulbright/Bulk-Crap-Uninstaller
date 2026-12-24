/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Registry
{
    public class EventLogScanner : JunkCreatorBase
    {
        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong) yield break;

            var otherUninstallers = GetOtherUninstallers(target).ToList();

            using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Services\EventLog\Application"))
            {
                if (key == null) yield break;

                var query = from name in key.GetSubKeyNames()
                    let m = ConfidenceGenerators.MatchStringToProductName(target, name)
                    where m >= 0 && m < 3
                    //orderby m ascending
                    select name;

                foreach (var result in query)
                {
                    using (var subkey = key.OpenSubKey(result))
                    {
                        if (subkey == null) continue;

                        var node = TryCreateNode(target, otherUninstallers, subkey.Name, subkey.GetStringSafe("EventMessageFile"));
                        if (node != null)
                            yield return node;
                    }
                }
            }
        }

        /// <summary>
        /// The event source key was already matched by name. It is offered if its message file is inside the install location.
        /// </summary>
        internal RegistryKeyJunk TryCreateNode(ApplicationUninstallerEntry target, IEnumerable<ApplicationUninstallerEntry> otherUninstallers,
            string keyName, string eventMessageFile)
        {
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong) return null;

            if (string.IsNullOrEmpty(eventMessageFile) || !PathTools.SubPathIsInsideBasePath(target.InstallLocation, Path.GetDirectoryName(eventMessageFile), true, false))
                return null;

            var node = new RegistryKeyJunk(keyName, target, this);
            node.Confidence.Add(ConfidenceRecords.ProductNamePerfectMatch);

            if (otherUninstallers.Any(x => PathTools.SubPathIsInsideBasePath(x.InstallLocation, Path.GetDirectoryName(eventMessageFile), true, false)))
                node.Confidence.Add(ConfidenceRecords.DirectoryStillUsed);

            return node;
        }

        public override string CategoryName => Localisation.Junk_EventLog_GroupName;
    }
}