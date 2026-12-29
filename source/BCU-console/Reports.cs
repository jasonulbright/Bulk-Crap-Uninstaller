using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using UninstallTools.Uninstaller;

namespace BCU_console
{
    /// <summary>
    ///     Common fields of every JSON document written to standard output. SchemaVersion changes
    ///     only when a field is removed or changes meaning.
    /// </summary>
    internal abstract class Envelope
    {
        // Common fields first, then the fields of the specific document
        [JsonPropertyOrder(-100)]
        public int SchemaVersion { get; } = 1;
        [JsonPropertyOrder(-99)]
        public string Command { get; set; }
        [JsonPropertyOrder(-98)]
        public bool Success { get; set; }
        [JsonPropertyOrder(-97)]
        public int ExitCode { get; set; }
        [JsonPropertyOrder(-96)]
        public string ExitCodeName { get; set; }

        /// <summary>False when the program ran without administrator rights and the scan may be incomplete.</summary>
        [JsonPropertyOrder(-95)]
        public bool Elevated { get; set; }

        [JsonPropertyOrder(-94)]
        public string Error { get; set; }
    }

    /// <summary>Document for commands that only report success or failure, and for every error.</summary>
    internal sealed class StatusEnvelope : Envelope
    {
    }

    internal sealed class ListEnvelope : Envelope
    {
        public int Count { get; set; }
        public IEnumerable<object> Applications { get; set; }

        /// <summary>"list --duplicates" only: what the entries of each group have in common.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public IEnumerable<DuplicateGroupModel> DuplicateGroups { get; set; }
    }

    internal sealed class DuplicateGroupModel
    {
        public string Name { get; set; }
        public string Publisher { get; set; }
        public string Architecture { get; set; }
        public string Kind { get; set; }

        /// <summary>Family name of the Store package of the group. Absent for other groups.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string PackageFamily { get; set; }

        public int Count { get; set; }
        public IEnumerable<string> Versions { get; set; }

        public static DuplicateGroupModel From(DuplicateGroup group) => new()
        {
            Name = group.Key.Name,
            Publisher = group.Key.Publisher,
            Architecture = group.Key.Architecture,
            Kind = group.Key.Kind,
            PackageFamily = group.Key.PackageFamily.Length == 0 ? null : group.Key.PackageFamily,
            Count = group.Entries.Count,
            Versions = group.Versions
        };
    }

    internal sealed class ExportEnvelope : Envelope
    {
        public string File { get; set; }
        public string FileFormat { get; set; }
        public int Count { get; set; }
    }

    internal sealed class MatchedApplication
    {
        public string DisplayName { get; set; }
        public string DisplayVersion { get; set; }
        public string Publisher { get; set; }
        public string RegistryKeyName { get; set; }
        public string UninstallerKind { get; set; }

        /// <summary>The application is protected. It is not uninstalled unless --include-protected is given.</summary>
        public bool IsProtected { get; set; }

        /// <summary>False when the uninstaller is not valid. Such an application is never uninstalled.</summary>
        public bool IsValid { get; set; }

        /// <summary>The command line that the uninstaller runs (or would run in a dry run).</summary>
        public string Command { get; set; }
    }

    internal sealed class UninstallResult
    {
        public string DisplayName { get; set; }

        /// <summary>Name of <see cref="UninstallStatus" />.</summary>
        public string Status { get; set; }

        public string Error { get; set; }

        /// <summary>
        ///     The files and folders that the delete of the application folder left behind. Empty for every other
        ///     result.
        /// </summary>
        public List<FailedItemReport> FailedItems { get; set; } = new();
    }

    internal sealed class FailedItemReport
    {
        public string Path { get; set; }

        /// <summary>AccessDenied, InUse, NotFound, ReadOnly or Other.</summary>
        public string Reason { get; set; }

        /// <summary>The error text of the system.</summary>
        public string Error { get; set; }
    }

    internal sealed class JunkItemReport
    {
        public string Application { get; set; }
        public string Item { get; set; }
        public string Type { get; set; }
        public string Confidence { get; set; }

        /// <summary>Raw confidence number, 0 is the mid-point and higher is safer to delete.</summary>
        public int Score { get; set; }

        /// <summary>Why the confidence is what it is, one entry per scoring rule that applied.</summary>
        public List<string> Reasons { get; set; } = new();

        /// <summary>
        ///     Found, WouldDelete, Deleted, Failed, Protected, Skipped (already removed) or ScheduledForRestart.
        ///     ScheduledForRestart means that nothing was deleted yet: Windows deletes the item at the next restart.
        /// </summary>
        public string Status { get; set; }

