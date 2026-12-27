using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>The links of an application as text, and the copy of a link.</summary>
    internal static class ApplicationLinks
    {
        /// <summary>The text of the link in the uninstall data, trimmed. Empty when there is none. It is not checked.</summary>
        public static string Text(ApplicationInfo? application, ApplicationLink link)
        {
            var text = link == ApplicationLink.Support ? application?.SupportLink : application?.UpdateLink;
            return text?.Trim() ?? string.Empty;
        }

        /// <summary>
        ///     The text that the copy of a link puts on the clipboard: the trimmed link when it is an http or https
        ///     address, and null for every other text. So Copy and Open accept the same links.
        /// </summary>
        public static string? CopyableText(ApplicationInfo? application, ApplicationLink link)
        {
            var text = Text(application, link);
            return SafeLauncher.CheckUrl(text, out _) == null ? null : text;
        }
    }
}
