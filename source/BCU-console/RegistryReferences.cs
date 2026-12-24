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
        public static Func<IEnumerable<string>> ValueSource { get; set; } = ReadRegistryValues;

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

        private static IEnumerable<string> ReadRegistryValues()
        {
            var roots = new (RegistryKey Hive, string Path, string Skip)[]
            {
                (Registry.LocalMachine, "SOFTWARE", "WOW6432Node"),
                (Registry.LocalMachine, @"SOFTWARE\WOW6432Node", null),
                (Registry.CurrentUser, "SOFTWARE", null)
            };
            foreach (var (hive, path, skip) in roots)
            {
                RegistryKey root;
                try { root = hive.OpenSubKey(path); }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { continue; }
                if (root == null)
                    continue;
                using (root)
                {
                    foreach (var value in Walk(root, 0, skip))
                        yield return value;
                }
            }
        }

        private static IEnumerable<string> Walk(RegistryKey key, int depth, string skipChild)
        {
            string[] valueNames;
            try { valueNames = key.GetValueNames(); }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { valueNames = Array.Empty<string>(); }

            foreach (var name in valueNames)
            {
                object data;
                RegistryValueKind kind;
                try
                {
                    kind = key.GetValueKind(name);
                    if (kind is not (RegistryValueKind.String or RegistryValueKind.ExpandString or RegistryValueKind.MultiString))
                        continue;
                    data = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { continue; }

                if (data is string text)
                    yield return text;
                else if (data is string[] many)
                    foreach (var item in many)
                        yield return item;
            }

            if (depth >= MaxDepth)
                yield break;

            string[] children;
            try { children = key.GetSubKeyNames(); }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { yield break; }

            foreach (var child in children)
            {
                if (skipChild != null && child.Equals(skipChild, StringComparison.OrdinalIgnoreCase))
                    continue;
                RegistryKey sub;
                try { sub = key.OpenSubKey(child); }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { continue; }
                if (sub == null)
                    continue;
                using (sub)
                {
                    foreach (var value in Walk(sub, depth + 1, null))
                        yield return value;
                }
            }
        }
    }
}
