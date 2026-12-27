using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>A dialog that the main window shows over its content. One dialog is open at a time.</summary>
    public abstract class DialogViewModel : ObservableObject
    {
        /// <summary>Closes the dialog and changes nothing. Escape does the same.</summary>
        public abstract ICommand CancelCommand { get; }
    }

    /// <summary>One column in the dialog that chooses the columns of the list.</summary>
    public sealed class ColumnChoiceViewModel : ObservableObject
    {
        private readonly Action _changed;
        private bool _isVisible;
        private string _widthText;

        internal ColumnChoiceViewModel(ColumnState state, Action<ColumnChoiceViewModel, int> move, Action changed)
        {
            Column = state.Column;
            Label = ListColumnNames.Of(state.Column);
            _isVisible = state.IsVisible;
            _widthText = FormatWidth(state.Width);
            _changed = changed;
            var up = new RelayCommand(() => move(this, -1), () => CanMoveUp);
            var down = new RelayCommand(() => move(this, 1), () => CanMoveDown);
            MoveUpCommand = up;
            MoveDownCommand = down;
        }

        public ListColumn Column { get; }
        public string Label { get; }

        /// <summary>The explanation that the row shows as a tooltip, or null when the column needs none. Only the estimated column has one.</summary>
        public string? Description => Column == ListColumn.LastUsed ? Strings.Column_LastUsedTooltip : null;

        /// <summary>False for the name, which the list always shows.</summary>
        public bool CanHide => Column != ListColumn.Name;

        /// <summary>False for the name, which takes the free width of the list.</summary>
        public bool HasWidth => Column != ListColumn.Name;

        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (SetProperty(ref _isVisible, value || !CanHide)) _changed();
            }
        }

        /// <summary>The width as the user typed it. <see cref="Width" /> is the width that the list gets.</summary>
        public string WidthText
        {
            get => _widthText;
            set
            {
                if (!SetProperty(ref _widthText, value ?? string.Empty)) return;
                OnPropertyChanged(nameof(IsWidthValid));
                _changed();
            }
        }

        /// <summary>False when the text is not a number in the permitted range.</summary>
        public bool IsWidthValid => !HasWidth || TryParseWidth(_widthText, out _);

        /// <summary>The width for the list. A text that is not valid gives the default width.</summary>
        public double Width => !HasWidth ? 0 : TryParseWidth(_widthText, out var width) ? width : ListColumns.DefaultWidth(Column);

        public bool CanMoveUp { get; private set; }
        public bool CanMoveDown { get; private set; }
        public ICommand MoveUpCommand { get; }
        public ICommand MoveDownCommand { get; }

        public string ShowName => string.Format(CultureInfo.CurrentCulture, Strings.Columns_ShowName, Label);
        public string MoveUpName => string.Format(CultureInfo.CurrentCulture, Strings.Columns_MoveUpName, Label);
        public string MoveDownName => string.Format(CultureInfo.CurrentCulture, Strings.Columns_MoveDownName, Label);
        public string WidthName => string.Format(CultureInfo.CurrentCulture, Strings.Columns_WidthName, Label);

        internal void SetPosition(bool canMoveUp, bool canMoveDown)
        {
            CanMoveUp = canMoveUp;
            CanMoveDown = canMoveDown;
            OnPropertyChanged(nameof(CanMoveUp));
            OnPropertyChanged(nameof(CanMoveDown));
            ((RelayCommand)MoveUpCommand).RaiseCanExecuteChanged();
            ((RelayCommand)MoveDownCommand).RaiseCanExecuteChanged();
        }

        internal void Set(bool isVisible, double width)
        {
            _isVisible = isVisible || !CanHide;
            _widthText = FormatWidth(width);
            OnPropertyChanged(nameof(IsVisible));
            OnPropertyChanged(nameof(WidthText));
            OnPropertyChanged(nameof(IsWidthValid));
        }

        internal ColumnState ToState() => new(Column, IsVisible, ListColumns.CleanWidth(Column, Width));

        private static string FormatWidth(double width) => width.ToString("0", CultureInfo.CurrentCulture);

        private static bool TryParseWidth(string text, out double width)
        {
            return double.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out width) &&
                   width >= ListColumns.MinimumWidth && width <= ListColumns.MaximumWidth;
        }
    }

    /// <summary>The names of the columns of the list.</summary>
    public static class ListColumnNames
    {
        public static string Of(ListColumn column)
        {
            return column switch
            {
                ListColumn.Name => Strings.Column_Name,
                ListColumn.Publisher => Strings.Column_Publisher,
                ListColumn.Certificate => Strings.Column_Certificate,
                ListColumn.Version => Strings.Column_Version,
                ListColumn.Installed => Strings.Column_Installed,
                ListColumn.Size => Strings.Column_Size,
                ListColumn.Kind => Strings.Details_Uninstaller,
                ListColumn.Architecture => Strings.Details_Architecture,
                ListColumn.Startup => Strings.Details_Startup,
                ListColumn.InstallLocation => Strings.Details_InstallLocation,
                ListColumn.InstallSource => Strings.Details_InstallSource,
                ListColumn.UninstallCommand => Strings.Details_UninstallCommand,
                ListColumn.QuietUninstallCommand => Strings.Details_QuietUninstallCommand,
                ListColumn.RegistryKey => Strings.Details_RegistryKey,
                ListColumn.Website => Strings.Details_Website,
                ListColumn.SupportLink => Strings.Column_SupportLink,
                ListColumn.UpdateLink => Strings.Column_UpdateLink,
                ListColumn.LastUsed => Strings.Column_LastUsed,
                ListColumn.SystemComponent => Strings.Details_SystemComponent,
                ListColumn.Integrity => Strings.Details_Integrity,
                ListColumn.Protected => Strings.Details_Protected,
                ListColumn.ProductCode => Strings.Details_ProductCode,
                ListColumn.CustomNote => Strings.Details_CustomNote,
                _ => column.ToString()
            };
        }
    }

    /// <summary>
    ///     The dialog that chooses the columns of the list, their order and their width. Nothing changes in the
    ///     list before the user applies the choice.
    /// </summary>
    public sealed class ColumnChooserViewModel : DialogViewModel
    {
        private readonly Action<IReadOnlyList<ColumnState>?> _close;
        private readonly RelayCommand _applyCommand;

        /// <param name="close">Gets the new columns, or null when the user cancels.</param>
        public ColumnChooserViewModel(IReadOnlyList<ColumnState> columns, Action<IReadOnlyList<ColumnState>?> close)
        {
            _close = close ?? throw new ArgumentNullException(nameof(close));
            Items = new ObservableCollection<ColumnChoiceViewModel>(
                ListColumns.Normalize(columns).Select(x => new ColumnChoiceViewModel(x, Move, OnItemChanged)));
            _applyCommand = new RelayCommand(Apply, () => IsValid);
            CancelCommand = new RelayCommand(() => _close(null));
            ResetCommand = new RelayCommand(Reset);
            UpdatePositions();
        }

        public ObservableCollection<ColumnChoiceViewModel> Items { get; }

        /// <summary>Gives the list the columns of the dialog and closes the dialog.</summary>
        public ICommand ApplyCommand => _applyCommand;

        public override ICommand CancelCommand { get; }

        /// <summary>Puts the default columns in the dialog. The list changes only when the user applies them.</summary>
        public ICommand ResetCommand { get; }

        public bool IsValid => Items.All(x => x.IsWidthValid);

        /// <summary>The range of a width, or what is wrong with the widths.</summary>
        public string WidthHint => string.Format(CultureInfo.CurrentCulture,
            IsValid ? Strings.Columns_WidthHint : Strings.Columns_WidthInvalid, ListColumns.MinimumWidth, ListColumns.MaximumWidth);

        /// <summary>
        ///     Raised after a column moved, with the column and the direction (-1 up, 1 down). The view puts the
        ///     focus on the button of the column again, because the row of the column was made again.
        /// </summary>
        public event Action<ColumnChoiceViewModel, int>? Moved;

        public IReadOnlyList<ColumnState> Result() => ListColumns.Normalize(Items.Select(x => x.ToState()));

        private void Apply()
        {
            if (IsValid) _close(Result());
        }

        private void Reset()
        {
            var defaults = ListColumns.Defaults;
            for (var target = 0; target < defaults.Count; target++)
            {
                var item = Items.First(x => x.Column == defaults[target].Column);
                var index = Items.IndexOf(item);
                if (index != target) Items.Move(index, target);
                item.Set(defaults[target].IsVisible, defaults[target].Width);
            }
            UpdatePositions();
            OnItemChanged();
        }

        private void Move(ColumnChoiceViewModel item, int direction)
        {
            var index = Items.IndexOf(item);
            var target = index + direction;
            if (index < 0 || target < 0 || target >= Items.Count) return;

            Items.Move(index, target);
            UpdatePositions();
            Moved?.Invoke(item, direction);
        }

        private void UpdatePositions()
        {
            for (var i = 0; i < Items.Count; i++)
                Items[i].SetPosition(i > 0, i < Items.Count - 1);
        }

        private void OnItemChanged()
        {
            OnPropertyChanged(nameof(IsValid));
            OnPropertyChanged(nameof(WidthHint));
            _applyCommand.RaiseCanExecuteChanged();
        }
    }
}
