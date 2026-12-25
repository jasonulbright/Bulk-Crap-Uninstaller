using System;

namespace BCU.AvaloniaUI.Models
{
    /// <summary>
    ///     One installed application as the user interface shows it. It holds no reference to the engine,
    ///     so that view models work with any <see cref="Services.IApplicationSource" />.
    /// </summary>
    public sealed record ApplicationInfo
    {
        public string Name { get; init; } = string.Empty;
        public string Publisher { get; init; } = string.Empty;
        public string Version { get; init; } = string.Empty;
        public DateTime? InstallDate { get; init; }
        public long SizeBytes { get; init; }
        public CertificateState Certificate { get; init; }

        /// <summary>Display name of the uninstaller type, for example "Inno Setup".</summary>
        public string UninstallerKind { get; init; } = string.Empty;

        public bool QuietUninstallPossible { get; init; }
        public bool IsSystemComponent { get; init; }
        public bool IsProtected { get; init; }
        public bool IsTweak { get; init; }

        public string InstallLocation { get; init; } = string.Empty;
        public string InstallSource { get; init; } = string.Empty;
        public string UninstallCommand { get; init; } = string.Empty;
        public string AboutUrl { get; init; } = string.Empty;

        /// <summary>Processor architecture of the application, empty when it is not known.</summary>
        public string Architecture { get; init; } = string.Empty;

        public int StartupEntryCount { get; init; }
    }
}
