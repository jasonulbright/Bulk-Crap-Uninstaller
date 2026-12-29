using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>Names of the uninstall and leftover states as text. A state is always shown as text, not by color alone.</summary>
    public static class UninstallText
    {
        public static string Method(UninstallMethod method)
        {
            switch (method)
            {
                case UninstallMethod.Quiet: return Strings.Method_Quiet;
                case UninstallMethod.Winget: return Strings.Method_Winget;
                case UninstallMethod.Store: return Strings.Method_Store;
                case UninstallMethod.FolderDelete: return Strings.Method_FolderDelete;
                default: return Strings.Method_Loud;
            }
        }

        public static string PlanState(PlanState state)
        {
            switch (state)
            {
                case Models.PlanState.WillRun: return Strings.Plan_WillRun;
                case Models.PlanState.Protected: return Strings.Outcome_Protected;
                case Models.PlanState.Invalid: return Strings.Outcome_Invalid;
                default: return Strings.Outcome_Skipped;
            }
        }

        public static string Outcome(UninstallOutcome outcome)
        {
            switch (outcome)
            {
                case UninstallOutcome.Running: return Strings.Outcome_Running;
                case UninstallOutcome.Completed: return Strings.Outcome_Completed;
                case UninstallOutcome.Failed: return Strings.Outcome_Failed;
                case UninstallOutcome.Skipped: return Strings.Outcome_Skipped;
                case UninstallOutcome.Protected: return Strings.Outcome_Protected;
                case UninstallOutcome.Invalid: return Strings.Outcome_Invalid;
                case UninstallOutcome.StillRunning: return Strings.Outcome_StillRunning;
                default: return Strings.Outcome_Waiting;
            }
        }

        public static string Confidence(LeftoverConfidence confidence)
        {
            switch (confidence)
            {
                case LeftoverConfidence.VeryGood: return Strings.Confidence_VeryGood;
                case LeftoverConfidence.Good: return Strings.Confidence_Good;
                case LeftoverConfidence.Questionable: return Strings.Confidence_Questionable;
                case LeftoverConfidence.Bad: return Strings.Confidence_Bad;
                default: return Strings.Confidence_Unknown;
            }
        }

        public static string LeftoverOutcome(LeftoverOutcome outcome)
        {
            switch (outcome)
            {
                case Models.LeftoverOutcome.Deleted: return Strings.LeftoverOutcome_Deleted;
                case Models.LeftoverOutcome.Protected: return Strings.Outcome_Protected;
                case Models.LeftoverOutcome.AlreadyRemoved: return Strings.LeftoverOutcome_AlreadyRemoved;
                case Models.LeftoverOutcome.NotReached: return Strings.LeftoverOutcome_NotReached;
                default: return Strings.Outcome_Failed;
            }
        }

        public static string StopOutcome(ProcessStopOutcome outcome)
        {
            switch (outcome)
            {
                case ProcessStopOutcome.Stopped: return Strings.StopOutcome_Stopped;
                case ProcessStopOutcome.AlreadyEnded: return Strings.StopOutcome_AlreadyEnded;
                case ProcessStopOutcome.Refused: return Strings.StopOutcome_Refused;
                default: return Strings.Outcome_Failed;
            }
        }

        internal static string Join(params string[] parts)
        {
            return string.Join(", ", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
    }

    /// <summary>One application in the confirmation list.</summary>
    public sealed class PlanRowViewModel
    {
        private readonly bool _easy;

        public PlanRowViewModel(UninstallPlanItem item, bool easy = false)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
            _easy = easy;
        }

        /// <summary>The way of the uninstall (for example MSI or quiet) shows in the other mode only. Easy mode has plain rows.</summary>
        public bool ShowsMethod => !_easy;

        public UninstallPlanItem Item { get; }

        public string Name => Item.Application.Name;
        public string MethodText => UninstallText.Method(Item.Method);

        /// <summary>False for a protected, an invalid and a skipped application. Such an application is never run.</summary>
        public bool WillRun => Item.State == PlanState.WillRun;

        /// <summary>"Will run" or "Skipped". The reason names the cause of a skip.</summary>
        public string StateText => WillRun ? Strings.Plan_WillRun : Strings.Outcome_Skipped;

        /// <summary>Empty for an application that runs. Otherwise the state and the reason, for example "Protected: ...".</summary>
        public string ReasonText
        {
            get
            {
                if (WillRun) return string.Empty;
                var state = UninstallText.PlanState(Item.State);
                if (string.IsNullOrWhiteSpace(Item.Reason)) return state;
                return Item.State == PlanState.Skipped
                    ? Item.Reason
                    : string.Format(CultureInfo.CurrentCulture, Strings.Reason_WithState, state, Item.Reason);
            }
        }

        public bool HasReason => !WillRun;

        public string AccessibleName => _easy ? UninstallText.Join(Name, StateText, ReasonText) : UninstallText.Join(Name, MethodText, StateText, ReasonText);
    }

    /// <summary>One application in the progress view and in the results.</summary>
    public sealed class StatusRowViewModel : ObservableObject
    {
        private UninstallItemStatus _status;

        public StatusRowViewModel(UninstallItemStatus status)
        {
            _status = status ?? throw new ArgumentNullException(nameof(status));
            SkipCommand = new RelayCommand(() => _status.SkipQueued?.Invoke());
            RunNextCommand = new RelayCommand(() => _status.RunNext?.Invoke());
        }

        public RelayCommand SkipCommand { get; }
        public RelayCommand RunNextCommand { get; }
        public bool CanQueue => _status.Outcome == UninstallOutcome.Waiting && _status.SkipQueued != null;
        public UninstallItemStatus Status => _status;

        public string Id => _status.Id;
        public string Name => _status.Name;
        public UninstallOutcome Outcome => _status.Outcome;
        public string StatusText => UninstallText.Outcome(_status.Outcome);
        public string Message => _status.Message;
        public bool HasMessage => !string.IsNullOrWhiteSpace(_status.Message);
        public IReadOnlyList<FailedItemInfo> FailedItems => _status.FailedItems;
        public bool HasFailedItems => _status.FailedItems.Count > 0;

        public bool IsRunning => _status.Outcome == UninstallOutcome.Running;
        public bool IsCompleted => _status.Outcome == UninstallOutcome.Completed;
        public bool IsFailed => _status.Outcome == UninstallOutcome.Failed;

        public string AccessibleName => UninstallText.Join(Name, StatusText, Message);

        public void Update(UninstallItemStatus status)
        {
            if (status == null) throw new ArgumentNullException(nameof(status));
            if (Equals(_status, status) && ReferenceEquals(_status.FailedItems, status.FailedItems)) return;

            _status = status;
            // An empty name tells the bindings that every property changed.
            OnPropertyChanged(string.Empty);
        }
    }

    /// <summary>One leftover item with its check box.</summary>
    public sealed class LeftoverItemViewModel : ObservableObject
    {
        private readonly Action? _checkedChanged;
        private readonly bool _isPreview;
        private bool _isChecked;

        /// <param name="isPreview">The item is only shown: its application is still installed.</param>
        public LeftoverItemViewModel(LeftoverItem item, Action? checkedChanged = null, bool isPreview = false)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
            _checkedChanged = checkedChanged;
            _isPreview = isPreview;
        }

        public LeftoverItem Item { get; }

        public string Path => Item.Path;

        /// <summary>The path with a break opportunity after each separator, so that a long path wraps in the row and is not cut.</summary>
        public string PathDisplay => PathText.Breakable(Path);

        public string Application => Item.Application;
        public string Kind => Item.Kind;
        public LeftoverConfidence Confidence => Item.Confidence;
        public string ConfidenceText => UninstallText.Confidence(Item.Confidence);

        /// <summary>
        ///     False for an item that the guards keep, for an item below the removal floor and for every item of
        ///     a preview. Its check box is off and stays off.
        /// </summary>
        public bool CanSelect => !_isPreview && !Item.IsProtected && !Item.IsBelowRemovalFloor;

        public bool IsProtected => Item.IsProtected;

        /// <summary>The guards or the confidence keep the item. <see cref="ProtectedText" /> gives the reason.</summary>
        public bool IsBlocked => Item.IsProtected || Item.IsBelowRemovalFloor;

        /// <summary>The item is checked and its confidence is below Good.</summary>
        public bool NeedsConfirmation => _isChecked && Item.NeedsConfirmation;

        public string ProtectedText => Item.IsProtected
            ? string.IsNullOrWhiteSpace(Item.ProtectedReason)
                ? Strings.Leftovers_ProtectedNoReason
                : string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_ProtectedReason, Item.ProtectedReason)
            : Item.IsBelowRemovalFloor
                ? Strings.Leftovers_TooUncertain
                : string.Empty;

        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (value && !CanSelect) value = false;
                if (SetProperty(ref _isChecked, value)) _checkedChanged?.Invoke();
            }
        }

        public string AccessibleName => UninstallText.Join(Path, ConfidenceText, Kind, Application, ProtectedText);
    }

    /// <summary>The leftover items of one confidence level.</summary>
    public sealed class LeftoverGroupViewModel
    {
        public LeftoverGroupViewModel(LeftoverConfidence confidence, IReadOnlyList<LeftoverItemViewModel> items)
        {
            Confidence = confidence;
            Items = items ?? throw new ArgumentNullException(nameof(items));
        }

        public LeftoverConfidence Confidence { get; }
        public IReadOnlyList<LeftoverItemViewModel> Items { get; }

        public string Title => string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_GroupTitle,
            UninstallText.Confidence(Confidence));
    }

    /// <summary>One leftover item after the removal.</summary>
    public sealed class LeftoverResultRowViewModel
    {
        public LeftoverResultRowViewModel(LeftoverItemResult result)
        {
            Result = result ?? throw new ArgumentNullException(nameof(result));
        }

        public LeftoverItemResult Result { get; }

        public string Path => Result.Item.Path;

        /// <summary>The path with a break opportunity after each separator, so that a long path wraps in the row and is not cut.</summary>
        public string PathDisplay => PathText.Breakable(Path);

        public string StatusText => UninstallText.LeftoverOutcome(Result.Outcome);
        public string Message => Result.Message;
        public bool HasMessage => !string.IsNullOrWhiteSpace(Result.Message);
        public bool IsDeleted => Result.Outcome == LeftoverOutcome.Deleted;
        public bool IsFailed => Result.Outcome == LeftoverOutcome.Failed;

        public string AccessibleName => UninstallText.Join(Path, StatusText, Message);
    }

    /// <summary>One program that runs from the folder of an application that is to be uninstalled.</summary>
    public sealed class RunningProcessRowViewModel
    {
        public RunningProcessRowViewModel(RunningProcessInfo process)
        {
            Process = process ?? throw new ArgumentNullException(nameof(process));
        }

        public RunningProcessInfo Process { get; }

        public string Name => Process.Name;
        public string Path => Process.Path;
        public string IdText => string.Format(CultureInfo.CurrentCulture, Strings.Process_Id, Process.Id);

        public bool CanStop => Process.CanStop;

        /// <summary>Why the program is never stopped, as text in the row. Empty for a program that can be stopped.</summary>
        public string Note => Process.IsModuleOnly ? Strings.Process_NoteModuleOnly
            : Process.CanStop ? string.Empty : Strings.Process_NoteNotStopped;

        /// <summary>The note with the space that separates it from the path in one line of text.</summary>
        public string NoteSuffix => HasNote ? " " + Note : string.Empty;

        public bool HasNote => !Process.CanStop || Process.IsModuleOnly;

        public string AccessibleName => UninstallText.Join(Name, IdText, Path, Note);
    }
}