        public string Error { get; set; }

        /// <summary>A remark that is not an error, for example how many entries were scheduled for the restart. Null when there is none.</summary>
        public string Note { get; set; }
    }

    internal sealed class JunkReport
    {
        public string Level { get; set; }
        public List<JunkItemReport> Items { get; } = new();
        public int Deleted => Items.Count(x => x.Status == JunkStatus.Deleted);
        public int Failed => Items.Count(x => x.Status == JunkStatus.Failed);
        public int Protected => Items.Count(x => x.Status == JunkStatus.Protected);

        /// <summary>Items that were already gone when their turn came, for example the content of a folder that was just removed.</summary>
        public int Skipped => Items.Count(x => x.Status == JunkStatus.Skipped);

        /// <summary>Items that a dry run would delete.</summary>
        public int WouldDelete => Items.Count(x => x.Status == JunkStatus.WouldDelete);

        /// <summary>Items that a scan only lists.</summary>
        public int Listed => Items.Count(x => x.Status == JunkStatus.Found);

        /// <summary>Items that Windows deletes at the next restart. They are not deleted yet.</summary>
        public int Scheduled => Items.Count(x => x.Status == JunkStatus.ScheduledForRestart);

        /// <summary>True when a restart is needed to finish the removal. The program never restarts the computer.</summary>
        public bool RestartRequired => Scheduled > 0;

        /// <summary>Folder that received the backups of deleted registry items, null when none was made.</summary>
        public string BackupDirectory { get; set; }
    }

    internal static class JunkStatus
    {
        public const string Found = "Found";
        public const string WouldDelete = "WouldDelete";
        public const string Deleted = "Deleted";
        public const string Failed = "Failed";
        public const string Protected = "Protected";
        public const string Skipped = "Skipped";

        /// <summary>The item is in use. It is queued, and Windows deletes it at the next restart. It is not deleted yet.</summary>
        public const string ScheduledForRestart = "ScheduledForRestart";
    }

    internal sealed class UninstallEnvelope : Envelope
    {
        public bool DryRun { get; set; }
        public bool Cancelled { get; set; }

        /// <summary>Applications whose uninstaller still ran when a cancelled run stopped waiting. They are not stopped.</summary>
        public List<string> StillRunning { get; set; } = new();
        public List<MatchedApplication> Matched { get; set; } = new();
        public List<UninstallResult> Results { get; set; } = new();

        /// <summary>Null when junk removal was not requested.</summary>
        public JunkReport Junk { get; set; }
    }

    /// <summary>Result of "junk scan" and "junk remove".</summary>
    internal sealed class JunkEnvelope : Envelope
    {
        /// <summary>scan or remove.</summary>
        public string Mode { get; set; }
        public bool DryRun { get; set; }

        /// <summary>Lowest confidence level that was considered.</summary>
        public string Level { get; set; }

        /// <summary>Applications that were searched for leftovers. Empty for an orphan scan.</summary>
        public List<string> Targets { get; set; } = new();

        public List<JunkItemReport> Items { get; set; } = new();
        public int Found => Items.Count;
        public int Deleted => Items.Count(x => x.Status == JunkStatus.Deleted);
        public int Failed => Items.Count(x => x.Status == JunkStatus.Failed);
        public int Protected => Items.Count(x => x.Status == JunkStatus.Protected);

        /// <summary>Items that were already gone when their turn came, for example the content of a folder that was just removed.</summary>
        public int Skipped => Items.Count(x => x.Status == JunkStatus.Skipped);

        /// <summary>Items that a dry run would delete.</summary>
        public int WouldDelete => Items.Count(x => x.Status == JunkStatus.WouldDelete);

        /// <summary>Items that a scan only lists.</summary>
        public int Listed => Items.Count(x => x.Status == JunkStatus.Found);

        /// <summary>Items that Windows deletes at the next restart. They are not deleted yet.</summary>
        public int Scheduled => Items.Count(x => x.Status == JunkStatus.ScheduledForRestart);

        /// <summary>True when a restart is needed to finish the removal. The program never restarts the computer.</summary>
        public bool RestartRequired => Scheduled > 0;
        public bool Cancelled { get; set; }

        /// <summary>Folder that received the backups of deleted registry items, null when none was made.</summary>
        public string BackupDirectory { get; set; }
    }

    /// <summary>One operation of the next restart, from the PendingFileRenameOperations value.</summary>
    internal sealed class PendingOperationReport
    {
        public string Path { get; set; }

        /// <summary>Delete or Rename.</summary>
        public string Operation { get; set; }

