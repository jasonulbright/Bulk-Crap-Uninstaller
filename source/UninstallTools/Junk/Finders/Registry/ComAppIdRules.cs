/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Klocman.Tools;

namespace UninstallTools.Junk.Finders.Registry
{
    /// <summary>
    /// One key below "AppID" in a classes key, read as plain data. The registry is not opened by the rules.
    /// </summary>
    internal sealed class ComAppIdEntry
    {
        /// <summary>The classes key that holds the AppID key, for example HKEY_LOCAL_MACHINE\SOFTWARE\Classes.</summary>
        public string ClassesKeyPath;

        /// <summary>The name of the key: a GUID in braces, or the file name of a program.</summary>
        public string Name;

        /// <summary>The value "DllSurrogate". Empty means the default surrogate of Windows.</summary>
        public string DllSurrogate;

        /// <summary>The value "LocalService": the name of a service.</summary>
        public string LocalService;

        public string ServiceParameters;
        public string RunAs;

        /// <summary>The value "AppID" of a key that is named after a program: the GUID of the AppID that holds its settings.</summary>
        public string LinkedAppId;

        public string FullKeyPath => ClassesKeyPath + @"\AppID\" + Name;

        public bool IsGuidName => ComAppIdRules.IsGuidName(Name);
        public bool IsExecutableName => ComAppIdRules.IsExecutableName(Name);
    }

    /// <summary>
    /// One class below "CLSID" in a classes key, read as plain data.
    /// </summary>
    internal sealed class ComClassReference
    {
        public string ClassesKeyPath;
        public string Guid;

        /// <summary>The value "AppID" of the class. Null or empty if the class has none.</summary>
        public string AppId;

        /// <summary>The default values of the server keys of the class, as they are in the registry.</summary>
        public List<string> ServerValues = new();

        /// <summary>The default values of LocalServer32 and LocalServer, the keys that name a program.</summary>
        public List<string> ProgramValues = new();
    }

    /// <summary>
    /// What the registry holds about COM classes, in a form that the rules can search. Built once per scan.
    /// </summary>
    internal sealed class ComAppIdIndex
    {
        private readonly Dictionary<string, List<ComClassReference>> _classesByAppId = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<string>> _programPathsByFileName = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<ComAppIdEntry>> _linksByGuid = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _overflowFileNames = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Most paths that are kept for one file name. A name that exceeds it counts as used by a foreign program.</summary>
        internal const int MaxPathsPerFileName = 64;

        /// <summary>
        /// True if a part of the registry could not be read. The index may then miss a class or a key that uses an AppID, so the rules keep every key.
        /// </summary>
        public bool IsIncomplete { get; }

        /// <param name="classes">The classes that name an AppID or start a program.</param>
        /// <param name="appIds">The keys that can be offered for deletion.</param>
        /// <param name="allAppIdKeys">Every key below AppID, with any name. They are read for the AppID value that links them to a key
        /// that can be offered. If it is null, the keys of <paramref name="appIds"/> are used.</param>
        /// <param name="isIncomplete">A part of the registry could not be read.</param>
        public ComAppIdIndex(IEnumerable<ComClassReference> classes, IEnumerable<ComAppIdEntry> appIds,
            IEnumerable<ComAppIdEntry> allAppIdKeys = null, bool isIncomplete = false)
        {
            IsIncomplete = isIncomplete;

            foreach (var reference in classes)
            {
                var appId = ComAppIdRules.NormalizeGuid(reference.AppId);
                if (!string.IsNullOrEmpty(appId))
                {
                    if (!_classesByAppId.TryGetValue(appId, out var list))
                        _classesByAppId[appId] = list = new List<ComClassReference>();
                    list.Add(reference);
                }

                foreach (var value in reference.ProgramValues)
                {
                    var path = ComAppIdRules.ParseServerValue(value);
                    var fileName = path == null ? null : Path.GetFileName(path);
                    if (string.IsNullOrEmpty(fileName)) continue;

                    if (!_programPathsByFileName.TryGetValue(fileName, out var paths))
                        _programPathsByFileName[fileName] = paths = new List<string>();
                    if (paths.Count < MaxPathsPerFileName)
                        paths.Add(path);
                    else
                        _overflowFileNames.Add(fileName);
                }
            }

            foreach (var entry in allAppIdKeys ?? appIds)
            {
                var linked = ComAppIdRules.NormalizeGuid(entry.LinkedAppId);
                if (string.IsNullOrEmpty(linked)) continue;
                if (!_linksByGuid.TryGetValue(linked, out var links))
                    _linksByGuid[linked] = links = new List<ComAppIdEntry>();
                links.Add(entry);
            }
        }

