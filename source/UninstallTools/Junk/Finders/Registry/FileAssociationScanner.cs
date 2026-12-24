/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Klocman.Extensions;
using Klocman.Tools;
using Microsoft.Win32;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Registry
{
    /// <summary>
    /// Finds file association leftovers: program identifiers and "Applications" keys whose commands start
    /// a program inside the install location, and the "open with" values that point to them.
    /// </summary>
    public class FileAssociationScanner : JunkCreatorBase
    {
        private static readonly string[] ClassesKeys =
        {
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes"
        };

        private const string FileExtsKey = @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FileExts";

        /// <summary>
        /// Classes that Windows or several programs share. A program can put its own command into one of them,
        /// so the key is never offered for removal, whatever its commands point to.
        /// </summary>
        private static readonly HashSet<string> SharedClassNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "*", "AllFilesystemObjects", "AppID", "Applications", "CLSID", "Component Categories", "DesktopBackground",
            "Directory", "Drive", "Folder", "Interface", "LibraryFolder", "Local Settings", "MIME", "Network", "Printers",
            "SystemFileAssociations", "TypeLib", "Unknown", "WOW6432Node",
            "batfile", "cmdfile", "comfile", "dllfile", "exefile", "htmlfile", "inffile", "inifile", "lnkfile", "piffile",
            "regfile", "scrfile", "sysfile", "txtfile", "xmlfile",
            "file", "ftp", "http", "https", "mailto", "search", "search-ms"
        };

        private static readonly string[] SharedClassPrefixes = { "AppX", "Microsoft.", "Windows.", "ms-", "IE." };

        private Lazy<AssociationData> _data;

        public override string CategoryName => Localisation.Junk_FileAssociation_GroupName;

        public override void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
            base.Setup(allUninstallers);

            // The classes are read only when a target with a trusted install location is scanned
            _data = new Lazy<AssociationData>(ReadAssociationData);
        }

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            if (!CanScan(target))
                return [];

            var others = GetOtherUninstallers(target).ToList();
            return FindMatches(target, _data.Value,
                others.Select(x => x.InstallLocation).Where(x => !string.IsNullOrEmpty(x)),
                others.SelectMany(x => x.SortedExecutables ?? []).Select(GetFileNameSafe).Where(x => x != null));
        }

        private static bool CanScan(ApplicationUninstallerEntry target)
        {
            return target.GetInstallLocationTrust() == InstallLocationTrust.Strong
                   && !IsSystemLocation(target.InstallLocation, WindowsDirectory.Value);
        }

        private static readonly Lazy<string> WindowsDirectory = new(() => PathTools.GetWindowsDirectory().FullName);

        /// <summary>
        /// Check by the text of the path only. After an uninstall the install folder is normally gone,
        /// and a check that reads the attributes of a missing folder reports it as a system folder.
        /// </summary>
        internal static bool IsSystemLocation(string location, string windowsDirectory)
        {
            return string.IsNullOrWhiteSpace(location) || PathTools.IsDriveRoot(location)
                   || PathTools.IsPathAtOrInside(windowsDirectory, location);
        }

        /// <param name="otherInstallLocations">Install locations of the other applications. A program inside one of them is not a leftover of the target.</param>
        /// <param name="otherExecutableNames">File names of the executables of the other applications.</param>
        internal IEnumerable<IJunkResult> FindMatches(ApplicationUninstallerEntry target, AssociationData data,
            IEnumerable<string> otherInstallLocations, IEnumerable<string> otherExecutableNames)
        {
            var results = new List<IJunkResult>();
            if (!CanScan(target))
                return results;

            var otherLocations = otherInstallLocations.ToList();
            bool IsOwnedProgram(string path) =>
                PathTools.IsPathInsideInstallLocation(target.InstallLocation, path)
                && !otherLocations.Any(x => PathTools.IsPathInsideInstallLocation(x, path));

            // Every command of the class must start a program of the target. A class with a command of another program is shared.
            bool IsOwnedClass(AssociationClass classInfo) =>
                classInfo.CommandPaths.Count > 0 && classInfo.CommandPaths.All(IsOwnedProgram)
                && (classInfo.IsApplicationKey || !classInfo.IsComOrShellClass && !IsSharedClassName(classInfo.Name));

            foreach (var classInfo in data.Classes.Where(IsOwnedClass))
                results.Add(Explicit(new RegistryKeyJunk(classInfo.KeyPath, target, this)));

            // An open-with value holds only a name. The same name can exist in the other registry hive for another program,
            // so a name counts as owned only if every class with that name is owned.
            HashSet<string> GetOwnedNames(bool applicationKeys) =>
                data.Classes.Where(x => x.IsApplicationKey == applicationKeys)
                    .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                    .Where(group => group.All(IsOwnedClass))
                    .Select(group => group.Key)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var ownedProgIds = GetOwnedNames(false);
            var ownedExecutableNames = GetOwnedNames(true);

            foreach (var value in data.OpenWithProgIds)
            {
                if (ownedProgIds.Contains(value.ValueName))
                    results.Add(Explicit(new RegistryValueJunk(value.KeyPath, value.ValueName, target, this)));
            }

            // The list holds only a file name, so a name that another application also uses is left alone
            ownedExecutableNames.ExceptWith(otherExecutableNames);
            foreach (var value in data.OpenWithList)
            {
                if (!string.IsNullOrWhiteSpace(value.Data) && ownedExecutableNames.Contains(value.Data.Trim()))
                    results.Add(Explicit(new RegistryValueJunk(value.KeyPath, value.ValueName, target, this) { DisplayValueName = value.Data.Trim() }));
            }

            return results;
        }

        private static IJunkResult Explicit(IJunkResult junk)
        {
            junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            return junk;
        }

        internal static bool IsSharedClassName(string name)
        {
            return string.IsNullOrWhiteSpace(name) || name[0] == '.' || SharedClassNames.Contains(name)
                   || SharedClassPrefixes.Any(x => name.StartsWith(x, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Get the path of the program that a shell command starts. Returns null if the command has no full path.
        /// </summary>
        internal static string GetCommandPath(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) return null;

            try
            {
                var fileName = ProcessTools.SeparateArgsFromCommand(Environment.ExpandEnvironmentVariables(command)).FileName;
                fileName = fileName?.Trim().Trim('"').Trim();
                return !string.IsNullOrEmpty(fileName) && Path.IsPathFullyQualified(fileName) ? fileName : null;
            }
            catch (SystemException)
            {
                return null;
            }
        }

        private static string GetFileNameSafe(string path)
        {
            try
            {
                var name = Path.GetFileName(path);
                return string.IsNullOrEmpty(name) ? null : name;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static AssociationData ReadAssociationData()
        {
            var data = new AssociationData();

            try
            {
                foreach (var classesKeyPath in ClassesKeys)
                {
                    using var classesKey = RegistryTools.OpenRegistryKey(classesKeyPath, false, true);
                    if (classesKey == null) continue;

                    foreach (var className in classesKey.GetSubKeyNames())
                    {
                        if (className.Length > 0 && className[0] == '.')
                            Attempt(() => ReadValueNames(classesKey, className + @"\OpenWithProgids", data.OpenWithProgIds));
                        else if (!IsSharedClassName(className))
                            Attempt(() => ReadClass(classesKey, className, false, data.Classes));
                    }

                    using var applicationsKey = classesKey.OpenSubKey("Applications");
                    if (applicationsKey == null) continue;

                    foreach (var applicationName in applicationsKey.GetSubKeyNames())
                        Attempt(() => ReadClass(applicationsKey, applicationName, true, data.Classes));
                }

                using var fileExtsKey = RegistryTools.OpenRegistryKey(FileExtsKey, false, true);
                if (fileExtsKey != null)
                {
                    foreach (var extension in fileExtsKey.GetSubKeyNames())
                    {
                        Attempt(() => ReadValueNames(fileExtsKey, extension + @"\OpenWithProgids", data.OpenWithProgIds));
                        Attempt(() => ReadOpenWithList(fileExtsKey, extension + @"\OpenWithList", data.OpenWithList));
                    }
                }
            }
            catch (SystemException ex)
            {
                Trace.WriteLine("Unexpected error while scanning file associations, the results are not complete. Error: " + ex);
            }

            return data;
        }

        // One key that cannot be read must not stop the scan of the other keys
        private static void Attempt(Action action)
        {
            try
            {
                action();
            }
            catch (SystemException ex)
            {
                Trace.WriteLine("Failed to read a file association key: " + ex.Message);
            }
        }

        private static void ReadOpenWithList(RegistryKey parent, string subKeyPath, ICollection<AssociationValue> results)
        {
            using var key = parent.OpenSubKey(subKeyPath);
            if (key == null) return;

            foreach (var valueName in key.GetValueNames())
            {
                // The MRUList value holds the order of the other values, not a program name
                if (string.IsNullOrEmpty(valueName) || valueName.Equals("MRUList", StringComparison.OrdinalIgnoreCase)) continue;

                if (RegistryValueJunk.CanBackup(key.GetValueKind(valueName)) && key.GetValue(valueName) is string valueData)
                    results.Add(new AssociationValue(key.Name, valueName, valueData));
            }
        }

        private static void ReadValueNames(RegistryKey parent, string subKeyPath, ICollection<AssociationValue> results)
        {
            using var key = parent.OpenSubKey(subKeyPath);
            if (key == null) return;

            foreach (var valueName in key.GetValueNames())
            {
                // A value of a type that has no backup is not offered
                if (!string.IsNullOrEmpty(valueName) && RegistryValueJunk.CanBackup(key.GetValueKind(valueName)))
                    results.Add(new AssociationValue(key.Name, valueName, null));
            }
        }

        private static void ReadClass(RegistryKey parent, string className, bool isApplicationKey, ICollection<AssociationClass> results)
        {
            // A class without commands is recorded too: it shows that the name is in use and that this key is not owned
            var commands = new List<string>();
            using var shellKey = parent.OpenSubKey(className + @"\shell");
            foreach (var verb in shellKey?.GetSubKeyNames() ?? [])
            {
                using var commandKey = shellKey.OpenSubKey(verb + @"\command");
                var command = commandKey?.GetStringSafe(null);
                if (string.IsNullOrWhiteSpace(command)) continue;

                // A command without a full path keeps its text, so that it never counts as a program of the target
                commands.Add(GetCommandPath(command) ?? command);
            }

            bool HasSubKey(string name)
            {
                using var key = parent.OpenSubKey(className + @"\" + name);
                return key != null;
            }

            results.Add(new AssociationClass(parent.Name + @"\" + className, className, isApplicationKey, commands,
                !isApplicationKey && commands.Count > 0 && (HasSubKey("CLSID") || HasSubKey("ShellEx"))));
        }

        internal sealed class AssociationData
        {
            public List<AssociationClass> Classes { get; } = new();

            /// <summary>Values of "OpenWithProgids" keys. The value name is a program identifier.</summary>
            public List<AssociationValue> OpenWithProgIds { get; } = new();

            /// <summary>Values of "OpenWithList" keys. The value data is the file name of a program.</summary>
            public List<AssociationValue> OpenWithList { get; } = new();
        }

        /// <param name="KeyPath">Full path of the class key.</param>
        /// <param name="Name">Name of the class key: a program identifier, or the file name of a program for an "Applications" key.</param>
        /// <param name="IsApplicationKey">The key is a subkey of "Applications".</param>
        /// <param name="CommandPaths">Programs that the shell commands of the class start. Empty for a class without commands.</param>
        /// <param name="IsComOrShellClass">The class has a CLSID or ShellEx subkey. The COM scanner handles such classes.</param>
        internal sealed record AssociationClass(string KeyPath, string Name, bool IsApplicationKey, IReadOnlyList<string> CommandPaths, bool IsComOrShellClass);

        internal sealed record AssociationValue(string KeyPath, string ValueName, string Data);
    }
}
