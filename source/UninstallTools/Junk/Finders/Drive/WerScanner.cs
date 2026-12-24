/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Drive
{
    public class WerScanner : JunkCreatorBase
    {
        private const string CrashLabel = "AppCrash_";
        private static readonly ICollection<string> Archives;
        private ICollection<string> _werReportPaths;

        static WerScanner()
        {
            Archives = new[]
            {
                WindowsTools.GetEnvironmentPath(Klocman.Native.CSIDL.CSIDL_COMMON_APPDATA),
                WindowsTools.GetEnvironmentPath(Klocman.Native.CSIDL.CSIDL_LOCAL_APPDATA)
            }.SelectMany(x =>new[]
            {
                Path.Combine(x, @"Microsoft\Windows\WER\ReportArchive"),
                Path.Combine(x, @"Microsoft\Windows\WER\ReportQueue")
            }).Where(Directory.Exists)
            .ToArray();
        }

        public override void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
            base.Setup(allUninstallers);

            _werReportPaths = Archives.Attempt(Directory.GetDirectories).SelectMany(x => x).ToArray();
        }

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target) =>
            FindReports(target, _werReportPaths, ReadAppPath);

        /// <param name="readAppPath">Gets the path of the crashed program from a report folder, or null. Replaced by tests.</param>
        internal IEnumerable<IJunkResult> FindReports(ApplicationUninstallerEntry target, IEnumerable<string> reportPaths,
            Func<string, string> readAppPath)
        {
            // Executable names are only reliable when the location belongs to this application alone
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong || !PathTools.IsUsableInstallLocation(target.InstallLocation))
                yield break;

            if (target.SortedExecutables == null || target.SortedExecutables.Length == 0)
                yield break;

            var appExecutables = target.SortedExecutables.Attempt(Path.GetFileName).Where(x => !string.IsNullOrEmpty(x)).ToList();

            foreach (var reportPath in reportPaths)
            {
                if (!ReportIsOfAnExecutable(reportPath, appExecutables)) continue;

                // Another application can have an executable of the same name, the crashed program must be inside the install location
                var appPath = readAppPath(reportPath);
                if (string.IsNullOrWhiteSpace(appPath) || !PathTools.IsPathInsideInstallLocation(target.InstallLocation, appPath)) continue;

                var node = new FileSystemJunk(new DirectoryInfo(reportPath), target, this);
                node.Confidence.Add(ConfidenceRecords.ExplicitConnection);
                yield return node;
            }
        }

        /// <summary>
        /// Read the AppPath line of the Report.wer file in the report folder.
        /// </summary>
        internal static string ReadAppPath(string reportPath)
        {
            try
            {
                var file = Path.Combine(reportPath, "Report.wer");
                if (!File.Exists(file)) return null;

                // The file is UTF-16 with a byte order mark
                foreach (var line in File.ReadLines(file, System.Text.Encoding.Unicode))
                {
                    if (line.StartsWith("AppPath=", StringComparison.OrdinalIgnoreCase))
                        return line.Substring("AppPath=".Length).Trim();
                }
            }
            catch (SystemException ex)
            {
                System.Diagnostics.Trace.WriteLine(ex);
            }
            return null;
        }

        /// <summary>
        /// A report folder is named AppCrash_[executable name]_[hashes]. The whole executable name must match,
        /// "setup" must not match the reports of "setup.exe", nor "app.exe" the reports of "app.exe.config".
        /// </summary>
        internal static bool ReportIsOfAnExecutable(string reportPath, IEnumerable<string> executableNames)
        {
            var folderName = Path.GetFileName(reportPath?.TrimEnd('\\', '/'));
            if (string.IsNullOrEmpty(folderName) || !folderName.StartsWith(CrashLabel, StringComparison.OrdinalIgnoreCase))
                return false;

            return executableNames.Any(x => x.Length > 1
                && folderName.StartsWith(CrashLabel + x + "_", StringComparison.OrdinalIgnoreCase));
        }

        public override string CategoryName => Localisation.Junk_WerReports_GroupName;
    }
}