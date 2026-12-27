using System.Collections.Generic;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    public enum ExportFormat
    {
        Json = 0,
        Csv
    }

    /// <summary>The answer to an export of the list.</summary>
    /// <param name="Count">The count of the applications that were written.</param>
    /// <param name="Message">The reason of a failure, or a note about a success. Empty when there is none.</param>
    public sealed record ExportResult(bool Success, int Count, string Message);

    /// <summary>The links of an application that the list shows and opens, besides its website.</summary>
    public enum ApplicationLink
    {
        /// <summary>The support link of the uninstall key (HelpLink).</summary>
        Support = 0,

        /// <summary>The update link of the uninstall key (URLUpdateInfo).</summary>
        Update
    }

    /// <summary>
    ///     Actions on the list that change no application: an export of the list, and a look at the folder or
    ///     the registry key of one application. The user interface reaches the engine and the other programs of
    ///     Windows for these actions only through this interface.
    /// </summary>
    public interface IApplicationTools
    {
        /// <summary>Writes the applications to the file. A file that exists is replaced.</summary>
        ExportResult Export(IReadOnlyList<ApplicationInfo> applications, string file, ExportFormat format);

        /// <summary>True when the application has an install folder that <see cref="OpenInstallFolder" /> accepts.</summary>
        bool CanOpenInstallFolder(ApplicationInfo application);

        /// <summary>Shows the install folder of the application in the file manager of Windows.</summary>
        /// <returns>Null when the file manager started. The reason when it did not.</returns>
        string? OpenInstallFolder(ApplicationInfo application);

        /// <summary>True when the application has a registry key that <see cref="OpenRegistryKey" /> accepts.</summary>
        bool CanOpenRegistryKey(ApplicationInfo application);

        /// <summary>Shows the uninstall registry key of the application in the registry editor of Windows.</summary>
        /// <returns>Null when the registry editor started. The reason when it did not.</returns>
        string? OpenRegistryKey(ApplicationInfo application);

        /// <summary>True when the application has a web address that <see cref="OpenWebsite" /> accepts.</summary>
        bool CanOpenWebsite(ApplicationInfo application);

        /// <summary>
        ///     Shows the web page of the application in the browser of the user. The address comes from the data
        ///     of the application, so only an http or https address is opened.
        /// </summary>
        /// <returns>Null when the browser was asked to open the page. The reason when it was not.</returns>
        string? OpenWebsite(ApplicationInfo application);

        /// <summary>True when the link of the application is an http or https address that <see cref="OpenLink" /> accepts.</summary>
        bool CanOpenLink(ApplicationInfo application, ApplicationLink link);

        /// <summary>
        ///     Shows a link of the application in the browser of the user. The link comes from the uninstall data,
        ///     so only an http or https address is opened, and it is never opened without a call of the user.
        /// </summary>
        /// <returns>Null when the browser was asked to open the page. The reason when it was not.</returns>
        string? OpenLink(ApplicationInfo application, ApplicationLink link);
    }
}
