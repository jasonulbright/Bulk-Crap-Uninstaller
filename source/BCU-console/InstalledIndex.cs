using System;
using System.Collections.Generic;
using System.Linq;
using Klocman.Tools;
using UninstallTools;
using UninstallTools.Junk.Confidence;

namespace BCU_console
{
    /// <summary>
    ///     Answers whether a name (of a folder, a file, a registry key or value) could be the name of an installed
    ///     application, its publisher or its install folder. It asks the matcher of the junk scanners, so that
    ///     whatever a scanner can tie to an application name is also recognised here, for every installed application.
    /// </summary>
    internal sealed class InstalledIndex
    {
        // The scanners do not match names of four characters or less
        private const int MinimumContainedLength = 5;

        private sealed class Probe
        {
            public string Text;
            public string Lower;
            public string Publisher;
            public string Squashed;
            public string Canonical;
            public bool Generic;
            // The text is only the vendor of Windows, which names no application
            public bool VendorOnly;
            public ApplicationUninstallerEntry App;
        }

        private readonly List<Probe> _probes = new();
        private readonly Dictionary<string, ApplicationUninstallerEntry> _firstWords = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ApplicationUninstallerEntry> _cache = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<ApplicationUninstallerEntry> Applications { get; }

        /// <summary>
        ///     Family names of the installed Store packages. Empty when the scan returned no Store package at all,
        ///     which on Windows 10 and later means that the packages were not read.
        /// </summary>
        public HashSet<string> PackageFamilies { get; } = new(StringComparer.OrdinalIgnoreCase);

        public InstalledIndex(IEnumerable<ApplicationUninstallerEntry> installed)
        {
            Applications = installed.Where(x => x != null).ToList();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var app in Applications)
            {
                if (!string.IsNullOrEmpty(app.StorePackage?.FamilyName))
                    PackageFamilies.Add(app.StorePackage.FamilyName);

                var publisher = (app.PublisherTrimmed ?? string.Empty).ToLower();
                Add(app, app.DisplayName, publisher, seen);
                Add(app, app.DisplayNameTrimmed, publisher, seen);
                Add(app, app.RegistryDisplayName, publisher, seen);
                Add(app, app.Publisher, string.Empty, seen);
                Add(app, app.PublisherTrimmed, string.Empty, seen);

                // "EA Games" next to "EA app": folders of one vendor start with the same word
                foreach (var word in new[] { InstalledGuard.FirstWord(app.DisplayName), InstalledGuard.FirstWord(app.Publisher) })
                {
                    if (word != null && !ConfidenceGenerators.IsGenericName(word))
                        _firstWords.TryAdd(word, app);
                }

                var folder = InstallFolderName(app);
                if (folder != null)
                    Add(app, folder, string.Empty, seen);
            }
        }

