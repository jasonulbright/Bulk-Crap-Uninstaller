using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.IO;
using Klocman.Tools;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Uninstaller;

namespace BCU_console
{
    internal sealed class JunkRunOptions
    {
        /// <summary>Only items at or above this confidence are reported as candidates.</summary>
        public ConfidenceLevel MinimumLevel { get; set; }

        /// <summary>Report what would be deleted and delete nothing.</summary>
        public bool DryRun { get; set; }

        /// <summary>Export registry items to <see cref="BackupDirectory" /> before they are deleted.</summary>
        public bool Backup { get; set; }

        public string BackupDirectory { get; set; }

        /// <summary>
        ///     Applications that are still installed. Their files and uninstall keys are never deleted.
        ///     Null disables the check, which only the tests and the scan of a single application do.
        /// </summary>
        public IReadOnlyCollection<ApplicationUninstallerEntry> Installed { get; set; }

        /// <summary>
        ///     Keep a folder that a registry value points into. Set for the orphan scan, where no uninstall
        ///     entry ties a folder to an application. Not set for the cleanup of an application that was just
        ///     uninstalled, because its own leftover keys point into its folder.
        /// </summary>
        public bool CheckRegistryReferences { get; set; }
    }

    /// <summary>The checks that tell whether an uninstalled application is really gone. Replaced by fakes in tests.</summary>
    internal sealed class UninstallVerifier
    {
        /// <summary>Whether the uninstall key still exists. A key that can not be read counts as existing.</summary>
        public Func<ApplicationUninstallerEntry, bool> RegKeyExists { get; set; } = entry =>
        {
            try
            {
                using var key = entry.OpenRegKey();
                return key != null;
            }
            catch
            {
                return true;
            }
        };

        /// <summary>Whether the MSI product is still enumerated.</summary>
        public Func<Guid, bool> MsiProductExists { get; set; } = product => MsiTools.MsiEnumProducts().Any(x => x == product);

        public Func<string, bool> FileExists { get; set; } = File.Exists;

        public Func<string, bool> DirectoryExists { get; set; } = Directory.Exists;
    }

    /// <summary>
    ///     Reports, backs up and deletes junk items. Works on the <see cref="IJunkResult" /> interface only, so it
    ///     is tested with in-memory items. It deletes nothing unless <see cref="JunkRunOptions.DryRun" /> is false.
    /// </summary>
    internal static class JunkExecutor
    {
        public static JunkItemReport Describe(IJunkResult junk)
        {
            var confidence = junk.Confidence;
            return new JunkItemReport
            {
                Application = junk.Application?.DisplayName,
                Item = junk.GetDisplayName(),
                Type = junk.GetType().Name,
                Confidence = confidence.GetConfidence().ToString(),
                Score = confidence.GetRawConfidence(),
                Reasons = confidence.ConfidenceParts
                    .Select(x => string.IsNullOrEmpty(x.Reason) ? $"{x.Change:+0;-0;0}" : $"{x.Change:+0;-0;0} {x.Reason}")
                    .ToList(),
                Status = JunkStatus.Found
            };
        }

        /// <summary>
        ///     Last line of defence on top of the checks inside the junk scanners: never touch a drive root,
        ///     a Windows or known system folder, or this program's own folder, whatever the scanner returned.
        /// </summary>
        public static bool IsProtected(IJunkResult junk, out string reason)
        {
            reason = null;
            if (junk is not FileSystemJunk fileJunk || fileJunk.Path == null)
                return false;

            var path = fileJunk.Path.FullName;
            if (PathTools.IsDriveRoot(path))
            {
                reason = "drive root";
                return true;
            }

            if (InstalledGuard.IsOutsideLeftoverPlaces(path, out reason))
                return true;

            if (InstalledGuard.IsSharedSystemFolder(path, out var shared))
            {
                reason = $"is in the shared Windows or Microsoft folder \"{shared}\"";
                return true;
            }

            DirectoryInfo directory = fileJunk.Path as DirectoryInfo ?? (fileJunk.Path as FileInfo)?.Directory;
            if (directory == null)
                return false;

            if (fileJunk.Path is DirectoryInfo && (UninstallToolsGlobalConfig.IsKnownFolder(directory)))
            {
                reason = "known system folder";
                return true;
            }

            if (UninstallToolsGlobalConfig.IsSystemDirectory(directory))
            {
                reason = "system directory";
                return true;
            }

            return false;
        }

