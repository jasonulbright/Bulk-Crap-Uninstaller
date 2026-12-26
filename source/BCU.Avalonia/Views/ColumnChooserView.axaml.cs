using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.ViewModels;

namespace BCU.AvaloniaUI.Views
{
    public partial class ColumnChooserView : UserControl
    {
        private ColumnChooserViewModel? _viewModel;

        public ColumnChooserView()
        {
            InitializeComponent();
            DataContextChanged += (_, _) => Attach(DataContext as ColumnChooserViewModel);
        }

        private void Attach(ColumnChooserViewModel? viewModel)
        {
            if (_viewModel != null) _viewModel.Moved -= OnMoved;
            _viewModel = viewModel;
            if (_viewModel != null) _viewModel.Moved += OnMoved;
        }

        /// <summary>
        ///     A move makes the row of the column again, so the button that had the focus is gone. The focus goes
        ///     to the same button of the new row, or to the other button when the column is at an end of the list.
        /// </summary>
        private void OnMoved(ColumnChoiceViewModel item, int direction)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (ColumnList.ContainerFromItem(item) is not { } container) return;

                container.BringIntoView();
                var buttons = container.GetVisualDescendants().OfType<Button>().ToList();
                var wanted = direction < 0 ? "MoveUpButton" : "MoveDownButton";
                var target = buttons.FirstOrDefault(x => x.Name == wanted && x.IsEffectivelyEnabled)
                             ?? buttons.FirstOrDefault(x => x.Name is "MoveUpButton" or "MoveDownButton" && x.IsEffectivelyEnabled);
                target?.Focus(NavigationMethod.Tab);
            }, DispatcherPriority.Background);
        }
    }
}
