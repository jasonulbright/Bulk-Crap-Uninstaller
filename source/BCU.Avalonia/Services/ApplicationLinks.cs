using System;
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
        ///     The text that the copy of a link puts on the clipboard: the checked form of the address (the same text that Open
        ///     starts) when it is an http or https address, and null for every other text. So Copy and Open accept the same
        ///     links, and a character that is not visible (U+200B, U+202E) is escaped in the copy.
        /// </summary>
        public static string? CopyableText(ApplicationInfo? application, ApplicationLink link)
        {
            return SafeLauncher.CheckUrl(Text(application, link), out _);
        }

        /// <summary>The longest link text that a cell, a tooltip or an accessible name shows.</summary>
        public const int MaximumDisplayLength = 2048;

        /// <summary>
        ///     The text of a link for a cell, a tooltip and an accessible name: trimmed, each control character (a line break, a
        ///     tab, an escape) replaced by a space, and cut to 2048 characters with an ellipsis. Only a bounded part of a
        ///     long text is read. The full text stays in the data. Empty when there is no link.
        /// </summary>
        public static string Display(string? text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            // A text that is much longer than the limit has no use for its end: read a part that holds the limit and the spaces around it
            var span = text.AsSpan(0, Math.Min(text.Length, MaximumDisplayLength * 2 + 1)).Trim();
            if (span.IsEmpty) return string.Empty;

            var cut = span.Length > MaximumDisplayLength || text.Length > MaximumDisplayLength * 2 + 1;
            if (span.Length > MaximumDisplayLength) span = span.Slice(0, MaximumDisplayLength);

            var characters = span.ToArray();
            for (var i = 0; i < characters.Length; i++)
                if (char.IsControl(characters[i])) characters[i] = ' ';
            var result = new string(characters);
            return cut ? result.TrimEnd() + "…" : result;
        }
    }
}
