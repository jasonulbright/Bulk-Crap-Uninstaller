/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using Klocman.Extensions;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Registry
{
    public class DebugTracingScanner : IJunkCreator
    {
        private const string TracingKeyPath = @"SOFTWARE\Microsoft\Tracing";

        private readonly Func<bool, Microsoft.Win32.RegistryKey> _openTracingKey;

        public DebugTracingScanner() : this(writable => Microsoft.Win32.Registry.LocalMachine.OpenSubKey(TracingKeyPath, writable))
        {
        }

        /// <param name="openTracingKey">Opens the tracing key, with write access if the argument is true. Replaced by tests.</param>
        internal DebugTracingScanner(Func<bool, Microsoft.Win32.RegistryKey> openTracingKey)
        {
            _openTracingKey = openTracingKey;
        }

        public void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
        }

        public IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            var returnList = new List<IJunkResult>();

            // The match is made by executable names, which are only reliable when the location belongs to this application alone
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong)
                return returnList;

            if (!HasUsableLocation(target))
                return returnList;

            try
            {
                // The key is only read here. Deleting a result opens its parent key for writing at that time.
                using (var key = _openTracingKey(false))
                {
                    if (key != null && target.SortedExecutables != null)
                    {
                        var exeNames = target.SortedExecutables.Select(Path.GetFileNameWithoutExtension).ToList();

                        foreach (var keyName in SelectMatchingSubKeys(exeNames, key.GetSubKeyNames()))
                        {
                            var junk = new RegistryKeyJunk(Path.Combine(key.Name, keyName), target, this);
                            junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
                            returnList.Add(junk);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (ex is UnauthorizedAccessException || ex is SecurityException || ex is IOException)
                    Trace.WriteLine(ex);
                else
                    throw;
            }

            return returnList;
        }

        /// <summary>
        /// Select the RASAPI32 and RASMANCS tracing keys named after one of the executables, by the whole name.
        /// </summary>
        internal static IEnumerable<string> SelectMatchingSubKeys(IEnumerable<string> executableNames, IEnumerable<string> subKeyNames)
        {
            // "Update" is the program of every Squirrel application, so its keys are not tied to one of them
            var names = executableNames.Where(x => !string.IsNullOrEmpty(x) && !ConfidenceGenerators.IsGenericName(x)).ToList();
            return subKeyNames
                .Where(x => x.EndsWith("_RASAPI32") || x.EndsWith("_RASMANCS"))
                .Where(x => names.Contains(x.Substring(0, x.LastIndexOf('_')), StringComparison.InvariantCultureIgnoreCase))
                .ToList();
        }

        /// <summary>
        /// The location must be a folder below a drive or share root.
        /// </summary>
        internal static bool HasUsableLocation(ApplicationUninstallerEntry target)
        {
            return Klocman.Tools.PathTools.IsUsableInstallLocation(target.InstallLocation);
        }

        public string CategoryName => Localisation.Junk_DebugTracing_GroupName;
    }
}