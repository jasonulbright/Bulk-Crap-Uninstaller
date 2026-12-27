using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     A fixed list of applications for the designer, for tests and for the sample data and demo switches. It
    ///     reads nothing from the computer.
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
            }.Select(WithActionData).ToArray();
        }

        /// <summary>
        ///     A longer list for a look at the layout: 80 applications with every certificate state, a protected
        ///     application, system components, tweaks, Store apps, applications with no valid uninstaller, and
        ///     names, publishers and sizes of every length. The names are made up or generic. Nothing is read
        ///     from the computer.
        /// </summary>
        public static IReadOnlyList<ApplicationInfo> CreateDemoData()
        {
            const long mb = 1024 * 1024;
            string[] names =
            {
                "3D Model Viewer", "7-Zip 26.06 (x64)", "@Home Network Tools", "Acorn Audio Editor", "Alder Backup",
                "Amber Notes", "Aspen Remote Desktop", "Atlas Map Studio", "Basalt Disk Tools", "Beacon Mail",
                "Birch PDF Reader", "Bluebird Chat", "Calculator", "Cedar Code Editor", "Cinder Screen Recorder",
                "Clover Password Manager", "Comet Download Manager", "Coral Photo Library", "Delta Database Browser",
                "Dune File Sync", "Echo Voice Recorder", "Ember Terminal", "Example Media Player",
                "Example Old Tool", "Falcon FTP Client", "Fern Font Manager", "Flint Build Tools 2026 (x64) - Long Term Servicing Channel with Extended Component Pack",
                "Garnet Game Launcher", "Git", "Glacier Archive Manager", "Harbor Container Desktop", "HashTools",
                "Hazel Image Converter", "Indigo Diagram Designer", "Iris Color Picker", "Jade Java Runtime 21 (64-bit)",
                "Juniper VPN Client", "Kestrel Benchmark", "Kite Keyboard Layouts", "Lark Language Pack (English)",
                "Lumen Display Calibration", "Maple Markdown Editor", "Microsoft Edge",
                "Microsoft Visual C++ v14 Redistributable (x64) - 14.52.37029", "Microsoft Windows Desktop Runtime 10.0.15 (x64)",
                "Mouse Acceleration", "Nimbus Cloud Drive", "Notepad++ (64-bit x64)", "Nova Printer Driver",
                "Oak Office Suite", "Onyx Partition Editor", "Orchid Screenshot Tool", "Paint", "Pebble Podcast Player",
                "Pine Python 3.14 (64-bit)", "PowerShell 7-x64", "Quartz Query Tool", "Quill Journal",
                "Raven Registry Cleaner", "Reef Remote Support", "Sage Spreadsheet Viewer", "Slate System Monitor",
                "Snipping Tool", "Sparrow Subtitle Editor", "Tern Torrent Client", "Thistle Theme Pack",
                "Topaz Video Converter", "Umber USB Imager", "Unity Updater Service", "Vale Virtual Machine Platform",
                "Vesper Video Player", "Willow Web Browser", "Windows Terminal", "Wren Wallpaper Engine",
                "Xenon XML Editor", "Yarrow Yield Calculator", "Yew Disk Usage", "Zeta Archive Viewer",
                "Zinc Driver Updater", "Zephyr Mail Checker"
            };
            string[] publishers =
            {
                "Example Software", "Northwind Tools", "Contoso Ltd.", "Fabrikam, Inc.", "Litware Open Source Project",
                "Adventure Works Imaging and Document Solutions GmbH", "Tailspin Labs", string.Empty
            };
            string[] kinds = { "NSIS", "Inno Setup", "Windows Installer (MSI)", "Custom uninstaller", "Winget" };
            CertificateState[] certificates =
            {
                CertificateState.Verified, CertificateState.Verified, CertificateState.Verified, CertificateState.NoCertificate,
                CertificateState.Unverified, CertificateState.Verified, CertificateState.CheckFailed
            };
            var storeApps = new HashSet<string>(StringComparer.Ordinal)
            {
                "Calculator", "Paint", "Snipping Tool", "Windows Terminal", "3D Model Viewer", "Lark Language Pack (English)"
            };
            var unregistered = new HashSet<string>(StringComparer.Ordinal) { "Example Old Tool", "Yew Disk Usage", "Thistle Theme Pack" };
            var invalid = new HashSet<string>(StringComparer.Ordinal) { "Raven Registry Cleaner", "Nova Printer Driver", "Zinc Driver Updater" };
            var isProtected = new HashSet<string>(StringComparer.Ordinal) { "Microsoft Edge", "Unity Updater Service" };
            var system = new HashSet<string>(StringComparer.Ordinal)
            {
                "Microsoft Visual C++ v14 Redistributable (x64) - 14.52.37029", "Vale Virtual Machine Platform"
            };
            var tweaks = new HashSet<string>(StringComparer.Ordinal) { "Mouse Acceleration", "Kite Keyboard Layouts" };

            var result = new List<ApplicationInfo>(names.Length);
            for (var i = 0; i < names.Length; i++)
            {
                var name = names[i];
                var isMicrosoft = name.StartsWith("Microsoft", StringComparison.Ordinal) || name.StartsWith("PowerShell", StringComparison.Ordinal);
                var isStore = storeApps.Contains(name);
                var isUnregistered = unregistered.Contains(name);
                var isTweak = tweaks.Contains(name);
                var folder = @"C:\Program Files\" + name;

                // Fixed values that differ from row to row, so that each column shows short and long content
                long size = isTweak ? 0 : i % 11 == 5 ? 0 : (i * 37 % 97 + 1) * (i % 7 == 0 ? 96 * mb : i % 3 == 0 ? 9 * mb : mb / 2);
                DateTime? installed = isTweak || i % 13 == 6 ? null : new DateTime(2026, 1 + i * 5 % 12, 1 + i * 11 % 28);

                result.Add(new ApplicationInfo
                {
                    Id = name,
                    Name = name,
                    Publisher = isMicrosoft || isStore || isTweak ? "Microsoft Corporation" : isUnregistered ? string.Empty : publishers[i % publishers.Length],
                    Version = isTweak || isUnregistered ? string.Empty : i % 9 == 4 ? "2026.12.1.48213-preview" : (1 + i % 12) + "." + i * 7 % 40 + "." + i * 13 % 100,
                    InstallDate = installed,
                    SizeBytes = size,
                    Certificate = isStore ? CertificateState.StoreApp
                        : isUnregistered || isTweak ? CertificateState.Unregistered
                        : isMicrosoft ? CertificateState.Verified
                        : certificates[i % certificates.Length],
                    UninstallerKind = isStore ? "Windows Store App" : isUnregistered ? "Folder removal" : kinds[i % kinds.Length],
                    QuietUninstallPossible = i % 4 != 3,
                    HasValidUninstaller = !invalid.Contains(name),
                    IsProtected = isProtected.Contains(name),
                    IsSystemComponent = system.Contains(name),
                    IsTweak = isTweak,
                    InstallLocation = isStore || isTweak ? string.Empty : folder,
                    InstallSource = i % 5 == 0 ? @"D:\Setup\" + name : string.Empty,
                    UninstallCommand = isStore || isTweak || isUnregistered ? string.Empty : "\"" + folder + "\\uninstall.exe\"",
                    RegistryPath = isStore || isTweak || isUnregistered
                        ? string.Empty
                        : @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + name,
                    AboutUrl = i % 3 == 0 ? "https://example.com/" + i : string.Empty,
                    // A support link on some rows (one is not a web address), an update link on others, none on the rest
                    SupportLink = i % 4 == 1 ? "https://support.example.com/help/" + i : i % 23 == 2 ? "mailto:support@example.com" : string.Empty,
                    UpdateLink = i % 5 == 2 ? "https://updates.example.com/check?product=" + i : string.Empty,
                    // An estimate for some rows, from each source, and none for the rest (the sample dates are fixed, so a capture does not change)
                    LastUsedEstimate = i % 3 == 1 ? null : new DateTime(2026, 12, 1, 8, 30, 0, DateTimeKind.Utc).AddDays(-(i * 7 % 200)),
                    LastUsedSource = i % 3 == 1 ? LastUsedSourceKind.None : (LastUsedSourceKind)(1 + i % 4),
                    Architecture = isStore || isTweak ? string.Empty : i % 6 == 0 ? "X86" : "X64",
                    StartupEntryCount = i % 10 == 2 ? 1 + i % 3 : 0,
                    IsRegistered = !isUnregistered,
                    IsWebBrowser = name is "Microsoft Edge" or "Willow Web Browser",
                    ProductCode = !isStore && !isTweak && !isUnregistered && i % kinds.Length == 2
                        ? "{" + new Guid(i + 1, 0x4bc0, 0x11f0, 0x90, 0x01, 0x00, 0x15, 0x5d, 0x00, 0x00, (byte)i).ToString("D").ToUpperInvariant() + "}"
                        : string.Empty,
                    QuietUninstallCommand = isStore || isTweak || isUnregistered || i % 4 == 3
                        ? string.Empty
                        : "\"" + folder + "\\uninstall.exe\" /S",
                    CustomNote = i % 17 == 3 ? "Needed for the scanner in room 2" : string.Empty
                });
            }

            return result.Select(WithActionData).ToList();
        }

        /// <summary>
        ///     Gives a sample of the Windows Installer kind a product code and a modify command, so that the
        ///     commands for them have data to show.
        /// </summary>
        private static ApplicationInfo WithActionData(ApplicationInfo application, int index)
        {
            if (application.UninstallerKind != MsiKind) return application;

            var start = application.UninstallCommand.IndexOf('{');
            var end = application.UninstallCommand.IndexOf('}');
            var code = start >= 0 && end > start
                ? application.UninstallCommand.Substring(start, end - start + 1)
                : "{00000000-0000-0000-0000-" + (1000 + index).ToString("D12", System.Globalization.CultureInfo.InvariantCulture) + "}";
            return application with { ProductCode = code, ModifyCommand = "MsiExec.exe /I" + code };
        }

        public const string MsiKind = "Windows Installer (MSI)";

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
