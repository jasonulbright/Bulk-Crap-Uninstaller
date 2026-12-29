/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk
{
    public static class JunkManager
    {
        /// <summary>
        /// One scanner can return at most this many registry items for one application before the result set is
        /// considered implausible. A single application normally owns tens of keys; a match of this size means the search
        /// was too broad. The value is a configured limit, not a measurement.
        /// </summary>
        internal const int MaxRegistryResultsPerScannerAndTarget = 200;

        /// <summary>
        /// A registry key with more subkeys than this is a container shared by many components, not a key of one application.
        /// The value is a configured limit, not a measurement.
        /// </summary>
        internal const int MaxSubKeysOfOfferedKey = 100;

        /// <summary>
        /// One scanner can return at most this many scheduled tasks for one application before the result set is
        /// considered implausible. The value is a configured limit, not a measurement.
        /// </summary>
        internal const int MaxScheduledTaskResultsPerScannerAndTarget = 20;

        private static IEnumerable<IJunkResult> CleanUpResults(IEnumerable<IJunkResult> input)
        {
            return CleanUpResults(input, GetRegistrySubKeyCount);
        }

        /// <param name="getSubKeyCount">Gets the number of subkeys of a registry key, or null if it can't be read.</param>
        /// <param name="environment">The folders that are never offered. The folders of the running system if null.</param>
        internal static IEnumerable<IJunkResult> CleanUpResults(IEnumerable<IJunkResult> input, Func<string, int?> getSubKeyCount,
            InstallLocationTrustEnvironment environment = null)
        {
            var prohibitedLocations = GetProhibitedLocations();
            environment ??= InstallLocationTrustEnvironment.Current;

            return RemoveDuplicates(input)
                .Select(LimitSquirrelFolder)
                .Where(x => JunkDoesNotPointToDirectories(x, prohibitedLocations))
                .Where(x => JunkIsNotProtectedFolder(x, environment))
                .Where(JunkDoesNotPointToSelf)
                .Where(x => RegistryKeyIsSafeToOffer(x, getSubKeyCount))
                .Where(ScheduledTaskIsSafeToOffer);
        }

        /// <summary>
        /// Safety net for scheduled tasks, whatever scanner produced them. Never offer a task of Windows, a task
        /// with an action that starts no program by a command line, or a task that starts a shared program of Windows.
        /// </summary>
        private static bool ScheduledTaskIsSafeToOffer(IJunkResult result)
        {
            if (result is not ScheduledTaskJunk taskJunk)
                return true;

            var reason = ScheduledTaskRules.GetProtectionReason(taskJunk.TaskPath, taskJunk.Actions);
            if (reason == null)
                return true;

            Trace.WriteLine($"Scheduled task not offered, {reason}: {taskJunk.TaskPath}");
            return false;
        }

        /// <summary>
        /// The highest score of the folder that Squirrel made for an application: the top of the Good level.
        /// </summary>
        internal const int MaxSquirrelFolderScore = 4;

        /// <summary>
        /// Other scanners can find the folder of a Squirrel application too, and the merged item adds up their scores.
        /// The folder also holds data that the application wrote, so the merged item never goes above Good.
        /// </summary>
        private static IJunkResult LimitSquirrelFolder(IJunkResult result)
        {
            if (!result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.SquirrelApplicationFolder))
                return result;

            var excess = result.Confidence.GetRawConfidence() - MaxSquirrelFolderScore;
            if (excess > 0)
                result.Confidence.Add(new ConfidenceRecord(-excess, Localisation.ConfidencePart_SquirrelFolderLimit));

            return result;
        }

        private static int? GetRegistrySubKeyCount(string fullKeyPath)
        {
            try
            {
                using var key = RegistryTools.OpenRegistryKey(fullKeyPath, false, true);
                return key?.SubKeyCount;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or ObjectDisposedException)
            {
                Trace.WriteLine(ex);
                return null;
            }
        }

        private static readonly string[] ProtectedRegistryContainerKeys = BuildProtectedRegistryContainerKeys();

        private static string[] BuildProtectedRegistryContainerKeys()
        {
            var results = new List<string>();
            foreach (var hive in new[] { "HKEY_LOCAL_MACHINE", "HKEY_CURRENT_USER" })
            {
                var software = hive + @"\SOFTWARE";
                results.Add(hive);
                results.Add(software);
                results.Add(software + @"\Wow6432Node");

                foreach (var parent in new[] { software, software + @"\Wow6432Node" })
                {
                    results.Add(parent + @"\Classes");
                    results.Add(parent + @"\Microsoft");
                    results.Add(parent + @"\Policies");
                    results.Add(parent + @"\Classes\Wow6432Node");

                    foreach (var classes in new[] { parent + @"\Classes", parent + @"\Classes\Wow6432Node" })
                    {
                        foreach (var name in new[] { "CLSID", "Interface", "TypeLib", "AppID", "Installer", "MIME", "Local Settings" })
                            results.Add(classes + @"\" + name);
                    }
                }
            }

            results.Add(@"HKEY_LOCAL_MACHINE\SYSTEM");
            results.Add(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet");
            results.Add(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services");
            results.Add(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion");
            results.Add(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
            results.Add(@"HKEY_LOCAL_MACHINE\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall");
            results.Add(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
            return results.ToArray();
        }

        /// <summary>
        /// Safety net for registry keys, whatever scanner produced them. Never offer a container key itself
        /// (for example SOFTWARE\Classes or Classes\CLSID), and never offer a key with a very large number
        /// of subkeys unless its name matches the product. Registry values are not affected.
        /// </summary>
        private static bool RegistryKeyIsSafeToOffer(IJunkResult result, Func<string, int?> getSubKeyCount)
        {
            if (result is not RegistryKeyJunk keyJunk || result is RegistryValueJunk)
                return true;

            var path = keyJunk.FullRegKeyPath.Replace('/', '\\').TrimEnd('\\').Trim();
            if (path.StartsWith("HKLM\\", StringComparison.OrdinalIgnoreCase))
                path = "HKEY_LOCAL_MACHINE" + path.Substring(4);
            else if (path.StartsWith("HKCU\\", StringComparison.OrdinalIgnoreCase))
                path = "HKEY_CURRENT_USER" + path.Substring(4);

            if (ProtectedRegistryContainerKeys.Contains(path, StringComparer.OrdinalIgnoreCase))
            {
                Trace.WriteLine("Registry key not offered, it is a shared container key: " + keyJunk.FullRegKeyPath);
                return false;
            }

            if (keyJunk.Application != null && !string.IsNullOrWhiteSpace(keyJunk.RegKeyName)
                && ConfidenceGenerators.MatchStringToProductName(keyJunk.Application, keyJunk.RegKeyName) >= 0)
                return true;

            var subKeyCount = getSubKeyCount(keyJunk.FullRegKeyPath);
            if (subKeyCount > MaxSubKeysOfOfferedKey)
            {
                Trace.WriteLine($"Registry key not offered, it has {subKeyCount} subkeys and its name does not match the product: {keyJunk.FullRegKeyPath}");
                return false;
            }

            return true;
        }

        /// <summary>
        /// If one scanner returned an implausible number of registry items or scheduled tasks for one application, the matching rule was too
        /// broad. Such items lose their explicit connection and get a penalty, so that they are not suggested for removal.
        /// </summary>
        internal static void ApplyResultSetGuard(IReadOnlyCollection<IJunkResult> scannerResults)
        {
            var registryResults = scannerResults.OfType<RegistryKeyJunk>().ToList();
            if (registryResults.Count > MaxRegistryResultsPerScannerAndTarget)
            {
                foreach (var result in registryResults)
                {
                    result.Confidence.Remove(ConfidenceRecords.ExplicitConnection);
                    result.Confidence.Add(ConfidenceRecords.TooManyMatches);
                }
            }

            var taskResults = scannerResults.OfType<ScheduledTaskJunk>().ToList();
            if (taskResults.Count > MaxScheduledTaskResultsPerScannerAndTarget)
            {
                foreach (var result in taskResults)
                {
                    result.Confidence.Remove(ConfidenceRecords.ExplicitConnection);
                    result.Confidence.Remove(ConfidenceRecords.ScheduledTaskStartsProgramOfApplication);
                    result.Confidence.Add(ConfidenceRecords.TooManyMatches);
                }
            }
        }

        /// <summary>
        /// Make sure that the junk result doesn't point to this application.
        /// </summary>
        private static bool JunkDoesNotPointToSelf(IJunkResult x)
        {
            if (x is FileSystemJunk fileSystemJunk)
            {
                return fileSystemJunk.Path == null || 
                       !fileSystemJunk.Path.FullName.StartsWith(UninstallToolsGlobalConfig.AppLocation, StringComparison.OrdinalIgnoreCase);
            }

            if (x is StartupJunkNode startupJunk)
            {
                return startupJunk.Entry?.CommandFilePath == null || 
                       !startupJunk.Entry.CommandFilePath.StartsWith(UninstallToolsGlobalConfig.AppLocation, StringComparison.OrdinalIgnoreCase);
            }

            if (x is ScheduledTaskJunk taskJunk)
            {
                return !taskJunk.Actions.Any(action =>
                    PathTools.IsPathAtOrInside(UninstallToolsGlobalConfig.AppLocation, action.ProgramPath)
                    || PathTools.IsPathAtOrInside(UninstallToolsGlobalConfig.AppLocation, action.WorkingDirectory));
            }

            return true;
        }

        /// <summary>
        /// Merge duplicate junk entries and their confidence parts
        /// </summary>
        private static IEnumerable<IJunkResult> RemoveDuplicates(IEnumerable<IJunkResult> input)
        {
            foreach (var appGroup in input.GroupBy(x => x.Application))
            {
                foreach (var group in appGroup.GroupBy(x => PathTools.NormalizePath(x.GetDisplayName()).ToLowerInvariant()))
                {
                    IJunkResult firstJunkResult = null;
                    foreach (var junkResult in group)
                    {
                        if (firstJunkResult == null)
                            firstJunkResult = junkResult;
                        else
                            firstJunkResult.Confidence.AddRange(junkResult.Confidence.ConfidenceParts);
                    }

                    if (firstJunkResult != null)
                        yield return firstJunkResult;
                }
            }
        }

        /// <summary>
        /// Drive roots, the folders that hold installed applications and everything that contains them (profile, AppData,
        /// the Users folder) are never offered, whichever scanner produced them.
        /// </summary>
        private static bool JunkIsNotProtectedFolder(IJunkResult result, InstallLocationTrustEnvironment environment)
        {
            if (result is not FileSystemJunk { Path: not null } fileSystemJunk)
                return true;

            if (!InstallLocationTrustClassifier.IsProtectedFolder(fileSystemJunk.Path.FullName, environment))
                return true;

            Trace.WriteLine("Folder not offered, it is a drive root or a folder that holds applications: " + fileSystemJunk.Path.FullName);
            return false;
        }

        private static bool JunkDoesNotPointToDirectories(IJunkResult arg, HashSet<string> prohibitedDirs)
        {
            if (arg is not FileSystemJunk fileSystemJunk)
                return true;

            return !prohibitedDirs.Contains(fileSystemJunk.Path.FullName.ToLowerInvariant());
        }

        /// <summary>
        /// Prevent suggesting removing special directories if the app for some reason was installed into them or otherwise used them
        /// </summary>
        private static HashSet<string> GetProhibitedLocations()
        {
            var results = new HashSet<string>();

            void AddRange(IEnumerable<string> paths)
            {
                foreach (var path in paths
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Attempt(System.IO.Path.GetFullPath)
                    .Select(x => x.ToLowerInvariant()))
                {
                    results.Add(path);
                }
            }

            AddRange(Enum.GetValues<Klocman.Native.CSIDL>().Attempt(WindowsTools.GetEnvironmentPath));

            var knownFolderstype = Type.GetType("Windows.Storage.KnownFolders, Microsoft.Windows.SDK.NET", false);
            // Might not be available on some systems
            if (knownFolderstype != null)
            {
                try
                {
                    AddRange(knownFolderstype.GetProperties().Select(TryGetKnownFolderPath));
                }
                catch (Exception ex)
                {
                    Trace.WriteLine("Failed to collect KnownFolders: " + ex);
                }
            }

            return results;
        }

        /// <summary>
        /// Read a Windows.Storage.KnownFolders property. Shell folders that do not exist on the system
        /// (HomeGroup on Windows 11) throw a COMException, which is expected and yields null.
        /// </summary>
        internal static string TryGetKnownFolderPath(System.Reflection.PropertyInfo property)
        {
            try
            {
                return (property.GetValue(null) as Windows.Storage.StorageFolder)?.Path;
            }
            catch (System.Reflection.TargetInvocationException ex) when (ex.InnerException is System.Runtime.InteropServices.COMException)
            {
                return null;
            }
            catch (Exception ex)
            {
                Trace.WriteLine("Failed to read known folder " + property.Name + ": " + ex);
                return null;
            }
        }

        /// <param name="targetsAreNotInstalled">
        /// The caller states that no target is installed: targets that are made from a name and a folder and have
        /// no registry key, or the targets of a preview of an uninstall, which are still installed. Scanners that
        /// offer items only for an application that is gone (scheduled tasks, the folder of a Squirrel application,
        /// the setup information folder of InstallShield) then do not ask a target whether it is still present.
        /// The result is the list that the scan gives after the targets are uninstalled.
        /// </param>
        public static IEnumerable<IJunkResult> FindJunk(IEnumerable<ApplicationUninstallerEntry> targets,
            ICollection<ApplicationUninstallerEntry> allUninstallers, ListGenerationProgress.ListGenerationCallback progressCallback,
            bool targetsAreNotInstalled = false)
        {
            progressCallback(new ListGenerationProgress(-1, 0, Localisation.Junk_Progress_Startup));

            var scanners = ReflectionTools.GetTypesImplementingBase<IJunkCreator>()
                .Attempt(Activator.CreateInstance)
                .Cast<IJunkCreator>()
                .ToList();

            return FindJunk(targets, allUninstallers, progressCallback, scanners, targetsAreNotInstalled);
        }

        /// <summary>
        /// A scan with the given scanners, with the statement of the caller about the targets passed to each of them.
        /// </summary>
        public static IEnumerable<IJunkResult> FindJunk(IEnumerable<ApplicationUninstallerEntry> targets,
            ICollection<ApplicationUninstallerEntry> allUninstallers, ListGenerationProgress.ListGenerationCallback progressCallback,
            IList<IJunkCreator> scanners, bool targetsAreNotInstalled)
        {
            var targetEntries = targets as IList<ApplicationUninstallerEntry> ?? targets.ToList();
            MarkTargetsAsNotInstalled(scanners, targetsAreNotInstalled, targetEntries);

            return FindJunk(targetEntries, allUninstallers, progressCallback, scanners);
        }

        internal static void MarkTargetsAsNotInstalled(IEnumerable<IJunkCreator> scanners, bool targetsAreNotInstalled,
            ICollection<ApplicationUninstallerEntry> targets = null)
        {
            foreach (var scanner in scanners.OfType<Finders.JunkCreatorBase>())
            {
                scanner.TargetsAreNotInstalled = targetsAreNotInstalled;
                scanner.TargetsOfScan = targetsAreNotInstalled && targets != null
                    ? new HashSet<ApplicationUninstallerEntry>(targets, ReferenceEqualityComparer.Instance)
                    : null;
            }
        }

        internal static IEnumerable<IJunkResult> FindJunk(IEnumerable<ApplicationUninstallerEntry> targets,
            ICollection<ApplicationUninstallerEntry> allUninstallers, ListGenerationProgress.ListGenerationCallback progressCallback,
            IList<IJunkCreator> scanners)
        {
            foreach (var junkCreator in scanners)
            {
                junkCreator.Setup(allUninstallers);
            }

            var results = new List<IJunkResult>();
            var scanErrors = new List<Exception>();
            var targetEntries = targets as IList<ApplicationUninstallerEntry> ?? targets.ToList();
            InstallLocationTrustClassifier.Prepare(targetEntries, allUninstallers);
            var progress = 0;
            foreach (var junkCreator in scanners)
            {
                var scannerProgress = new ListGenerationProgress(progress++, scanners.Count, junkCreator.CategoryName);

                var entryProgress = 0;
                foreach (var target in targetEntries)
                {
                    scannerProgress.Inner = new ListGenerationProgress(entryProgress++, targetEntries.Count, target.DisplayName);
                    progressCallback(scannerProgress);

                    // Results found before a scanner throws are kept
                    var found = new List<IJunkResult>();
                    try { found.AddRange(junkCreator.FindJunk(target)); }
                    catch (SystemException ex) { scanErrors.Add(ex); }

                    ApplyResultSetGuard(found);
                    results.AddRange(found);
                }
            }

            ReportScanErrors(scanErrors);

            progressCallback(new ListGenerationProgress(-1, 0, Localisation.Junk_Progress_Finishing));

            var startMenuFolders = new StartMenuPublisherFolder();
            foreach (var target in targetEntries)
            {
                results.AddRange(target.AdditionalJunk);
                results.AddRange(startMenuFolders.Find(target, results));
            }

            return CleanUpResults(results);
        }

        /// <summary>
        /// Most distinct errors that a scan summary lists. The configured limit keeps the summary readable.
        /// </summary>
        internal const int MaxListedScanErrors = 10;

        /// <summary>
        /// Report the errors of one scan as a single error, so that a graphical application shows one message instead of
        /// one for every application and scanner. Equal errors are listed once.
        /// </summary>
        internal static void ReportScanErrors(IReadOnlyCollection<Exception> errors)
        {
            if (errors.Count == 0)
                return;

            var distinct = errors.GroupBy(x => x.GetType().FullName + ": " + x.Message).Select(x => x.First()).ToList();
            var message = $"{errors.Count} errors while looking for leftovers, {distinct.Count} different.";
            if (distinct.Count > MaxListedScanErrors)
                message += $" The first {MaxListedScanErrors} are listed.";

            UninstallToolsGlobalConfig.ReportError(new AggregateException(message, distinct.Take(MaxListedScanErrors)));
        }

        public static IEnumerable<IJunkResult> FindProgramFilesJunk(
            ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
            var pfScanner = new ProgramFilesOrphans();
            pfScanner.Setup(allUninstallers);
            return CleanUpResults(pfScanner.FindAllJunk().ToList());
        }
    }
}