using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.IO;
using Klocman.Tools;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Junk;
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

        /// <summary>
        ///     An item that can not be deleted because it is in use may be scheduled for deletion at the next restart
        ///     (--restart-delete). The item has passed every other check by then. Off unless the user asked for it.
        /// </summary>
        public bool RestartDelete { get; set; }

        /// <summary>
        ///     The folder of the removed program for an item, or null when none is known. A file or folder is scheduled
        ///     only when it is inside this folder.
        /// </summary>
        public Func<IJunkResult, string> RestartScope { get; set; }

        /// <summary>The queue of the restart. Null uses the queue of Windows. Tests replace it.</summary>
        public IRestartDeleteQueue RestartQueue { get; set; }

        /// <summary>The trusted places for a delete at restart. Null uses the folders of this computer. Tests replace it.</summary>
        public RestartDeleteEnvironment RestartEnvironment { get; set; }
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
        ///     For a scheduled task: never a task of Windows or a task that starts a shared program of Windows.
        /// </summary>
        public static bool IsProtected(IJunkResult junk, out string reason)
        {
            reason = null;
            if (junk is ScheduledTaskJunk taskJunk)
            {
                reason = ScheduledTaskRules.GetProtectionReason(taskJunk.TaskPath, taskJunk.Actions);
                return reason != null;
            }

            if (junk is RegistryKeyJunk keyJunk && InstalledGuard.IsSharedWindowsKey(keyJunk.FullRegKeyPath, junk is RegistryValueJunk))
            {
                reason = "is a key of Windows or of a Microsoft product";
                return true;
            }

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

            // The setup information folder of the application itself is not shared, its container is
            if (InstalledGuard.IsSharedSystemFolder(path, out var shared)
                && !InstallShieldInformationFolder.IsOwnedFolder(junk.Application, path))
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

        /// <summary>
        ///     The target of a leftover search for an application that is not installed any more, made from what
        ///     the caller knows about it. It has no registry key.
        /// </summary>
        public static ApplicationUninstallerEntry CreateUninstalledTarget(string name, string publisher, string location) =>
            new()
            {
                DisplayName = name,
                Publisher = publisher,
                InstallLocation = location,
                IsRegistered = false
            };

        /// <summary>
        ///     The leftovers of the applications that an uninstall run removed. A dry run removes nothing, so its
        ///     applications are still installed, and it must list what the real run deletes. The scan is then told
        ///     that the applications are not installed. Without that, each scanner that offers an item only for an
        ///     application that is gone (a scheduled task in a subfolder of the library is one) offers nothing in a dry run.
        /// </summary>
        /// <param name="removed">The applications whose uninstall is verified, or in a dry run the ones that would run.</param>
        /// <param name="installed">Every application of the scan before the uninstall, with the removed ones.</param>
        /// <param name="scanners">The scanners to run. All scanners of the library if null. Tests pass their own.</param>
        public static List<IJunkResult> FindLeftoversOfUninstall(IList<ApplicationUninstallerEntry> removed,
            ICollection<ApplicationUninstallerEntry> installed, bool isDryRun, IList<IJunkCreator> scanners = null) =>
            (scanners == null
                ? JunkManager.FindJunk(removed, installed, _ => { }, isDryRun)
                : JunkManager.FindJunk(removed, installed, _ => { }, scanners, isDryRun)).ToList();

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
                InstalledGuard.IsVendorOrProductKey(vendor.FullRegKeyPath, apps, out var keyOwner, junk.Application))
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

                if (junk is ScheduledTaskJunk task && task.Actions.Any(x =>
                        Overlaps(x.ProgramPath, app.InstallLocation) || Overlaps(x.ProgramPath, app.UninstallerLocation) ||
                        Overlaps(x.WorkingDirectory, app.InstallLocation) || Overlaps(x.WorkingDirectory, app.UninstallerLocation)))
                {
                    reason = $"starts a program of the installed application \"{app.DisplayName}\"";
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
                // The name is released only when it names the removed product for every installed application that it could belong to
                var owners = index.FindOwners(name);
                if (owners.Count == 0)
                    continue;
                var holder = owners.FirstOrDefault(o => !InstalledGuard.NamesRemovedProduct(name, junk.Application, o));
                if (holder != null)
                {
                    reason = $"\"{name}\" could be the installed application \"{holder.DisplayName}\", its publisher or its folder";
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
                    return InstalledGuard.PathSegmentsBelowInstallParent(file.Path.FullName, file.Application, apps);

                case RegistryValueJunk value:
                    var names = InstalledGuard.KeySegments(value.FullRegKeyPath);
                    names.AddRange(InstalledGuard.TextSegmentsBelowInstallParent(value.ValueName, value.Application, apps));
                    names.AddRange(InstalledGuard.TextSegmentsBelowInstallParent(value.DisplayValueName, value.Application, apps));
                    var data = InstalledGuard.ValueData(value);
                    names.AddRange(InstalledGuard.TextSegmentsBelowInstallParent(data, value.Application, apps));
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

                case ScheduledTaskJunk task:
                    // The folders and the name of the task. The programs are matched by their folders, not by their names
                    return InstalledGuard.KeySegments(task.TaskPath);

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

        /// <summary>
        ///     The items that the run can delete. The run keeps the protected items, so the list that is shown
        ///     before the run does not offer them.
        /// </summary>
        public static List<JunkItemReport> Offered(IEnumerable<JunkItemReport> scanned) =>
            scanned.Where(x => x.Status != JunkStatus.Protected).ToList();

        /// <summary>True when the run asks the user before it deletes: something can be deleted, and the run is real and attended.</summary>
        public static bool NeedsConfirmation(int offeredCount, bool unattended, bool isDryRun) =>
            offeredCount > 0 && !unattended && !isDryRun;

        private static List<string> RemovedPaths(IEnumerable<JunkItemReport> reported) =>
            reported.Where(x => x.Status is JunkStatus.WouldDelete or JunkStatus.Deleted or JunkStatus.ScheduledForRestart ||
                                (x.Status == JunkStatus.Skipped && x.Error == "Already removed"))
                .Select(x => x.Item).ToList();

        /// <summary>
        ///     The lines of the list that the console prints before it removes leftovers: the items that the run can
        ///     delete, and the number of items that it keeps. The list holds what the run does, so it leaves out the protected items.
        /// </summary>
        /// <param name="offered">The items that the run can delete.</param>
        public static List<string> DescribeOffered(IList<JunkItemReport> candidates, bool isDryRun, out List<JunkItemReport> offered)
        {
            offered = Offered(candidates);
            var kept = candidates.Count - offered.Count;
            var lines = new List<string>();
            if (offered.Count == 0)
            {
                lines.Add($"No remaining junk found that can be deleted. {kept} item(s) are protected and are kept.");
                return lines;
            }

            lines.Add(isDryRun
                ? "The following junk items would be permanently deleted:"
                : "The following junk items will be permanently deleted:");
            lines.AddRange(offered.Select(x => x.Item));
            if (kept > 0)
                lines.Add($"{kept} more item(s) are protected and are kept.");
            return lines;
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
            var scheduledPaths = new List<string>();
            using var recycleBatch = RecycleBatch.Begin();

            // A Start Menu folder of a publisher goes after the shortcuts in it, which it needs to be empty
            foreach (var junk in found.Where(j => j.Confidence.GetConfidence() >= options.MinimumLevel)
                         .OrderBy(j => (j as FileSystemJunk)?.Source is StartMenuPublisherFolder ? 1 : 0))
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

                // The folder was empty or held only found shortcuts when it was scanned. It must still be so now
                if (junk is FileSystemJunk menuFolder && menuFolder.Source is StartMenuPublisherFolder && menuFolder.Path != null &&
                    StartMenuPublisherFolder.FindBlockingFile(menuFolder.Path.FullName, RemovedPaths(result)) is { } blocking)
                {
                    item.Status = JunkStatus.Protected;
                    item.Error = "Protected: the folder holds \"" + blocking + "\", which is not removed with it";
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
                    if (scheduledPaths.Any(d => full.StartsWith(d.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)))
                    {
                        item.Status = JunkStatus.Skipped;
                        item.Error = "Already scheduled for the restart with its folder";
                        continue;
                    }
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
                    if (options.RestartDelete && junk is FileSystemJunk inUse && inUse.Path != null)
                    {
                        var scheduled = RestartDelete.Schedule(inUse.Path, options.RestartScope?.Invoke(junk),
                            options.RestartQueue, options.RestartEnvironment);
                        if (scheduled.IsScheduled)
                        {
                            item.Status = JunkStatus.ScheduledForRestart;
                            item.Note = scheduled.Outcome == RestartDeleteOutcome.AlreadyScheduled
                                ? "Already in the list of the restart. Windows deletes it at the next restart. It is not deleted yet."
                                : $"{scheduled.Queued} file(s) and folder(s) are in the list of the restart. They are not deleted yet. Windows deletes them for good at the next restart, by path and without the Recycle Bin. A file that is at a queued path then (for example from a program that is installed again) is deleted too. Files at other paths stay. To cancel: junk pending --remove.";
                            scheduledPaths.Add(inUse.Path.FullName);
                            continue;
                        }

                        item.Status = JunkStatus.Failed;
                        item.Error = $"{ex.Message} Not scheduled for the restart: {scheduled.Reason}";
                        continue;
                    }

                    item.Status = JunkStatus.Failed;
                    item.Error = ex.Message;
                }
            }

            return result;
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
