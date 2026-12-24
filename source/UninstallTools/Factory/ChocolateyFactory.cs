using Klocman.Tools;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UninstallTools.Properties;

namespace UninstallTools.Factory
{
    public sealed class ChocolateyFactory : IIndependantUninstallerFactory
    {
        private static bool GetChocoInfo(out string chocoLocation)
        {
            chocoLocation = null;
            try
            {
                var chocoPath = PathTools.GetFullPathOfExecutable("choco.exe");
                if (string.IsNullOrEmpty(chocoPath)) return false;

                var result = StartProcessAndReadOutput(chocoPath, string.Empty, QuickCommandTimeout);
                if (result != null && result.StartsWith("Chocolatey", StringComparison.Ordinal))
                {
                    chocoLocation = chocoPath;
                    return true;
                }
            }
            catch (SystemException ex)
            {
                Trace.WriteLine("Failed to get Choco info: " + ex);
            }
            return false;
        }

        private static readonly string[] NewlineSeparators = StringTools.NewLineChars.ToArray();

        public IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback)
        {
            var results = new List<ApplicationUninstallerEntry>();

            // Check on every reload in case Chocolatey was uninstalled since last reload
            if (!GetChocoInfo(out var chocoFullFilename)) return results;
            var result = ReadPackageList((args, timeout) => FactoryTools.RunHelper(chocoFullFilename, args, timeout, Encoding.Default));
            if (result == null) return results;

            foreach (var info in SplitPackageBlocks(result))
            {
                if (!TryParsePackageHeader(info, out var appName)) continue;

                var kvps = ExtractPackageInformation(info);
                if (kvps.Count == 0) continue;

                var entry = new ApplicationUninstallerEntry();

                AddInfo(entry, kvps, "Title", (e, s) => e.RawDisplayName = s);

                entry.DisplayVersion = ApplicationEntryTools.CleanupDisplayVersion(appName.Version);
                entry.RatingId = "Choco " + appName.Name;
                entry.UninstallerKind = UninstallerType.Chocolatey;

                AddInfo(entry, kvps, "Summary", (e, s) => e.Comment = s);
                if (string.IsNullOrEmpty(entry.Comment))
                {
                    AddInfo(entry, kvps, "Description", (e, s) => e.Comment = s);
                    if (string.IsNullOrEmpty(entry.Comment))
                        AddInfo(entry, kvps, "Tags", (e, s) => e.Comment = s);
                }

                AddInfo(entry, kvps, "Documentation", (e, s) => e.AboutUrl = s);
                if (string.IsNullOrEmpty(entry.AboutUrl))
                {
                    AddInfo(entry, kvps, "Software Site", (e, s) => e.AboutUrl = s);
                    if (string.IsNullOrEmpty(entry.AboutUrl))
                        AddInfo(entry, kvps, "Chocolatey Package Source", (e, s) => e.AboutUrl = s);
                }

                var psc = new ProcessStartCommand(chocoFullFilename, $"uninstall {appName.Name} -y -r");

                entry.UninstallString = psc.ToString();

                if (entry.RawDisplayName == "Chocolatey")
                    entry.InstallLocation = GetChocoInstallLocation(chocoFullFilename);

                // Prevent chocolatey from trying to run the original uninstaller (it's deleted by now), only remove the package
                psc.Arguments += " -n --skipautouninstaller";
                var junk = new Junk.Containers.RunProcessJunk(entry, null, psc, Localisation.ChocolateyFactory_UninstallInChocolateyJunkName);
                junk.Confidence.Add(Junk.Confidence.ConfidenceRecords.ExplicitConnection);
                junk.Confidence.Add(4);
                entry.AdditionalJunk.Add(junk);

                results.Add(entry);
            }

            return results;
        }

