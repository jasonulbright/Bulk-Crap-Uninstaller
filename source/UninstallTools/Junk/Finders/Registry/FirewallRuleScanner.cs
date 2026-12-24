/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Registry
{
    public class FirewallRuleScanner : JunkCreatorBase
    {
        private const string FirewallRulesKey = @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules";

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            var results = new List<IJunkResult>();
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong)
                return results;

            using var key = GetFirewallRulesKey();
            
            if (key != null)
            {
                var rules = key.TryGetValueNames().Select(valueName => new KeyValuePair<string, string>(valueName, key.GetStringSafe(valueName)));
                results.AddRange(FindMatchingRules(target, rules));
            }

            return results;
        }

        internal IEnumerable<IJunkResult> FindMatchingRules(ApplicationUninstallerEntry target, IEnumerable<KeyValuePair<string, string>> rules)
        {
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong)
                yield break;

            foreach (var rule in rules)
            {
                var value = rule.Value;
                if (string.IsNullOrEmpty(value)) continue;

                var appIndex = value.IndexOf("|App=", StringComparison.InvariantCultureIgnoreCase);
                var start = appIndex + 5;
                if (appIndex == -1 || start >= value.Length) continue;

                var charCount = value.IndexOf('|', start) - start;
                if (charCount <= 0) continue;

                var fullPath = Environment.ExpandEnvironmentVariables(value.Substring(start, charCount));
                if (PathTools.IsPathInsideInstallLocation(target.InstallLocation, fullPath))
                {
                    var node = new RegistryValueJunk(FirewallRulesKey, rule.Key, target, this);
                    node.Confidence.Add(ConfidenceRecords.ExplicitConnection);
                    yield return node;
                }
            }
        }

        private static Microsoft.Win32.RegistryKey GetFirewallRulesKey()
        {
            try
            {
                return RegistryTools.OpenRegistryKey(FirewallRulesKey);
            }
            catch (SystemException ex)
            {
                Trace.WriteLine("Failed to get firewall rule registry key: " + ex);
                return null;
            }
        }

        public override string CategoryName => Localisation.Junk_FirewallRule_GroupName;
    }
}