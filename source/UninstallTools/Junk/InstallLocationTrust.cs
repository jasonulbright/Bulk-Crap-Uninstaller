/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Klocman.Native;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;

namespace UninstallTools.Junk
{
    /// <summary>
    /// How far the install location of an application can be trusted as the folder of that application alone.
    /// </summary>
    public enum InstallLocationTrust
    {
        /// <summary>
        /// The location is blank, a system or shared folder, or a folder that contains other applications.
        /// Nothing can be concluded from it.
        /// </summary>
        None,

        /// <summary>
        /// The location is a plausible folder but there is no evidence that it belongs to this application only.
        /// Suitable for exact path matches, not for matching everything below it.
        /// </summary>
        Weak,

        /// <summary>
        /// The location is a folder of this application below a program files folder.
        /// </summary>
        Strong
    }

    /// <summary>
    /// Folders that never belong to a single application. Injectable so that the rules can be tested with fixed values.
    /// </summary>
    internal sealed class InstallLocationTrustEnvironment
    {
        /// <summary>Folders that hold installed applications (Program Files, custom ones, the per-user Programs folders).</summary>
        public IReadOnlyCollection<string> ProgramRoots { get; init; } = [];

        /// <summary>Folders that are never an application folder: ProgramData, profile roots, known folders, the Windows directory.</summary>
        public IReadOnlyCollection<string> ForbiddenFolders { get; init; } = [];

        /// <summary>Folders below which nothing is an application folder (the Windows directory).</summary>
        public IReadOnlyCollection<string> ForbiddenTrees { get; init; } = [];

        /// <summary>Names of folders that are shared containers wherever they are.</summary>
        public IReadOnlyCollection<string> ForbiddenNames { get; init; } = [];

        /// <summary>Identifies the program folders, so that cached results can be dropped when they change.</summary>
        public string Signature => string.Join("|", ProgramRoots);

        private static readonly Lazy<InstallLocationTrustEnvironment> StaticPartLazy = new(CreateCurrent);

        /// <summary>
        /// The environment of the running system. Custom program folders can change between scans, so they are read on every call.
        /// </summary>
        public static InstallLocationTrustEnvironment Current
        {
            get
            {
                var custom = UninstallToolsGlobalConfig.CustomProgramFiles;
                var cached = _cachedCurrent;
                if (cached != null && cached.Custom.AsSpan().SequenceEqual(custom ?? []))
                    return cached.Environment;

                var fixedPart = StaticPartLazy.Value;
                var roots = fixedPart.ProgramRoots.Concat(UninstallToolsGlobalConfig.GetAllProgramFiles())
                    .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                var environment = new InstallLocationTrustEnvironment
                {
                    ProgramRoots = roots,
                    ForbiddenFolders = fixedPart.ForbiddenFolders,
                    ForbiddenTrees = fixedPart.ForbiddenTrees,
                    ForbiddenNames = fixedPart.ForbiddenNames
                };
                _cachedCurrent = new CachedEnvironment((string[])(custom ?? []).Clone(), environment);
                return environment;
            }
        }

        private sealed record CachedEnvironment(string[] Custom, InstallLocationTrustEnvironment Environment);

        private static volatile CachedEnvironment _cachedCurrent;

        private static InstallLocationTrustEnvironment CreateCurrent()
        {
            var roots = new List<string>();
            foreach (var csidl in new[] { CSIDL.CSIDL_APPDATA, CSIDL.CSIDL_LOCAL_APPDATA, CSIDL.CSIDL_COMMON_APPDATA })
            {
                var folder = WindowsTools.GetEnvironmentPath(csidl);
                if (!string.IsNullOrWhiteSpace(folder))
                    roots.Add(Path.Combine(folder, "Programs"));
            }

            var forbidden = new List<string>(UninstallToolsGlobalConfig.KnownFolderList);
            var profile = WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_PROFILE);
            if (!string.IsNullOrWhiteSpace(profile))
            {
                var usersRoot = Path.GetDirectoryName(profile.TrimEnd('\\', '/'));
                if (!string.IsNullOrEmpty(usersRoot))
                    forbidden.Add(usersRoot);
            }

