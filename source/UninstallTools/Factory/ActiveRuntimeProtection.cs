using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace UninstallTools.Factory
{
    /// <summary>
    /// Protects the shared .NET runtime installation that the running process is loaded from.
    /// Removing it breaks every framework-dependent .NET application, including this one.
    /// </summary>
    public static class ActiveRuntimeProtection
    {
        private const string FrameworkDirectoryMarker = @"\shared\Microsoft.NETCore.App\";

        // Examples: "Microsoft .NET Runtime - 8.0.34 (x64)", "Microsoft Windows Desktop Runtime - 8.0.34 (x64)"
        private static readonly Regex RuntimeNameRegex = new(
            @"^Microsoft (?:\.NET Runtime|Windows Desktop Runtime|\.NET Host|\.NET Host FX Resolver) - (?<version>\d+\.\d+\.\d+)(?:[^()]*) \((?<arch>x64|x86|arm64)\)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>
        /// Mark entries of the runtime this process runs on as protected. Does nothing if the process
        /// is self-contained, because then no installed runtime is in use.
        /// </summary>
        public static void MarkProtectedEntries(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            if (!IsFrameworkDependent(RuntimeEnvironment.GetRuntimeDirectory()))
                return;

            MarkProtectedEntries(entries, Environment.Version, RuntimeInformation.ProcessArchitecture);
        }

        /// <summary>
        /// True if the entry is the shared .NET runtime that this process runs on. Unlike the protected flag,
        /// this does not depend on a scan and can not be switched off.
        /// </summary>
        public static bool IsActiveRuntime(ApplicationUninstallerEntry entry) =>
            entry != null && IsFrameworkDependent(RuntimeEnvironment.GetRuntimeDirectory()) &&
            IsActiveRuntimeName(entry.DisplayName, Environment.Version, RuntimeInformation.ProcessArchitecture);

        internal static void MarkProtectedEntries(IEnumerable<ApplicationUninstallerEntry> entries, Version runtimeVersion, Architecture architecture)
        {
            foreach (var entry in entries)
            {
                if (IsActiveRuntimeName(entry.DisplayName, runtimeVersion, architecture))
                    entry.IsProtected = true;
            }
        }

        /// <summary>
        /// True if the runtime directory is inside a shared dotnet installation, as opposed to the application folder of a self-contained app.
        /// </summary>
        internal static bool IsFrameworkDependent(string runtimeDirectory)
        {
            return runtimeDirectory != null &&
                   runtimeDirectory.Contains(FrameworkDirectoryMarker, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsActiveRuntimeName(string displayName, Version runtimeVersion, Architecture architecture)
        {
            if (string.IsNullOrEmpty(displayName) || runtimeVersion == null)
                return false;

            var match = RuntimeNameRegex.Match(displayName.Trim());
            if (!match.Success)
                return false;

            var expectedVersion = string.Create(CultureInfo.InvariantCulture, $"{runtimeVersion.Major}.{runtimeVersion.Minor}.{runtimeVersion.Build}");
            return match.Groups["version"].Value == expectedVersion &&
                   string.Equals(match.Groups["arch"].Value, ArchitectureName(architecture), StringComparison.OrdinalIgnoreCase);
        }

        private static string ArchitectureName(Architecture architecture)
        {
            return architecture switch
            {
                Architecture.X64 => "x64",
                Architecture.X86 => "x86",
                Architecture.Arm64 => "arm64",
                _ => string.Empty
            };
        }
    }
}