        /// <summary>The classes of every classes key (both views of the registry, machine and user) that name the AppID.</summary>
        public IReadOnlyList<ComClassReference> ClassesOf(string appIdGuid) =>
            _classesByAppId.TryGetValue(ComAppIdRules.NormalizeGuid(appIdGuid) ?? string.Empty, out var list) ? list : Array.Empty<ComClassReference>();

        /// <summary>The keys below AppID, with any name, whose value "AppID" names the AppID.</summary>
        public IReadOnlyList<ComAppIdEntry> KeysLinkedTo(string appIdGuid) =>
            _linksByGuid.TryGetValue(ComAppIdRules.NormalizeGuid(appIdGuid) ?? string.Empty, out var list) ? list : Array.Empty<ComAppIdEntry>();

        /// <summary>The full paths of the servers (LocalServer32) of every class that start a program with this file name.</summary>
        public IReadOnlyList<string> ProgramPathsOf(string fileName) =>
            _programPathsByFileName.TryGetValue(fileName, out var list) ? list : Array.Empty<string>();

        public bool HasTooManyPaths(string fileName) => _overflowFileNames.Contains(fileName);
    }

    /// <summary>
    /// The result of the rules for one AppID key.
    /// </summary>
    internal sealed class ComAppIdVerdict
    {
        public bool IsLeftover;

        /// <summary>Why the key is, or is not, a leftover. For traces and tests.</summary>
        public string Reason;

        /// <summary>The key is named after a program and only the file name of the program ties it to the application.</summary>
        public bool ByFileNameOnly;

        public static ComAppIdVerdict Leftover(string reason, bool byFileNameOnly = false) =>
            new() { IsLeftover = true, Reason = reason, ByFileNameOnly = byFileNameOnly };

        public static ComAppIdVerdict Keep(string reason) => new() { IsLeftover = false, Reason = reason };
    }

    /// <summary>
    /// Decides which AppID keys are leftovers of a removed application.
    ///
    /// An AppID holds the DCOM settings of one or more classes, and the classes of several programs can name the same
    /// AppID. The key is a leftover only when nothing outside the install location of the application still uses it:
    /// every class that names it has its servers inside the install location, or no class names it and the key itself
    /// points into the install location. Any class that cannot be tied to the application keeps the key.
    /// </summary>
    internal static class ComAppIdRules
    {
        private static readonly Regex GuidName = new(
            @"^\{[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}\}$", RegexOptions.CultureInvariant);