        /// <summary>True when a registry value points to the folder, or to something below it.</summary>
        public static bool IsReferencedByRegistry(IJunkResult junk, out string reason)
        {
            reason = null;
            if (junk is not FileSystemJunk file || file.Path == null || !RegistryReferences.Current.IsReferenced(file.Path.FullName))
                return false;
            reason = "referenced by registry";
            return true;
        }

        /// <summary>True when the two folders are the same, or one is inside the other, after resolving links.</summary>
        public static bool Overlaps(string a, string b) => InstalledGuard.Overlaps(a, b);

        private static string NormalizeKey(string key) => key?.Trim().Trim('\\');

        /// <summary>
        ///     True when the item is, or could be, a live file of an installed application: a path inside (or
        ///     holding) its install folder, its own uninstall key (or something inside that key), or an item with
        ///     a folder, file, key or value name that the matcher of the junk scanners ties to the name, the publisher
        ///     or the install folder name of any installed application.
        /// </summary>
        public static bool BelongsToInstalledApplication(IJunkResult junk,
            IEnumerable<ApplicationUninstallerEntry> installed, out string reason)
        {
            reason = null;
            return installed != null && BelongsToInstalledApplication(junk, new InstalledIndex(installed), out reason);
        }

        internal static bool BelongsToInstalledApplication(IJunkResult junk, InstalledIndex index, out string reason)
        {
            reason = null;
            if (index == null)
                return false;

            var apps = index.Applications;

            if (junk is FileSystemJunk packaged && packaged.Path != null)
            {
                var family = InstalledGuard.PackageFamilyOf(packaged.Path.FullName);
                if (family != null && (index.PackageFamilies.Count == 0 || index.PackageFamilies.Contains(family)))
                {
                    reason = index.PackageFamilies.Count == 0
                        ? "is the data of a Store package, and the installed Store packages are not known"
                        : $"is the data of the installed Store package \"{family}\"";
                    return true;
                }
            }

            if (junk.Application != null && index.IsInstalled(junk.Application))
            {
                reason = $"is an item of the installed application \"{junk.Application.DisplayName}\"";
                return true;
            }

            if (junk is FileSystemJunk named && named.Path != null &&
                InstalledGuard.IsNamedLikeInstalledApplication(named.Path.FullName, apps, out var namedOwner))
            {
                reason = $"is named like the installed application \"{namedOwner}\" or its publisher";
                return true;
            }

            if (junk is RegistryKeyJunk vendor &&
                InstalledGuard.IsVendorOrProductKey(vendor.FullRegKeyPath, apps, out var keyOwner))
            {
                reason = $"is a vendor or product key of the installed application \"{keyOwner}\"";
                return true;
            }

            foreach (var app in apps)
            {
                if (junk is FileSystemJunk file && file.Path != null &&
                    (Overlaps(file.Path.FullName, app.InstallLocation) ||
                     Overlaps(file.Path.FullName, app.UninstallerLocation)))
                {
                    reason = $"belongs to the installed application \"{app.DisplayName}\"";
                    return true;
                }

                if (junk is RegistryKeyJunk key)
                {
                    var own = NormalizeKey(app.RegistryPath);
                    var path = NormalizeKey(key.FullRegKeyPath);
                    if (!string.IsNullOrEmpty(own) && !string.IsNullOrEmpty(path) &&
                        (string.Equals(path, own, StringComparison.OrdinalIgnoreCase) ||
                         path.StartsWith(own + "\\", StringComparison.OrdinalIgnoreCase)))
                    {
                        reason = $"is the uninstall key of the installed application \"{app.DisplayName}\"";
                        return true;
                    }
                }
            }

            var names = OwnerNames(junk, apps, out var locationOwner, out var tooLarge);
            if (tooLarge)
            {
                reason = "the key can not be read completely, so its owners are not known";
                return true;
            }
            foreach (var name in names)
            {
                var owner = index.FindOwner(name);
                if (owner != null)
                {
                    reason = $"\"{name}\" could be the installed application \"{owner.DisplayName}\", its publisher or its folder";
                    return true;
                }
            }

            if (locationOwner != null)
            {
                reason = $"points into the folder of the installed application \"{locationOwner.DisplayName}\"";
                return true;
            }

            return false;
        }

