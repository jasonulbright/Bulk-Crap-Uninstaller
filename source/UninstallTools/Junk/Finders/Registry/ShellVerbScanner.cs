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
            return ReadVerbs(path =>
            {
                var key = RegistryTools.OpenRegistryKey(path, false, true);
                return key == null ? null : new RegistryShellKeyNode(key);
            });
        }

        /// <param name="openClassesKey">Opens a classes key by its full path. Returns null when the key does not exist.</param>
        internal static List<ShellVerb> ReadVerbs(Func<string, IShellKeyNode> openClassesKey)
        {
            var verbs = new List<ShellVerb>();

            try
            {
                foreach (var classesKeyPath in ClassesKeys)
                {
                    using var classesKey = openClassesKey(classesKeyPath);
                    if (classesKey == null) continue;

                    foreach (var parentName in SharedShellParents)
                    {
                        try
                        {
                            using var shellKey = classesKey.OpenSubKey(parentName + @"\shell");
                            if (shellKey == null) continue;

                            verbs.AddRange(ReadItems(shellKey, 0).Select(ToVerb));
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

        /// <summary>
        /// Read the keys below a "shell" key with their commands and the items of their cascading menus.
        /// </summary>
        private static List<ShellVerbNode> ReadItems(IShellKeyNode shellKey, int depth)
        {
            var items = new List<ShellVerbNode>();

            foreach (var itemName in shellKey.GetSubKeyNames())
            {
                using var itemKey = shellKey.OpenSubKey(itemName);
                if (itemKey == null) continue;

                string command;
                using (var commandKey = itemKey.OpenSubKey("command"))
                    command = commandKey?.GetDefaultString();

                List<ShellVerbNode> children = [];
                var isComplete = true;
                using (var subShellKey = itemKey.OpenSubKey("shell"))
                {
                    if (subShellKey != null)
                    {
                        if (depth < MaxCascadeDepth)
                            children = ReadItems(subShellKey, depth + 1);
                        else
                            isComplete = false;
                    }
                }

                items.Add(new ShellVerbNode(itemKey.Name, itemName, command, children, isComplete));
            }

            return items;
        }

        /// <summary>Cascading menus below this number of levels are not read, and their verb is never offered.</summary>
        internal const int MaxCascadeDepth = 4;

        /// <summary>
        /// Collect the commands of a verb and of every item of its cascading menus, at all levels.
        /// </summary>
        internal static ShellVerb ToVerb(ShellVerbNode verb)
        {
            var commands = new List<string>();
            CollectCommands(verb, commands);
            return new ShellVerb(verb.KeyPath, verb.Name, commands);
        }

        private static void CollectCommands(ShellVerbNode node, ICollection<string> commands)
        {
            AddCommand(node, commands);

            // The text of the key stands in for a menu that was not read, so that the verb never counts as owned
            if (!node.IsComplete)
                commands.Add(node.KeyPath);

            foreach (var item in node.Items)
            {
                var before = commands.Count;
                CollectCommands(item, commands);
                // An item that starts nothing by a command line is run by a handler that is not checked
                // here, so the text of its key stands in and the verb never counts as owned
                if (commands.Count == before)
                    commands.Add(item.KeyPath);
            }
        }

        private static void AddCommand(ShellVerbNode node, ICollection<string> commands)
        {
            if (string.IsNullOrWhiteSpace(node.Command)) return;

            // A command without a full path keeps its text, so that it never counts as a program of the target
            commands.Add(FileAssociationScanner.GetCommandPath(node.Command) ?? node.Command);
        }

        /// <summary>The part of a registry key that the scanner reads. Tests supply keys built in code.</summary>
        internal interface IShellKeyNode : IDisposable
        {
            /// <summary>Full path of the key.</summary>
            string Name { get; }

            IEnumerable<string> GetSubKeyNames();

            /// <summary>Returns null when the subkey does not exist.</summary>
            IShellKeyNode OpenSubKey(string path);

            /// <summary>Text of the default value, or null.</summary>
            string GetDefaultString();
        }

        private sealed class RegistryShellKeyNode : IShellKeyNode
        {
            private readonly RegistryKey _key;

            public RegistryShellKeyNode(RegistryKey key) => _key = key;

            public string Name => _key.Name;

            public IEnumerable<string> GetSubKeyNames() => _key.GetSubKeyNames();

            public IShellKeyNode OpenSubKey(string path)
            {
                var subKey = _key.OpenSubKey(path);
                return subKey == null ? null : new RegistryShellKeyNode(subKey);
            }

            public string GetDefaultString() => _key.GetStringSafe(null);

            public void Dispose() => _key.Dispose();
        }

        /// <param name="KeyPath">Full path of the key.</param>
        /// <param name="Name">Name of the key.</param>
        /// <param name="Command">Default value of the "command" subkey, or null.</param>
        /// <param name="Items">Keys below the "shell" subkey: the items of a cascading menu.</param>
        /// <param name="IsComplete">False when the key has a cascading menu that was not read.</param>
        internal sealed record ShellVerbNode(string KeyPath, string Name, string Command, IReadOnlyList<ShellVerbNode> Items, bool IsComplete);

        /// <param name="KeyPath">Full path of the verb key, for example "HKEY_CURRENT_USER\SOFTWARE\Classes\*\shell\Example".</param>
        /// <param name="Name">Name of the verb key.</param>
        /// <param name="CommandPaths">Programs that the commands of the verb start. Empty for a verb without a command line.</param>
        internal sealed record ShellVerb(string KeyPath, string Name, IReadOnlyList<string> CommandPaths);
    }
}
