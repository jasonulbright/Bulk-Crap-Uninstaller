using System.Collections.Generic;
using System.Threading.Tasks;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>A kind of file that a file dialog offers, for example "Uninstall list" with the pattern "*.bcul".</summary>
    public sealed record FileKind(string Name, IReadOnlyList<string> Patterns);

    /// <summary>
    ///     Asks the user for a file. The view models reach the file dialogs of the system only through this
    ///     interface, so a test gives a path without a dialog.
    /// </summary>
    public interface IFilePicker
    {
        /// <summary>Asks for a file that exists.</summary>
        /// <returns>The full path, or null when the user chose no file.</returns>
        Task<string?> PickOpenFileAsync(string title, FileKind kind);

        /// <summary>Asks where to write a file.</summary>
        /// <returns>The full path, or null when the user chose no file.</returns>
        Task<string?> PickSaveFileAsync(string title, FileKind kind, string suggestedName, string defaultExtension);
    }

    /// <summary>A file picker for tests and for a window that is not open: it gives the paths that the test set.</summary>
    public sealed class FakeFilePicker : IFilePicker
    {
        /// <summary>The path that the next open request gets. Null stands for a dialog that the user closed.</summary>
        public string? OpenPath { get; set; }

        /// <summary>The path that the next save request gets. Null stands for a dialog that the user closed.</summary>
        public string? SavePath { get; set; }

        public List<string> OpenRequests { get; } = new();
        public List<string> SaveRequests { get; } = new();

        public Task<string?> PickOpenFileAsync(string title, FileKind kind)
        {
            OpenRequests.Add(title);
            return Task.FromResult(OpenPath);
        }

        public Task<string?> PickSaveFileAsync(string title, FileKind kind, string suggestedName, string defaultExtension)
        {
            SaveRequests.Add(title);
            return Task.FromResult(SavePath);
        }
    }
}
