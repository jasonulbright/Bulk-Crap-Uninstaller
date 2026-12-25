using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Writes the rows of the JSON export as comma separated text: the same fields with the same names, one
    ///     line for each application.
    /// </summary>
    internal static class ListCsv
    {
        private static readonly char[] FormulaStarts = { '=', '+', '-', '@', '\t', '\r' };
        private static readonly char[] QuoteTriggers = { ',', '"', '\r', '\n' };

        /// <param name="rows">An array of objects, as the JSON export writes it.</param>
        public static string Write(JsonElement rows)
        {
            if (rows.ValueKind != JsonValueKind.Array) throw new ArgumentException("An array of rows is needed.", nameof(rows));

            var text = new StringBuilder();
            List<string>? fields = null;
            foreach (var row in rows.EnumerateArray())
            {
                if (fields == null)
                {
                    fields = row.EnumerateObject().Select(x => x.Name).ToList();
                    AppendLine(text, fields.Select(x => Cell(x, true)));
                }
                AppendLine(text, fields.Select(x => row.TryGetProperty(x, out var value) ? Cell(value) : string.Empty));
            }
            return text.ToString();
        }

        private static void AppendLine(StringBuilder text, IEnumerable<string> cells)
        {
            text.Append(string.Join(",", cells)).Append("\r\n");
        }

        private static string Cell(JsonElement value)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                    return string.Empty;
                case JsonValueKind.String:
                    return Cell(value.GetString() ?? string.Empty, true);
                case JsonValueKind.True:
                case JsonValueKind.False:
                case JsonValueKind.Number:
                    return value.GetRawText();
                default:
                    return Cell(value.GetRawText(), true);
            }
        }

        /// <summary>
        ///     A text cell. A spreadsheet program runs a cell that starts with one of the formula characters as
        ///     a formula, and the texts come from the registry. Such a cell gets an apostrophe in front, which
        ///     makes it plain text.
        /// </summary>
        internal static string Cell(string text, bool guardFormula)
        {
            if (guardFormula && text.Length > 0 && Array.IndexOf(FormulaStarts, text[0]) >= 0) text = "'" + text;

            var needsQuotes = text.IndexOfAny(QuoteTriggers) >= 0 ||
                              (text.Length > 0 && (char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[^1])));
            return needsQuotes ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
        }
    }
}
