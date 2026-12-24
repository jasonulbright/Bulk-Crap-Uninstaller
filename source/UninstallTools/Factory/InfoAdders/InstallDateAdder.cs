/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;

namespace UninstallTools.Factory.InfoAdders
{
    public class InstallDateAdder : IMissingInfoAdder
    {
        public void AddMissingInformation(ApplicationUninstallerEntry target)
        {
            AddMissingInformation(target, UninstallToolsGlobalConfig.AssemblyLocation);
        }

        internal static void AddMissingInformation(ApplicationUninstallerEntry target, string helperDirectory)
        {
            try
            {
                if (IsBundledHelper(target.UninstallerFullFilename, helperDirectory))
                {
                    // The creation time of a helper program shipped with BCU says nothing about the application
                    if (Directory.Exists(target.InstallLocation))
                        target.InstallDate = Directory.GetCreationTime(target.InstallLocation);
                }
                else if (File.Exists(target.UninstallerFullFilename))
                    target.InstallDate = File.GetCreationTime(target.UninstallerFullFilename);
                else if (Directory.Exists(target.InstallLocation))
                    target.InstallDate = Directory.GetLastWriteTime(target.InstallLocation);
            }
            catch
            {
                target.InstallDate = DateTime.MinValue;
            }
        }

        private static bool IsBundledHelper(string filename, string helperDirectory)
        {
            if (string.IsNullOrEmpty(filename) || string.IsNullOrEmpty(helperDirectory))
                return false;

            var directory = Path.GetDirectoryName(filename);
            return !string.IsNullOrEmpty(directory) && string.Equals(
                directory.TrimEnd('\\', '/'), helperDirectory.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
        }

        public string[] RequiredValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.InstallLocation),
            nameof(ApplicationUninstallerEntry.UninstallerFullFilename)
        };
        public bool RequiresAllValues { get; } = false;
        public bool AlwaysRun { get; } = false;

        public string[] CanProduceValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.InstallDate)
        };

        public InfoAdderPriority Priority { get; } = InfoAdderPriority.RunLast;
    }
}