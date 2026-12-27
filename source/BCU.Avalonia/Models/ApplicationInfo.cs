using System;

namespace BCU.AvaloniaUI.Models
{
    /// <summary>
    ///     Where the estimate of the last use of an application came from. The Avalonia window shows it in the tooltip of the cell,
    ///     so the user sees which source gave the date and how sure it is. It mirrors the source of the engine.
    /// </summary>
    public enum LastUsedSourceKind
    {
        /// <summary>No source had a date.</summary>
        None = 0,

        /// <summary>The UserAssist list of the current user, matched by the path of the program file.</summary>
        UserAssistPath,

        /// <summary>The UserAssist list of the current user, matched by the file name only.</summary>
        UserAssistName,

        /// <summary>The Prefetch folder of Windows, matched by the file name.</summary>
        Prefetch,

        /// <summary>The application was not checked, because the time limit of the estimate was reached before its turn.</summary>
        NotChecked
    }

    /// <summary>
    ///     One installed application as the user interface shows it. It holds no reference to the engine,
    ///     so that view models work with any <see cref="Services.IApplicationSource" />.
    /// </summary>
    public sealed record ApplicationInfo
    {
        /// <summary>
        ///     Key of the application in the scan that found it. The uninstall service uses it to find the
        ///     application again. A key of an earlier scan matches nothing.
        /// </summary>
        public string Id { get; init; } = string.Empty;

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

        /// <summary>False when the uninstaller of the application is not valid. Such an application is never run.</summary>
        public bool HasValidUninstaller { get; init; } = true;

        public string InstallLocation { get; init; } = string.Empty;
        public string InstallSource { get; init; } = string.Empty;
        public string UninstallCommand { get; init; } = string.Empty;

        /// <summary>The command that changes or repairs the application. Empty when it has none.</summary>
        public string ModifyCommand { get; init; } = string.Empty;

        /// <summary>The Windows Installer product code of the application, with braces. Empty when it has none.</summary>
        public string ProductCode { get; init; } = string.Empty;

        /// <summary>The registry key that holds the uninstall data of the application. Empty when it has none.</summary>
        public string RegistryPath { get; init; } = string.Empty;
        public string AboutUrl { get; init; } = string.Empty;

        /// <summary>The support link of the uninstall key (HelpLink), trimmed. Empty when there is none. It is not checked.</summary>
        public string SupportLink { get; init; } = string.Empty;

        /// <summary>The update link of the uninstall key (URLUpdateInfo), trimmed. Empty when there is none. It is not checked.</summary>
        public string UpdateLink { get; init; } = string.Empty;

        /// <summary>
        ///     The estimated time of the last use in UTC, or null when no source has a date. It is a best effort estimate and can be
        ///     wrong or missing (see <see cref="LastUsedSource" />). It is never a fact.
        /// </summary>
        public DateTime? LastUsedEstimate { get; init; }

        /// <summary>The source of <see cref="LastUsedEstimate" />. <see cref="LastUsedSourceKind.None" /> when there is no estimate.</summary>
        public LastUsedSourceKind LastUsedSource { get; init; }

        /// <summary>
        ///     The file that holds the icon of the application, as the uninstall data names it (DisplayIcon, with a
        ///     resource index after a comma). Empty when there is none. It is not checked here: the icon loader
        ///     accepts only a file on a drive with a letter.
        /// </summary>
        public string IconPath { get; init; } = string.Empty;

        /// <summary>Processor architecture of the application, empty when it is not known.</summary>
        public string Architecture { get; init; } = string.Empty;

        public int StartupEntryCount { get; init; }

        /// <summary>False when the application is on the drive but not in the lists of installed applications.</summary>
        public bool IsRegistered { get; init; } = true;

        /// <summary>True when Windows lists the application as a web browser.</summary>
        public bool IsWebBrowser { get; init; }



        /// <summary>The command of a quiet uninstall. Empty when the application has none.</summary>
        public string QuietUninstallCommand { get; init; } = string.Empty;

        /// <summary>The note that the user wrote for the application in the Windows Forms window. Empty when there is none.</summary>
        public string CustomNote { get; init; } = string.Empty;
    }
}
