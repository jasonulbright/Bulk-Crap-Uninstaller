using System;
using Avalonia;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.ViewModels;

namespace BCU.AvaloniaUI.Views
{
    public partial class StartupManagerView : UserControl
    {
        private StartupManagerViewModel? _viewModel;

        public StartupManagerView()
        {
            InitializeComponent();
            DataContextChanged += (_, _) => Attach(DataContext as StartupManagerViewModel);
            // F6 moves the focus between the regions of the dialog. The main window does nothing for F6 while a dialog is open.
            AddHandler(KeyDownEvent, OnRegionKey, RoutingStrategies.Tunnel);
        }

        private void Attach(StartupManagerViewModel? viewModel)
        {
            if (_viewModel != null)
            {
                _viewModel.ConfirmOpened -= OnConfirmOpened;
                _viewModel.ConfirmCancelled -= OnConfirmCancelled;
                _viewModel.ListFocusRequested -= OnListFocusRequested;
            }

            _viewModel = viewModel;
            if (_viewModel == null) return;
            _viewModel.ConfirmOpened += OnConfirmOpened;
            _viewModel.ConfirmCancelled += OnConfirmCancelled;
            _viewModel.ListFocusRequested += OnListFocusRequested;
        }

        /// <summary>The focus goes to the button that changes nothing when the question of the delete opens.</summary>
        private void OnConfirmOpened()
        {
            Dispatcher.UIThread.Post(() => StartupConfirmCancelButton.Focus(NavigationMethod.Tab), DispatcherPriority.Background);
        }

        /// <summary>The focus returns to the button that asked the question.</summary>
        private void OnConfirmCancelled()
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (StartupDeleteButton.IsEffectivelyVisible && StartupDeleteButton.IsEffectivelyEnabled) StartupDeleteButton.Focus(NavigationMethod.Tab);
                else FocusList();
            }, DispatcherPriority.Background);
        }

        private void OnListFocusRequested()
        {
            Dispatcher.UIThread.Post(FocusList, DispatcherPriority.Background);
        }

        /// <summary>The list takes no focus itself: the selected row, or the first row, or the search box when the list is empty.</summary>
        internal void FocusList()
        {
            Control? target = ListTarget() ?? (Control?)StartupSearchBox;
            target?.Focus(NavigationMethod.Tab);
        }

        private Control? ListTarget()
        {
            if (!StartupList.IsEffectivelyVisible || StartupList.ItemCount == 0) return null;
            var index = StartupList.SelectedIndex >= 0 ? StartupList.SelectedIndex : 0;
            StartupList.ScrollIntoView(index);
            return StartupList.ContainerFromIndex(index);
        }

        /// <summary>The regions of the dialog in visual order: the search, the list, the actions.</summary>
        internal (Control Container, Control? Target)[] Regions() => new (Control, Control?)[]
        {
            (StartupFilterRegion, StartupSearchBox),
            (StartupListRegion, ListTarget()),
            (StartupActionRegion, ActionTarget())
        };

        private Control? ActionTarget()
        {
            return new Control[] { StartupToggleButton, StartupOpenLocationButton, StartupOpenFolderButton, StartupDeleteButton, DialogCancelButton }
                .FirstOrDefault(x => x.IsEffectivelyVisible && x.IsEffectivelyEnabled);
        }

        private void OnRegionKey(object? sender, KeyEventArgs e)
        {
            // The question of the delete has two buttons and no regions
            if (e.Key != Key.F6 || _viewModel is not { IsConfirmingDelete: false }) return;

            var regions = Array.FindAll(Regions(), x => x.Target is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true });
            if (regions.Length == 0) return;

            var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual;
            var current = Array.FindIndex(regions,
                x => focused != null && (ReferenceEquals(x.Container, focused) || x.Container.IsVisualAncestorOf(focused)));
            var back = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            var next = current < 0
                ? (back ? regions.Length - 1 : 0)
                : (current + (back ? -1 : 1) + regions.Length) % regions.Length;
            regions[next].Target!.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }
    }
}