            var trees = new List<string>();
            if (!string.IsNullOrWhiteSpace(UninstallToolsGlobalConfig.WindowsDirectory))
                trees.Add(UninstallToolsGlobalConfig.WindowsDirectory);

            return new InstallLocationTrustEnvironment
            {
                ProgramRoots = roots.Where(x => !string.IsNullOrWhiteSpace(x)).ToList(),
                ForbiddenFolders = forbidden.Where(x => !string.IsNullOrWhiteSpace(x)).ToList(),
                ForbiddenTrees = trees,
                ForbiddenNames = UninstallToolsGlobalConfig.DirectoryNameBlacklist.ToList()
            };
        }
    }

    /// <summary>
    /// Classifies install locations and remembers the result per entry. Pure string rules, no file system access.
    /// </summary>
    internal static class InstallLocationTrustClassifier
    {
        private sealed class CachedTrust
        {
            public string Location;
            public string Roots;
            public InstallLocationTrust Trust;
        }

        private static readonly ConditionalWeakTable<ApplicationUninstallerEntry, CachedTrust> Cache = new();

        /// <summary>
        /// Compute and remember the trust of every entry. Call once per scan, before the scanners run,
        /// so that the container rule sees all other entries.
        /// </summary>
        public static void Prepare(IEnumerable<ApplicationUninstallerEntry> targets, ICollection<ApplicationUninstallerEntry> allEntries)
        {
            var otherLocations = GetLocations(allEntries);
            var env = InstallLocationTrustEnvironment.Current;
            foreach (var target in targets)
                Cache.AddOrUpdate(target, new CachedTrust
                {
                    Location = target.InstallLocation,
                    Roots = env.Signature,
                    Trust = CapForDerivedLocation(target, CapForReparsePoint(target, Classify(target, otherLocations, env)))
                });
        }

        /// <summary>
        /// Get the remembered trust of the entry. If it was not prepared, or the location changed since, it is computed
        /// without knowledge of the other entries.
        /// </summary>
        public static InstallLocationTrust GetTrust(ApplicationUninstallerEntry entry)
        {
            var env = InstallLocationTrustEnvironment.Current;
            if (Cache.TryGetValue(entry, out var cached)
                && string.Equals(cached.Location, entry.InstallLocation, StringComparison.Ordinal)
                && string.Equals(cached.Roots, env.Signature, StringComparison.Ordinal))
                return cached.Trust;

            var trust = CapForDerivedLocation(entry, CapForReparsePoint(entry, Classify(entry, [], env)));
            Cache.AddOrUpdate(entry, new CachedTrust { Location = entry.InstallLocation, Roots = env.Signature, Trust = trust });
            return trust;
        }

        /// <summary>
        /// A location that BCU derived (see <see cref="ApplicationUninstallerEntry.InstallLocationDerived" />) was not
        /// registered by the application, so it is never trusted as the folder of this application alone.
        /// </summary>
        internal static InstallLocationTrust CapForDerivedLocation(ApplicationUninstallerEntry entry, InstallLocationTrust trust) =>
            entry.InstallLocationDerived && trust == InstallLocationTrust.Strong ? InstallLocationTrust.Weak : trust;

        /// <summary>
        /// A junction or symbolic link as install location points somewhere else, so what lies below it
        /// is not known to belong to the application. Such a location is at most weak.
        /// </summary>
        internal static InstallLocationTrust CapForReparsePoint(ApplicationUninstallerEntry entry, InstallLocationTrust trust)
        {
            if (trust != InstallLocationTrust.Strong) return trust;

            try
            {
                var location = entry.InstallLocation?.Trim().Trim('"').Trim();
                // The attributes of the link itself are read (the target is not opened), so a link to a deleted
                // or offline target and a symbolic link to a file are found as well. A missing path throws.
                if (!string.IsNullOrEmpty(location) && File.GetAttributes(location).HasFlag(FileAttributes.ReparsePoint))
                    return InstallLocationTrust.Weak;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                // A location that cannot be read has not been shown to be a plain folder, but it is not a link either
            }

            return trust;
        }

        internal static IReadOnlyList<(ApplicationUninstallerEntry Entry, string Location)> GetLocations(
            IEnumerable<ApplicationUninstallerEntry> entries)
        {
            // Entries without a location stay in the list: their uninstaller can still be inside of another application's folder
            return entries?.Where(x => !string.IsNullOrWhiteSpace(x.InstallLocation) || !string.IsNullOrWhiteSpace(x.UninstallerFullFilename))
                       .Select(x => (x, x.InstallLocation ?? string.Empty)).ToList()
                   ?? [];
        }

        internal static InstallLocationTrust Classify(ApplicationUninstallerEntry entry,
            IReadOnlyList<(ApplicationUninstallerEntry Entry, string Location)> otherEntries, InstallLocationTrustEnvironment env)
        {
            var location = entry.InstallLocation?.Trim().Trim('"').Trim();
            if (string.IsNullOrEmpty(location))
                return InstallLocationTrust.None;

            if (!IsFullyQualified(location) || IsDriveOrShareRoot(location))
                return InstallLocationTrust.None;

            var normalized = Normalize(location);

            if (env.ProgramRoots.Any(x => SameFolder(x, normalized))
                || env.ForbiddenFolders.Any(x => SameFolder(x, normalized))
                || env.ForbiddenTrees.Any(x => IsInsideOrSame(x, normalized))
                || env.ForbiddenNames.Any(x => x.Equals(GetLastSegment(normalized), StringComparison.OrdinalIgnoreCase)))
                return InstallLocationTrust.None;

            if (IsContainerOfOtherEntries(entry, normalized, otherEntries))
                return InstallLocationTrust.None;

            // Several entries at one folder (products of one suite) can't be told apart by it
            if (otherEntries.Any(x => !ReferenceEquals(x.Entry, entry) && !string.IsNullOrWhiteSpace(x.Location) && SameFolder(x.Location.Trim().Trim('"'), normalized)))
                return InstallLocationTrust.Weak;

            var programRoot = env.ProgramRoots.FirstOrDefault(x => IsInsideOrSame(x, normalized) && !SameFolder(x, normalized));
            if (programRoot != null)
            {
                // A shared folder name anywhere below the program folder (Common Files\Foo) means the folder is not the application's own
                var relative = normalized.Substring(Normalize(programRoot).Length);
                if (HasForbiddenName(relative, env))
                    return InstallLocationTrust.Weak;

                // Listed executables are not evidence: they are found by scanning the install location itself
                return (HasUninstallerAsDirectChild(entry, normalized) || FolderNameMatchesEntry(entry, normalized))
                       && !HoldsOtherEntry(entry, normalized, otherEntries)
                    ? InstallLocationTrust.Strong
                    : InstallLocationTrust.Weak;
            }

            // Outside of the program folders the folder must prove itself: deep enough, no shared name in the path,
            // and either the uninstaller of the entry directly inside of it or a folder name that matches the product.
            // Listed executables are not evidence: they are found by scanning the install location itself.
            if (GetDepthBelowRoot(normalized) >= 2 && !HasForbiddenName(normalized, env)
                && (HasUninstallerAsDirectChild(entry, normalized) || FolderNameMatchesEntry(entry, normalized))
                && !HoldsOtherEntry(entry, normalized, otherEntries))
                return InstallLocationTrust.Strong;

            return InstallLocationTrust.Weak;
        }

        /// <summary>
        /// True if the install location holds the uninstaller of the entry, or is named like the product.
        /// </summary>
        internal static bool LocationHasOwnershipEvidence(ApplicationUninstallerEntry entry) =>
            LocationHasOwnershipEvidence(entry, InstallLocationTrustEnvironment.Current);

        /// <summary>
        /// Evidence never applies to a drive root, a folder directly below it, a program or system folder,
        /// or a path with a shared folder name in it: those can hold the uninstaller of one application and still be shared.
        /// </summary>
        internal static bool LocationHasOwnershipEvidence(ApplicationUninstallerEntry entry, InstallLocationTrustEnvironment env)
        {
            // A location that BCU derived was not registered by the application, so nothing here connects it to the application
            if (entry.InstallLocationDerived) return false;

            var location = entry.InstallLocation?.Trim().Trim('"').Trim();
            if (string.IsNullOrEmpty(location) || !IsFullyQualified(location) || IsDriveOrShareRoot(location)) return false;

            var normalized = Normalize(location);
            if (GetDepthBelowRoot(normalized) < 2 || HasForbiddenName(normalized, env)
                || env.ProgramRoots.Any(x => SameFolder(x, normalized))
                || env.ForbiddenFolders.Any(x => SameFolder(x, normalized))
                || env.ForbiddenTrees.Any(x => IsInsideOrSame(x, normalized)))
                return false;

            var uninstaller = entry.UninstallerFullFilename?.Trim().Trim('"');
            if (!string.IsNullOrWhiteSpace(uninstaller) && IsFullyQualified(uninstaller)
                && IsInsideOrSame(normalized, Normalize(uninstaller)) && !SameFolder(uninstaller, normalized))
                return true;

            return FolderNameMatchesEntry(entry, normalized);
        }

        /// <summary>
        /// True if the path is a drive or share root, one of the folders that hold applications or never belong to one
        /// application (Program Files, ProgramData, profile roots), or a folder that contains any of them.
        /// </summary>
        internal static bool IsProtectedFolder(string path, InstallLocationTrustEnvironment env)
        {
            var trimmed = path?.Trim().Trim('"').Trim();
            if (string.IsNullOrEmpty(trimmed) || !IsFullyQualified(trimmed))
                return false;

            if (IsDriveOrShareRoot(trimmed))
                return true;

            var normalized = Normalize(trimmed);
            return env.ProgramRoots.Concat(env.ForbiddenFolders).Concat(env.ForbiddenTrees)
                .Any(x => !string.IsNullOrWhiteSpace(x) && IsInsideOrSame(normalized, Normalize(x)));
        }

        private static int GetDepthBelowRoot(string normalizedPath)
        {
            var root = Path.GetPathRoot(normalizedPath) ?? string.Empty;
            return normalizedPath.Substring(Math.Min(root.Length, normalizedPath.Length))
                .Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries).Length;
        }

        private static bool HasForbiddenName(string normalizedPath, InstallLocationTrustEnvironment env)
        {
            return normalizedPath.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries)
                .Any(segment => env.ForbiddenNames.Any(x => x.Equals(segment, StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>
        /// Another application has its install location or its uninstaller below the folder, so the folder is not one application's alone.
        /// </summary>
        private static bool HoldsOtherEntry(ApplicationUninstallerEntry entry, string normalizedLocation,
            IReadOnlyList<(ApplicationUninstallerEntry Entry, string Location)> otherEntries)
        {
            var prefix = normalizedLocation + '\\';
            foreach (var (other, otherLocation) in otherEntries)
            {
                if (ReferenceEquals(other, entry)) continue;

                // The cheap prefix test rejects nearly all entries before a path is normalized
                var location = otherLocation.Trim().Trim('"');
                if (location.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && IsInsideOrSame(normalizedLocation, Normalize(location)))
                    return true;

                var uninstaller = other.UninstallerFullFilename?.Trim().Trim('"');
                if (!string.IsNullOrWhiteSpace(uninstaller) && uninstaller.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && IsFullyQualified(uninstaller) && IsInsideOrSame(normalizedLocation, Normalize(uninstaller)))
                    return true;
            }

            return false;
        }

        private static bool HasUninstallerAsDirectChild(ApplicationUninstallerEntry entry, string normalizedLocation)
        {
            var file = entry.UninstallerFullFilename?.Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(file) || !IsFullyQualified(file)) return false;

            var parent = Path.GetDirectoryName(Normalize(file));
            return parent != null && SameFolder(parent, normalizedLocation);
        }

        private static bool IsFullyQualified(string path)
        {
            try { return Path.IsPathFullyQualified(path); }
            catch (ArgumentException) { return false; }
        }

        private static bool IsDriveOrShareRoot(string location)
        {
            if (PathTools.IsDriveRoot(location)) return true;

            // \\server and \\server\share: the share itself is shared by everything on it
            if (location.StartsWith(@"\\", StringComparison.Ordinal) || location.StartsWith("//", StringComparison.Ordinal))
            {
                var parts = location.Substring(2).Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
                return parts.Length <= 2;
            }

            return false;
        }

        private static string Normalize(string path)
        {
            try { path = Path.GetFullPath(path); }
            catch (SystemException) { }
            return path.TrimEnd('\\', '/');
        }

        private static string GetLastSegment(string normalizedPath)
        {
            var index = normalizedPath.LastIndexOfAny(['\\', '/']);
            return index < 0 ? normalizedPath : normalizedPath.Substring(index + 1);
        }

        private static bool SameFolder(string a, string b) =>
            !string.IsNullOrWhiteSpace(a) && string.Equals(Normalize(a), b, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// True if sub is the same folder as, or inside of, baseFolder. Whole path segments only.
        /// </summary>
        private static bool IsInsideOrSame(string baseFolder, string normalizedSub)
        {
            if (string.IsNullOrWhiteSpace(baseFolder)) return false;
            var normalizedBase = Normalize(baseFolder);
            return normalizedSub.Equals(normalizedBase, StringComparison.OrdinalIgnoreCase)
                   || normalizedSub.StartsWith(normalizedBase + '\\', StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The folder is the direct parent of the install locations of at least two other applications.
        /// </summary>
        private static bool IsContainerOfOtherEntries(ApplicationUninstallerEntry entry, string normalizedLocation,
            IReadOnlyList<(ApplicationUninstallerEntry Entry, string Location)> otherEntries)
        {
            var children = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (other, otherLocation) in otherEntries)
            {
                if (ReferenceEquals(other, entry) || string.IsNullOrWhiteSpace(otherLocation)) continue;

                var otherNormalized = Normalize(otherLocation.Trim().Trim('"'));
                var index = otherNormalized.LastIndexOfAny(['\\', '/']);
                if (index <= 0) continue;

                if (otherNormalized.Substring(0, index).Equals(normalizedLocation, StringComparison.OrdinalIgnoreCase))
                    children.Add(otherNormalized);
            }

            return children.Count >= 2;
        }

        private static readonly string[] EditionSuffixes = ["application", "app", "pro", "professional", "suite", "edition", "free", "bit", "x64", "x86", "arm64",
        "desktop", "enterprise", "community", "standard", "lite", "home", "premium", "ultimate", "portable", "personal", "express", "plus",
        "beta", "preview", "developer", "basic", "starter", "trial"];

        /// <summary>
        /// What follows the folder name in the product name is only a version, a platform or an edition. A product word
        /// (Mozilla + Firefox) means that the folder is a vendor folder.
        /// </summary>
        private static bool IsVersionOrEditionSuffix(string rest) =>
            rest.Any(char.IsDigit) || EditionSuffixes.Any(x => rest.Equals(x, StringComparison.Ordinal));

        private static string Simplify(string value) =>
            new(value?.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray() ?? []);

        /// <summary>
        /// The last segment of the location names this application and is not a publisher or a generic folder.
        /// </summary>
        private static bool FolderNameMatchesEntry(ApplicationUninstallerEntry entry, string normalizedLocation)
        {
            var lastSegment = GetLastSegment(normalizedLocation);
            var folder = Simplify(lastSegment);
            if (folder.Length < 4 || string.IsNullOrEmpty(entry.DisplayName) || ConfidenceGenerators.IsGenericName(lastSegment)) return false;

            var publisher = Simplify(string.IsNullOrEmpty(entry.Publisher) ? null : entry.PublisherTrimmed);

            // The trimmed name drops words like "Application", folders usually keep them
            foreach (var name in new[] { Simplify(entry.DisplayName), Simplify(entry.DisplayNameTrimmed) })
            {
                if (name.Length < 4) continue;

                // A vendor folder (Adobe, Mozilla) holds several products and is not the folder of one of them
                if (publisher.Length > 0 && name != folder && (folder == publisher || publisher.StartsWith(folder, StringComparison.Ordinal)))
                    continue;

                if (folder == name) return true;
                if (folder.Length >= 5 && name.StartsWith(folder, StringComparison.Ordinal) && IsVersionOrEditionSuffix(name.Substring(folder.Length)))
                    return true;
            }

            return false;
        }
    }
}
