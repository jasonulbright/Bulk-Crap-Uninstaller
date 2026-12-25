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
        /// <summary>Why no uninstall can start now, or null when it can.</summary>
        string? GetUnavailableReason();

        /// <summary>
        ///     The method and the state of each application for a run. It changes nothing on the computer.
        /// </summary>
        UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, bool preferQuiet);

        /// <summary>
        ///     Runs the plan. A cancel skips the waiting applications. A running uninstaller is not stopped.
        ///     The task completes with a result in both cases and does not throw for a cancel.
        /// </summary>
        /// <param name="progress">Receives the status of every application after each change. Can be null.</param>
        Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken);

        /// <summary>
        ///     Looks for the leftovers of the applications that <paramref name="run" /> removed. It only reads.
        ///     A cancel throws <see cref="OperationCanceledException" />.
        /// </summary>
        Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            CancellationToken cancellationToken);

        /// <summary>
        ///     Deletes the selected items of <paramref name="scan" />. A protected item and an item that is not
        ///     part of the scan are never deleted. A cancel stops before the next item.
        /// </summary>
        Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken);
    }
}
