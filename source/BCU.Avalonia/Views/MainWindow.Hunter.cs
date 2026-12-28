using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.ViewModels;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     The Hunter window of the main window (upstream request 514): it opens and closes with the menu item, comes
    ///     back at its saved place, and closes with the main window. A found application is selected in the list.
    /// </summary>
    public partial class MainWindow
    {
        private HunterWindow? _hunterWindow;

        /// <summary>The open Hunter window. Null while it is closed.</summary>
        internal HunterWindow? HunterWindow => _hunterWindow;

        private void AttachHunter(MainWindowViewModel viewModel)
        {
            viewModel.ApplicationRevealed += OnApplicationRevealed;
            viewModel.HunterUninstallStarted += OnHunterUninstallStarted;
            Closed -= OnClosedCloseHunter;
            Closed += OnClosedCloseHunter;
        }

        private void DetachHunter(MainWindowViewModel viewModel)
        {
            viewModel.ApplicationRevealed -= OnApplicationRevealed;
            viewModel.HunterUninstallStarted -= OnHunterUninstallStarted;
        }

        private void OnClosedCloseHunter(object? sender, EventArgs e)
        {
            // The Hunter has no owner, so it would keep the program running after the main window is gone
            _hunterWindow?.Close();
        }

        private void OnHunterOpenChanged()
        {
            if (_viewModel == null) return;

            if (_viewModel.IsHunterOpen) ShowHunter();
            else _hunterWindow?.Close();
        }

        private void ShowHunter()
        {
            if (_hunterWindow != null || _viewModel?.Hunter == null) return;

            var window = new HunterWindow { DataContext = _viewModel.Hunter };
            _hunterWindow = window;
            FollowTextSize(window);

            // A saved place that is on a screen is used. Otherwise the window opens at the right edge of this window.
            var size = new Size(window.Width, 0);
            var place = WindowPlacement.ResolvePosition(_viewModel.HunterLeft, _viewModel.HunterTop, new Size(size.Width, 160), CurrentScreens());
            window.Opened += (_, _) =>
            {
                if (place is { } saved) window.Position = saved;
                else window.Position = DefaultHunterPlace(window);
            };
            window.Closing += (_, _) => KeepHunterPlace(window);
            window.Closed += (_, _) =>
            {
                _hunterWindow = null;
                if (_viewModel != null && _viewModel.IsHunterOpen) _viewModel.IsHunterOpen = false;
            };
            window.Show();
        }

        /// <summary>The first place of the Hunter: the top right corner of the screen of this window, inside the working area.</summary>
        private PixelPoint DefaultHunterPlace(HunterWindow window)
        {
            var screens = CurrentScreens();
            var area = screens is { Count: > 0 } ? WindowPlacement.ScreenOf(screens, Position).WorkingArea : new PixelRect(Position, new PixelSize(1280, 800));
            var scale = window.RenderScaling > 0 ? window.RenderScaling : 1;
            var width = (int)Math.Round(window.Bounds.Width * scale);
            var margin = (int)Math.Round(24 * scale);
            return new PixelPoint(Math.Max(area.X, area.Right - width - margin), area.Y + margin);
        }

        private void KeepHunterPlace(HunterWindow window)
        {
            if (_viewModel == null || window.CurrentPlace is not { } place) return;
            _viewModel.SetHunterPlace(place.X, place.Y);
        }

        private void FollowTextSize(HunterWindow window)
        {
            void OnChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
            {
                if (_viewModel != null && e.PropertyName == nameof(MainWindowViewModel.TextSize)) window.ApplyTextSize(_viewModel.TextSize);
            }

            if (_viewModel == null) return;
            window.ApplyTextSize(_viewModel.TextSize);
            _viewModel.PropertyChanged += OnChanged;
            window.Closed += (_, _) => _viewModel.PropertyChanged -= OnChanged;
        }

        /// <summary>The Hunter selected an application: the list scrolls to it and this window comes to the front.</summary>
        private void OnApplicationRevealed(ApplicationRowViewModel row)
        {
            ProgramList.ScrollIntoView(row);
            BringToFront();
        }

        private void OnHunterUninstallStarted() => BringToFront();

        private void BringToFront()
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }
    }
}