        /// <summary>
        ///     Every name in the item that can name its owner: folder and file names, key names, and for a
        ///     registry value its name and the names in its data. Other kinds of items give the names in their description.
        /// </summary>
        private static List<string> OwnerNames(IJunkResult junk, IReadOnlyList<ApplicationUninstallerEntry> apps,
            out ApplicationUninstallerEntry locationOwner, out bool tooLarge)
        {
            locationOwner = null;
            tooLarge = false;
            switch (junk)
            {
                case FileSystemJunk file when file.Path != null:
                    return InstalledGuard.PathSegments(file.Path.FullName);

                case RegistryValueJunk value:
                    var names = InstalledGuard.KeySegments(value.FullRegKeyPath);
                    names.AddRange(InstalledGuard.TextSegments(value.ValueName));
                    names.AddRange(InstalledGuard.TextSegments(value.DisplayValueName));
                    var data = InstalledGuard.ValueData(value);
                    names.AddRange(InstalledGuard.TextSegments(data));
                    locationOwner = OwnerOfLocationIn(data, apps);
                    return names;

                case RegistryKeyJunk key:
                    var keyNames = InstalledGuard.KeySegments(key.FullRegKeyPath);
                    var keyData = InstalledGuard.KeyData(key);
                    if (keyData == InstalledGuard.TooLarge)
                    {
                        tooLarge = true;
                        return keyNames;
                    }
                    keyNames.AddRange(InstalledGuard.TextSegments(keyData));
                    locationOwner = OwnerOfLocationIn(keyData, apps);
                    return keyNames;

                default:
                    var text = junk.GetDisplayName();
                    locationOwner = OwnerOfLocationIn(text, apps);
                    return InstalledGuard.TextSegments(text);
            }
        }

        private static ApplicationUninstallerEntry OwnerOfLocationIn(string text, IReadOnlyList<ApplicationUninstallerEntry> apps)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            foreach (var app in apps)
            {
                var location = app.InstallLocation?.Trim().Trim('"').TrimEnd('\\', '/');
                if (!string.IsNullOrEmpty(location) && location.Length > 3 &&
                    text.Contains(location, StringComparison.OrdinalIgnoreCase))
                    return app;
            }
            return null;
        }

        /// <summary>
        ///     Why leftovers can not be removed after the given failures of the scan for installed applications,
        ///     or null when there were none. An application that the scan missed looks uninstalled, and its files look like leftovers.
        /// </summary>
        public static string IncompleteScanProblem(IReadOnlyCollection<FactoryFailure> failures)
        {
            if (failures == null || failures.Count == 0)
                return null;

            var sources = string.Join("; ", failures.Select(x => $"{x.Source} ({x.Error?.GetType().Name}: {x.Error?.Message})"));
            return $"The list of installed applications is incomplete, because {failures.Count} source(s) could not be read: {sources}. " +
                   "No leftovers were removed, because files of an application that is missing from the list would look like leftovers.";
        }

