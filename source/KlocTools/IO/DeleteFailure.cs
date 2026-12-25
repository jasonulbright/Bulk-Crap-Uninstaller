/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Klocman.Properties;

namespace Klocman.IO
{
    /// <summary>Why a file or a folder could not be deleted. The names are part of the console JSON output.</summary>
    public enum DeleteFailureReason
    {
        /// <summary>Any other error. The message of the item holds the text of the system.</summary>
        Other = 0,
        AccessDenied,

        /// <summary>Another program holds the item open, or a folder still has content that is held open.</summary>
        InUse,

        /// <summary>The system reports the item as missing although its folder still lists it.</summary>
        NotFound,

        /// <summary>The item or its volume is read-only and the read-only state could not be removed.</summary>
        ReadOnly
    }

    /// <summary>One file or folder that could not be deleted.</summary>
    public sealed class DeleteFailure
    {
        public DeleteFailure(string path, DeleteFailureReason reason, string message)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Reason = reason;
            Message = message ?? string.Empty;
        }

        public string Path { get; }
        public DeleteFailureReason Reason { get; }

        /// <summary>The error text of the system.</summary>
        public string Message { get; }

        /// <summary>The reason in the language of the user interface.</summary>
        public string ReasonText => GetReasonText(Reason);

        /// <summary>The path with the reason, for a list of failed items.</summary>
        public string Describe() =>
            string.Format(CultureInfo.CurrentCulture, Localisation.DeleteFailure_ItemFormat, Path, ReasonText);

        public static string GetReasonText(DeleteFailureReason reason)
        {
            switch (reason)
            {
                case DeleteFailureReason.AccessDenied: return Localisation.DeleteFailure_Reason_AccessDenied;
                case DeleteFailureReason.InUse: return Localisation.DeleteFailure_Reason_InUse;
                case DeleteFailureReason.NotFound: return Localisation.DeleteFailure_Reason_NotFound;
                case DeleteFailureReason.ReadOnly: return Localisation.DeleteFailure_Reason_ReadOnly;
                default: return Localisation.DeleteFailure_Reason_Other;
            }
        }

        /// <summary>
        ///     One text for all failed items: the count, then the first items with their reasons, then the number of
        ///     items that are not shown.
        /// </summary>
        public static string Summarise(IReadOnlyCollection<DeleteFailure> failures, int shown, bool oneLine)
        {
            if (failures == null) throw new ArgumentNullException(nameof(failures));

            var parts = failures.Take(shown).Select(x => x.Describe()).ToList();
            if (failures.Count > parts.Count)
                parts.Add(string.Format(CultureInfo.CurrentCulture, Localisation.DeleteFailure_More, failures.Count - parts.Count));

            var heading = string.Format(CultureInfo.CurrentCulture, Localisation.DeleteFailure_Summary, failures.Count);
            return oneLine
                ? heading + " " + string.Join("; ", parts)
                : heading + Environment.NewLine + string.Join(Environment.NewLine, parts);
        }
    }

    /// <summary>
    ///     The list of items that the folder delete helper could not delete, as a file that the program which
    ///     started the helper reads. An exit code alone cannot carry the paths and the reasons.
    /// </summary>
    public static class DeleteFailureReport
    {
        // A report is text for people. A longer file is not a report of the helper.
        private const int MaximumLines = 100000;

        /// <summary>
        ///     The report file for a target folder, or null if the path cannot be resolved. The helper and its
        ///     caller get the same file for the same folder, whatever the spelling of the path.
        /// </summary>
        public static string GetReportPath(string targetDirectory)
        {
            if (string.IsNullOrWhiteSpace(targetDirectory))
                return null;

            try
            {
                var full = Path.GetFullPath(targetDirectory.Trim(' ', '"'))
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .ToUpperInvariant();
                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(full)), 0, 16);
                return Path.Combine(Path.GetTempPath(), "BCU-UniversalUninstaller", hash + ".failures.txt");
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException or System.Security.SecurityException)
            {
                return null;
            }
        }

        /// <summary>Remove a report of an earlier run. A report that cannot be removed is not an error.</summary>
        public static void Clear(string reportPath)
        {
            if (reportPath == null) return;
            try
            {
                File.Delete(reportPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        /// <summary>Write the report. One line for each item: the reason, the path and the message, with tabs between them.</summary>
        public static void Write(string reportPath, IEnumerable<DeleteFailure> failures)
        {
            if (reportPath == null) throw new ArgumentNullException(nameof(reportPath));
            if (failures == null) throw new ArgumentNullException(nameof(failures));

            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            File.Delete(reportPath);

            // CreateNew does not follow a link that was put in place of the report
            using var stream = new FileStream(reportPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            foreach (var failure in failures)
                writer.WriteLine(string.Join("\t", failure.Reason.ToString(), OneLine(failure.Path), OneLine(failure.Message)));
        }

        /// <summary>Read a report. A missing or unreadable report gives an empty list, and lines that are not report lines are left out.</summary>
        public static IReadOnlyList<DeleteFailure> Read(string reportPath)
        {
            var result = new List<DeleteFailure>();
            if (reportPath == null)
                return result;

            try
            {
                foreach (var line in File.ReadLines(reportPath, Encoding.UTF8).Take(MaximumLines))
                {
                    var parts = line.Split('\t');
                    if (parts.Length != 3 || parts[1].Length == 0) continue;
                    if (!Enum.TryParse(parts[0], false, out DeleteFailureReason reason) || !Enum.IsDefined(reason)) continue;
                    result.Add(new DeleteFailure(parts[1], reason, parts[2]));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
            }

            return result;
        }

        private static string OneLine(string text) =>
            (text ?? string.Empty).Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
    }
}
