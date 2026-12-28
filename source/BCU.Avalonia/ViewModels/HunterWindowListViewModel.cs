using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     The list of open windows of the Hunter: the way to pick a program with the keyboard. It lists the
    ///     windows with the window picker of the program and changes nothing.
    /// </summary>
    public sealed class HunterWindowListViewModel : ObservableObject
    {
        /// <summary>The longest wait for the list of windows. A program that does not answer in this time is not listed.</summary>
        public static readonly TimeSpan ListTimeout = TimeSpan.FromSeconds(10);

        private readonly IWindowPicker _picker;
        private readonly RelayCommand _selectCommand;
        private IReadOnlyList<WindowRowViewModel> _windows = Array.Empty<WindowRowViewModel>();
        private WindowRowViewModel? _selected;
        private string _message = string.Empty;
        private bool _isLoading;

        public HunterWindowListViewModel(IWindowPicker picker)
        {
            _picker = picker ?? throw new ArgumentNullException(nameof(picker));
            _selectCommand = new RelayCommand(Pick, () => _selected != null);
            RefreshCommand = new RelayCommand(() => _ = LoadAsync(), () => !_isLoading);
        }

        /// <summary>The user picked a window.</summary>
        public event Action<OpenWindowInfo>? Picked;

        public IReadOnlyList<WindowRowViewModel> Windows
        {
            get => _windows;
            private set
            {
                if (!SetProperty(ref _windows, value)) return;
                OnPropertyChanged(nameof(HasNoWindows));
            }
        }

        public WindowRowViewModel? Selected
        {
            get => _selected;
            set
            {
                if (SetProperty(ref _selected, value)) _selectCommand.RaiseCanExecuteChanged();
            }
        }

        /// <summary>The reason that the list is empty or incomplete. Empty when the list was read.</summary>
        public string Message
        {
            get => _message;
            private set
            {
                if (SetProperty(ref _message, value)) OnPropertyChanged(nameof(HasMessage));
            }
        }

        public bool HasMessage => _message.Length > 0;

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (!SetProperty(ref _isLoading, value)) return;
                OnPropertyChanged(nameof(HasNoWindows));
                ((RelayCommand)RefreshCommand).RaiseCanExecuteChanged();
            }
        }

        /// <summary>True when the read ended and no window was found. The window then shows its empty text.</summary>
        public bool HasNoWindows => !_isLoading && _windows.Count == 0 && _message.Length == 0;

        public ICommand SelectCommand => _selectCommand;

        public ICommand RefreshCommand { get; }

        /// <summary>Reads the open windows. A read that takes longer than <see cref="ListTimeout" /> ends with a message.</summary>
        public async Task LoadAsync()
        {
            if (_isLoading) return;

            IsLoading = true;
            Selected = null;
            Message = string.Empty;
            try
            {
                using var cancellation = new CancellationTokenSource(ListTimeout);
                var read = Task.Run(() => _picker.ListWindows(), CancellationToken.None);
                _ = read.ContinueWith(x => x.Exception, TaskScheduler.Default);
                var windows = await read.WaitAsync(cancellation.Token);
                Windows = windows.Select(x => new WindowRowViewModel(x)).ToList();
            }
            catch (OperationCanceledException)
            {
                Windows = Array.Empty<WindowRowViewModel>();
                Message = string.Format(CultureInfo.CurrentCulture, Strings.Picker_Failed, Strings.Hunter_Timeout);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Windows = Array.Empty<WindowRowViewModel>();
                Message = string.Format(CultureInfo.CurrentCulture, Strings.Picker_Failed, ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void Pick()
        {
            var picked = _selected;
            if (picked != null) Picked?.Invoke(picked.Info);
        }
    }
}
