using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Klocman.IO;
using UniversalUninstaller.Properties;

namespace UniversalUninstaller
{
    internal static class Program
    {
        private static bool _quietMode;

        /// <summary>
        /// The main entry point for the application.
        /// args:
        /// Exe.exe [/q] DirPath
        /// /q - quiet
        /// return codes:
        /// 0 - ok
        /// 1 - Installation aborted by user (cancel button)
        /// 11 - invalid arguments
        /// 161 - failed to delete one or more items. The other items are deleted. The items that are left
        ///       are written to standard output and to the file of <see cref="DeleteFailureReport"/>.
        /// </summary>
        [STAThread]
        private static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var args = Environment.GetCommandLineArgs().Skip(1).ToList();

            if (args.Any(x => x.Equals("/q", StringComparison.OrdinalIgnoreCase)))
                _quietMode = true;

            if (args.Count > 2 || args.Count < 1)
            {
                ShowInvalidArgsBox();
                return 11;
            }

            var strings = args.Where(x => !x.StartsWith("/", StringComparison.Ordinal)).ToList();
            if (strings.Count != 1)
            {
                ShowInvalidArgsBox();
                return 11;
            }

            DirectoryInfo dir;
            try
            {
                dir = new DirectoryInfo(strings.Single().Trim(' ', '"'));
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                ShowInvalidArgsBox();
                return 11;
            }

            // The folder argument ends with a separator
            var target = Path.TrimEndingDirectorySeparator(dir.FullName);
            var reportPath = DeleteFailureReport.GetReportPath(target);
            // A report of an earlier run does not describe this run
            DeleteFailureReport.Clear(reportPath);

            if (!_quietMode)
            {
                var uninstallWindow = new UninstallSelection(dir, reportPath);
                Application.Run(uninstallWindow);
                if (uninstallWindow.WasCancelled)
                    return ExitCancelled;
                if (uninstallWindow.DeleteFailed)
                    return ExitDeleteFailed;
                return 0;
            }

            return RunQuiet(target, new PhysicalDeleteFileSystem(), reportPath, Console.Out);
        }

        internal const int ExitCancelled = 1;
        internal const int ExitDeleteFailed = 161;

        // The window shows this many items. The report file and standard output hold all of them.
        internal const int ShownFailures = 15;

        /// <summary>The run without a window: delete the folder and report what is left.</summary>
        internal static int RunQuiet(string directory, IDeleteFileSystem fileSystem, string reportPath, TextWriter output)
        {
            IReadOnlyList<DeleteFailure> failures;
            try
            {
                failures = new DeleteEngine(fileSystem).Delete(new[] { directory });
            }
            catch (Exception exception)
            {
                output.WriteLine(exception);
                Klocman.LogWriter.WriteMessageToLog(exception.ToString());
                return ExitDeleteFailed;
            }

            return ReportFailures(failures, reportPath, output) ? ExitDeleteFailed : 0;
        }

        public static IReadOnlyList<DeleteFailure> DeleteItems(IEnumerable<FileSystemInfo> it)
        {
            return new DeleteEngine(new PhysicalDeleteFileSystem()).Delete(it.Select(x => x.FullName).ToList());
        }

        /// <summary>
        ///     Write every item that could not be deleted to the output, to the log and to the report file.
        /// </summary>
        /// <returns>True if there are such items.</returns>
        internal static bool ReportFailures(IReadOnlyList<DeleteFailure> failures, string reportPath, TextWriter output)
        {
            if (failures.Count == 0)
                return false;

            foreach (var failure in failures)
            {
                var line = $"Not deleted ({failure.Reason}): {failure.Path} - {failure.Message}";
                output.WriteLine(line);
                Klocman.LogWriter.WriteMessageToLog(line);
            }

            if (reportPath != null)
            {
                try
                {
                    DeleteFailureReport.Write(reportPath, failures);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // The exit code and the lines above still report the failure
                    output.WriteLine(ex);
                    Klocman.LogWriter.WriteMessageToLog(ex.ToString());
                }
            }

            return true;
        }

        /// <summary>The text of the window that lists the items that could not be deleted.</summary>
        internal static string BuildFailureMessage(IReadOnlyList<DeleteFailure> failures)
        {
            return DeleteFailure.Summarise(failures, ShownFailures, false) + Environment.NewLine + Environment.NewLine +
                   Localisation.UninstallSelection_DeleteFailed_Details;
        }

        private static void ShowInvalidArgsBox()
        {
            if (_quietMode) return;

            MessageBox.Show(Localisation.Program_ShowInvalidArgsBox_Message,
                Localisation.Program_ShowInvalidArgsBox_Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}