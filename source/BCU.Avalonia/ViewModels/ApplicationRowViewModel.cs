using System;
using System.Globalization;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.ViewModels
{
    public sealed class ApplicationRowViewModel : ListEntryViewModel
    {
        /// <summary>Number of colors for the letter tiles. The token file of the window has one brush for each.</summary>
        public const int TileCount = 8;

        private readonly Action<ApplicationRowViewModel>? _checkedChanged;
        private bool _isChecked;

        public ApplicationRowViewModel(ApplicationInfo info, Action<ApplicationRowViewModel>? checkedChanged = null)
        {
            Info = info ?? throw new ArgumentNullException(nameof(info));
            _checkedChanged = checkedChanged;
        }

        public ApplicationInfo Info { get; }

        public override bool IsSelectable => true;

        /// <summary>The check box of the row: the application is marked for the next action.</summary>
        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (SetProperty(ref _isChecked, value))
                    _checkedChanged?.Invoke(this);
            }
        }

        /// <summary>
        ///     What makes a row the row of the same application in two scans. The key of a scan changes with each scan,
        ///     so this is the registry path, or the name, the version and the install location without one.
        /// </summary>
        public string SameApplicationKey => string.IsNullOrEmpty(Info.RegistryPath)
            ? string.Join("\u0001", Info.Name, Info.Version, Info.InstallLocation)
            : Info.RegistryPath;

        public string Name => Info.Name;
        public string Kind => OrEmptyMark(Info.UninstallerKind);
        public string Publisher => OrEmptyMark(Info.Publisher);
        public string Version => OrEmptyMark(Info.Version);
        public string InstallDate => Info.InstallDate.HasValue ? Info.InstallDate.Value.ToString("d", CultureInfo.CurrentCulture) : Strings.Value_Empty;
        public string Size => DisplayFormat.Size(Info.SizeBytes);

        public string Initial => GroupKey.FirstLetterOrDigit(Info.Name)?.ToUpper(CultureInfo.CurrentCulture) ?? Strings.Group_Other;

        /// <summary>Number of the color of the letter tile, from 0. The same name always gets the same number.</summary>
        public int TileIndex => StableIndex(Info.Name, TileCount);

        public CertificateState Certificate => Info.Certificate;
        public string CertificateText => DisplayFormat.CertificateName(Info.Certificate);
        public bool IsVerified => Info.Certificate == CertificateState.Verified;
        public bool IsUnverified => Info.Certificate == CertificateState.Unverified;
        public bool IsUnregistered => Info.Certificate == CertificateState.Unregistered;
        public bool IsStoreApp => Info.Certificate == CertificateState.StoreApp;
        public bool HasNoCertificate => Info.Certificate == CertificateState.NoCertificate;
        public bool IsCheckFailed => Info.Certificate == CertificateState.CheckFailed;

        public string QuietMode => Info.QuietUninstallPossible ? Strings.Details_QuietSupported : Strings.Details_QuietNotAvailable;
        public string Architecture => OrEmptyMark(Info.Architecture);
        public string Startup => Info.StartupEntryCount > 0
            ? string.Format(CultureInfo.CurrentCulture, Strings.Details_StartupCount, Info.StartupEntryCount)
            : Strings.Details_StartupNone;
        public string InstallLocation => OrEmptyMark(Info.InstallLocation);
        public string InstallSource => OrEmptyMark(Info.InstallSource);
        public string UninstallCommand => OrEmptyMark(Info.UninstallCommand);
        public string AboutUrl => OrEmptyMark(Info.AboutUrl);

        /// <summary>
        ///     The support link for display: trimmed, control characters as spaces, at most 2048 characters (see
        ///     <see cref="Services.ApplicationLinks.Display" />). Empty (not a dash) when the application has none, so the cell
        ///     of the list is empty. The full text is in <see cref="ApplicationInfo.SupportLink" />.
        /// </summary>
        public string SupportLink => Services.ApplicationLinks.Display(Info.SupportLink);

        /// <summary>The update link for display, like <see cref="SupportLink" />. Empty when the application has none.</summary>
        public string UpdateLink => Services.ApplicationLinks.Display(Info.UpdateLink);

        /// <summary>The display text of the support link as the tooltip and the accessible name of its cell. Null when there is none, so no empty tooltip shows.</summary>
        public string? SupportLinkTip => SupportLink.Length == 0 ? null : SupportLink;

        /// <summary>The display text of the update link as the tooltip and the accessible name of its cell. Null when there is none.</summary>
        public string? UpdateLinkTip => UpdateLink.Length == 0 ? null : UpdateLink;

        /// <summary>
        ///     The estimated date of the last use in the time zone of the user. Empty (not a dash) when no source has a date, so the cell of
        ///     the list is empty and a guess is never shown as a fact.
        /// </summary>
        public string LastUsed => Info.LastUsedEstimate.HasValue
            ? Info.LastUsedEstimate.Value.ToLocalTime().ToString("d", CultureInfo.CurrentCulture)
            : string.Empty;

        /// <summary>
        ///     The tooltip and the accessible name of the cell: the date, the source that gave it, and the warning that it is an estimate. With
        ///     no date it says that no source has one.
        /// </summary>
        public string LastUsedTip => Info.LastUsedSource == LastUsedSourceKind.NotChecked
            ? Strings.LastUsed_NotChecked
            : Info.LastUsedEstimate.HasValue && Info.LastUsedSource != LastUsedSourceKind.None
                ? string.Format(CultureInfo.CurrentCulture, Strings.LastUsed_Tooltip,
                    Info.LastUsedEstimate.Value.ToLocalTime().ToString("f", CultureInfo.CurrentCulture), LastUsedSourceText(Info.LastUsedSource))
                : Strings.LastUsed_Unknown;

        /// <summary>The name of a source in the language of the window, for the tooltip.</summary>
        public static string LastUsedSourceText(LastUsedSourceKind source)
        {
            return source switch
            {
                LastUsedSourceKind.UserAssistPath => Strings.LastUsed_SourceUserAssistPath,
                LastUsedSourceKind.UserAssistName => Strings.LastUsed_SourceUserAssistName,
                LastUsedSourceKind.Prefetch => Strings.LastUsed_SourcePrefetch,
                _ => string.Empty
            };
        }

        /// <summary>The file with the icon of the application. Empty when there is none.</summary>
        public string IconPath => Info.IconPath ?? string.Empty;
        public string RegistryPath => OrEmptyMark(Info.RegistryPath);
        public string QuietUninstallCommand => OrEmptyMark(Info.QuietUninstallCommand);
        public string SystemComponent => YesNo(Info.IsSystemComponent);
        public string Protected => YesNo(Info.IsProtected);
        public string ProductCode => OrEmptyMark(Info.ProductCode);
        public string CustomNote => OrEmptyMark(Info.CustomNote);

        /// <summary>
        ///     The state of the registration and of the uninstaller, in the words of the Windows Forms window:
        ///     good, invalid (the uninstaller is missing or not valid), unregistered, or both.
        /// </summary>
        public string Integrity
        {
            get
            {
                var invalid = !Info.HasValidUninstaller;
                var unregistered = !Info.IsRegistered;
                if (invalid && unregistered) return Strings.Integrity_InvalidUnregistered;
                if (unregistered) return Strings.Integrity_Unregistered;
                return invalid ? Strings.Integrity_Invalid : Strings.Integrity_Good;
            }
        }

        /// <summary>The text of a cell of the list for a column.</summary>
        public string ColumnText(ListColumn column)
        {
            return column switch
            {
                ListColumn.Name => Name,
                ListColumn.Publisher => Publisher,
                ListColumn.Certificate => CertificateText,
                ListColumn.Version => Version,
                ListColumn.Installed => InstallDate,
                ListColumn.Size => Size,
                ListColumn.Kind => Kind,
                ListColumn.Architecture => Architecture,
                ListColumn.Startup => Startup,
                ListColumn.InstallLocation => InstallLocation,
                ListColumn.InstallSource => InstallSource,
                ListColumn.UninstallCommand => UninstallCommand,
                ListColumn.QuietUninstallCommand => QuietUninstallCommand,
                ListColumn.RegistryKey => RegistryPath,
                ListColumn.Website => AboutUrl,
                ListColumn.SupportLink => SupportLink,
                ListColumn.UpdateLink => UpdateLink,
                ListColumn.LastUsed => LastUsed,
                ListColumn.SystemComponent => SystemComponent,
                ListColumn.Integrity => Integrity,
                ListColumn.Protected => Protected,
                ListColumn.ProductCode => ProductCode,
                ListColumn.CustomNote => CustomNote,
                _ => Strings.Value_Empty
            };
        }

        /// <summary>The details of the application as text, one line for each value, for the clipboard.</summary>
        public string DetailsText()
        {
            var lines = new[]
            {
                (Strings.Column_Name, Name),
                (Strings.Column_Publisher, Publisher),
                (Strings.Column_Certificate, CertificateText),
                (Strings.Details_Version, Version),
                (Strings.Details_Installed, InstallDate),
                (Strings.Details_Size, Size),
                (Strings.Details_Uninstaller, Kind),
                (Strings.Details_QuietMode, QuietMode),
                (Strings.Details_Architecture, Architecture),
                (Strings.Details_Startup, Startup),
                (Strings.Details_InstallLocation, InstallLocation),
                (Strings.Details_InstallSource, InstallSource),
                (Strings.Details_UninstallCommand, UninstallCommand),
                (Strings.Details_QuietUninstallCommand, QuietUninstallCommand),
                (Strings.Details_RegistryKey, RegistryPath),
                (Strings.Details_Website, AboutUrl),
                (Strings.Column_SupportLink, OrEmptyMark(SupportLink)),
                (Strings.Column_UpdateLink, OrEmptyMark(UpdateLink)),
                (Strings.Column_LastUsed, Info.LastUsedEstimate.HasValue ? LastUsed : Strings.Value_Empty),
                (Strings.Details_SystemComponent, SystemComponent),
                (Strings.Details_Integrity, Integrity),
                (Strings.Details_Protected, Protected),
                (Strings.Details_ProductCode, ProductCode),
                (Strings.Details_CustomNote, CustomNote)
            };
            return string.Join(Environment.NewLine,
                Array.ConvertAll(lines, x => string.Format(CultureInfo.CurrentCulture, Strings.Details_CopyLine, x.Item1, x.Item2)));
        }

        /// <summary>
        ///     The name of the check box of the row. It comes from the name of the application, which never changes,
        ///     so the binding raises no change event for a screen reader.
        /// </summary>
        public string SelectName => string.Format(CultureInfo.CurrentCulture, Strings.List_SelectRowNamed, Name);

        public override string AccessibleName => UninstallText.Join(Name, CertificateText, Info.Publisher,
            Info.Version, Info.SizeBytes > 0 ? Size : string.Empty);

        private static string YesNo(bool value) => value ? Strings.Value_Yes : Strings.Value_No;

        private static string OrEmptyMark(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? Strings.Value_Empty : value;
        }

        private static int StableIndex(string text, int count)
        {
            // string.GetHashCode differs between runs, so it cannot pick a stable color.
            uint hash = 2166136261;
            foreach (var c in text)
                hash = unchecked((hash ^ c) * 16777619);
            return (int)(hash % (uint)count);
        }
    }
}
