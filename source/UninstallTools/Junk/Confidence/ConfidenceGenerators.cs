/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using Klocman.Tools;
using UninstallTools.Junk.Containers;

namespace UninstallTools.Junk.Confidence
{
    public static class ConfidenceGenerators
    {
        /// <summary>
        /// Names that describe a kind of file or component instead of a product. Matching these by name connects unrelated applications.
        /// </summary>
        private static readonly HashSet<string> GenericNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "update", "updates", "updater", "setup", "install", "installer", "installation", "uninstall", "uninstaller",
            "launcher", "service", "services", "client", "server", "helper", "agent", "application", "applications",
            "program", "programs", "software", "tools", "runtime", "runtimes", "driver", "drivers", "config", "configuration",
            "settings", "plugin", "plugins", "player", "manager", "browser", "common", "shared", "support", "framework",
            "games", "game", "apps", "app", "data", "utilities", "utility", "files", "file", "version", "versions"
        };

        public static IEnumerable<ConfidenceRecord> GenerateConfidence(string itemName, ApplicationUninstallerEntry applicationUninstallerEntry)
        {
            return GenerateConfidence(itemName, null, 0, applicationUninstallerEntry);
        }

        internal static IEnumerable<ConfidenceRecord> GenerateConfidence(string itemName, string itemParentPath, int level, ApplicationUninstallerEntry applicationUninstallerEntry)
        {
            var matchResult = MatchStringToProductName(applicationUninstallerEntry, itemName);

            return GenerateConfidence(itemName, matchResult, itemParentPath, level, applicationUninstallerEntry);
        }

        internal static IEnumerable<ConfidenceRecord> GenerateConfidence(string itemName, int similarityToEntry, string itemParentPath, int level,
            ApplicationUninstallerEntry applicationUninstallerEntry)
        {
            if (similarityToEntry < 0)
                yield break;

            yield return similarityToEntry < 2
                ? ConfidenceRecords.ProductNamePerfectMatch
                : ConfidenceRecords.ProductNameDodgyMatch;

            // Base rating according to path depth. 0 is best
            yield return new ConfidenceRecord(2 - Math.Abs(level) * 2);

            if (ItemNameEqualsCompanyName(applicationUninstallerEntry, itemName))
                yield return ConfidenceRecords.ItemNameEqualsCompanyName;

            if (level > 0)
            {
                if (applicationUninstallerEntry.PublisherTrimmed.ToLowerInvariant()
                    .Contains(PathTools.GetName(itemParentPath).Replace('_', ' ').ToLowerInvariant()))
                    yield return ConfidenceRecords.CompanyNameMatch;
            }

            if (UninstallToolsGlobalConfig.IsKnownFolder(itemParentPath))
                yield return ConfidenceRecords.DirectlyInsideKnownFolder;
        }

        /// <summary>
        /// -1 if match failed, 0 if string matched perfectly, higher if match was worse
        /// </summary>
        internal static int MatchStringToProductName(ApplicationUninstallerEntry applicationUninstallerEntry, string str)
        {
            return MatchStringToName(applicationUninstallerEntry.DisplayNameTrimmed.ToLowerInvariant(),
                applicationUninstallerEntry.PublisherTrimmed.ToLower(), str);
        }

        /// <summary>
        /// True for a name that describes a kind of file or component instead of a product.
        /// </summary>
        public static bool IsGenericName(string name)
        {
            return name != null && GenericNames.Contains(name.Trim());
        }

