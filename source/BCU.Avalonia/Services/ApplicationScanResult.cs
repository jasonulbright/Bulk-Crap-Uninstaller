using System;
using System.Collections.Generic;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    public sealed class ApplicationScanResult
    {
        public ApplicationScanResult(IReadOnlyList<ApplicationInfo> applications, IReadOnlyList<string>? failedSources = null,
            IReadOnlyList<string>? missingHelpers = null)
        {
            Applications = applications ?? throw new ArgumentNullException(nameof(applications));
            FailedSources = failedSources ?? Array.Empty<string>();
            MissingHelpers = missingHelpers ?? Array.Empty<string>();
        }

        public IReadOnlyList<ApplicationInfo> Applications { get; }

        /// <summary>
        ///     Names of the sources of applications that could not be read. The applications of such a source are
        ///     missing from <see cref="Applications" />.
        /// </summary>
        public IReadOnlyList<string> FailedSources { get; }

        /// <summary>
        ///     Files of helper programs that are not next to the program (see <see cref="HelperPrograms" />). The sources
        ///     that use them cannot list their applications.
        /// </summary>
        public IReadOnlyList<string> MissingHelpers { get; }
    }
}
