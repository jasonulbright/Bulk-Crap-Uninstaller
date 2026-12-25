using System;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     A quick filter above the list. It shows one certificate state, or all applications when it has no state.
    /// </summary>
    public sealed class FilterChipViewModel : ObservableObject
    {
        private int _count;
        private bool _isActive;

        public FilterChipViewModel(CertificateState? state, string label, Action<FilterChipViewModel> select)
        {
            State = state;
            Label = label;
            SelectCommand = new RelayCommand(() => select(this));
        }

        /// <summary>Null for the chip that shows all applications.</summary>
        public CertificateState? State { get; }

        public string Label { get; }

        public ICommand SelectCommand { get; }

        public int Count
        {
            get => _count;
            set
            {
                if (SetProperty(ref _count, value)) OnPropertyChanged(nameof(AccessibleName));
            }
        }

        public bool IsActive
        {
            get => _isActive;
            set => SetProperty(ref _isActive, value);
        }

        public bool IsAll => State == null;
        public bool IsVerified => State == CertificateState.Verified;
        public bool IsUnverified => State == CertificateState.Unverified;
        public bool IsUnregistered => State == CertificateState.Unregistered;
        public bool IsStoreApp => State == CertificateState.StoreApp;

        public string AccessibleName => Label + ", " + Count.ToString(System.Globalization.CultureInfo.CurrentCulture);
    }
}