        /// <summary>
        /// The comparison behind <see cref="MatchStringToProductName" />, for callers that have names instead of an entry.
        /// -1 if match failed, 0 if string matched perfectly, higher if match was worse
        /// </summary>
        /// <param name="productName">Lower case product name without its version number.</param>
        /// <param name="publisher">Lower case publisher name without its company suffix, or an empty string.</param>
        public static int MatchStringToName(string productName, string publisher, string str)
        {
            str = str.Replace('_', ' ').ToLowerInvariant().Trim();
            var lowestLength = Math.Min(productName.Length, str.Length);

            // Don't match short strings
            if (lowestLength <= 4)
                return -1;

            // Don't match generic names, they appear in unrelated applications
            if (GenericNames.Contains(productName) || GenericNames.Contains(str))
                return -1;

            var result = Sift4.SimplestDistance(productName, str, 1);

            // Strings match perfectly
            if (result <= 1)
                return result;

            // If the product name contains company name, try trimming it and testing again
            if (publisher != null && publisher.Length > 4 && productName.Contains(publisher))
            {
                var trimmedProductName = productName.Replace(publisher, "").Trim();
                if (trimmedProductName.Length <= 4)
                    return -1;

                // A generic word that is left, like "version" or "launcher", is not a product name
                if (!GenericNames.Contains(trimmedProductName))
                {
                    var trimmedResult = Sift4.SimplestDistance(trimmedProductName, str, 1);

                    if (trimmedResult <= 1)
                        return trimmedResult;
                }
            }

            var dirToName = str.Contains(productName);
            var nameToDir = productName.Contains(str);

            if (dirToName || nameToDir)
                return 2;

            // Hard cut-off if the difference is more than a third of the checked name
            if (result < lowestLength / 3)
                return result;

            return -1;
        }

