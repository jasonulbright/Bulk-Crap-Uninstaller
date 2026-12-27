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

        /// <summary>
        ///     True when the source estimates the last use of the applications only on request (see <see cref="EstimateLastUsed" />),
        ///     because the estimate reads the registry and takes time. A source that has the dates already (the demo data) says false.
        /// </summary>
        bool EstimatesLastUsedOnRequest => false;

        /// <summary>
        ///     Whether the next scan estimates the last use. The window sets it to true only when the column "Last used" is shown or
        ///     the list is sorted by it, so a scan with the column hidden does not read the registry for it.
        /// </summary>
        bool EstimateLastUsed
        {
            get => false;
            set { }
        }
    }
}
