using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>Keeps the settings of the window between two runs of the program.</summary>
    public interface ISettingsStore
    {
        /// <summary>The saved settings. The defaults when nothing is saved or the saved data can not be read. It does not throw.</summary>
        AppSettings Load();

        /// <summary>Saves the settings. False when they could not be saved. It does not throw.</summary>
        bool Save(AppSettings settings);
    }
}
