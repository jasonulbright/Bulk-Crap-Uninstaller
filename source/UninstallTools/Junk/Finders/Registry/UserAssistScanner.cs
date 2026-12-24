/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Registry
{
    public class UserAssistScanner : IJunkCreator
    {
        public string CategoryName => Localisation.Junk_UserAssist_GroupName;

        internal static readonly IEnumerable<string> UserAssistGuids = new[]
        {
            //GUIDs for Windows XP
            "{75048700-EF1F-11D0-9888-006097DEACF9}",
            "{5E6AB780-7743-11CF-A12B-00AA004AE837}",
            //GUIDs for Windows 7
            "{CEBFF5CD-ACE2-4F4F-9178-9926F41749EA}",
            "{F4E57C4B-2036-45F0-A9AB-443BCFE33D9F}"
        };

        public void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
        }

        public IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong)
                yield break;

            foreach (var userAssistGuid in UserAssistGuids)
            {
                using (var key = RegistryTools.OpenRegistryKey(
                    $@"{SoftwareRegKeyScanner.KeyCu}\Microsoft\Windows\CurrentVersion\Explorer\UserAssist\{userAssistGuid}\Count"))
                {
                    if (key == null)
                        continue;

                    foreach (var junk in FindMatchingValues(target, key.Name, key.GetValueNames()))
                        yield return junk;
                }
            }
        }

        internal IEnumerable<IJunkResult> FindMatchingValues(ApplicationUninstallerEntry target, string keyName, IEnumerable<string> valueNames)
        {
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong)
                yield break;

            foreach (var valueName in valueNames)
            {
                // Convert the value name to a usable form
                var convertedName = Rot13(valueName);
                var guidEnd = convertedName.IndexOf('}') + 1;
                Guid g;
                if (guidEnd > 0 && GuidTools.GuidTryParse(convertedName.Substring(0, guidEnd), out g))
                    convertedName = KnownFolders.GetKnownFolderPath(g) + convertedName.Substring(guidEnd);

                // Check for matches
                if (PathTools.IsPathInsideInstallLocation(target.InstallLocation, convertedName))
                {
                    var junk = new RegistryValueJunk(keyName, valueName, target, this);
                    junk.DisplayValueName = convertedName;
                    junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
                    yield return junk;
                }
            }
        }

        internal static string Rot13(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            return new string(input.Select(x => x >= 'a' && x <= 'z'
                ? (char)((x - 'a' + 13) % 26 + 'a')
                : (x >= 'A' && x <= 'Z'
                    ? (char)((x - 'A' + 13) % 26 + 'A')
                    : x)).ToArray());
        }
    }
}