        /// <summary>The name of the install folder, unless it says nothing about the application ("bin", "App", "1.2").</summary>
        private static string InstallFolderName(ApplicationUninstallerEntry app)
        {
            if (string.IsNullOrWhiteSpace(app.InstallLocation))
                return null;

            string name;
            try
            {
                var location = app.InstallLocation.Trim().Trim('"').TrimEnd('\\', '/');
                if (PathTools.IsDriveRoot(location) || UninstallToolsGlobalConfig.IsKnownFolder(location))
                    return null;
                name = PathTools.GetName(location);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or System.IO.IOException)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(name) || ConfidenceGenerators.IsGenericName(name))
                return null;
            var canonical = InstalledGuard.Canonical(name);
            return canonical.Length >= 4 && canonical.Any(char.IsLetter) ? name : null;
        }

        private void Add(ApplicationUninstallerEntry app, string text, string publisher, HashSet<string> seen)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            var lower = text.Replace('_', ' ').ToLowerInvariant().Trim();
            var squashed = InstalledGuard.Squash(text);
            if (squashed.Length < 3 || !seen.Add(lower + "\n" + publisher))
                return;

            _probes.Add(new Probe
            {
                Text = text,
                Lower = lower,
                Publisher = publisher,
                Squashed = squashed,
                Canonical = InstalledGuard.Canonical(text),
                Generic = ConfidenceGenerators.IsGenericName(lower),
                VendorOnly = InstalledGuard.IsPlatformVendorName(text),
                App = app
            });
        }

        /// <summary>
        ///     The matcher of the junk scanners, without its containment rule: a name that only holds the other
        ///     name inside a longer word or after other words ("Showing Downloads" for "download") is not similar.
        /// </summary>
        private static bool IsSimilar(string product, string publisher, string name)
        {
            var result = ConfidenceGenerators.MatchStringToName(product, publisher, name);
            if (result < 0)
                return false;
            if (result < 2)
                return true;

            var lower = name.Replace('_', ' ').ToLowerInvariant().Trim();
            if (!lower.Contains(product, StringComparison.Ordinal) && !product.Contains(lower, StringComparison.Ordinal))
                return true;
            return InstalledGuard.StartsWithWords(product, InstalledGuard.Squash(lower)) ||
                   InstalledGuard.StartsWithWords(lower, InstalledGuard.Squash(product));
        }

        private HashSet<ApplicationUninstallerEntry> _set;

        /// <summary>True when the entry is one of the installed applications of this index.</summary>
        public bool IsInstalled(ApplicationUninstallerEntry app) =>
            (_set ??= new HashSet<ApplicationUninstallerEntry>(Applications, ReferenceEqualityComparer.Instance)).Contains(app);

        /// <summary>The installed application that the name could belong to, or null.</summary>
        /// <param name="sameFirstWord">Also accept an application or publisher that only starts with the same word.</param>
        public ApplicationUninstallerEntry FindOwner(string name, bool sameFirstWord = true)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            name = name.Trim();
            if (!sameFirstWord)
                return FindOwnerUncached(name, false);

            lock (_cache)
            {
                if (_cache.TryGetValue(name, out var known))
                    return known;
            }

            var owner = FindOwnerUncached(name, true);
            lock (_cache)
                _cache[name] = owner;
            return owner;
        }

        private ApplicationUninstallerEntry FindOwnerUncached(string name, bool sameFirstWord)
        {
            var squashed = InstalledGuard.Squash(name);
            if (squashed.Length < 3 || !squashed.Any(char.IsLetter))
                return null;

            var canonical = InstalledGuard.Canonical(name);
            var generic = InstalledGuard.IsGenericWord(name);

            var first = InstalledGuard.FirstWord(name);
            if (sameFirstWord && first != null && _firstWords.TryGetValue(first, out var sameVendor))
                return sameVendor;

            var vendorOnly = InstalledGuard.IsPlatformVendorName(name);
            foreach (var probe in _probes)
            {
                // "Microsoft Corporation" as publisher is no reason to take every name that starts with
                // "Microsoft" as the name of that application. The vendor name alone still matches
                if (probe.VendorOnly)
                {
                    if (vendorOnly)
                        return probe.App;
                    continue;
                }

                if (InstalledGuard.NameLooksLike(name, probe.Text))
                    return probe.App;

                if (generic)
                    continue;

                if (IsSimilar(probe.Lower, probe.Publisher, name))
                    return probe.App;

                if (!probe.Generic)
                {
                    // "com.spectrapdf.app" and "SpectraPDF.ExplorerCommands_x" hold the name of "Spectra PDF".
                    // The words must be whole: "GitHubDesktop" does not hold "Git", and "Windows Notepad" is not "Notepad++"
                    if (probe.Canonical.Length >= MinimumContainedLength && InstalledGuard.HoldsWords(name, probe.Canonical))
                        return probe.App;
                    if (canonical.Length >= MinimumContainedLength && InstalledGuard.StartsWithWords(probe.Text, canonical))
                        return probe.App;

                    if (IsSimilar(probe.Canonical, string.Empty, squashed) || IsSimilar(probe.Canonical, string.Empty, canonical))
                        return probe.App;
                }
            }
            return null;
        }
    }
}