        /// <summary>
        ///     Why the list of installed applications can not be relied on after the given failures of the scan, or
        ///     null when the registry was read. The registry is the main source: without one of its uninstall keys
        ///     a list, an export or a selection misses applications.
        /// </summary>
        public static string RegistryScanProblem(IReadOnlyCollection<FactoryFailure> failures)
        {
            var registry = failures?.Where(x => x.Source == nameof(RegistryFactory)).ToList();
            if (registry == null || registry.Count == 0)
                return null;

            return "The list of installed applications is incomplete, because the registry could not be read: " +
                   string.Join(" ", registry.Select(x => x.Error?.Message));
        }

        /// <summary>
        ///     The text for a scan that only lists items, from the text of <see cref="IncompleteScanProblem" />.
        ///     The items are not removed, but they must not be removed by hand either.
        /// </summary>
        public static string ScanWarning(string incompleteScanProblem) =>
            incompleteScanProblem?.Replace("No leftovers were removed, because",
                "Do not remove the listed items, because");

        /// <summary>Items at or above the minimum level, described, with protected ones marked.</summary>
        public static List<JunkItemReport> Scan(IEnumerable<IJunkResult> found, ConfidenceLevel minimumLevel,
            IEnumerable<ApplicationUninstallerEntry> installed = null, bool checkRegistryReferences = false)
        {
            var result = new List<JunkItemReport>();
            var index = installed == null ? null : new InstalledIndex(installed);
            foreach (var junk in found.Where(j => j.Confidence.GetConfidence() >= minimumLevel))
            {
                var item = Describe(junk);
                if (IsProtected(junk, out var reason) || BelongsToInstalledApplication(junk, index, out reason) ||
                    (checkRegistryReferences && IsReferencedByRegistry(junk, out reason)))
                {
                    item.Status = JunkStatus.Protected;
                    item.Error = "Protected: " + reason;
                }
                result.Add(item);
            }
            return result;
        }

