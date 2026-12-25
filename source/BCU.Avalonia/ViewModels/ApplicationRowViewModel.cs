using System;
using System.Globalization;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.ViewModels
{
    public sealed class ApplicationRowViewModel : ListEntryViewModel
    {
        private static readonly string[] TileColors =
        {
            "#5B6EE1", "#2F9E8F", "#C2570C", "#8A5CC2", "#3B82A6", "#B0457A", "#6B8E23", "#A0522D"
        };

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

        public string Name => Info.Name;
        public string Kind => OrEmptyMark(Info.UninstallerKind);
        public string Publisher => OrEmptyMark(Info.Publisher);
        public string Version => OrEmptyMark(Info.Version);
        public string InstallDate => Info.InstallDate.HasValue ? Info.InstallDate.Value.ToString("d", CultureInfo.CurrentCulture) : Strings.Value_Empty;
        public string Size => DisplayFormat.Size(Info.SizeBytes);

        public string Initial => GroupKey.FirstLetterOrDigit(Info.Name)?.ToUpper(CultureInfo.CurrentCulture) ?? Strings.Group_Other;

        /// <summary>Color of the letter tile, as #RRGGBB. The same name always gets the same color.</summary>
        public string TileColor => TileColors[StableIndex(Info.Name, TileColors.Length)];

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
        public string RegistryPath => OrEmptyMark(Info.RegistryPath);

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
                (Strings.Details_RegistryKey, RegistryPath),
                (Strings.Details_Website, AboutUrl)
            };
            return string.Join(Environment.NewLine,
                Array.ConvertAll(lines, x => string.Format(CultureInfo.CurrentCulture, Strings.Details_CopyLine, x.Item1, x.Item2)));
        }

        public override string AccessibleName => string.Join(", ", Name, CertificateText, Publisher, Version, Size);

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
