using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using Klocman.Extensions;
using Klocman.Native;
using Klocman.Tools;
using UninstallTools.Factory;

namespace UninstallTools
{
    public static class UninstallToolsGlobalConfig
    {
        static UninstallToolsGlobalConfig()
        {
            AssemblyLocation = Assembly.GetExecutingAssembly().Location;
            if (AssemblyLocation.ContainsAny(new[] { ".dll", ".exe" }, StringComparison.OrdinalIgnoreCase))
                AssemblyLocation = PathTools.GetDirectory(AssemblyLocation);

            var dir = new DirectoryInfo(AssemblyLocation);
            if (dir.Name.StartsWith("win-x") && dir.Parent != null)
                dir = dir.Parent;
            AppLocation = dir.FullName;

            UninstallerAutomatizerPath = Path.Combine(AssemblyLocation, @"UninstallerAutomatizer.exe");
            UninstallerAutomatizerExists = File.Exists(UninstallerAutomatizerPath);

            QuestionableDirectoryNames = new[]
            {
                "install", "settings", "config", "configuration", "users", "data"
            };

            var allKnownFolders = Enum.GetValues<CSIDL>().Attempt(WindowsTools.GetEnvironmentPath)
                                      .Where(x => !string.IsNullOrWhiteSpace(x)).Attempt(Path.GetFullPath)
                                      .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            _downloadsDir = KnownFolders.GetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"));
            if (!string.IsNullOrWhiteSpace(_downloadsDir))
            {
                _downloadsDir = Path.GetFullPath(_downloadsDir);
                allKnownFolders.Add(_downloadsDir);
            }
            else _downloadsDir = null;
            KnownFolderList = allKnownFolders;

            DirectoryNameBlacklist = new[]
            {
                "Microsoft", "Microsoft Games", "Temp", "Programs", "Common", "Common Files", "Clients", "Downloads",
                "Desktop", "Internet Explorer", "Windows", "Windows NT", "Windows Photo Viewer", "Windows Mail",
                "Windows Defender", "Windows Media Player", "Uninstall Information", "Reference Assemblies",
                "InstallShield Installation Information", "Installer", "winsxs", "WindowsApps", "DirectX", "DirectXRedist"
            };

            WindowsDirectory = WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_WINDOWS);

            StockProgramFiles = new[]
            {
                WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_PROGRAM_FILES),
                WindowsTools.GetProgramFilesX86Path(),
                GetProgramFilesArmPath()
            }.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();