        /// <summary>
        /// Ask Chocolatey for its version and for the list of local packages.
        /// A command that timed out or failed is recorded as a failure of this source.
        /// </summary>
        /// <param name="run">Runs choco with the given arguments and timeout.</param>
        /// <returns>The output of the list command, or null if the list could not be read.</returns>
        internal static string ReadPackageList(Func<string, TimeSpan, FactoryTools.HelperRunResult> run)
        {
            var versionResult = FactoryTools.ReadRequiredOutput(nameof(ChocolateyFactory), "choco --version",
                run("--version", QuickCommandTimeout), QuickCommandTimeout, false);
            if (versionResult == null) return null;

            var versionString = versionResult.Trim();
            if (!Version.TryParse(versionString, out var version))
            {
                ApplicationUninstallerFactory.ReportSourceFailure(nameof(ChocolateyFactory),
                    "choco --version returned text that is not a version: " + versionString);
                return null;
            }

            var listArgs = version >= new Version(2, 0, 0) ? @"list -nocolor --detail" : @"list -lo -nocolor --detail";
            // With the feature useEnhancedExitCodes, a list without results exits with 2
            return FactoryTools.ReadRequiredOutput(nameof(ChocolateyFactory), "choco list",
                run(listArgs, FactoryTools.DefaultHelperTimeout), FactoryTools.DefaultHelperTimeout, false, 0, 2);
        }

        private static readonly System.Text.RegularExpressions.Regex PackageStartRegex =
            new(@"^\w.*\r?\n Title:", System.Text.RegularExpressions.RegexOptions.Multiline);

        /// <summary>
        ///     Split the output of "choco list --detail" into one text block per package.
        ///     The last block runs to the end of the output.
        /// </summary>
        internal static List<string> SplitPackageBlocks(string output)
        {
            var blocks = new List<string>();
            if (string.IsNullOrEmpty(output)) return blocks;

            var matches = PackageStartRegex.Matches(output);
            for (var i = 0; i < matches.Count; i++)
            {
                var begin = matches[i].Index;
                var end = i + 1 < matches.Count ? matches[i + 1].Index : output.Length;
                blocks.Add(output.Substring(begin, end - begin));
            }

            return blocks;
        }

        internal static bool TryParsePackageHeader(string block, out (string Name, string Version) header)
        {
            header = default;
            var lineEnd = block.IndexOfAny(new[] { '\r', '\n' });
            var firstLine = (lineEnd < 0 ? block : block.Substring(0, lineEnd)).Trim();
            var space = firstLine.IndexOf(' ');
            if (space <= 0) return false;

            header = (firstLine.Substring(0, space), firstLine.Substring(space + 1).Trim());
            return true;
        }

        private static string GetChocoInstallLocation(string chocoFullFilename)
        {
            // The path is C:\ProgramData\chocolatey\bin\choco.exe OR C:\ProgramData\chocolatey\choco.exe
            var chocoLocation = Path.GetDirectoryName(chocoFullFilename);
            if (chocoLocation != null && chocoLocation.EndsWith(@"\bin", StringComparison.OrdinalIgnoreCase))
                return chocoLocation.Substring(0, chocoLocation.Length - 4);
            return chocoLocation;
        }

        private static void AddInfo(ApplicationUninstallerEntry target, Dictionary<string, string> source,
            string key, Action<ApplicationUninstallerEntry, string> setter)
        {
            if (source.TryGetValue(key, out var val))
            {
                try
                {
                    setter(target, val);
                }
                catch (SystemException ex)
                {
                    Trace.WriteLine(@"Exception while extracting info from choco: " + ex.Message);
                }
            }
        }

        internal static Dictionary<string, string> ExtractPackageInformation(string result)
        {
            // Parse the console output into lines, then into key-value pairs
            var lines = result.Split(NewlineSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Where(x => x.Length > 2 && x[0] == ' ' && x[1] != ' ' && x.Contains(": "))
                .Select(x => x.TrimStart())
                .SelectMany(x => x.Split(new[] { " | " }, StringSplitOptions.None));

            var kvps = new Dictionary<string, string>();
            foreach (var line in lines)
            {
                var i = line.IndexOf(": ", StringComparison.Ordinal);
                if (i <= 0) continue;

                var key = line.Substring(0, i);
                var val = line.Substring(i + 2);
                if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(val)) continue;

                // Keep the first value when a key repeats
                kvps.TryAdd(key, val);
            }

            return kvps;
        }

        public bool IsEnabled() => UninstallToolsGlobalConfig.ScanChocolatey;
        public string DisplayName => Localisation.Progress_AppStores_Chocolatey;

        private static readonly TimeSpan QuickCommandTimeout = TimeSpan.FromSeconds(30);

        internal static string StartProcessAndReadOutput(string filename, string args, TimeSpan? timeout = null)
        {
            return FactoryTools.ReadOutputOrReportTimeout(filename, args,
                timeout ?? FactoryTools.DefaultHelperTimeout, Encoding.Default, nameof(ChocolateyFactory));
        }
    }
}
