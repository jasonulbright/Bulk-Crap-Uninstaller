using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>A way to start MsiExec for an application that has a product code.</summary>
    public enum MsiMode
    {
        InstallOrConfigure = 0,
        Uninstall,
        QuietUninstall
    }

    /// <summary>A page of the properties of an application.</summary>
    public enum PropertyPage
    {
        Overview = 0,
        UninstallerFile,
        Certificate,
        Registry
    }

    public sealed record PropertyRow(string Name, string Value)
    {
        /// <summary>The row as one text for a screen reader.</summary>
        public string AccessibleName => Name + ": " + Value;
    }

    /// <summary>The answer to "can this action start, and what does it start".</summary>
    /// <param name="Allowed">False when the action does not start.</param>
    /// <param name="CommandLine">The command line that the action starts. Empty when there is none.</param>
    /// <param name="Problem">Why the action does not start. Empty when it is allowed.</param>
    public sealed record ActionCheck(bool Allowed, string CommandLine, string Problem);

    /// <summary>The end of an action that started a program.</summary>
    /// <param name="Started">True when the program started.</param>
    /// <param name="Message">What happened, for the user.</param>
    public sealed record ActionResult(bool Started, string Message);

    /// <summary>The applications that a folder, a file or a window belongs to.</summary>
    /// <param name="Notes">One line for each path in which no application was found.</param>
    public sealed record LookupResult(IReadOnlyList<ApplicationInfo> Applications, IReadOnlyList<string> Notes)
    {
        /// <summary>
        ///     Applications that may belong to the path, but that the lookup did not choose: the folder holds several
        ///     applications, or several share the install folder. Only the lookup of the Hunter fills it.
        /// </summary>
        public IReadOnlyList<ApplicationInfo> Candidates { get; init; } = Array.Empty<ApplicationInfo>();
    }

    /// <summary>What a script export would write, before a file is asked for.</summary>
    /// <param name="Count">The count of the commands of the script. Zero when no script is possible.</param>
    /// <param name="Skipped">The count of the applications that have no command in the script.</param>
    /// <param name="Problem">Why no script is possible. Empty when one is.</param>
    public sealed record ScriptCheck(int Count, int Skipped, string Problem)
    {
        public bool Possible => Count > 0 && string.IsNullOrEmpty(Problem);
    }

    /// <summary>The kind of a script that the export writes.</summary>
    public enum ScriptKind
    {
        /// <summary>A batch file with the uninstall command of each application.</summary>
        BatchUninstall = 0,

        /// <summary>A PowerShell file with one remove command for each Store app.</summary>
        StoreAppRemove
    }

    /// <summary>
    ///     Actions on applications that need engine code: modify, MsiExec, properties, scripts and the lookup of
    ///     an application by a path. The user interface reaches the engine for these actions only through this
    ///     interface. An action that starts a program is called only after the user confirmed it, and the
    ///     implementation checks the application again.
    /// </summary>
    public interface IApplicationActions
    {
        /// <summary>Checks if the modify command of the application can start. It starts nothing.</summary>
        ActionCheck CheckModify(ApplicationInfo application);

        /// <summary>
        ///     Starts the modify command of the application and waits for its end. A cancel stops the wait.
        ///     The program is not stopped.
        /// </summary>
        Task<ActionResult> ModifyAsync(ApplicationInfo application, CancellationToken cancellationToken);

        /// <summary>Checks if MsiExec can start for the application in the mode. It starts nothing.</summary>
        ActionCheck CheckMsi(ApplicationInfo application, MsiMode mode);

        /// <summary>
        ///     Starts MsiExec for the application and waits for its end. A cancel stops the wait. MsiExec is not
        ///     stopped.
        /// </summary>
        Task<ActionResult> RunMsiAsync(ApplicationInfo application, MsiMode mode, CancellationToken cancellationToken);

        /// <summary>The rows of a page of the properties. It only reads.</summary>
        Task<IReadOnlyList<PropertyRow>> GetPropertiesAsync(ApplicationInfo application, PropertyPage page,
            CancellationToken cancellationToken);

        /// <summary>Counts the commands that a script for the applications would have. It writes nothing.</summary>
        ScriptCheck CheckScript(IReadOnlyList<ApplicationInfo> applications, ScriptKind kind);

        /// <summary>
        ///     Writes a script for the applications to the file. A file that exists is replaced. It runs
        ///     nothing. <see cref="ExportResult.Count" /> is the count of the commands in the script.
        /// </summary>
        ExportResult ExportScript(IReadOnlyList<ApplicationInfo> applications, string file, ScriptKind kind);

        /// <summary>
        ///     Finds the applications of folders and files. A file stands for its folder. A folder that belongs
        ///     to no listed application is scanned for an application. It only reads. A cancel ends the wait at
        ///     once with an <see cref="OperationCanceledException" />, and the result of the search is dropped.
        /// </summary>
        Task<LookupResult> FindApplicationsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken);

        /// <summary>
        ///     Finds the listed applications of the last scan that the folders and files belong to, with the same
        ///     matching of the install location as <see cref="FindApplicationsAsync" />. A folder that belongs to no
        ///     listed application is not scanned, so the result is fast and only has applications of the list. It only
        ///     reads. A service with no separate matching uses the lookup above. A cancel ends the wait at once with an <see cref="OperationCanceledException" />.
        /// </summary>
        Task<LookupResult> FindInstalledApplicationsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken)
            => FindApplicationsAsync(paths, cancellationToken);

        /// <summary>True when the manual of the program is there to open.</summary>
        bool CanOpenManual { get; }

        /// <summary>Opens the manual in the program that Windows uses for it.</summary>
        /// <returns>Null when it opened. The reason when it did not.</returns>
        string? OpenManual();
    }

    /// <summary>A window of a program that runs, as the picker of "uninstall by window" lists it.</summary>
    /// <param name="File">The full path of the program file.</param>
    public sealed record OpenWindowInfo(int ProcessId, string Title, string ProcessName, string File);

    /// <summary>
    ///     Lists the windows that the user can pick an application by. It only reads. A test uses a list of its
    ///     own.
    /// </summary>
    public interface IWindowPicker
    {
        IReadOnlyList<OpenWindowInfo> ListWindows();
    }
}
