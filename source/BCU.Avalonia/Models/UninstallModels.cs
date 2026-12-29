using System;
using System.Collections.Generic;

namespace BCU.AvaloniaUI.Models
{
    /// <summary>How an application is removed.</summary>
    public enum UninstallMethod
    {
        /// <summary>The quiet uninstall command of the application. It shows no dialogs.</summary>
        Quiet = 0,

        /// <summary>The uninstaller of the application with its own dialogs.</summary>
        Loud,
        Winget,

        /// <summary>Removal of a Store package.</summary>
        Store,

        /// <summary>The application has no uninstaller. Its folder is deleted.</summary>
        FolderDelete
    }

    /// <summary>What the uninstall does with one selected application.</summary>
    public enum PlanState
    {
        WillRun = 0,

        /// <summary>The application is not run for a reason other than protection or an invalid uninstaller.</summary>
        Skipped,
        Protected,
        Invalid
    }

    public sealed record UninstallPlanItem
    {
        public ApplicationInfo Application { get; init; } = new();
        public UninstallMethod Method { get; init; }
        public PlanState State { get; init; }

        /// <summary>Why the application is not run. Empty when it runs.</summary>
        public string Reason { get; init; } = string.Empty;
    }

    /// <summary>For whom a Store app is removed.</summary>
    public enum StoreRemovalScope
    {
        /// <summary>The user that runs the program.</summary>
        CurrentUser = 0,
        AllUsers
    }

    /// <summary>The choices of the user for one uninstall run. They are not saved.</summary>
    public sealed record UninstallOptions
    {
        public UninstallPreferences Preferences { get; init; } = new();

        /// <summary>Use the quiet uninstaller of an application when it has one.</summary>
        public bool PreferQuiet { get; init; }

        /// <summary>
        ///     Act the run out. No uninstaller and no command starts, no restore point is made and nothing is
        ///     deleted.
        /// </summary>
        public bool Simulate { get; init; }

        /// <summary>Make a system restore point before the first uninstaller starts.</summary>
        public bool CreateRestorePoint { get; init; }

        public StoreRemovalScope StoreScope { get; init; }

        /// <summary>
        ///     With <see cref="StoreRemovalScope.AllUsers" />: also stop Windows from installing the app for new
        ///     users. It has no effect with the other scope.
        /// </summary>
        public bool StoreDeprovision { get; init; }

        /// <summary>Command lines that run before the first uninstaller starts, in this order.</summary>
        public IReadOnlyList<string> PreCommands { get; init; } = Array.Empty<string>();

        /// <summary>Command lines that run after the last uninstaller ended, in this order.</summary>
        public IReadOnlyList<string> PostCommands { get; init; } = Array.Empty<string>();
    }

    /// <summary>The selected applications with the method and the state of each, before anything runs.</summary>
    public sealed class UninstallPlan
    {
        public UninstallPlan(IReadOnlyList<UninstallPlanItem> items, bool preferQuiet)
            : this(items, new UninstallOptions { PreferQuiet = preferQuiet })
        {
        }

        public UninstallPlan(IReadOnlyList<UninstallPlanItem> items, UninstallOptions options)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            Options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public IReadOnlyList<UninstallPlanItem> Items { get; }
        public UninstallOptions Options { get; }

        /// <summary>Use the quiet uninstaller of an application when it has one.</summary>
        public bool PreferQuiet => Options.PreferQuiet;
    }

    /// <summary>A program that runs from the folder of an application that is to be uninstalled.</summary>
    public sealed record RunningProcessInfo(int Id, string Name, string Path)
    {
        /// <summary>
        ///     When the program started, or null when it is not known. Windows gives the number of a program that
        ///     ended to a new program. The start time tells the two apart.
        /// </summary>
        public DateTime? StartTime { get; init; }

        /// <summary>
        ///     The file of the program is not in the folder: the program only loaded a file from it, as the
        ///     file manager does with an extension. Such a program is shown and is never stopped.
        /// </summary>
        public bool IsModuleOnly { get; init; }

        /// <summary>
        ///     False for a program that is never stopped: one that only loaded a file from the folder, one in
        ///     the Windows folder, and one whose start time is not known.
        /// </summary>
        public bool CanStop { get; init; } = true;
    }

    public enum ProcessStopOutcome
    {
        Stopped = 0,

        /// <summary>The program was not there any more when its turn came.</summary>
        AlreadyEnded,

        /// <summary>The service did not try: the program is not one that it listed, or it must not be stopped.</summary>
        Refused,
        Failed
    }

    /// <summary>What happened to one program that the user asked to stop.</summary>
    public sealed record ProcessStopResult(RunningProcessInfo Process, ProcessStopOutcome Outcome, string Message);

    /// <summary>The answer to a request to start the program again with administrator rights.</summary>
    /// <param name="Started">The new program started. This program must close now.</param>
    /// <param name="Message">Why the new program did not start. Empty when it started.</param>
    public sealed record ElevationRestartResult(bool Started, string Message);

