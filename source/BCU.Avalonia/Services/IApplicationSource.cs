using System;
using System.Threading;
using System.Threading.Tasks;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Supplies the list of installed applications. The user interface reaches the engine only through this interface.
    /// </summary>
    public interface IApplicationSource
    {
        /// <param name="progress">Receives a short text for each step of the scan. Can be null.</param>
        Task<ApplicationScanResult> GetApplicationsAsync(IProgress<string>? progress, CancellationToken cancellationToken);
    }
}
