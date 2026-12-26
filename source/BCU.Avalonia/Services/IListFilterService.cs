using System.Collections.Generic;
using System.Threading;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The advanced filtering of the list: reads and writes an uninstall list file (.bcul) and tests the
    ///     applications against its filters. The user interface reaches the engine for these actions only through
    ///     this interface.
    /// </summary>
    public interface IListFilterService
    {
        /// <summary>The properties that a condition can test. The first one stands for all properties.</summary>
        IReadOnlyList<FilterProperty> Properties { get; }

        /// <summary>
        ///     Reads an uninstall list file. The call reads the disk, so the user interface calls it on a background
        ///     thread. A file that is larger than the limit of the service is not read.
        /// </summary>
        /// <returns>The filters of the file, or null with the reason in <paramref name="problem" />.</returns>
        FilterListModel? Load(string path, out string problem);

        /// <summary>Writes an uninstall list file that the Windows Forms window and BCU-console can read.</summary>
        /// <returns>Null when the file was written. The reason when it was not.</returns>
        string? Save(string path, FilterListModel list);

        /// <summary>
        ///     Tests the applications against the filters. The call can take long, so the user interface calls it on a
        ///     background thread. A regular expression has a time limit for each value. A test that reaches the limit
        ///     counts as no match, and the result names the filter.
        /// </summary>
        /// <exception cref="System.OperationCanceledException">The token was canceled.</exception>
        FilterMatchResult Match(FilterListModel list, IReadOnlyList<ApplicationInfo> applications,
            CancellationToken cancellation = default);
    }
}
