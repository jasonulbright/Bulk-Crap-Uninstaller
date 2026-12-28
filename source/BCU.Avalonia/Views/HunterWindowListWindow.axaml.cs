using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Fluent2;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     The dialog that lists the open windows, so that a user who cannot use the crosshair picks the program of a
    ///     window with the keyboard. Enter on a row selects it, a double click selects it and Esc cancels.
    /// </summary>
    public partial class HunterWindowListWindow : Window
    {
        public HunterWindowListWindow()
        {
            InitializeComponent();
            FlowDirection = UiLanguage.FlowDirectionOf(CultureInfo.CurrentUICulture);
            Fluent2Backdrop.Apply(this);
            CancelButton.Click += (_, _) => Close();
            HunterWindowList.DoubleTapped += OnListDoubleTapped;
            Opened += (_, _) => FocusList();
        }


        /// <summary>Sets the classes of the text size level, as the main window does for itself.</summary>
        public void ApplyTextSize(BCU.AvaloniaUI.Models.TextSizeLevel level)
        {
            foreach (var other in System.Enum.GetValues<BCU.AvaloniaUI.Models.TextSizeLevel>())
            {
                var name = BCU.AvaloniaUI.Themes.AppTextSize.ClassOf(other);
                if (name != null) Classes.Set(name, other == level);
            }
        }

        /// <summary>The window ends when the user picks a window.</summary>
        public void Attach(HunterWindowListViewModel viewModel)
        {
            DataContext = viewModel;
            viewModel.Picked += _ => Close();
            _ = viewModel.LoadAsync().ContinueWith(_ => Avalonia.Threading.Dispatcher.UIThread.Post(FocusList), System.Threading.Tasks.TaskScheduler.Default);
        }

        /// <summary>The focus goes to the first row, or to the button that reads the list again while the list is empty.</summary>
        private void FocusList()
        {
            if (HunterWindowList.ItemCount > 0)
            {
                var index = HunterWindowList.SelectedIndex >= 0 ? HunterWindowList.SelectedIndex : 0;
                HunterWindowList.ScrollIntoView(index);
                if (HunterWindowList.SelectedIndex < 0) HunterWindowList.SelectedIndex = 0;
                (HunterWindowList.ContainerFromIndex(index) ?? RefreshButton).Focus();
            }
            else
            {
                RefreshButton.Focus();
            }
        }

        private void OnListDoubleTapped(object? sender, TappedEventArgs e)
        {
            if (DataContext is HunterWindowListViewModel { Selected: not null } viewModel && viewModel.SelectCommand.CanExecute(null))
                viewModel.SelectCommand.Execute(null);
        }
    }
}