        /// <summary>The new name of a rename. Null for a delete.</summary>
        public string NewPath { get; set; }

        /// <summary>True when the file or folder exists now.</summary>
        public bool Exists { get; set; }

        /// <summary>True for a delete that BCU queued. "junk pending --remove --all" cancels these.</summary>
        public bool QueuedByBcu { get; set; }
    }

    /// <summary>Result of "junk pending".</summary>
    internal sealed class PendingEnvelope : Envelope
    {
        public int Count => Operations.Count;

        /// <summary>For "junk pending --remove": the number of deletes that were taken out of the list. Zero for a listing.</summary>
        public int Removed { get; set; }
        public List<PendingOperationReport> Operations { get; set; } = new();
    }

    internal static class JsonOutput
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() }
        };

        public static string Serialize(Envelope envelope)
        {
            return JsonSerializer.Serialize(envelope, envelope.GetType(), Options);
        }

        public static T Fill<T>(T envelope, string command, int exitCode, bool elevated, string error = null)
            where T : Envelope
        {
            envelope.Command = command;
            envelope.ExitCode = exitCode;
            envelope.ExitCodeName = ExitCodes.Describe(exitCode);
            envelope.Success = exitCode == ExitCodes.Success;
            envelope.Elevated = elevated;
            envelope.Error = error;
            return envelope;
        }
    }

    internal static class TextReport
    {
        /// <summary>Plain text form of an uninstall result, one fact per line.</summary>
        public static IEnumerable<string> Uninstall(UninstallEnvelope report)
        {
            if (report.Cancelled)
                yield return "Cancelled: the uninstall was stopped before it finished.";

            foreach (var result in report.Results)
            {
                yield return result.Error == null
                    ? $"{result.Status}: {result.DisplayName}"
                    : $"{result.Status}: {result.DisplayName} - {result.Error}";

                // The error text holds the first items only
                foreach (var item in result.FailedItems)
                    yield return $"  Not deleted ({item.Reason}): {item.Path} - {item.Error}";
            }

            if (report.StillRunning.Count > 0)
                yield return $"{report.StillRunning.Count} uninstaller(s) still run and were not stopped: {string.Join("; ", report.StillRunning)}";

            if (report.Junk != null)
            {
                foreach (var item in report.Junk.Items)
                {
                    var line = $"Junk {item.Status} ({item.Confidence}): {item.Application} - {item.Item}";
                    yield return item.Error == null ? line : line + " - " + item.Error;
                }
            }

            // A selection that matched nothing, or too much, ran no simulation
            if (report.DryRun && report.Results.Count > 0)
                yield return "Dry run finished. No changes were made.";
        }
        public static IEnumerable<string> Junk(JunkEnvelope report)
        {
            if (report.Cancelled)
                yield return "Cancelled: the junk removal was stopped before it finished.";

            foreach (var item in report.Items)
            {
                var owner = item.Application == null ? string.Empty : item.Application + " - ";
                var line = $"{item.Status} ({item.Confidence}): {owner}{item.Item}";
                yield return item.Error == null ? line : line + " - " + item.Error;
            }

            var scheduled = report.Scheduled > 0 ? $", {report.Scheduled} scheduled for restart" : string.Empty;
            yield return $"{report.Found} item(s): {report.Deleted} deleted, {report.WouldDelete} would be deleted, {report.Failed} failed, {report.Protected} protected, {report.Skipped} already removed, {report.Listed} listed{scheduled}.";
            if (report.Scheduled > 0)
                yield return "Restart needed: Windows deletes the scheduled items at the next restart, for good and by path (no Recycle Bin). Windows deletes only the queued paths: a file that is at a queued path then (for example from a program that is installed again) is deleted too, and a queued folder is deleted when it is empty then. Files at other paths stay. To cancel run: BCU-console junk pending --remove --all. Nothing was restarted.";
            if (report.DryRun)
                yield return "Dry run finished. No changes were made.";
            if (report.BackupDirectory != null)
                yield return "Backup: " + report.BackupDirectory;
        }
    }

    internal static class ConsoleEncoding
    {
        /// <summary>
        ///     Redirected output and machine readable output are UTF-8 without a byte order mark, which
        ///     every parser accepts. An interactive console keeps UTF-16, as before.
        /// </summary>
        public static System.Text.Encoding Choose(bool outputRedirected, bool errorRedirected, bool machineReadable)
        {
            return outputRedirected || errorRedirected || machineReadable
                ? new System.Text.UTF8Encoding(false)
                : System.Text.Encoding.Unicode;
        }
    }
}
