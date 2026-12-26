using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     Data for the XAML designer. It uses the fake source, so the designer reads nothing from the computer.
    /// </summary>
    public static class DesignData
    {
        public static MainWindowViewModel MainWindow
        {
            get
            {
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(), null, null, new FakeApplicationTools(),
                    listFilters: new UninstallListFilterService());
                // The fake source completes at once, so the list is filled when this call returns.
                _ = viewModel.ReloadAsync();
                return viewModel;
            }
        }
    }
}
