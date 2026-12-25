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

    /// <summary>The selected applications with the method and the state of each, before anything runs.</summary>
    public sealed class UninstallPlan
    {
        public UninstallPlan(IReadOnlyList<UninstallPlanItem> items, bool preferQuiet)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            PreferQuiet = preferQuiet;
        }

        public IReadOnlyList<UninstallPlanItem> Items { get; }

        /// <summary>Use the quiet uninstaller of an application when it has one.</summary>
        public bool PreferQuiet { get; }
    }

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
