using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Fluent2;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     The Hunter window (upstream request 514): a small window that stays on top of the other windows. The user
    ///     presses the crosshair and drags it onto a program window, or drops a shortcut, a program file or a folder
    ///     on the window. The window reads the window under the pointer when the button is released. It sends no
    ///     message to that window and does not touch its program.
    /// </summary>
    public partial class HunterWindow : Window
    {
        /// <summary>The shortest time between two reads of the window under the crosshair while it is dragged.</summary>
        internal static readonly TimeSpan HoverInterval = TimeSpan.FromMilliseconds(80);

        private readonly Stopwatch _hoverClock = new();
        private bool _dragging;
        private IPointer? _pointer;

        public HunterWindow()
        {
            InitializeComponent();
            // Arabic and other right to left languages mirror the window
            FlowDirection = UiLanguage.FlowDirectionOf(CultureInfo.CurrentUICulture);
            Fluent2Backdrop.Apply(this);

            Crosshair.PointerPressed += OnCrosshairPressed;
            Crosshair.PointerMoved += OnCrosshairMoved;
            Crosshair.PointerReleased += OnCrosshairReleased;
            Crosshair.PointerCaptureLost += OnCrosshairCaptureLost;
            AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
            AddHandler(DragDrop.DragOverEvent, OnDragOver);
            AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
            AddHandler(DragDrop.DropEvent, OnDrop);
            // The first focus is on the button that lists the windows: the way to use the Hunter with the keyboard
            Opened += (_, _) => PickButton.Focus();
            DataContextChanged += (_, _) => AttachViewModel(DataContext as HunterViewModel);
        }

        private HunterViewModel? _attached;

        private void AttachViewModel(HunterViewModel? viewModel)
        {
            if (ReferenceEquals(_attached, viewModel)) return;
            if (_attached != null) _attached.ListRequested -= OpenWindowList;
            _attached = viewModel;
            if (_attached != null) _attached.ListRequested += OpenWindowList;
        }

        /// <summary>Opens the dialog with the list of open windows. The window that the user picks is hunted as if the crosshair were released on it.</summary>
        internal void OpenWindowList()
        {
            if (Hunter?.WindowPicker is not { } picker || _listDialog != null) return;

            var viewModel = new HunterWindowListViewModel(picker);
            var hunter = Hunter;
            viewModel.Picked += info => _ = hunter.HuntWindowAsync(info);
            var dialog = new HunterWindowListWindow();
            dialog.ApplyTextSize(_textSize);
            dialog.Attach(viewModel);
            _listDialog = dialog;
            dialog.Closed += (_, _) =>
            {
                _listDialog = null;
                // The focus goes back to the control that opened the dialog
                PickButton.Focus();
            };
            _ = dialog.ShowDialog(this);
        }

        private HunterWindowListWindow? _listDialog;
        private TextSizeLevel _textSize;

        /// <summary>The open dialog with the list of windows. Null while it is closed.</summary>
        internal HunterWindowListWindow? ListDialog => _listDialog;


        /// <summary>Sets the classes of the text size level, as the main window does for itself. The sizes come from the resources of the application.</summary>
        public void ApplyTextSize(TextSizeLevel level)
        {
            _textSize = level;
            foreach (var other in Enum.GetValues<TextSizeLevel>())
            {
                var name = Themes.AppTextSize.ClassOf(other);
                if (name != null) Classes.Set(name, other == level);
            }
        }

        private HunterViewModel? Hunter => DataContext as HunterViewModel;

        /// <summary>The saved place of the window in device pixels, after the check against the screens. Null for the default place.</summary>
        public static PixelPoint? ResolvePlace(double? left, double? top, Size size, IReadOnlyList<ScreenArea>? screens)
        {
            return WindowPlacement.ResolvePosition(left, top, size, screens);
        }

        /// <summary>The place of the window in device pixels for the saving of the next start. Null while the window is not shown.</summary>
        public PixelPoint? CurrentPlace => IsVisible && WindowState == WindowState.Normal && Position.X > -30000 && Position.Y > -30000 ? Position : null;

        // ---- The crosshair ----

        private PixelPoint ScreenPoint(PointerEventArgs e)
        {
            return Crosshair.PointToScreen(e.GetPosition(Crosshair));
        }

        private void OnCrosshairPressed(object? sender, PointerPressedEventArgs e)
        {
            if (Hunter == null || Hunter.IsBusy || !e.GetCurrentPoint(Crosshair).Properties.IsLeftButtonPressed) return;

            _dragging = true;
            _pointer = e.Pointer;
            e.Pointer.Capture(Crosshair);
            Crosshair.Classes.Set("dragging", true);
            _hoverClock.Restart();
            var point = ScreenPoint(e);
            Hunter.Hover(point.X, point.Y);
            e.Handled = true;
        }

        private void OnCrosshairMoved(object? sender, PointerEventArgs e)
        {
            if (!_dragging || Hunter == null || _hoverClock.Elapsed < HoverInterval) return;

            _hoverClock.Restart();
            var point = ScreenPoint(e);
            Hunter.Hover(point.X, point.Y);
        }

        private void OnCrosshairReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (!_dragging || Hunter == null) return;
            // Another button that is pressed and released during the drag does not end it. Only the left button does.
            if (e.InitialPressMouseButton != MouseButton.Left) return;

            var point = ScreenPoint(e);
            EndDrag();
            _ = Hunter.HuntPointAsync(point.X, point.Y);
            e.Handled = true;
        }

        private void OnCrosshairCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            // The capture ended with no release (another window took it, or Esc): nothing is looked up
            if (_dragging) EndDrag();
        }

        private void EndDrag()
        {
            _dragging = false;
            Crosshair.Classes.Set("dragging", false);
            _pointer?.Capture(null);
            _pointer = null;
            Hunter?.EndHover();
        }

        /// <summary>Ends a drag of the crosshair with Esc and looks nothing up. Esc without a drag closes the window.</summary>
        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None) return;

            if (_dragging) EndDrag();
            else if (Hunter is { IsBusy: true } busy) busy.Cancel();
            else Close();
            e.Handled = true;
        }

        // ---- A drop of files and folders ----

        private static bool HasFiles(DragEventArgs e) => e.Data.Contains(DataFormats.Files);

        private void OnDragOver(object? sender, DragEventArgs e)
        {
            var accepts = HasFiles(e) && Hunter is { IsBusy: false };
            e.DragEffects = accepts ? DragDropEffects.Link : DragDropEffects.None;
            Classes.Set("dropTarget", accepts);
            e.Handled = true;
        }

        private void OnDragLeave(object? sender, RoutedEventArgs e)
        {
            Classes.Set("dropTarget", false);
        }

        private void OnDrop(object? sender, DragEventArgs e)
        {
            Classes.Set("dropTarget", false);
            e.Handled = true;
            if (Hunter == null || Hunter.IsBusy || !HasFiles(e)) return;

            var paths = (e.Data.GetFiles() ?? Array.Empty<Avalonia.Platform.Storage.IStorageItem>())
                .Select(x => x.TryGetLocalPath())
                .Where(x => !string.IsNullOrEmpty(x))
                .Select(x => x!)
                .ToList();
            _ = Hunter.HuntPathsAsync(paths);
        }
    }
}
