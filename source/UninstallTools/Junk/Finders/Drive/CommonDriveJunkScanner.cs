/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Drive
{
    public class CommonDriveJunkScanner : JunkCreatorBase
    {
        private IEnumerable<DirectoryInfo> _foldersToCheck;

        /// <summary>The folders that are searched. The data and program folders of the running system if null.</summary>
        internal IEnumerable<string> SearchDirs { get; set; }

        /// <summary>The folders that hold applications. The folders of the running system if null.</summary>
        internal InstallLocationTrustEnvironment TrustEnvironment { get; set; }

        /// <summary>
        /// The local application data folder of the user, where Squirrel installs. The folder of the current user if null.
        /// </summary>
        internal string LocalAppData { get; set; }

        public override void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
            base.Setup(allUninstallers);

            var allDirs = SearchDirs ?? UninstallToolsGlobalConfig.JunkSearchDirs.Concat(UninstallToolsGlobalConfig.GetAllProgramFiles());
            var validDirs = allDirs.Attempt(dir =>
                            {
                                var dirinfo = new DirectoryInfo(dir);
                                return dirinfo.Exists ? dirinfo : null;
                            }).Where(x => x != null);
            _foldersToCheck = validDirs.DistinctBy(x => x.FullName.ToLowerInvariant()).ToList();
        }

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            // The folder that Squirrel made for the application is offered by the scanner of the uninstaller kind,
            // which checks it. A name match here would offer it without those checks and add to its score.
            var squirrelFolder = SquirrelApplicationFolder.GetOwnedFolder(target, TrustEnvironment ?? InstallLocationTrustEnvironment.Current, LocalAppData);

            return _foldersToCheck.SelectMany(x => FindJunkRecursively(x, target, squirrelFolder));
        }

        public override string CategoryName => Localisation.Junk_Drive_GroupName;

        private IEnumerable<FileSystemJunk> FindJunkRecursively(DirectoryInfo directory, ApplicationUninstallerEntry uninstaller, string skippedFolder, int level = 0)
        {
            var added = new List<FileSystemJunk>();
            IEnumerable<FileSystemJunk> results = added;

            try
            {
                var dirs = directory.GetDirectories();

                foreach (var dir in dirs)
                {
                    if (UninstallToolsGlobalConfig.IsSystemDirectory(dir))
                        continue;

                    // Nothing inside is searched either: the folder can be a link to the files of something else
                    if (skippedFolder != null && PathTools.PathsEqual(dir.FullName, skippedFolder))
                        continue;

                    FileSystemJunk newNode = null;
                    if (!UninstallToolsGlobalConfig.IsKnownFolder(dir))
                    {
                        var generatedConfidence = GenerateConfidence(dir.GetNameWithoutExtension(), directory.FullName, uninstaller, level, GetOtherInstallLocations(uninstaller),
                            GetOtherUninstallers(uninstaller).Where(x => string.IsNullOrWhiteSpace(x.InstallLocation)).Select(x => x.PublisherTrimmed)).ToList();

                        if (generatedConfidence.Any())
                        {
                            newNode = new FileSystemJunk(dir, uninstaller, this);
                            newNode.Confidence.AddRange(generatedConfidence);

                            if (CheckIfDirIsStillUsed(dir.FullName, GetOtherInstallLocations(uninstaller)))
                                newNode.Confidence.Add(ConfidenceRecords.DirectoryStillUsed);

                            added.Add(newNode);
                        }
                    }

                    if (level > 1) continue;

                    var junkNodes = FindJunkRecursively(dir, uninstaller, skippedFolder, level + 1).ToList();
                    // ReSharper disable once PossibleMultipleEnumeration
                    results = results.Concat(junkNodes);

                    if (newNode != null)
                    {
                        // Check if the directory will have nothing left after junk removal.
                        if (!dir.GetFiles().Any())
                        {
                            var subDirs = dir.GetDirectories();
                            if (!subDirs.Any() || subDirs.All(d => junkNodes.Any(y => PathTools.PathsEqual(d.FullName, y.Path.FullName))))
                                newNode.Confidence.Add(ConfidenceRecords.AllSubdirsMatched);
                        }
                    }
                }

                ConfidenceGenerators.TestForSimilarNames(uninstaller, AllUninstallers, added.Select(x => new KeyValuePair<JunkResultBase, string>(x, x.Path.GetNameWithoutExtension())).ToList());
            }
            catch (Exception ex)
            {
                if (Debugger.IsAttached) throw;
                Trace.WriteLine(ex);
            }

            // ReSharper disable once PossibleMultipleEnumeration
            return results;
        }

        internal static IEnumerable<ConfidenceRecord> GenerateConfidence(string itemName, string itemParentPath,
            ApplicationUninstallerEntry uninstaller, int level, IEnumerable<string> otherInstallLocations = null,
            IEnumerable<string> publishersWithoutLocation = null)
        {
            var baseOutput = ConfidenceGenerators.GenerateConfidence(itemName, itemParentPath, level, uninstaller).ToList();

            // The data folder often carries the short name of the install folder instead of the product name
            // This evidence is weak on its own, so it is limited to the Questionable level. Other findings can raise it.
            if (baseOutput.Count == 0 && ConfidenceGenerators.MatchesInstallFolderName(uninstaller, itemName, otherInstallLocations, publishersWithoutLocation))
            {
                baseOutput.Add(ConfidenceRecords.InstallFolderNameMatch);
                if (UninstallToolsGlobalConfig.IsKnownFolder(itemParentPath))
                    baseOutput.Add(ConfidenceRecords.DirectlyInsideKnownFolder);
            }

            if (!baseOutput.Any(x => x.Change > 0))
                return Enumerable.Empty<ConfidenceRecord>();

            if (UninstallToolsGlobalConfig.QuestionableDirectoryNames.Contains(itemName, StringComparison.OrdinalIgnoreCase))
                baseOutput.Add(ConfidenceRecords.QuestionableDirectoryName);

            return baseOutput;
        }
    }
}
