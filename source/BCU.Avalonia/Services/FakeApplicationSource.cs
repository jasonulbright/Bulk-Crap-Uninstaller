using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     A fixed list of applications for the designer, for tests and for the sample data switch. It reads nothing
    ///     from the computer.
    /// </summary>
    public sealed class FakeApplicationSource : IApplicationSource
    {
        private readonly IReadOnlyList<ApplicationInfo> _applications;
        private readonly IReadOnlyList<string> _failedSources;

        public FakeApplicationSource() : this(CreateSampleData())
        {
        }

        public FakeApplicationSource(IReadOnlyList<ApplicationInfo> applications, IReadOnlyList<string>? failedSources = null)
        {
            _applications = applications ?? throw new ArgumentNullException(nameof(applications));
            _failedSources = failedSources ?? Array.Empty<string>();
        }

        /// <summary>Number of scans that were started.</summary>
        public int CallCount { get; private set; }

        public Task<ApplicationScanResult> GetApplicationsAsync(IProgress<string>? progress, CancellationToken cancellationToken)
        {
            CallCount++;
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new ApplicationScanResult(_applications, _failedSources));
        }

        public static IReadOnlyList<ApplicationInfo> CreateSampleData()
        {
            const long mb = 1024 * 1024;
            return new[]
            {
                Sample("7-Zip 26.06 (x64)", "Igor Pavlov", "26.06", new DateTime(2026, 11, 22), 5899264, CertificateState.NoCertificate, "NSIS", true,
                    @"C:\Program Files\7-Zip", @"""C:\Program Files\7-Zip\Uninstall.exe""", "https://www.7-zip.org", "X64"),
                Sample("AV1 Video Extension", "Microsoft Corporation", "2.0.35.0", new DateTime(2026, 10, 19), 4347904, CertificateState.StoreApp, "Windows Store App", true),
                Sample("Calculator", "Microsoft Corporation", "11.2607.0.0", new DateTime(2026, 9, 8), 19273728, CertificateState.StoreApp, "Windows Store App", true),
                Sample("Example Media Player", "Example Software", "3.0.21", new DateTime(2026, 8, 2), 172 * mb, CertificateState.Verified, "NSIS", true,
                    @"C:\Program Files\Example Media Player", @"""C:\Program Files\Example Media Player\uninstall.exe""", "https://example.com", "X64", 1),
                Sample("Example Old Tool", string.Empty, string.Empty, new DateTime(2026, 10, 13), 14001152, CertificateState.Unregistered, "Folder removal", true,
                    @"C:\Program Files (x86)\Example Old Tool"),
                Sample("Git", "The Git Development Community", "2.56.1.2", new DateTime(2026, 12, 20), 399705088, CertificateState.Unverified, "Inno Setup", true,
                    @"C:\Program Files\Git", @"""C:\Program Files\Git\unins000.exe""", "https://gitforwindows.org", "X64"),
                Sample("HashTools", "Binary Fortress Software", "4.8.4.0", new DateTime(2026, 9, 9), 79532032, CertificateState.Verified, "Inno Setup", true,
                    @"C:\Program Files (x86)\HashTools", @"""C:\Program Files (x86)\HashTools\unins000.exe""", string.Empty, "X86"),
                Sample("Microsoft Edge", "Microsoft Corporation", "157.0.4341.46", new DateTime(2026, 11, 10), 780 * mb, CertificateState.Verified, "Custom uninstaller", false,
                    @"C:\Program Files (x86)\Microsoft\Edge\Application", string.Empty, string.Empty, "X64", 0, isProtected: true),
                Sample("Microsoft Visual C++ v14 Redistributable (x64) - 14.52.37029", "Microsoft Corporation", "14.52.37029.0", new DateTime(2026, 12, 14), 21977088, CertificateState.Verified, "Windows Installer (MSI)", true,
                    string.Empty, "MsiExec.exe /X{00000000-0000-0000-0000-000000000001}", string.Empty, "X64", 0, isSystemComponent: true),
                Sample("Microsoft Windows Desktop Runtime 10.0.15 (x64)", "Microsoft Corporation", "10.0.15.50000", new DateTime(2026, 11, 11), 301102080, CertificateState.Verified, "Windows Installer (MSI)", true,
                    @"C:\Program Files\dotnet", "MsiExec.exe /X{00000000-0000-0000-0000-000000000002}", string.Empty, "X64"),
                Sample("Mouse Acceleration", "Microsoft Corporation", string.Empty, null, 0, CertificateState.Unregistered, "Custom uninstaller", true, isTweak: true),
                Sample("Notepad++ (64-bit x64)", "Notepad++ Team", "8.9.1", new DateTime(2026, 9, 29), 16 * mb, CertificateState.Verified, "NSIS", true,
                    @"C:\Program Files\Notepad++", @"""C:\Program Files\Notepad++\uninstall.exe""", "https://notepad-plus-plus.org", "X64"),
                Sample("Paint", "Microsoft Corporation", "11.2609.441.0", new DateTime(2026, 11, 18), 457705472, CertificateState.StoreApp, "Windows Store App", true),
                Sample("PowerShell 7-x64", "Microsoft Corporation", "7.6.11.0", new DateTime(2026, 12, 20), 298844160, CertificateState.Verified, "Windows Installer (MSI)", true,
                    @"C:\Program Files\PowerShell\7", "MsiExec.exe /X{00000000-0000-0000-0000-000000000003}", string.Empty, "X64"),
                Sample("Snipping Tool", "Microsoft Corporation", "11.2610.26.0", new DateTime(2026, 12, 17), 613020672, CertificateState.StoreApp, "Windows Store App", true),
                Sample("Windows Terminal", "Microsoft Corporation", "1.25.3551.0", new DateTime(2026, 12, 22), 19438592, CertificateState.StoreApp, "Windows Store App", true),
                Sample("Zeta Archive Viewer", "Zeta Works", "0.9", new DateTime(2026, 7, 4), 3 * mb, CertificateState.NoCertificate, "Custom uninstaller", false,
                    @"C:\Tools\Zeta", @"""C:\Tools\Zeta\remove.exe""", string.Empty, "X86")
            };
        }

        private static ApplicationInfo Sample(string name, string publisher, string version, DateTime? installDate, long sizeBytes,
            CertificateState certificate, string kind, bool quiet, string installLocation = "", string uninstallCommand = "",
            string aboutUrl = "", string architecture = "", int startupEntryCount = 0, bool isSystemComponent = false,
            bool isProtected = false, bool isTweak = false)
        {
            return new ApplicationInfo
            {
                Id = name,
                Name = name,
                Publisher = publisher,
                Version = version,
                InstallDate = installDate,
                SizeBytes = sizeBytes,
                Certificate = certificate,
                UninstallerKind = kind,
                QuietUninstallPossible = quiet,
                InstallLocation = installLocation,
                UninstallCommand = uninstallCommand,
                // A sample with an uninstall command stands for an application that the registry lists
                RegistryPath = string.IsNullOrEmpty(uninstallCommand)
                    ? string.Empty
                    : @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + name,
                AboutUrl = aboutUrl,
                Architecture = architecture,
                StartupEntryCount = startupEntryCount,
                IsSystemComponent = isSystemComponent,
                IsProtected = isProtected,
                IsTweak = isTweak
            };
        }
    }
}