        /// <summary>
        /// True if the name is the same as the name of the folder the application is installed in.
        /// Short and generic names never match. Folders that are shared with other applications or are named after the publisher never match.
        /// </summary>
        /// <param name="otherInstallLocations">Install locations of the other installed applications.</param>
        /// <param name="publishersWithoutLocation">Publishers of the other applications that have no install location (suite parts, Steam games). Their folder is unknown, so one with this application's publisher may share the folder.</param>
        internal static bool MatchesInstallFolderName(ApplicationUninstallerEntry applicationUninstallerEntry, string str,
            IEnumerable<string> otherInstallLocations = null, IEnumerable<string> publishersWithoutLocation = null)
        {
            if (string.IsNullOrWhiteSpace(str) || !applicationUninstallerEntry.IsInstallLocationValid()
                || applicationUninstallerEntry.GetInstallLocationTrust() == InstallLocationTrust.None)
                return false;

            var folderName = PathTools.GetName(applicationUninstallerEntry.InstallLocation.TrimEnd('\\', '/'))
                ?.Replace('_', ' ').Trim();
            str = str.Replace('_', ' ').Trim();

            if (string.IsNullOrEmpty(folderName) || folderName.Length <= 4 || GenericNames.Contains(folderName)
                || !folderName.Equals(str, StringComparison.OrdinalIgnoreCase))
                return false;

            // A folder named after the publisher is a container for the data of all of its products
            foreach (var publisher in new[] { applicationUninstallerEntry.Publisher, applicationUninstallerEntry.PublisherTrimmed })
            {
                if (string.IsNullOrWhiteSpace(publisher)) continue;

                if (publisher.Contains(folderName, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            // Also reject when one name is the start of the other, like "NVIDIA" and "NVIDIA Corporation Data"
            var trimmedPublisher = applicationUninstallerEntry.PublisherTrimmed;
            if (!string.IsNullOrWhiteSpace(trimmedPublisher)
                && (folderName.StartsWith(trimmedPublisher, StringComparison.OrdinalIgnoreCase)
                    || trimmedPublisher.StartsWith(folderName, StringComparison.OrdinalIgnoreCase)))
                return false;

            if (!string.IsNullOrWhiteSpace(trimmedPublisher) && publishersWithoutLocation != null
                && publishersWithoutLocation.Any(x => string.Equals(x?.Trim(), trimmedPublisher.Trim(), StringComparison.OrdinalIgnoreCase)))
                return false;

            // Another application installed inside of, at or above this folder shares it
            var installLocation = applicationUninstallerEntry.InstallLocation;
            if (otherInstallLocations != null && otherInstallLocations.Any(other => !string.IsNullOrWhiteSpace(other)
                && (PathTools.SubPathIsInsideBasePath(installLocation, other, true, true)
                    || PathTools.SubPathIsInsideBasePath(other, installLocation, true, true))))
                return false;

            return true;
        }

        // Check if name is the same as publisher, could be "Adobe AIR" getting matched to a folder "Adobe"
        internal static bool ItemNameEqualsCompanyName(ApplicationUninstallerEntry applicationUninstallerEntry, string itemName)
        {
            var publisher = applicationUninstallerEntry.PublisherTrimmed.ToLowerInvariant();
            itemName = itemName.ToLowerInvariant();
            return !publisher.Equals(applicationUninstallerEntry.DisplayNameTrimmed.ToLowerInvariant()) && publisher.Contains(itemName);
        }

        /// <summary>
        /// Check if there are any similar names that match DisplayNameTrimmed, and if there are then add negative confidence to names other than the best match.
        /// This is to avoid e.g. `AppX Extended` matching junk entries from `AppX`
        /// </summary>
        internal static void TestForSimilarNames(ApplicationUninstallerEntry thisUninstaller, IEnumerable<ApplicationUninstallerEntry> otherUninstallers,
            ICollection<KeyValuePair<JunkResultBase, string>> createdJunk)
        {
            if (createdJunk.Count == 0) return;

            var thisDisplayName = thisUninstaller.DisplayNameTrimmed;

            // Another installed copy of the same product (for example another version) shares the folders and keys that are
            // named after the product or its publisher. Keep them below the level that is selected by default.
            if (otherUninstallers.Any(x => IsOtherInstallOfSameProduct(thisUninstaller, x)))
            {
                var publisher = thisUninstaller.PublisherTrimmed;
                foreach (var shared in createdJunk.Where(x => !string.IsNullOrWhiteSpace(x.Value) &&
                             (x.Value.Equals(thisDisplayName, StringComparison.OrdinalIgnoreCase) ||
                              !string.IsNullOrWhiteSpace(publisher) && x.Value.Equals(publisher, StringComparison.OrdinalIgnoreCase))))
                {
                    const int highestQuestionable = 1;
                    var change = Math.Min(ConfidenceRecords.UsedBySimilarNamedApp.Change,
                        highestQuestionable - shared.Key.Confidence.GetRawConfidence());
                    shared.Key.Confidence.Add(new ConfidenceRecord(change, ConfidenceRecords.UsedBySimilarNamedApp.Reason));
                }
            }

            // Check if any of the other apps match any of the entries, as long as the app names don't contain this app's name
            var otherFiltered = otherUninstallers.Where(x => x != thisUninstaller && !x.DisplayNameTrimmed.Contains(thisDisplayName)).ToList();
            var matchingWithOther = createdJunk.Where(x => otherFiltered.Any(y => y.DisplayNameTrimmed.Contains(x.Value)));

            if (createdJunk.Count >= 2)
            {
                // Check for folders with similar names like `AppX Extended` and `AppX` and give confidence penalty to every one other than the best match
                matchingWithOther = matchingWithOther
                    .Concat(createdJunk
                        .Where(x => x.Value.Contains(thisDisplayName) || thisDisplayName.Contains(x.Value))
                        .OrderBy(x => Sift4.SimplestDistance(x.Value, thisDisplayName, 100))
                        .Skip(1))
                    .Distinct();
            }

            foreach (var sketchyJunk in matchingWithOther)
                sketchyJunk.Key.Confidence.Add(ConfidenceRecords.UsedBySimilarNamedApp);
        }

        /// <summary>
        /// True if the other entry has the same product name and is installed in a different folder.
        /// Two entries with the same name and no different folder are treated as one installation, because
        /// many installers register a bundle entry and a package entry for the same files.
        /// </summary>
        internal static bool IsOtherInstallOfSameProduct(ApplicationUninstallerEntry thisUninstaller, ApplicationUninstallerEntry other)
        {
            if (other == null || ReferenceEquals(other, thisUninstaller)) return false;

            var name = thisUninstaller.DisplayNameTrimmed;
            if (string.IsNullOrWhiteSpace(name) || !name.Equals(other.DisplayNameTrimmed, StringComparison.OrdinalIgnoreCase))
                return false;

            if (!PathTools.IsUsableInstallLocation(thisUninstaller.InstallLocation) || !PathTools.IsUsableInstallLocation(other.InstallLocation))
                return false;

            return !PathTools.SubPathIsInsideBasePath(thisUninstaller.InstallLocation, other.InstallLocation, true, true)
                   && !PathTools.SubPathIsInsideBasePath(other.InstallLocation, thisUninstaller.InstallLocation, true, true);
        }
    }
}