            // JunkSearchDirs --------------
            var localData = WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_LOCAL_APPDATA);
            var paths = new List<string>
            {
                WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_PROGRAMS),
                WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_COMMON_PROGRAMS),
                WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_APPDATA),
                WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_COMMON_APPDATA),
                localData
                //Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) danger?
            };

            var appDataParentDir = Path.GetDirectoryName(localData.TrimEnd('\\', '/', ' '));
            if (!string.IsNullOrEmpty(appDataParentDir))
            {
                var lowDir = Path.Combine(appDataParentDir, "LocalLow");
                if (Directory.Exists(lowDir))
                    paths.Add(lowDir);
            }

            var vsPath = Path.Combine(localData, "VirtualStore");
            if (Directory.Exists(vsPath))
                paths.AddRange(Directory.GetDirectories(vsPath));

            JunkSearchDirs = paths.Distinct().ToList();

            AppInfoCachePath = Path.Combine(AssemblyLocation, "InfoCache.xml");

            _pf32 = WindowsTools.GetProgramFilesX86Path();
            _pf64 = WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_PROGRAM_FILES);
            if (string.IsNullOrWhiteSpace(_pf64) || PathTools.PathsEqual(_pf32, _pf64)) _pf64 = null;
        }

        public static bool EnableAppInfoCache
        {
            get => UninstallerFactoryCache != null;
            set
            {
                if (value == EnableAppInfoCache) return;

                if (value) ReloadCache();
                else ClearChache();
            }
        }

        private static void ReloadCache()
        {
            var cachePath = AppInfoCachePath;
            try
            {
                UninstallerFactoryCache = new ApplicationUninstallerFactoryCache(cachePath);
                if (File.Exists(cachePath)) UninstallerFactoryCache.Read();
            }
            catch (SystemException e)
            {
                UninstallerFactoryCache = new ApplicationUninstallerFactoryCache(cachePath);
                Trace.WriteLine("Cache reload failed: " + e);
            }
        }

        public static void ClearChache()
        {
            UninstallerFactoryCache?.Delete();
            UninstallerFactoryCache = null;
        }

        public static string AppInfoCachePath { get; }

        /// <summary>
        ///     Receives every non-fatal error that the library catches while scanning or cleaning up.
        ///     The default shows a dialog (graphical applications). Console programs and services must
        ///     replace it with a reporter that never blocks, for example <see cref="TextWriterErrorReporter" />.
        /// </summary>
        public static IErrorReporter ErrorReporter { get; set; } = new DialogErrorReporter();

        /// <summary>
        ///     Never show a dialog while deleting leftover files. Errors are thrown instead. Console
        ///     programs and services set this, the graphical application leaves it off.
        /// </summary>
        public static bool SuppressDialogs { get; set; }

        /// <summary>
        ///     Milliseconds that a simulated uninstall (dry run) takes per application. The graphical
        ///     application shows the simulation as progress, a console has no use for the wait.
        /// </summary>
        public static int SimulationDelay { get; set; } = 2500;

        /// <summary>
        ///     Pass a caught exception to <see cref="ErrorReporter" />. A failing reporter never
        ///     breaks the operation that reported the error.
        /// </summary>
        internal static void ReportError(Exception ex)
        {
            if (ex == null)
                return;

            try
            {
                ErrorReporter?.Report(ex);
            }
            catch (Exception reporterFailure)
            {
                Trace.WriteLine("Error reporter failed: " + reporterFailure);
            }
        }

        internal static ApplicationUninstallerFactoryCache UninstallerFactoryCache { get; private set; }

        /// <summary>
        ///     Path to directory this assembly sits in.
        /// </summary>
        internal static string AssemblyLocation { get; }
        internal static string AppLocation { get; }

        public static bool AutoDetectCustomProgramFiles { get; set; }

        public static bool AutoDetectScanRemovable { get; set; }

        /// <summary>
        ///     Custom "Program Files" directories. Use with dirs that get used to install applications to.
        /// </summary>
        public static string[] CustomProgramFiles { get; set; }

        /// <summary>
        ///     Directories that the drive scan for applications must not read. Their subdirectories are skipped too.
        /// </summary>
        public static string[] ExcludedScanDirectories { get; set; }

        /// <summary>
        ///     Check if the path is one of the <see cref="ExcludedScanDirectories"/> or is inside of one.
        /// </summary>
        public static bool IsExcludedFromScan(string path)
        {
            var excluded = ExcludedScanDirectories;
            if (excluded == null || excluded.Length == 0 || string.IsNullOrWhiteSpace(path))
                return false;

            return excluded.Any(x => IsFullPath(x) && PathTools.IsPathAtOrInside(x, path));
        }

        // A relative entry would be resolved against the current directory of the process, so it is ignored
        private static bool IsFullPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;

            path = path.Trim().Trim('"').Trim();
            return path.Length > 0 && (Path.IsPathFullyQualified(path) || PathTools.IsDriveRoot(path));
        }

        /// <summary>
        ///     Directory names that should be ignored for safety.
        /// </summary>
        internal static IEnumerable<string> DirectoryNameBlacklist { get; }

        internal static IEnumerable<string> KnownFolderList { get; }

        internal static string WindowsDirectory { get; }

        /// <summary>
        ///     Directories that can contain program junk.
        /// </summary>
        internal static IEnumerable<string> JunkSearchDirs { get; }

        /// <summary>
        ///     Directory names that probably aren't top-level or contain applications.
        /// </summary>
        internal static IEnumerable<string> QuestionableDirectoryNames { get; }

        /// <summary>
        ///     Automatize non-quiet uninstallers.
        /// </summary>
        public static bool QuietAutomatization { get; set; }

        /// <summary>
        ///     Kill stuck automatized uninstallers.
        /// </summary>
        public static bool QuietAutomatizationKillStuck { get; set; }

        public static bool ScanRegistry { get; set; } = true;
        public static bool ScanDrives { get; set; } = true;
        public static bool ScanPreDefined { get; set; } = true;

        public static bool ScanSteam { get; set; } = true;
        public static bool ScanStoreApps { get; set; } = true;

        /// <summary>
        /// List Store apps of all users, not only of the account that runs BCU. Needs administrator rights,
        /// without them the scan falls back to the current user and says so.
        /// </summary>
        public static bool ScanStoreAppsAllUsers { get; set; } = true;

        /// <summary>
        /// Also list framework, resource and optional Store packages. Packages that other packages need, or that
        /// Windows protects, are listed as protected.
        /// </summary>
        public static bool ScanStoreAppComponents { get; set; }
        public static bool ScanOculus { get; set; } = true;
        public static bool ScanEpic { get; set; } = true;
        public static bool ScanWinFeatures { get; set; } = true;
        public static bool ScanWinUpdates { get; set; } = true;
        public static bool ScanChocolatey { get; set; } = true;
        public static bool ScanScoop { get; set; } = true;

        /// <summary>
        ///     Pass --accept-source-agreements to winget. Off by default, because it accepts the terms of the
        ///     winget sources on behalf of the user.
        /// </summary>
        public static bool WingetAcceptSourceAgreements { get; set; }

        /// <summary>
        ///     Uninstall with winget the applications that winget knows as portable packages, also when the entry
        ///     has an uninstall command of its own. Off by default. If winget refuses, the entry's own
        ///     uninstaller is used.
        /// </summary>
        public static bool WingetPreferForPortable { get; set; }

        /// <summary>
        ///     Ask the Windows Package Manager which installed programs it manages, and add the package id, source
        ///     and newest version to the matching entries. Needs the network for the source data.
        /// </summary>
        public static bool ScanWinget { get; set; }

        /// <summary>
        ///     Built-in program files paths.
        /// </summary>
        internal static IEnumerable<string> StockProgramFiles { get; }

        /// <summary>
        ///     Program Files folder of ARM64 applications on ARM64 Windows, usually "Program Files (Arm)". Null if it can't be determined.
        /// </summary>
        private static string GetProgramFilesArmPath()
        {
            var fromEnvironment = Environment.GetEnvironmentVariable("ProgramFiles(Arm)");
            if (!string.IsNullOrWhiteSpace(fromEnvironment))
                return fromEnvironment;

            var root = Path.GetPathRoot(WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_PROGRAM_FILES));
            return string.IsNullOrEmpty(root) ? null : Path.Combine(root, "Program Files (Arm)");
        }

        public static bool UseQuietUninstallDaemon { get; set; }

        /// <summary>
        ///     Directiories containing programs, both built in "Program Files" and user-defined ones. Fast.
        /// </summary>
        internal static IEnumerable<string> GetAllProgramFiles()
        {
            if (CustomProgramFiles == null || CustomProgramFiles.Length == 0)
                return StockProgramFiles;

            // Create copy of custom dirs in case they change
            return StockProgramFiles.Concat(CustomProgramFiles).ToList();
        }

        private static readonly string _pf64, _pf32;
        private static readonly string _downloadsDir;

        /// <summary>
        ///     Get a list of directiories containing programs. Optionally user-defined directories are added.
        ///     The boolean value is true if the directory is confirmed to contain 64bit applications, false if 32bit.
        /// </summary>
        /// <param name="includeUserDirectories">Add user-defined directories.</param>
        internal static List<DirectoryInfo> GetProgramFilesDirectories(bool includeUserDirectories)
        {
            var pfDirectories = new List<string>(2);

            pfDirectories.Add(_pf32);
            if (_pf64 != null) pfDirectories.Add(_pf64);

            if (includeUserDirectories && CustomProgramFiles != null)
                pfDirectories.AddRange(CustomProgramFiles.Where(x => !pfDirectories.Any(y => PathTools.PathsEqual(x, y))));

            pfDirectories.Add(Path.Combine(WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_APPDATA), "Programs"));
            pfDirectories.Add(Path.Combine(WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_LOCAL_APPDATA), "Programs"));
            pfDirectories.Add(Path.Combine(WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_COMMON_APPDATA), "Programs"));

            var output = new List<DirectoryInfo>(pfDirectories.Count);
            foreach (var directory in pfDirectories)
            {
                // Ignore missing or inaccessible directories
                try
                {
                    var di = new DirectoryInfo(directory);
                    if (di.Exists)
                        output.Add(di);
                }
                catch (Exception ex)
                {
                    Debug.Fail("Failed to open dir", ex.Message);
                }
            }

            return output;
        }

        /// <summary>
        /// Check if the path is inside of 64 or 32 bit program files
        /// </summary>
        public static MachineType IsPathInsideProgramFiles(string fullPath)
        {
            if (fullPath.StartsWith(_pf32, StringComparison.InvariantCultureIgnoreCase))
                return MachineType.X86;
            if (_pf64 != null && fullPath.StartsWith(_pf64, StringComparison.InvariantCultureIgnoreCase))
                return MachineType.X64;
            return MachineType.Unknown;
        }

        public static bool IsKnownFolder(string itemParentPath) => KnownFolderList.Any(y => PathTools.PathsEqual(y, itemParentPath));
        public static bool IsKnownFolder(DirectoryInfo dir) => KnownFolderList.Any(y => PathTools.PathsEqual(y, dir.FullName));

        /// <summary>
        ///     Check if dir is a system directory and should be left alone.
        /// </summary>
        public static bool IsSystemDirectory(DirectoryInfo dir)
        {
            return PathTools.IsDriveRoot(dir.FullName)
                   || HasSystemAttribute(dir)
                   || dir.FullName.StartsWith(WindowsDirectory, StringComparison.OrdinalIgnoreCase)
                   || _downloadsDir != null && dir.FullName.StartsWith(_downloadsDir, StringComparison.OrdinalIgnoreCase)
                   || DirectoryNameBlacklist.Any(y => y.Equals(dir.Name, StringComparison.InvariantCultureIgnoreCase));
        }

        // The attributes of a path that does not exist are -1, which has every bit set. Such a path is judged by its text only.
        private static bool HasSystemAttribute(DirectoryInfo dir)
        {
            var attributes = dir.Attributes;
            return (int)attributes != -1 && (attributes & FileAttributes.System) == FileAttributes.System;
        }

        /// <summary>
        ///     Check if dir is a system directory and should be left alone.
        ///     A folder that does not exist is checked by its path only: the Windows directory, the downloads folder and reserved folder names.
        /// </summary>
        public static bool IsSystemDirectory(string installLocation)
        {
            if (string.IsNullOrEmpty(installLocation)) return false;

            // Must run on the raw string: a bare "C:" would otherwise resolve to the current directory of that drive
            if (PathTools.IsDriveRoot(installLocation)) return true;

            try
            {
                return IsSystemDirectory(new DirectoryInfo(installLocation));
            }
            catch (ArgumentException ex)
            {
                Trace.WriteLine(ex);
                // Treat this as a no-touch directory just to be safe
                return true;
            }
            catch (IOException ex)
            {
                Trace.WriteLine(ex);
                // Treat this as a no-touch directory just to be safe
                return true;
            }
        }

        /// <summary>
        ///     Safely try to extract icon from specified file. Return null if failed.
        /// </summary>
        internal static Icon TryExtractAssociatedIcon(string path)
        {
            if (path != null && File.Exists(path))
            {
                try
                {
                    return DrawingTools.ExtractAssociatedIcon(path);
                }
                catch (Exception ex)
                {
                    Debug.Fail(ex.Message);
                }
            }
            return null;
        }

        public static string UninstallerAutomatizerPath { get; }
        public static bool UninstallerAutomatizerExists { get; }
    }
}