using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Klocman.IO;
using Klocman.Native;
using Klocman.Tools;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Factory.Json;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Factory
{
    public sealed partial class ScoopFactory : IIndependantUninstallerFactory
    {
        private static string _scoopUserPath;
        private static string _scoopGlobalPath;
        private static string _scriptPath;
        private static string _powershellPath;
        private static readonly JsonContext _jsonContext;

        static ScoopFactory()
        {
            JsonSerializerOptions jsonOptions = new(JsonSerializerDefaults.Web); // ignore property name case
            jsonOptions.Converters.Add(new PowerShellDateTimeOffsetConverter());
            _jsonContext = new JsonContext(jsonOptions);
        }

        private static bool GetScoopInfo()
        {
            try
            {
                var userProfilePath = WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_PROFILE);
                _scoopUserPath = Environment.GetEnvironmentVariable("SCOOP");
                if (string.IsNullOrEmpty(_scoopUserPath))
                    _scoopUserPath = Path.Combine(userProfilePath, "scoop");

                _scoopGlobalPath = Environment.GetEnvironmentVariable("SCOOP_GLOBAL");
                if (string.IsNullOrEmpty(_scoopGlobalPath))
                    _scoopGlobalPath = Path.Combine(WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_COMMON_APPDATA), "scoop");

                if (TrySetScoopRootFromShim())
                    Trace.WriteLine($"[Factory] Detected Scoop shim under {_scoopUserPath}");

                TryApplyScoopConfigOverrides(userProfilePath);
                UpdateScoopScriptPath();

                if (File.Exists(_scriptPath))
                {
                    _powershellPath = PathTools.GetFullPathOfExecutable("powershell.exe");
                    if (!File.Exists(_powershellPath))
                        throw new InvalidOperationException(@"Detected Scoop program installer, but failed to detect PowerShell");

                    return true;
                }
            }
            catch (SystemException ex)
            {
                Trace.WriteLine("Failed to get Scoop info: " + ex);
            }

            return false;
        }

        private static void UpdateScoopScriptPath()
        {
            _scriptPath = string.IsNullOrWhiteSpace(_scoopUserPath)
                ? null
                : Path.Combine(_scoopUserPath, "shims\\scoop.ps1");
        }

        private static bool TrySetScoopRootFromShim()
        {
            foreach (var executableName in new[] { "scoop.cmd", "scoop.ps1" })
            {
                var commandPath = PathTools.GetFullPathOfExecutable(executableName);
                if (string.IsNullOrWhiteSpace(commandPath))
                    continue;

                var shimsDirectory = Path.GetDirectoryName(commandPath);
                if (string.IsNullOrWhiteSpace(shimsDirectory))
                    continue;

                var rootDirectory = Path.GetDirectoryName(shimsDirectory);
                if (string.IsNullOrWhiteSpace(rootDirectory))
                    continue;

                var scriptPath = executableName.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase)
                    ? commandPath
                    : Path.Combine(rootDirectory, "shims\\scoop.ps1");

                if (!File.Exists(scriptPath))
                    continue;

                _scoopUserPath = rootDirectory;
                _scriptPath = scriptPath;
                return true;
            }

            return false;
        }

        private static void TryApplyScoopConfigOverrides(string userProfilePath)
        {
            foreach (var configPath in GetScoopConfigCandidates(userProfilePath).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!File.Exists(configPath))
                    continue;

                try
                {
                    var config = JsonSerializer.Deserialize<ScoopConfig>(File.ReadAllText(configPath));
                    if (!string.IsNullOrWhiteSpace(config?.RootPath))
                        _scoopUserPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(config.RootPath));
                    if (!string.IsNullOrWhiteSpace(config?.GlobalPath))
                        _scoopGlobalPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(config.GlobalPath));

                    Trace.WriteLine($"[Factory] Loaded Scoop config overrides from {configPath}");
                    return;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
                {
                    Trace.WriteLine($"[Factory] Failed to parse Scoop config {configPath}: {ex.Message}");
                }
            }
        }

        private static IEnumerable<string> GetScoopConfigCandidates(string userProfilePath)
        {
            if (!string.IsNullOrWhiteSpace(_scoopUserPath))
                yield return Path.Combine(_scoopUserPath, "config.json");

            if (!string.IsNullOrWhiteSpace(userProfilePath))
                yield return Path.Combine(userProfilePath, ".config\\scoop\\config.json");
        }

        private sealed class ExportInfo
        {
            //public ExportBucketEntry[] Buckets { get; set; }
            public ExportAppEntry[] Apps { get; set; }
        }
        private sealed class ScoopConfig
        {
            [JsonPropertyName("root_path")]
            public string RootPath { get; set; }

            [JsonPropertyName("global_path")]
            public string GlobalPath { get; set; }
        }
        //private sealed class ExportBucketEntry
        //{
        //    public string Name { get; set; }
        //    public string Source { get; set; }
        //    public DateTimeOffset Updated { get; set; }
        //    public ulong Manifests { get; set; }
        //}
        private sealed class ExportAppEntry
        {
            public string Name { get; set; }
            public string Version { get; set; }
            public string Source { get; set; }
            public DateTimeOffset Updated { get; set; }
            public string Info { get; set; }

            [JsonIgnore] public bool IsPublic => Info?.Contains("Global install", StringComparison.InvariantCultureIgnoreCase) == true;
        }

        public IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback)
        {
            var results = new List<ApplicationUninstallerEntry>();
            if (!GetScoopInfo()) return results;

            // Make uninstaller for scoop itself
            var scoopEntry = new ApplicationUninstallerEntry
            {
                RawDisplayName = "Scoop",
                Comment = "Automated program installer",
                AboutUrl = "https://github.com/ScoopInstaller/Scoop",
                InstallLocation = _scoopUserPath,
                IsOrphaned = false,
                RatingId = "Scoop"
            };

            // Make sure the global directory gets removed as well
            var junk = new FileSystemJunk(new DirectoryInfo(_scoopGlobalPath), scoopEntry, null);
            junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            junk.Confidence.Add(4);
            scoopEntry.AdditionalJunk.Add(junk);

            scoopEntry.UninstallString = MakeScoopCommand("uninstall scoop").ToString();
            scoopEntry.UninstallerKind = UninstallerType.PowerShell;
            results.Add(scoopEntry);

            // Make uninstallers for apps installed by scoop
            var result = ReadExport(RunScoopCommand);
            if (string.IsNullOrEmpty(result)) return results;

            var exeSearcher = new AppExecutablesSearcher();

            // JSON export format since July 2022
            try
            {
                var export = JsonSerializer.Deserialize(ExtractJsonObject(result), _jsonContext.ExportInfo);
                foreach (var app in export?.Apps ?? [])
                {
                    if (!IsSafeAppName(app.Name))
                    {
                        Trace.WriteLine("[Factory] Skipping Scoop app with an unsupported name: " + app.Name);
                        continue;
                    }

                    var entry = CreateUninstallerEntry(
                        app.Name, app.Version, app.IsPublic, exeSearcher);

                    entry.InstallDate = app.Updated.LocalDateTime;

                    results.Add(entry);
                }
            }
            // Fallback to plain text export format
            catch (JsonException e)
            {
                var appEntries = result.Split(StringTools.NewLineChars.ToArray(), StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim());
                foreach (var str in appEntries)
                {
                    // Format should be "$app (v:$ver) $global_display $bucket $arch"
                    // app has no spaces, $global_display is *global*, bucket is inside [] brackets like [main]
                    // version should always be there but the check errored out for some users, everything after version is optional
                    string name;
                    string version = null;
                    bool isGlobal = false;
                    var spaceIndex = str.IndexOf(" ", StringComparison.Ordinal);
                    if (spaceIndex > 0)
                    {
                        name = str.Substring(0, spaceIndex);

                        var startIndex = str.IndexOf("(v:", StringComparison.Ordinal);
                        if (startIndex > 0)
                        {
                            var verEndIndex = str.IndexOf(')', startIndex);
                            version = str.Substring(Math.Min(startIndex + 3, str.Length - 1), Math.Max(verEndIndex - startIndex - 3, 0));
                            if (version.Length == 0) version = null;
                        }
                        isGlobal = str.Substring(spaceIndex).Contains("*global*");
                    }
                    else
                    {
                        name = str;
                    }

                    // Make sure that this isn't just a corrupted json export
                    if (string.Equals(name, "\"apps\":", StringComparison.Ordinal) ||
                        string.Equals(name, "\"buckets\":", StringComparison.Ordinal))
                        throw new InvalidDataException("Scoop export is in unkown or invalid format! Try updating Scoop and try again.\n\nContents:\n" + result, e);

                    if (!IsSafeAppName(name))
                    {
                        Trace.WriteLine("[Factory] Skipping Scoop app with an unsupported name: " + name);
                        continue;
                    }

                    var entry = CreateUninstallerEntry(name, version, isGlobal, exeSearcher);

                    results.Add(entry);
                }
            }

            return results;
        }

        private sealed class AppInstall
        {
            public string Bucket { get; set; }
            public string Architecture { get; set; }
        }
        private sealed class AppManifest
        {
            public string Homepage { get; set; }
            [JsonPropertyName("env_add_path"), JsonConverter(typeof(DynamicStringArrayConverter))]
            public string[] EnvAddPath { get; set; }
            [JsonConverter(typeof(DynamicStringArrayConverter))]
            public string[] Bin { get; set; }
            public string[][] Shortcuts { get; set; }
            public IDictionary<string, AppManifestArchitecture> Architecture { get; set; }
        }
        private sealed class AppManifestArchitecture
        {
            public string[] EnvAddPath { get; set; }
            [JsonConverter(typeof(DynamicStringArrayConverter))]
            public string[] Bin { get; set; }
            public string[][] Shortcuts { get; set; }
        }

        public static ApplicationUninstallerEntry CreateUninstallerEntry(
            string name,
            string version,
            bool isGlobal,
            AppExecutablesSearcher searcher)
        {
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = name,
                DisplayVersion = ApplicationEntryTools.CleanupDisplayVersion(version),
                RatingId = "Scoop " + name
            };

            var installDir = Path.Combine(isGlobal ? _scoopGlobalPath : _scoopUserPath, "apps\\" + name);
            if (Directory.Exists(installDir))
                AddInstallDirectoryInformation(entry, installDir, searcher);

            entry.UninstallerKind = UninstallerType.PowerShell;
            entry.UninstallString = MakeScoopCommand(GetUninstallArguments(name, isGlobal)).ToString();

            return entry;
        }

        private static AppManifestArchitecture GetArchitectureSection(AppManifest manifest, AppInstall install)
        {
            if (manifest?.Architecture == null || string.IsNullOrEmpty(install?.Architecture))
                return null;

            return manifest.Architecture.TryGetValue(install.Architecture, out var section) ? section : null;
        }

        internal static string GetUninstallArguments(string name, bool isGlobal)
        {
            return "uninstall " + name + (isGlobal ? " --global" : "");
        }

        /// <summary>
        ///     Remove any text that Scoop printed around the JSON object (warnings, update notices).
        ///     Reads exactly one JSON value starting at the first line that begins with an opening brace
        ///     and ignores everything after it. Returns the input when no JSON object is found.
        /// </summary>
        internal static string ExtractJsonObject(string output)
        {
            if (string.IsNullOrEmpty(output)) return output;

            var start = System.Text.RegularExpressions.Regex.Match(output, @"(?m)^[ \t]*\{");
            if (!start.Success) return output;

            var begin = output.IndexOf('{', start.Index);
            try
            {
                var bytes = Encoding.UTF8.GetBytes(output.Substring(begin));
                var reader = new Utf8JsonReader(bytes);
                reader.Read();
                reader.Skip();
                return Encoding.UTF8.GetString(bytes, 0, (int)reader.BytesConsumed);
            }
            catch (JsonException)
            {
                return output;
            }
        }

        /// <summary>
        ///     Add the persist directory of the app as junk, so the user can choose to remove it.
        /// </summary>
        internal static void AddPersistJunk(ApplicationUninstallerEntry entry, string installDir)
        {
            try
            {
                var appName = Path.GetFileName(installDir.TrimEnd('\\', '/'));
                var scoopRoot = Path.GetDirectoryName(Path.GetDirectoryName(installDir.TrimEnd('\\', '/')));
                if (string.IsNullOrEmpty(appName) || string.IsNullOrEmpty(scoopRoot)) return;

                var persistRoot = Path.GetFullPath(Path.Combine(scoopRoot, "persist"));
                var persistDir = Path.GetFullPath(Path.Combine(persistRoot, appName));
                if (!persistDir.StartsWith(persistRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                    || !Directory.Exists(persistDir))
                    return;

                // Scoop keeps persisted data on purpose, so the folder is listed without any confidence and is not preselected
                var junk = new FileSystemJunk(new DirectoryInfo(persistDir), entry, null);
                entry.AdditionalJunk.Add(junk);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
            {
                Trace.WriteLine($"[Factory] Failed to check Scoop persist directory of {installDir}: {ex.Message}");
            }
        }

        internal static FileSize GetDirectorySize(string directory)
        {
            long bytes = 0;
            try
            {
                // Junctions inside the directory point at persisted data that is not part of the installed version
                var options = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true,
                    AttributesToSkip = FileAttributes.ReparsePoint
                };
                foreach (var file in new DirectoryInfo(directory).EnumerateFiles("*", options))
                    bytes += file.Length;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Trace.WriteLine($"[Factory] Failed to get size of {directory}: {ex.Message}");
            }
            return FileSize.FromBytes(bytes);
        }

        internal static void AddInstallDirectoryInformation(ApplicationUninstallerEntry entry, string installDir, AppExecutablesSearcher searcher)
        {
            List<string> executables = new();
            var currentDir = Path.Combine(installDir, "current");

            // Only the active version counts, older versions stay in sibling directories
            if (Directory.Exists(currentDir))
                entry.EstimatedSize = GetDirectorySize(currentDir);

            try
            {
                var install = JsonSerializer.Deserialize(
                    File.ReadAllText(Path.Combine(currentDir, "install.json")),
                    _jsonContext.AppInstall);

                var manifest = JsonSerializer.Deserialize(
                    File.ReadAllText(Path.Combine(currentDir, "manifest.json")),
                    _jsonContext.AppManifest);

                entry.AboutUrl = manifest.Homepage;

                var archSection = GetArchitectureSection(manifest, install);
                var shortcuts = archSection?.Shortcuts ?? manifest.Shortcuts;
                if (shortcuts != null)
                {
                    var files = shortcuts.Select(x => Path.Combine(currentDir, x[0]))
                                         .Where(File.Exists)
                                         .Select(Path.GetFullPath)
                                         .Distinct(StringComparer.OrdinalIgnoreCase)
                                         .ToList();

                    executables.AddRange(files.Where(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).Concat(files.Where(x => x.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase))));

                    var potentialIcons = files.Where(x => x.EndsWith(".ico", StringComparison.OrdinalIgnoreCase)).Concat(files.Where(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))).ToList();
                    foreach (var potentialIcon in potentialIcons)
                    {
                        try
                        {
                            var icon = potentialIcon.EndsWith(".ico", StringComparison.OrdinalIgnoreCase) ? new Icon(potentialIcon) : DrawingTools.ExtractAssociatedIcon(potentialIcon);
                            if (icon == null || icon.Size == Size.Empty) continue;
                            entry.IconBitmap = icon;
                            break;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($@"Failed to get icon for [{entry.RawDisplayName}] from [{potentialIcon}] - {ex}");
                        }
                    }
                }

                var bin = archSection?.Bin ?? manifest.Bin;
                if (bin != null)
                {
                    var filteredBins = bin.Select(x => Path.Combine(installDir, "current", x))
                                          .Where(File.Exists)
                                          .Select(Path.GetFullPath)
                                          .Except(executables, StringComparer.OrdinalIgnoreCase)
                                          .Where(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase))
                                          .ToList();
                    executables.AddRange(filteredBins);
                }

                var env = archSection?.EnvAddPath ?? manifest.EnvAddPath;
                if (env is { Length: > 0 })
                {
                    currentDir = Path.Combine(currentDir, env[0]);
                }
            }
            catch (IOException)
            { }
            catch (UnauthorizedAccessException)
            { }
            catch (JsonException)
            { }

            if (executables.Any())
            {
                // No need to sort, safe to assume the manifest has the most important executables in first positions
                entry.SortedExecutables = executables.ToArray();
            }
            else
            {
                // Avoid looking for executables in old versions
                entry.InstallLocation = currentDir;
                searcher.AddMissingInformation(entry);
            }

            entry.InstallLocation = installDir;
            AddPersistJunk(entry, installDir);
        }

        public bool IsEnabled() => UninstallToolsGlobalConfig.ScanScoop;
        public string DisplayName => Localisation.Progress_AppStores_Scoop;

        /// <summary>
        /// Read the list of the apps that Scoop installed. An export that timed out or failed is recorded as a
        /// failure of this source. The plain text export of an old Scoop with no apps is empty, so no output is not a failure.
        /// </summary>
        /// <param name="run">Runs scoop with the given arguments.</param>
        /// <returns>The output of the export, or null if the list could not be read.</returns>
        internal static string ReadExport(Func<string, FactoryTools.HelperRunResult> run)
        {
            return FactoryTools.ReadRequiredOutput(nameof(ScoopFactory), "scoop export", run("export"),
                FactoryTools.DefaultHelperTimeout, true);
        }

        private static FactoryTools.HelperRunResult RunScoopCommand(string scoopArgs)
        {
            var command = MakeScoopCommand(scoopArgs);
            return FactoryTools.RunHelper(command.FileName, command.Arguments,
                FactoryTools.DefaultHelperTimeout, Encoding.Default);
        }

        private static ProcessStartCommand MakeScoopCommand(string scoopArgs)
        {
            return MakeScoopCommand(_powershellPath, _scriptPath, scoopArgs);
        }

        // Without -File a quoted script path is only a string expression, so the script never runs when the path has a space
        internal static ProcessStartCommand MakeScoopCommand(string powershellPath, string scriptPath, string scoopArgs)
        {
            return new ProcessStartCommand(powershellPath, $"-NoProfile -ExecutionPolicy Unrestricted -File \"{scriptPath}\" {scoopArgs}");
        }

        /// <summary>
        ///     Scoop app names are single words. Anything else would be split or interpreted
        ///     when it is placed in the uninstall command line.
        /// </summary>
        internal static bool IsSafeAppName(string name)
        {
            return !string.IsNullOrEmpty(name) && System.Text.RegularExpressions.Regex.IsMatch(name, @"^[A-Za-z0-9][A-Za-z0-9._@+-]*$");
        }


        [JsonSerializable(typeof(ExportInfo))]
        [JsonSerializable(typeof(AppInstall))]
        [JsonSerializable(typeof(AppManifest))]
        private sealed partial class JsonContext : JsonSerializerContext
        { }
    }
}