        /// <param name="isCancelled">Checked before every item. Items not reached are not reported.</param>
        /// <param name="cancelled">True when the run stopped early.</param>
        public static List<JunkItemReport> Run(IEnumerable<IJunkResult> found, JunkRunOptions options,
            Func<bool> isCancelled, out bool cancelled)
        {
            cancelled = false;
            var result = new List<JunkItemReport>();
            string backupDirectory = null;
            var index = options.Installed == null ? null : new InstalledIndex(options.Installed);
            var deletedPaths = new List<string>();
            using var recycleBatch = RecycleBatch.Begin();

            foreach (var junk in found.Where(j => j.Confidence.GetConfidence() >= options.MinimumLevel))
            {
                if (isCancelled())
                {
                    cancelled = true;
                    break;
                }

                var item = Describe(junk);
                result.Add(item);

                if (IsProtected(junk, out var reason) ||
                    BelongsToInstalledApplication(junk, index, out reason) ||
                    (options.CheckRegistryReferences && IsReferencedByRegistry(junk, out reason)))
                {
                    item.Status = JunkStatus.Protected;
                    item.Error = "Protected: " + reason;
                    continue;
                }

                if (options.DryRun)
                {
                    item.Status = JunkStatus.WouldDelete;
                    continue;
                }

                // A child of a folder that was just recycled, or an item that is already gone, is not a failure
                if (junk is FileSystemJunk gone && gone.Path != null)
                {
                    var full = gone.Path.FullName;
                    if (deletedPaths.Any(d => full.StartsWith(d.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) ||
                        (!Directory.Exists(full) && !File.Exists(full)))
                    {
                        item.Status = JunkStatus.Skipped;
                        item.Error = "Already removed";
                        continue;
                    }
                }

                if (options.Backup && junk is RegistryValueJunk valueJunk && !InstalledGuard.CanBackUpValue(valueJunk))
                {
                    item.Status = JunkStatus.Failed;
                    item.Error = "Backup failed, item kept: only text values can be exported. Delete it by hand, or use --no-backup";
                    continue;
                }

                try
                {
                    if (options.Backup)
                    {
                        backupDirectory ??= EnsureDirectory(options.BackupDirectory);
                        junk.Backup(backupDirectory);
                    }
                }
                catch (Exception ex)
                {
                    // An item that can't be backed up is not deleted
                    item.Status = JunkStatus.Failed;
                    item.Error = "Backup failed, item kept: " + ex.Message;
                    continue;
                }

                try
                {
                    junk.Delete();
                    item.Status = JunkStatus.Deleted;
                    if (junk is FileSystemJunk done && done.Path != null)
                        deletedPaths.Add(done.Path.FullName);
                }
                catch (Exception ex)
                {
                    item.Status = JunkStatus.Failed;
                    item.Error = ex.Message;
                }
            }

            return result;
        }

        /// <summary>
        ///     Applications whose leftovers may be removed after an uninstall: only those whose uninstall is
        ///     verified (see <see cref="VerifyUninstalled" />). Any other one is still installed as far as the
        ///     guards are concerned, so its files are live files and its leftovers are not offered.
        /// </summary>
        /// <param name="notVerified">Each application that was not verified, with the reason.</param>
        public static List<ApplicationUninstallerEntry> UninstalledEntries(IEnumerable<BulkUninstallEntry> results,
            UninstallVerifier verifier, out List<string> notVerified)
        {
            verifier ??= new UninstallVerifier();
            var verified = new List<ApplicationUninstallerEntry>();
            notVerified = new List<string>();
            foreach (var result in results)
            {
                var entry = result.UninstallerEntry;
                if (result.CurrentStatus != UninstallStatus.Completed)
                {
                    notVerified.Add($"{entry.DisplayName}: the uninstall did not complete ({result.CurrentStatus})");
                    continue;
                }

                var problem = VerifyUninstalled(entry, verifier);
                if (problem == null)
                    verified.Add(entry);
                else
                    notVerified.Add($"{entry.DisplayName}: {problem}");
            }
            return verified;
        }

        /// <summary>
        ///     Null when the application is verifiably gone: nothing shows it is installed, and at least one
        ///     positive signal shows it was there and is not any more (its uninstall key is gone, its MSI product is
        ///     gone, or its install folder, uninstaller or main executable is gone). An application with no such
        ///     proof is never verified. Otherwise the first thing that still shows it is installed, or that no proof exists.
        /// </summary>
        public static string VerifyUninstalled(ApplicationUninstallerEntry entry, UninstallVerifier verifier)
        {
            var proof = false;
            if (!string.IsNullOrEmpty(entry.RegistryPath))
            {
                if (verifier.RegKeyExists(entry))
                    return "its uninstall key still exists";
                proof = true;
            }

            if (entry.BundleProviderKey != Guid.Empty)
            {
                if (verifier.MsiProductExists(entry.BundleProviderKey))
                    return "its MSI product is still installed";
                proof = true;
            }

            var location = entry.InstallLocation;
            if (!string.IsNullOrWhiteSpace(location))
            {
                foreach (var file in new[] { entry.UninstallerFullFilename, entry.GetSortedExecutables().FirstOrDefault() })
                {
                    if (string.IsNullOrWhiteSpace(file) || !Overlaps(file, location))
                        continue;
                    if (verifier.FileExists(file))
                        return $"\"{file}\" is still in its install folder";
                    proof = true;
                }

                if (!verifier.DirectoryExists(location))
                    proof = true;
            }
            return proof ? null : "nothing proves that it is gone (no uninstall key, MSI product, install folder or tracked file)";
        }

        private static string EnsureDirectory(string directory)
        {
            Directory.CreateDirectory(directory);
            return directory;
        }

        /// <summary>Default backup location: one time stamped folder per run.</summary>
        public static string DefaultBackupDirectory(DateTime now) =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BCU-console", "junk-backup", now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture));
    }
}