        private static readonly Regex ProgramPart = new(
            @"^(.+?\.(?:exe|dll|ocx|cpl|scr|com|bat|cmd))(?:\s|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Characters that never belong to a file name. A key name that has one is not the name of a program.</summary>
        private static readonly char[] InvalidNameChars = "\\/:*?\"<>|".ToCharArray();

        public static bool IsGuidName(string name) => name != null && GuidName.IsMatch(name);

        /// <summary>
        /// The GUID in braces for a value that holds a GUID with or without braces. Any other value is only trimmed. Null for an empty value.
        /// </summary>
        public static string NormalizeGuid(string value)
        {
            var text = value?.Trim();
            if (string.IsNullOrEmpty(text)) return null;
            if (!text.StartsWith('{') && Guid.TryParseExact(text, "D", out var guid))
                return guid.ToString("B");
            return text;
        }

        /// <summary>
        /// True for a key name that is the file name of a program. The name is used to build a registry path, so a name that the
        /// registry tools would shorten (a trailing space) or that is not a plain file name is refused.
        /// </summary>
        public static bool IsExecutableName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 255) return false;
            if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || name.Length <= 4) return false;
            if (name.IndexOfAny(InvalidNameChars) >= 0 || name.Any(char.IsControl)) return false;
            if (char.IsWhiteSpace(name[0]) || char.IsWhiteSpace(name[name.Length - 1])) return false;
            return true;
        }

        /// <summary>
        /// The full path of the file in a server value: the text up to the extension of a file (arguments after it are removed),
        /// the quoted part of a quoted value, or null if the value holds no fully qualified path.
        /// Unlike the scanner of the classes, a path in a Windows folder is returned, so that the caller sees that the server is somewhere else.
        /// </summary>
        public static string ParseServerValue(string registryValue)
        {
            if (string.IsNullOrWhiteSpace(registryValue)) return null;

            try
            {
                var path = Environment.ExpandEnvironmentVariables(registryValue).Trim();
                if (path.StartsWith('"'))
                {
                    var closingQuote = path.IndexOf('"', 1);
                    if (closingQuote < 0) return null;
                    path = path.Substring(1, closingQuote - 1).Trim();
                }
                else
                {
                    var match = ProgramPart.Match(path);
                    if (match.Success) path = match.Groups[1].Value;
                }

                if (path.Length == 0 || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || path.Contains('"')) return null;

                path = PathTools.NormalizePath(path);
                return Path.IsPathFullyQualified(path) ? path : null;
            }
            catch (SystemException)
            {
                return null;
            }
        }

        /// <summary>
        /// Evaluate one AppID key for the application that was installed in <paramref name="installLocation"/>.
        /// </summary>
        /// <param name="getServiceImagePath">Gets the file of the service with the name, or null if there is no such service.</param>
        /// <param name="isSignedByMicrosoft">Tells if the file exists and is signed by Microsoft.</param>
        public static ComAppIdVerdict Evaluate(ComAppIdEntry entry, string installLocation, ComAppIdIndex index,
            Func<string, string> getServiceImagePath, Func<string, bool> isSignedByMicrosoft)
        {
            if (entry == null) return ComAppIdVerdict.Keep("no entry");
            if (!PathTools.IsUsableInstallLocation(installLocation)) return ComAppIdVerdict.Keep("the install location is not usable");
            if (index.IsIncomplete) return ComAppIdVerdict.Keep("a part of the registry could not be read, so a class or a key that uses it could be missed");

            if (entry.IsGuidName)
                return EvaluateGuid(entry, installLocation, index, getServiceImagePath, isSignedByMicrosoft);
            if (entry.IsExecutableName)
                return EvaluateExecutable(entry, installLocation, index, getServiceImagePath, isSignedByMicrosoft);

            return ComAppIdVerdict.Keep("the name is neither a GUID nor the name of a program");
        }

        private static ComAppIdVerdict EvaluateGuid(ComAppIdEntry entry, string installLocation, ComAppIdIndex index,
            Func<string, string> getServiceImagePath, Func<string, bool> isSignedByMicrosoft)
        {
            var conflict = FindConflictInEntry(entry, installLocation, getServiceImagePath, out var evidence);
            if (conflict != null) return ComAppIdVerdict.Keep(conflict);

            var classes = index.ClassesOf(entry.Name);
            foreach (var reference in classes)
            {
                var problem = CheckClassBelongsToLocation(reference, installLocation, isSignedByMicrosoft);
                if (problem != null) return ComAppIdVerdict.Keep($"the class {reference.Guid} that names it {problem}");
            }

            // A key that names this AppID also needs it. A key of a program must be ours. A key with another name, for example a
            // library, cannot be tied to the application by its name, so it keeps the AppID.
            foreach (var link in index.KeysLinkedTo(entry.Name))
            {
                if (string.Equals(link.Name, entry.Name, StringComparison.OrdinalIgnoreCase)) continue;

                if (!link.IsExecutableName)
                    return ComAppIdVerdict.Keep($"the key \"{link.Name}\" points at it and is not the name of a program");
                if (!ProgramBelongsToLocation(link.Name, installLocation, index))
                    return ComAppIdVerdict.Keep($"the key \"{link.Name}\" of a program points at it and the program is not shown to be part of the application");
                evidence = true;
            }

            if (classes.Count > 0)
                return ComAppIdVerdict.Leftover($"all {classes.Count} class(es) that name it have their server in the install location");

            return evidence
                ? ComAppIdVerdict.Leftover("no class names it and it points into the install location")
                : ComAppIdVerdict.Keep("no class names it and nothing in it points into the install location");
        }

        private static ComAppIdVerdict EvaluateExecutable(ComAppIdEntry entry, string installLocation, ComAppIdIndex index,
            Func<string, string> getServiceImagePath, Func<string, bool> isSignedByMicrosoft)
        {
            var conflict = FindConflictInEntry(entry, installLocation, getServiceImagePath, out var evidence);
            if (conflict != null) return ComAppIdVerdict.Keep(conflict);

            if (!ProgramBelongsToLocation(entry.Name, installLocation, index))
                return ComAppIdVerdict.Keep("no server in the install location starts this program, or another program of this name exists elsewhere");

            // The servers that start the program are the proof of ownership, so they must not be files of Microsoft
            foreach (var path in index.ProgramPathsOf(entry.Name))
            {
                if (isSignedByMicrosoft != null && isSignedByMicrosoft(path))
                    return ComAppIdVerdict.Keep($"the program \"{path}\" is signed by Microsoft");
            }

            // The settings of the program are in the AppID that it names. If that AppID is shared, the shared key stays and only this key goes.
            var linkedIsLeftover = false;
            var linked = NormalizeGuid(entry.LinkedAppId);
            if (!string.IsNullOrEmpty(linked) && IsGuidName(linked))
            {
                var classes = index.ClassesOf(linked);
                linkedIsLeftover = classes.Count > 0
                                   && classes.All(c => CheckClassBelongsToLocation(c, installLocation, isSignedByMicrosoft) == null);
            }

            return ComAppIdVerdict.Leftover(
                linkedIsLeftover
                    ? "the program is started by a server in the install location and its AppID is a leftover"
                    : "the program is started by a server in the install location",
                byFileNameOnly: !linkedIsLeftover && !evidence);
        }

        /// <summary>
        /// The program with this file name is started by a server in the install location, and no server outside the install location starts
        /// a program with the same file name. The settings of a key named after a program apply to every server that starts that program.
        /// </summary>
        internal static bool ProgramBelongsToLocation(string fileName, string installLocation, ComAppIdIndex index)
        {
            if (string.IsNullOrEmpty(fileName) || index.HasTooManyPaths(fileName)) return false;

            var paths = index.ProgramPathsOf(fileName);
            var inside = false;
            foreach (var path in paths)
            {
                if (PathTools.IsPathInsideInstallLocation(installLocation, path))
                    inside = true;
                else
                    return false;
            }
            return inside;
        }

        /// <summary>
        /// Null if every server of the class is a file in the install location. Otherwise the reason that the class is not shown to belong to it.
        /// </summary>
        internal static string CheckClassBelongsToLocation(ComClassReference reference, string installLocation,
            Func<string, bool> isSignedByMicrosoft)
        {
            if (reference.ServerValues.Count == 0)
                return "has no server, so its owner is unknown";

            foreach (var value in reference.ServerValues)
            {
                var path = ParseServerValue(value);
                if (path == null)
                    return $"has the server \"{value}\", which is not a full path";
                if (!PathTools.IsPathInsideInstallLocation(installLocation, path))
                    return $"has the server \"{path}\", which is outside the install location";
                if (isSignedByMicrosoft != null && isSignedByMicrosoft(path))
                    return $"has the server \"{path}\", which is signed by Microsoft";
            }
            return null;
        }

        /// <summary>
        /// Looks at the values of the AppID key. Returns the reason to keep the key if a value names a surrogate or a service of another program.
        /// <paramref name="evidence"/> is true if a value points into the install location.
        /// </summary>
        private static string FindConflictInEntry(ComAppIdEntry entry, string installLocation, Func<string, string> getServiceImagePath,
            out bool evidence)
        {
            evidence = false;

            if (!string.IsNullOrWhiteSpace(entry.DllSurrogate))
            {
                var surrogate = ParseServerValue(entry.DllSurrogate);
                if (surrogate == null)
                    return $"its surrogate \"{entry.DllSurrogate}\" is not a full path";
                if (PathTools.IsPathInsideInstallLocation(installLocation, surrogate))
                    evidence = true;
                else if (!UninstallToolsGlobalConfig.IsSystemDirectory(surrogate))
                    return $"its surrogate \"{surrogate}\" is outside the install location";
            }

            if (!string.IsNullOrWhiteSpace(entry.LocalService))
            {
                var image = SafeServiceImage(getServiceImagePath, entry.LocalService);
                var servicePath = image == null ? null : ParseServerValue(image);
                if (servicePath != null)
                {
                    if (PathTools.IsPathInsideInstallLocation(installLocation, servicePath))
                        evidence = true;
                    else
                        return $"the service \"{entry.LocalService}\" runs \"{servicePath}\", which is outside the install location";
                }
                else if (image != null)
                {
                    return $"the service \"{entry.LocalService}\" has the file \"{image}\", which is not a full path";
                }
            }

            foreach (var text in new[] { entry.ServiceParameters, entry.RunAs })
            {
                if (!string.IsNullOrWhiteSpace(text) && PathTools.ContainsPathSegments(text, installLocation))
                    evidence = true;
            }

            return null;
        }

        private static string SafeServiceImage(Func<string, string> getServiceImagePath, string serviceName)
        {
            if (getServiceImagePath == null || serviceName.IndexOfAny(['\\', '/']) >= 0) return null;
            try { return getServiceImagePath(serviceName.Trim()); }
            catch (SystemException) { return null; }
        }
    }
}
