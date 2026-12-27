using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>One choice of the icon size box. The label is in the language of the window.</summary>
    public sealed class IconSizeOption
    {
        public IconSizeOption(IconSizeLevel value, string label)
        {
            Value = value;
            Label = label;
        }

        public IconSizeLevel Value { get; }
        public string Label { get; }

        public override string ToString() => Label;
    }

    /// <summary>One choice of the text size box. The label is in the language of the window.</summary>
    public sealed class TextSizeOption
    {
        public TextSizeOption(TextSizeLevel value, string label)
        {
            Value = value;
            Label = label;
        }

        public TextSizeLevel Value { get; }
        public string Label { get; }

        public override string ToString() => Label;
    }

    /// <summary>
    ///     The support link and the update link of the current application (copy and open), and the icon size of
    ///     the rows. A link is only opened or copied when it is an http or https address, and only when the user
    ///     asks for it: the list never opens a link by itself.
    /// </summary>
    public sealed partial class MainWindowViewModel
    {
        private RelayCommand _openSupportLinkCommand = null!;
        private RelayCommand _openUpdateLinkCommand = null!;
        private RelayCommand _copySupportLinkCommand = null!;
        private RelayCommand _copyUpdateLinkCommand = null!;
        private IReadOnlyList<IconSizeOption> _iconSizeOptions = Array.Empty<IconSizeOption>();
        private IReadOnlyList<TextSizeOption> _textSizeOptions = Array.Empty<TextSizeOption>();

        private void InitLinks()
        {
            _openSupportLinkCommand = new RelayCommand(() => OpenLink(ApplicationLink.Support), () => CanOpenLink(ApplicationLink.Support));
            _openUpdateLinkCommand = new RelayCommand(() => OpenLink(ApplicationLink.Update), () => CanOpenLink(ApplicationLink.Update));
            _copySupportLinkCommand = new RelayCommand(() => _ = CopyLinkAsync(ApplicationLink.Support), () => CanCopyLink(ApplicationLink.Support));
            _copyUpdateLinkCommand = new RelayCommand(() => _ = CopyLinkAsync(ApplicationLink.Update), () => CanCopyLink(ApplicationLink.Update));
        }

        public ICommand OpenSupportLinkCommand => _openSupportLinkCommand;
        public ICommand OpenUpdateLinkCommand => _openUpdateLinkCommand;
        public ICommand CopySupportLinkCommand => _copySupportLinkCommand;
        public ICommand CopyUpdateLinkCommand => _copyUpdateLinkCommand;

        private void RaiseLinkCommands()
        {
            _openSupportLinkCommand?.RaiseCanExecuteChanged();
            _openUpdateLinkCommand?.RaiseCanExecuteChanged();
            _copySupportLinkCommand?.RaiseCanExecuteChanged();
            _copyUpdateLinkCommand?.RaiseCanExecuteChanged();
        }

        /// <summary>True when the link of the current application is an http or https address that the tools open.</summary>
        public bool CanOpenLink(ApplicationLink link) => _tools != null && _current != null && _tools.CanOpenLink(_current.Info, link);

        /// <summary>True when the link of the current application is an http or https address. Any other text is not copied as a link.</summary>
        public bool CanCopyLink(ApplicationLink link) => _current != null && CopyText != null && ApplicationLinks.CopyableText(_current.Info, link) != null;

        private void OpenLink(ApplicationLink link)
        {
            if (!CanOpenLink(link)) return;
            ReportOpen(() => _tools!.OpenLink(_current!.Info, link),
                link == ApplicationLink.Support ? Strings.Open_SupportLinkDone : Strings.Open_UpdateLinkDone);
        }

        /// <summary>Puts the link of the current application on the clipboard. Only an http or https address is copied.</summary>
        public async Task CopyLinkAsync(ApplicationLink link)
        {
            var row = _current;
            var text = row == null ? null : ApplicationLinks.CopyableText(row.Info, link);
            if (row == null || text == null || CopyText == null) return;

            try
            {
                await CopyText(text);
                StatusText = string.Format(CultureInfo.CurrentCulture, Strings.Copy_LinkDone, row.Name);
            }
            catch (Exception ex)
            {
                SetProblem(string.Format(CultureInfo.CurrentCulture, Strings.Copy_Failed, ex.Message));
            }
        }

        // ----- Text size

        /// <summary>The choices of the text size box: Standard, Larger and Largest.</summary>
        public IReadOnlyList<TextSizeOption> TextSizeOptions =>
            _textSizeOptions.Count > 0
                ? _textSizeOptions
                : _textSizeOptions = new[]
                {
                    new TextSizeOption(TextSizeLevel.Standard, Strings.TextSize_Standard),
                    new TextSizeOption(TextSizeLevel.Larger, Strings.TextSize_Larger),
                    new TextSizeOption(TextSizeLevel.Largest, Strings.TextSize_Largest)
                };

        /// <summary>The size of the text of the window. The window follows a change at once and the choice is saved.</summary>
        public TextSizeLevel TextSize => _textSize;

        /// <summary>The selected choice of the text size box.</summary>
        public TextSizeOption SelectedTextSize
        {
            get => TextSizeOptions.First(x => x.Value == _textSize);
            set
            {
                // A list control sets null while its items change. The size then stays as it is.
                if (value == null || value.Value == _textSize) return;
                _textSize = value.Value;
                OnPropertyChanged(nameof(SelectedTextSize));
                OnPropertyChanged(nameof(TextSize));
                SaveSettings();
            }
        }

        // ----- Icon size

        /// <summary>The choices of the icon size box: Small, Medium and Large.</summary>
        public IReadOnlyList<IconSizeOption> IconSizeOptions =>
            _iconSizeOptions.Count > 0
                ? _iconSizeOptions
                : _iconSizeOptions = new[]
                {
                    new IconSizeOption(IconSizeLevel.Small, Strings.IconSize_Small),
                    new IconSizeOption(IconSizeLevel.Medium, Strings.IconSize_Medium),
                    new IconSizeOption(IconSizeLevel.Large, Strings.IconSize_Large)
                };

        /// <summary>The size of the application icon in the rows. The window follows a change at once and the choice is saved.</summary>
        public IconSizeLevel IconSize => _iconSize;

        /// <summary>The selected choice of the icon size box.</summary>
        public IconSizeOption SelectedIconSize
        {
            get => IconSizeOptions.First(x => x.Value == _iconSize);
            set
            {
                // A list control sets null while its items change. The size then stays as it is.
                if (value == null || value.Value == _iconSize) return;
                _iconSize = value.Value;
                OnPropertyChanged(nameof(SelectedIconSize));
                OnPropertyChanged(nameof(IconSize));
                SaveSettings();
            }
        }
    }
}
