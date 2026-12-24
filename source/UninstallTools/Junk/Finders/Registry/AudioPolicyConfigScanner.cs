/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Registry
{
    public class AudioPolicyConfigScanner : IJunkCreator
    {
        private static readonly string AudioPolicyConfigSubkey = @"Microsoft\Internet Explorer\LowRegistry\Audio\PolicyConfig\PropertyStore";

        public void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
        }

        public IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            var returnList = new List<IJunkResult>();

            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong)
                return returnList;

            using (var key = RegistryTools.OpenRegistryKey(Path.Combine(SoftwareRegKeyScanner.KeyCu, AudioPolicyConfigSubkey)))
            {
                if (key == null)
                    return returnList;

                var entries = new List<KeyValuePair<string, string>>();
                foreach (var subKeyName in key.GetSubKeyNames())
                {
                    using (var subKey = key.OpenSubKey(subKeyName))
                    {
                        if (subKey == null) continue;
                        entries.Add(new KeyValuePair<string, string>(subKey.Name, subKey.GetStringSafe(null)));
                    }
                }

                returnList.AddRange(FindMatchingKeys(target, entries));
            }

            return returnList;
        }

        /// <param name="keys">Full key names and the default values of the keys.</param>
        internal IEnumerable<IJunkResult> FindMatchingKeys(ApplicationUninstallerEntry target, IEnumerable<KeyValuePair<string, string>> keys)
        {
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong)
                yield break;

            foreach (var key in keys)
            {
                if (PathTools.ContainsPathSegments(key.Value, target.InstallLocation, true))
                {
                    var junk = new RegistryKeyJunk(key.Key, target, this);
                    junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
                    yield return junk;
                }
            }
        }

        public string CategoryName => Localisation.Junk_AudioPolicy_GroupName;
    }
}