using System.Text;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>Text of a path for display.</summary>
    public static class PathText
    {
        /// <summary>The zero width space: it shows nothing and gives the text layout a place to break the line.</summary>
        public const char BreakOpportunity = '\u200B';

        /// <summary>A part of a path with no separator that is longer than this gets a break opportunity inside it (a long name or a GUID).</summary>
        public const int LongPart = 24;

        /// <summary>
        ///     The text of a path for a label that wraps. A path has no space, and the line break rules of Unicode do
        ///     not break a line at a backslash or a slash, so a long path was cut at the edge of its row. This
        ///     adds a zero width space after each separator, and inside a part with no separator that is long. The
        ///     result is for display only: the tooltip, the accessible name and the copy of a path use the path.
        /// </summary>
        public static string Breakable(string? path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;

            var text = new StringBuilder(path.Length + path.Length / 4);
            var run = 0;
            for (var i = 0; i < path.Length; i++)
            {
                var c = path[i];
                var last = i == path.Length - 1;
                text.Append(c);
                run++;
                if (last)
                {
                    break;
                }

                // A break between a character and its combining mark would split one letter
                if (Continues(path[i + 1]))
                {
                    continue;
                }

                if (c is '\\' or '/' or ',' or ';')
                {
                    text.Append(BreakOpportunity);
                    run = 0;
                }
                else if (char.IsWhiteSpace(c))
                {
                    run = 0;
                }
                else if (run >= LongPart && !char.IsHighSurrogate(c))
                {
                    text.Append(BreakOpportunity);
                    run = 0;
                }
            }

            return text.ToString();
        }

        /// <summary>True for a character that belongs to the character before it: a combining mark, a joiner, a variation selector or the second half of a surrogate pair.</summary>
        private static bool Continues(char next)
        {
            if (char.IsLowSurrogate(next) || next == '\u200D' || next == '\u200C') return true;
            var category = char.GetUnicodeCategory(next);
            return category is System.Globalization.UnicodeCategory.NonSpacingMark or System.Globalization.UnicodeCategory.SpacingCombiningMark
                or System.Globalization.UnicodeCategory.EnclosingMark;
        }
    }
}
