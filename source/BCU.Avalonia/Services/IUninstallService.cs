using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Uninstalls applications and removes their leftovers. The user interface reaches the engine for these
    ///     actions only through this interface.
    /// </summary>
    public interface IUninstallService
    {
        Task<string> CreateRestorePointAsync() => Task.FromResult(Properties.Strings.Note_RestorePointNotAvailable);

        /// <summary>
        ///     Why no uninstall and no removal of leftovers can start now, or null when they can. A simulation
        ///     can run in both cases.
        /// </summary>
        string? GetUnavailableReason();

        /// <summary>
        ///     The method and the state of each application for a run with the options. It changes nothing on
        ///     the computer.
        /// </summary>
        UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options);

        /// <summary>
        ///     The programs that run from the folders of the applications that the plan runs. It only reads and
        ///     stops no program.
        /// </summary>
        Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan, CancellationToken cancellationToken);

        /// <summary>
        ///     Runs the plan with its options. A cancel skips the waiting applications. A running uninstaller is
        ///     not stopped. The task completes with a result in both cases and does not throw for a cancel.
        ///     A plan with <see cref="UninstallOptions.Simulate" /> starts nothing and changes nothing.
        /// </summary>
        /// <param name="progress">Receives the status of every application after each change. Can be null.</param>
        Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken);

        /// <summary>
        ///     Looks for the leftovers of the applications that <paramref name="run" /> removed. It only reads.
        ///     A cancel throws <see cref="OperationCanceledException" />. The scan after a simulation is a
        ///     preview: see <see cref="LeftoverScanResult.IsPreview" />.
        /// </summary>
        Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            CancellationToken cancellationToken);

        /// <summary>
        ///     Looks for the files, folders and registry items of applications that are still installed, for an
        ///     uninstall by hand: the uninstaller of the application does not run. It only reads. A protected
        ///     application is not searched. A cancel throws <see cref="OperationCanceledException" />. Without
        ///     the rights for a removal the result is a preview. The selected items are deleted with
        ///     <see cref="RemoveLeftoversAsync" />.
        /// </summary>
        Task<LeftoverScanResult> FindItemsOfInstalledAsync(IReadOnlyList<ApplicationInfo> applications, IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        ///     Deletes the selected items of <paramref name="scan" />. A protected item and an item that is not
        ///     part of the scan are never deleted. A cancel stops before the next item. A preview scan is refused.
        /// </summary>
        Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken);

        /// <summary>
        ///     The programs that run from the selected leftover files and folders of <paramref name="scan" />.
        ///     It only reads and stops no program.
        /// </summary>
        Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan,
            IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken);

        /// <summary>
        ///     Stops programs that <see cref="FindRunningProcessesAsync" /> or
        ///     <see cref="FindLeftoverProcessesAsync" /> returned. The caller asks the user first. A program is
        ///     found by its process number, and it is stopped only when its file and its start time are still the
        ///     listed ones. A program is never looked up by its name. A program that the service did not list is
        ///     refused. The result has one entry for each program, in the same order.
        /// </summary>
        Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes,
            CancellationToken cancellationToken);

        /// <summary>
        ///     True when <see cref="RestartElevated" /> can help: the program has no administrator rights and
        ///     the service can start it again.
        /// </summary>
        bool CanRestartElevated();

        /// <summary>
        ///     Starts the program again with administrator rights. The caller asks the user first and closes
        ///     this program when the result says that the new one started. Windows can ask the user once more.
        /// </summary>
        ElevationRestartResult RestartElevated();
    }

    public static class UninstallServiceExtensions
    {
        /// <summary>The plan of a run with the default options and the given quiet choice.</summary>
        public static UninstallPlan CreatePlan(this IUninstallService service, IReadOnlyList<ApplicationInfo> applications, bool preferQuiet)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            return service.CreatePlan(applications, new UninstallOptions { PreferQuiet = preferQuiet });
        }
    }
}
