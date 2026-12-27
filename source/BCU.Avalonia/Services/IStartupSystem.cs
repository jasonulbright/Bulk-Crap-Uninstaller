using System.Collections.Generic;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>The kinds of startup entry that the startup manager shows. They are the kinds of the engine.</summary>
    public enum StartupKind
    {
        /// <summary>A value of a Run key of the registry, or a link in a startup folder.</summary>
        Startup = 0,

        /// <summary>A scheduled task that starts at logon or at boot.</summary>
        Task,

        /// <summary>An add-on of a web browser that starts with the browser.</summary>
        BrowserHelper,

        /// <summary>A Windows service. The startup manager shows it and changes nothing of it.</summary>
        Service
    }

    /// <summary>One startup entry as the startup manager shows it.</summary>
    /// <param name="Id">The key of the entry for the calls of <see cref="IStartupSystem" />. It is valid until the next load.</param>
    /// <param name="Location">Where the entry is stored, for example the registry key or the name of the folder.</param>
    /// <param name="CanChange">False when the manager does not enable or disable the entry. The entry is shown only.</param>
    /// <param name="CanDelete">False when the manager does not delete the entry.</param>
    /// <param name="CanOpenLocation">True when the manager can show the place where the entry is stored.</param>
    /// <param name="CanOpenFolder">True when the entry has a program whose folder the manager can show.</param>
    /// <param name="StateUnknown">True when the state of the entry could not be read. <see cref="StartupItem.IsDisabled" /> has no meaning then.</param>
    public sealed record StartupItem(string Id, string Name, StartupKind Kind, string Command, string Location, bool IsDisabled,
        bool CanChange, bool CanDelete, bool CanOpenLocation, bool CanOpenFolder, bool StateUnknown = false);

    /// <summary>
    ///     The startup entries of the computer. The user interface reaches the registry, the task scheduler, the
    ///     services and the startup folders only through this interface, so a test uses the fake and touches none
    ///     of them. An entry is named by the <see cref="StartupItem.Id" /> of the last <see cref="Load" />.
    /// </summary>
    public interface IStartupSystem
    {
        /// <summary>Reads every startup entry. It can take some time, so it is not called on the thread of the window.</summary>
        IReadOnlyList<StartupItem> Load();

        /// <summary>
        ///     Enables or disables the entry and checks the state. A scheduled task is read from the task scheduler again.
        ///     For the other kinds the state is the one that the entry holds after the change.
        /// </summary>
        /// <returns>Null when the entry has the state that was asked for. The reason when it has not.</returns>
        string? SetEnabled(string id, bool enabled);

        /// <summary>Removes the entry from the computer and checks that it is gone.</summary>
        /// <returns>Null when the entry is gone. The reason when it is not.</returns>
        string? Delete(string id);

        /// <summary>Shows the place of the entry: the registry editor, the task scheduler or the file manager.</summary>
        /// <returns>Null when the program started. The reason when it did not.</returns>
        string? OpenLocation(string id);

        /// <summary>Shows the folder of the program that the entry starts, in the file manager.</summary>
        /// <returns>Null when the file manager started. The reason when it did not.</returns>
        string? OpenFolder(string id);
    }
}
