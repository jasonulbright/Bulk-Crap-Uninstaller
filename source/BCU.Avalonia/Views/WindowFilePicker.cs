using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>Asks for a file with the file dialogs of the system. The dialogs belong to the window.</summary>
    public sealed class WindowFilePicker : IFilePicker
    {
        /// <summary>The window that owns the dialogs. The program sets it when the window exists.</summary>
        public Window? Owner { get; set; }

        public async Task<string?> PickOpenFileAsync(string title, FileKind kind)
        {
            var owner = Owner ?? throw new InvalidOperationException(Strings.Picker_NoWindow);
            var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = title,
                AllowMultiple = false,
                FileTypeFilter = new[] { ToType(kind) }
            });
            return files.FirstOrDefault()?.TryGetLocalPath();
        }

        public async Task<string?> PickSaveFileAsync(string title, FileKind kind, string suggestedName, string defaultExtension)
        {
            var owner = Owner ?? throw new InvalidOperationException(Strings.Picker_NoWindow);
            var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = title,
                SuggestedFileName = suggestedName,
                DefaultExtension = defaultExtension,
                ShowOverwritePrompt = true,
                FileTypeChoices = new[] { ToType(kind) }
            });
            return file?.TryGetLocalPath();
        }

        private static FilePickerFileType ToType(FileKind kind) => new(kind.Name) { Patterns = kind.Patterns.ToList() };
    }
}