    public enum UninstallOutcome
    {
        Waiting = 0,
        Running,
        Completed,
        Failed,
        Skipped,
        Protected,
        Invalid,

        /// <summary>The uninstaller still ran when the wait ended after a cancel. It was not stopped.</summary>
        StillRunning
    }

    /// <summary>One file or folder that a folder delete left behind.</summary>
    public sealed record FailedItemInfo(string Path, string Reason, string Message);

    public sealed record UninstallItemStatus
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public UninstallOutcome Outcome { get; init; }
        public Action? SkipQueued { get; init; }
        public Action? RunNext { get; init; }

        /// <summary>The error, the reason that the application was not run, or a note. Empty when there is none.</summary>
        public string Message { get; init; } = string.Empty;

        public IReadOnlyList<FailedItemInfo> FailedItems { get; init; } = Array.Empty<FailedItemInfo>();
    }

    /// <summary>The result of an uninstall run. A service can derive from it to keep its own data for the leftover scan.</summary>
    public class UninstallRunResult
    {
        public UninstallRunResult(IReadOnlyList<UninstallItemStatus> items, bool cancelled)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            Cancelled = cancelled;
        }

        public IReadOnlyList<UninstallItemStatus> Items { get; }
        public bool Cancelled { get; }

        /// <summary>The run was a simulation. Nothing on the computer changed.</summary>
        public bool Simulated { get; init; }

        /// <summary>
        ///     Lines about the run as a whole: the restore point, the commands before and after, the reason that
        ///     nothing was started.
        /// </summary>
        public IReadOnlyList<string> Notes { get; init; } = Array.Empty<string>();
    }

    /// <summary>Confidence that a leftover is safe to remove, lowest first.</summary>
    public enum LeftoverConfidence
    {
        Unknown = 0,
        Bad,
        Questionable,
        Good,
        VeryGood
    }

    /// <summary>One leftover file, folder, registry item or other item of an application that was uninstalled.</summary>
    public class LeftoverItem
    {
        /// <summary>The lowest confidence that is ever deleted. An item below it is only shown.</summary>
        public const LeftoverConfidence RemovalFloor = LeftoverConfidence.Questionable;

        /// <summary>The lowest confidence that is deleted without one more confirmation.</summary>
        public const LeftoverConfidence NoConfirmationLevel = LeftoverConfidence.Good;

        public string Path { get; init; } = string.Empty;
        public string Application { get; init; } = string.Empty;

        /// <summary>Kind of the item, for example a registry key.</summary>
        public string Kind { get; init; } = string.Empty;

        public LeftoverConfidence Confidence { get; init; }

        /// <summary>The guards keep the item. It is never deleted.</summary>
        public bool IsProtected { get; init; }

        public string ProtectedReason { get; init; } = string.Empty;

        /// <summary>The confidence is below <see cref="RemovalFloor" />. The item is never deleted.</summary>
        public bool IsBelowRemovalFloor => Confidence < RemovalFloor;

        public bool NeedsConfirmation => !IsBelowRemovalFloor && Confidence < NoConfirmationLevel;
    }

    public class LeftoverScanResult
    {
        public LeftoverScanResult(IReadOnlyList<LeftoverItem> items, IReadOnlyList<string>? notes = null, string? problem = null)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            Notes = notes ?? Array.Empty<string>();
            Problem = problem;
        }

        public IReadOnlyList<LeftoverItem> Items { get; }

        /// <summary>One line for each application whose leftovers are not offered, with the reason.</summary>
        public IReadOnlyList<string> Notes { get; }

        /// <summary>Why no leftovers are offered at all, or null.</summary>
        public string? Problem { get; }

        /// <summary>
        ///     The scan follows a simulation. The applications are still installed, so the items are only shown
        ///     and none of them is deleted.
        /// </summary>
        public bool IsPreview { get; init; }
    }

    public enum LeftoverOutcome
    {
        Deleted = 0,
        Failed,
        Protected,

        /// <summary>The item was gone when its turn came, for example the content of a folder that was just deleted.</summary>
        AlreadyRemoved,

        /// <summary>The removal was cancelled before the item.</summary>
        NotReached
    }

    public sealed record LeftoverItemResult(LeftoverItem Item, LeftoverOutcome Outcome, string Message);

    public sealed class LeftoverRemovalResult
    {
        public LeftoverRemovalResult(IReadOnlyList<LeftoverItemResult> items, bool cancelled, string? backupDirectory = null)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            Cancelled = cancelled;
            BackupDirectory = backupDirectory;
        }

        public IReadOnlyList<LeftoverItemResult> Items { get; }
        public bool Cancelled { get; }

        /// <summary>Folder with the backups of the deleted registry items, or null when none was made.</summary>
        public string? BackupDirectory { get; }
    }
}
