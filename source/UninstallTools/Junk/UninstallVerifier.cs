using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.IO;
using UninstallTools.Uninstaller;

namespace UninstallTools.Junk
{
    /// <summary>
    ///     Tells whether an application that was uninstalled is really gone. The checks are properties so that
    ///     tests replace them with fakes.
    /// </summary>
    public sealed class UninstallVerifier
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
        ///     Applications whose leftovers the graphical interface offers after a bulk uninstall: a completed
        ///     uninstall counts only when it is verified (see <see cref="VerifyUninstalled" />), so an uninstaller
        ///     that exits successfully after the user cancelled it does not expose the folder of a live
        ///     application. An invalid entry, or a skipped one whose uninstall key is gone, is kept as it is.
        /// </summary>
        /// <param name="notVerified">Each completed uninstall that could not be verified, with the reason.</param>
        public static List<ApplicationUninstallerEntry> LeftoverTargets(IEnumerable<BulkUninstallEntry> results,
            UninstallVerifier verifier, out List<string> notVerified)
        {
            verifier ??= new UninstallVerifier();
            var targets = new List<ApplicationUninstallerEntry>();
            notVerified = new List<string>();
            foreach (var result in results)
            {
                var entry = result.UninstallerEntry;
                switch (result.CurrentStatus)
                {
                    case UninstallStatus.Completed:
                        var problem = VerifyUninstalled(entry, verifier);
                        if (problem == null)
                            targets.Add(entry);
                        else
                            notVerified.Add($"{entry.DisplayName}: {problem}");
                        break;
                    case UninstallStatus.Invalid:
                        targets.Add(entry);
                        break;
                    case UninstallStatus.Skipped when !entry.IsStillPresent():
                        targets.Add(entry);
                        break;
                }
            }
            return targets;
        }

        /// <summary>The reason that <see cref="VerifyUninstalled" /> gives when nothing shows either way.</summary>
        public const string NoProofMessage = "nothing proves that it is gone (no uninstall key, MSI product, install folder or tracked file)";

        /// <summary>
        ///     Null when the application is verifiably gone: nothing shows it is installed, and at least one
        ///     positive signal shows it was there and is not any more (its uninstall key is gone, its MSI product is
        ///     gone, or its install folder, uninstaller or main executable is gone). An application with no such
        ///     proof is never verified. Otherwise the first thing that still shows it is installed, or that no proof exists.
        /// </summary>
        public static string VerifyUninstalled(ApplicationUninstallerEntry entry, UninstallVerifier verifier)
        {
            verifier ??= new UninstallVerifier();
            var proof = false;
            var keyIsGone = false;
            if (!string.IsNullOrEmpty(entry.RegistryPath))
            {
                if (verifier.RegKeyExists(entry))
                    return "its uninstall key still exists";
                proof = true;
                keyIsGone = true;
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
                var deadSquirrelFolder = keyIsGone ? GetDeadSquirrelFolder(entry, verifier) : null;
                foreach (var file in new[] { entry.UninstallerFullFilename, entry.GetSortedExecutables().FirstOrDefault() })
                {
                    if (string.IsNullOrWhiteSpace(file) || !PathResolver.Overlaps(file, location))
                        continue;
                    // The files that Squirrel keeps after it removed an application do not show that it is installed
                    if (deadSquirrelFolder != null && IsKeptBySquirrel(file, deadSquirrelFolder))
                        continue;
                    if (verifier.FileExists(file))
                        return $"\"{file}\" is still in its install folder";
                    proof = true;
                }

                if (!verifier.DirectoryExists(location))
                    proof = true;
            }
            return proof ? null : NoProofMessage;
        }

        /// <summary>The marker file that Squirrel writes into the folder of an application when it uninstalls it.</summary>
        internal const string SquirrelDeadMarker = ".dead";

        /// <summary>
        ///     True for the files that "Update.exe --uninstall" does not delete: Update.exe and the marker file in the
        ///     folder of the application, and "squirrel.exe" (a copy of Update.exe) in a version folder ("app-1.2.3")
        ///     directly below it. These three stayed after an uninstall of GitHub Desktop 4.0.1.
        /// </summary>
        internal static bool IsKeptBySquirrel(string file, string squirrelFolder)
        {
            try
            {
                var name = Path.GetFileName(file);
                var parent = Path.GetDirectoryName(file);
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(parent))
                    return false;

                if (IsSameFolder(parent, squirrelFolder))
                    return name.Equals(Factory.SquirrelUninstaller.UpdateExeName, StringComparison.OrdinalIgnoreCase)
                           || name.Equals(SquirrelDeadMarker, StringComparison.OrdinalIgnoreCase);

                return name.Equals("squirrel.exe", StringComparison.OrdinalIgnoreCase)
                       && Path.GetFileName(parent).StartsWith("app-", StringComparison.OrdinalIgnoreCase)
                       && IsSameFolder(Path.GetDirectoryName(parent), squirrelFolder);
            }
            catch (SystemException)
            {
                return false;
            }
        }

        private static bool IsSameFolder(string first, string second)
        {
            return !string.IsNullOrEmpty(first) && !string.IsNullOrEmpty(second)
                   && string.Equals(first.TrimEnd('\\', '/'), second.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     The folder of a Squirrel application that Squirrel has uninstalled, or null. "Update.exe --uninstall"
        ///     removes the uninstall key and the application files, but keeps Update.exe itself and writes the
        ///     marker file next to it. Without this rule the uninstaller that stays would always show the
        ///     application as installed.
        /// </summary>
        /// <remarks>Every other file in the folder, such as the main program in a version folder, still shows the application as installed.</remarks>
        private static string GetDeadSquirrelFolder(ApplicationUninstallerEntry entry, UninstallVerifier verifier)
        {
            if (entry.UninstallerKind != UninstallerType.Squirrel)
                return null;

            try
            {
                var uninstaller = entry.UninstallerFullFilename;
                if (string.IsNullOrWhiteSpace(uninstaller)
                    || !string.Equals(Path.GetFileName(uninstaller), Factory.SquirrelUninstaller.UpdateExeName, StringComparison.OrdinalIgnoreCase))
                    return null;

                var folder = Path.GetDirectoryName(uninstaller);
                return !string.IsNullOrEmpty(folder) && verifier.FileExists(Path.Combine(folder, SquirrelDeadMarker)) ? folder : null;
            }
            catch (SystemException)
            {
                return null;
            }
        }
    }
}
