/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    /// Finds context menu commands that a program added to a class that Windows and other programs share
    /// ("*", "Directory", "Drive" and so on): a verb key below "shell" whose commands all start a program
    /// inside the install location. Only the verb key is offered, never the shared class.
    /// </summary>
    public class ShellVerbScanner : JunkCreatorBase
    {
        private static readonly string[] ClassesKeys =
        {
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes"
        };

        /// <summary>
        /// Keys whose "shell" subkey holds the context menu commands of files, folders, drives and the desktop.
        /// </summary>
        internal static readonly string[] SharedShellParents =
        {
            "*", "AllFilesystemObjects", "Directory", @"Directory\Background", "Drive", "Folder",
            "DesktopBackground", "LibraryFolder", @"LibraryFolder\Background"
        };

        /// <summary>
        /// Verbs that Windows defines. A program can replace the command of one of them, and the key is
        /// then not a leftover of that program alone, so these are never offered.
        /// </summary>
        private static readonly HashSet<string> StandardVerbNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "open", "opennewwindow", "opennewprocess", "opennewtab", "explore", "find", "edit", "print", "printto",
            "properties", "runas", "runasuser", "cmd", "powershell"
        };

        private Lazy<List<ShellVerb>> _verbs;

        public override string CategoryName => Localisation.Junk_FileAssociation_GroupName;

        public override void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
            base.Setup(allUninstallers);

            // The verbs are read only when a target with a trusted install location is scanned
            _verbs = new Lazy<List<ShellVerb>>(ReadVerbs);
        }

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            if (!CanScan(target))
                return [];

            return FindMatches(target, _verbs.Value, GetOtherInstallLocations(target));
        }

        private static readonly Lazy<string> WindowsDirectory = new(() => PathTools.GetWindowsDirectory().FullName);

        private static bool CanScan(ApplicationUninstallerEntry target)
        {
            return target.GetInstallLocationTrust() == InstallLocationTrust.Strong
                   && !FileAssociationScanner.IsSystemLocation(target.InstallLocation, WindowsDirectory.Value);
        }

        /// <param name="otherInstallLocations">Install locations of the other applications. A program inside one of them is not a leftover of the target.</param>
        internal IEnumerable<IJunkResult> FindMatches(ApplicationUninstallerEntry target, IEnumerable<ShellVerb> verbs,
            IEnumerable<string> otherInstallLocations)
        {
            var results = new List<IJunkResult>();
            if (!CanScan(target))
                return results;

            var otherLocations = otherInstallLocations.ToList();
            bool IsOwnedProgram(string path) =>
                PathTools.IsPathInsideInstallLocation(target.InstallLocation, path)
                && !otherLocations.Any(x => PathTools.IsPathInsideInstallLocation(x, path));

            foreach (var verb in verbs)
            {
                // Every command of the verb must start a program of the target. A verb with a command of another program is shared.
                if (IsStandardVerbName(verb.Name) || verb.CommandPaths.Count == 0 || !verb.CommandPaths.All(IsOwnedProgram))
                    continue;

                var junk = new RegistryKeyJunk(verb.KeyPath, target, this);
                junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
                results.Add(junk);
            }

            return results;
        }

        internal static bool IsStandardVerbName(string name)
        {
            return string.IsNullOrWhiteSpace(name) || StandardVerbNames.Contains(name.Trim());
        }

        private static List<ShellVerb> ReadVerbs()
        {
            var verbs = new List<ShellVerb>();

            try
            {
                foreach (var classesKeyPath in ClassesKeys)
                {
                    using var classesKey = RegistryTools.OpenRegistryKey(classesKeyPath, false, true);
                    if (classesKey == null) continue;

                    foreach (var parentName in SharedShellParents)
                    {
                        try
                        {
                            ReadShellKey(classesKey, parentName + @"\shell", verbs);
                        }
                        catch (SystemException ex)
                        {
                            // One key that cannot be read must not stop the scan of the other keys
                            Trace.WriteLine("Failed to read a context menu key: " + ex.Message);
                        }
                    }
                }
            }
            catch (SystemException ex)
            {
                Trace.WriteLine("Unexpected error while scanning context menu commands, the results are not complete. Error: " + ex);
            }

            return verbs;
        }

        private static void ReadShellKey(RegistryKey classesKey, string shellKeyPath, ICollection<ShellVerb> results)
        {
            using var shellKey = classesKey.OpenSubKey(shellKeyPath);
            if (shellKey == null) return;

            foreach (var verbName in shellKey.GetSubKeyNames())
            {
                using var verbKey = shellKey.OpenSubKey(verbName);
                if (verbKey == null) continue;

                var commands = new List<string>();
                AddCommand(verbKey, commands);

                // A cascading menu keeps the commands of its items one level down
                using (var subShellKey = verbKey.OpenSubKey("shell"))
                {
                    foreach (var itemName in subShellKey?.GetSubKeyNames() ?? [])
                    {
                        using var itemKey = subShellKey.OpenSubKey(itemName);
                        if (itemKey == null) continue;

                        var before = commands.Count;
                        AddCommand(itemKey, commands);
                        // An item that starts nothing by a command line is run by a handler that is not checked
                        // here, so the text of its key stands in and the verb never counts as owned
                        if (commands.Count == before)
                            commands.Add(itemKey.Name);
                    }
                }

                results.Add(new ShellVerb(verbKey.Name, verbName, commands));
            }
        }

        private static void AddCommand(RegistryKey verbKey, ICollection<string> commands)
        {
            using var commandKey = verbKey.OpenSubKey("command");
            var command = commandKey?.GetStringSafe(null);
            if (string.IsNullOrWhiteSpace(command)) return;

            // A command without a full path keeps its text, so that it never counts as a program of the target
            commands.Add(FileAssociationScanner.GetCommandPath(command) ?? command);
        }

        /// <param name="KeyPath">Full path of the verb key, for example "HKEY_CURRENT_USER\SOFTWARE\Classes\*\shell\Example".</param>
        /// <param name="Name">Name of the verb key.</param>
        /// <param name="CommandPaths">Programs that the commands of the verb start. Empty for a verb without a command line.</param>
        internal sealed record ShellVerb(string KeyPath, string Name, IReadOnlyList<string> CommandPaths);
    }
}
