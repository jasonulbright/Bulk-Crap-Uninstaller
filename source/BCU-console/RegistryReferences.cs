using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace BCU_console
{
    /// <summary>
    ///     The folders that the registry points into. A folder that a registry value names, or that holds a
    ///     path that a value names, is in use by something, so it is not an orphan.
    /// </summary>
    internal sealed class RegistryReferences
    {
        private const int MaxDepth = 4;

        // A path runs up to a character that can not be in a path, or up to the next drive path, so that
        // "C:\A\a.exe C:\B\b.exe" gives two paths. Both kinds of slash are accepted.
        private static readonly Regex PathPattern = new(@"[A-Za-z]:[\\/][^""|;*?<>\r\n]*?(?=[A-Za-z]:[\\/]|[""|;*?<>\r\n]|$)", RegexOptions.Compiled);

        private readonly HashSet<string> _folders = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Supplies every text value of the registry that can hold a path. Replaced by fakes in tests.</summary>
        public static Func<IEnumerable<string>> ValueSource { get; set; } = () => ReadValues(RegistryNode.Open);

        private static RegistryReferences _cached;

        /// <summary>The index of the current run: built by one pass over the registry, then reused.</summary>
        public static RegistryReferences Current => _cached ??= new RegistryReferences(ValueSource());

        public static void ResetCache() => _cached = null;

        public RegistryReferences(IEnumerable<string> values)
        {
            foreach (var value in values)
            {
                if (string.IsNullOrWhiteSpace(value))
                    continue;

                string expanded;
                try { expanded = Environment.ExpandEnvironmentVariables(value); }
                catch (ArgumentException) { expanded = value; }

                foreach (Match match in PathPattern.Matches(expanded))
                    AddWithParents(match.Value.Replace('/', '\\'));
            }
        }

        private void AddWithParents(string text)
        {
            var path = text.Trim().TrimEnd('\\', '/', ' ');
            while (path.Length > 3)
            {
                if (!_folders.Add(path))
                    return;
                var cut = path.LastIndexOf('\\');
                if (cut <= 2)
                    return;
                path = path.Substring(0, cut);
            }
        }

        /// <summary>True when a value names this folder, or a file or folder below it. Whole path segments only.</summary>
        public bool IsReferenced(string folder)
        {
            var path = folder?.Trim().TrimEnd('\\', '/', ' ');
            return !string.IsNullOrEmpty(path) && _folders.Contains(path);
        }

        /// <summary>One registry key. Real keys are wrapped by <see cref="RegistryNode" />, tests supply fakes.</summary>
        internal interface IRegistryNode : IDisposable
        {
            string[] GetSubKeyNames();

            /// <summary>Opens a child key, or returns null when it is missing or can not be read.</summary>
            IRegistryNode OpenSubKey(string name);

            /// <summary>The text values of the key as (name, text) pairs. A multi-string value gives one pair per line.</summary>
            IEnumerable<(string Name, string Text)> GetTextValues();
        }

        /// <summary>
        ///     One bounded pass: the general walk of the software hives, then the places that hold a path below the
        ///     depth of that walk or outside of it: service images, shell commands of file types and application paths.
        /// </summary>
        /// <param name="open">Opens a key of a hive (HKLM when the flag is true, otherwise HKCU), or returns null.</param>
        internal static IEnumerable<string> ReadValues(Func<bool, string, IRegistryNode> open)
        {
            var roots = new (bool Machine, string Path, string Skip)[]
            {
                (true, "SOFTWARE", "WOW6432Node"),
                (true, @"SOFTWARE\WOW6432Node", null),
                (false, "SOFTWARE", null)
            };
            foreach (var (machine, path, skip) in roots)
            {
                using var root = open(machine, path);
                if (root == null)
                    continue;
                foreach (var value in Walk(root, 0, skip))
                    yield return value;
            }

            foreach (var value in ReadServiceImages(open))
                yield return value;

            foreach (var classes in new[] { (true, @"SOFTWARE\Classes"), (true, @"SOFTWARE\WOW6432Node\Classes"), (false, @"SOFTWARE\Classes") })
                foreach (var value in ReadShellCommands(open, classes.Item1, classes.Item2))
                    yield return value;

            foreach (var appPaths in new[] { (true, AppPathsKey), (true, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths"), (false, AppPathsKey) })
                foreach (var value in ReadAppPaths(open, appPaths.Item1, appPaths.Item2))
                    yield return value;
        }

        private const string AppPathsKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths";

        /// <summary>The ImagePath of every service: the folder of a service executable or driver is in use.</summary>
        private static IEnumerable<string> ReadServiceImages(Func<bool, string, IRegistryNode> open)
        {
            using var services = open(true, @"SYSTEM\CurrentControlSet\Services");
            if (services == null)
                yield break;
            foreach (var name in services.GetSubKeyNames())
            {
                using var service = services.OpenSubKey(name);
                if (service == null)
                    continue;
                foreach (var (valueName, text) in service.GetTextValues())
                    if (valueName.Equals("ImagePath", StringComparison.OrdinalIgnoreCase))
                        yield return text;
            }
        }

        /// <summary>The default value of Classes\&lt;progid&gt;\shell\&lt;verb&gt;\command of every file type.</summary>
        private static IEnumerable<string> ReadShellCommands(Func<bool, string, IRegistryNode> open, bool machine, string path)
        {
            using var classes = open(machine, path);
            if (classes == null)
                yield break;
            foreach (var progId in classes.GetSubKeyNames())
            {
                using var progKey = classes.OpenSubKey(progId);
                using var shell = progKey?.OpenSubKey("shell");
                if (shell == null)
                    continue;
                foreach (var verb in shell.GetSubKeyNames())
                {
                    using var verbKey = shell.OpenSubKey(verb);
                    using var command = verbKey?.OpenSubKey("command");
                    if (command == null)
                        continue;
                    foreach (var (valueName, text) in command.GetTextValues())
                        if (valueName.Length == 0)
                            yield return text;
                }
            }
        }

        /// <summary>The default value and the Path value of every App Paths entry.</summary>
        private static IEnumerable<string> ReadAppPaths(Func<bool, string, IRegistryNode> open, bool machine, string path)
        {
            using var appPaths = open(machine, path);
            if (appPaths == null)
                yield break;
            foreach (var exe in appPaths.GetSubKeyNames())
            {
                using var key = appPaths.OpenSubKey(exe);
                if (key == null)
                    continue;
                foreach (var (valueName, text) in key.GetTextValues())
                    if (valueName.Length == 0 || valueName.Equals("Path", StringComparison.OrdinalIgnoreCase))
                        yield return text;
            }
        }

        private static IEnumerable<string> Walk(IRegistryNode key, int depth, string skipChild)
        {
            foreach (var (_, text) in key.GetTextValues())
                yield return text;

            if (depth >= MaxDepth)
                yield break;

            string[] children;
            try { children = key.GetSubKeyNames(); }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { yield break; }

            foreach (var child in children)
            {
                if (skipChild != null && child.Equals(skipChild, StringComparison.OrdinalIgnoreCase))
                    continue;
                using var sub = key.OpenSubKey(child);
                if (sub == null)
                    continue;
                foreach (var value in Walk(sub, depth + 1, null))
                    yield return value;
            }
        }

        private sealed class RegistryNode : IRegistryNode
        {
            private readonly RegistryKey _key;

            private RegistryNode(RegistryKey key) => _key = key;

            public static IRegistryNode Open(bool machine, string path)
            {
                try
                {
                    var key = (machine ? Registry.LocalMachine : Registry.CurrentUser).OpenSubKey(path);
                    return key == null ? null : new RegistryNode(key);
                }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { return null; }
            }

            public string[] GetSubKeyNames()
            {
                try { return _key.GetSubKeyNames(); }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { return Array.Empty<string>(); }
            }

            public IRegistryNode OpenSubKey(string name)
            {
                try
                {
                    var key = _key.OpenSubKey(name);
                    return key == null ? null : new RegistryNode(key);
                }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { return null; }
            }

            public IEnumerable<(string Name, string Text)> GetTextValues()
            {
                var result = new List<(string Name, string Text)>();
                string[] valueNames;
                try { valueNames = _key.GetValueNames(); }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { return result; }

                foreach (var name in valueNames)
                {
                    object data;
                    try
                    {
                        var kind = _key.GetValueKind(name);
                        if (kind is not (RegistryValueKind.String or RegistryValueKind.ExpandString or RegistryValueKind.MultiString))
                            continue;
                        data = _key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    }
                    catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { continue; }

                    if (data is string text)
                        result.Add((name, text));
                    else if (data is string[] many)
                        result.AddRange(many.Select(item => (name, item)));
                }

                return result;
            }

            public void Dispose() => _key.Dispose();
        }
    }
}
