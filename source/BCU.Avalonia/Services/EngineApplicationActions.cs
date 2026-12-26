using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using Klocman.Tools;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Uninstaller;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The parts of <see cref="EngineApplicationActions" /> that start a program, write a file or read the
    ///     disk. A test replaces them, so that no test starts a setup program.
    /// </summary>
    internal sealed class ActionSeams
    {
        public Func<bool> IsElevated { get; init; } = () =>
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        };

        /// <summary>Starts the modify command of the engine and waits for its end. The value is the exit code.</summary>
        public Func<ApplicationUninstallerEntry, int> Modify { get; init; } = entry => entry.Modify(false);

        /// <summary>Starts MsiExec with the engine and waits for its end. The value is the exit code.</summary>
        public Func<ApplicationUninstallerEntry, MsiUninstallModes, int> RunMsi { get; init; } =
            (entry, mode) => entry.UninstallUsingMsi(mode, false);

        public Action<string, string[]> WriteLines { get; init; } = File.WriteAllLines;

        public Func<string, bool> DirectoryExists { get; init; } = Directory.Exists;
        public Func<string, bool> FileExists { get; init; } = File.Exists;

        /// <summary>The lookup of the engine. The last argument receives each directory with no application.</summary>
        public Func<IEnumerable<ApplicationUninstallerEntry>, ICollection<DirectoryInfo>, Action<DirectoryInfo>,
            ICollection<ApplicationUninstallerEntry>> FindInDirectories { get; init; } = ApplicationLookup.GetApplicationsFromDirectories;

        public Func<ApplicationUninstallerEntry, InfoType, AppPropertiesText, DataTable> GetInfo { get; init; } = AppPropertiesGatherer.GetInfo;

        /// <summary>The folder of this program. The manual is a file in it.</summary>
        public string ProgramFolder { get; init; } = AppContext.BaseDirectory;

        public Action<ProcessStartInfo> StartProcess { get; init; } = info =>
        {
            using var process = Process.Start(info);
        };
    }

    /// <summary>
    ///     Modify, MsiExec, properties, scripts and the lookup by path, with the code of the UninstallTools
    ///     engine that the Windows Forms window uses. It works on the applications of the last scan. A protected
    ///     application is never changed, and a program starts only with administrator rights.
    /// </summary>
    public sealed class EngineApplicationActions : IApplicationActions
    {
        public const string ManualFileName = "BCU_manual.html";

        /// <summary>The characters of a package full name. A name with another character is not written to a script.</summary>
        private static readonly Regex PackageFullName = new(@"^[A-Za-z0-9][A-Za-z0-9._~\-]*$", RegexOptions.CultureInvariant);

        private readonly EngineSession _session;
        private readonly ActionSeams _seams;

        public EngineApplicationActions(EngineSession session) : this(session, null)
        {
        }

        internal EngineApplicationActions(EngineSession session, ActionSeams? seams)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _seams = seams ?? new ActionSeams();
        }

        private ApplicationUninstallerEntry? Find(ApplicationInfo application)
        {
            return application != null && _session.TryGet(application.Id, out var entry) ? entry : null;
        }

        // ---- Modify and MsiExec ----

        public ActionCheck CheckModify(ApplicationInfo application)
        {
            var entry = Find(application);
            if (entry == null) return new ActionCheck(false, string.Empty, Strings.Action_NotInScan);

            var problem = SingleEntryActions.CheckModify(new[] { entry }, false, out _);
            return Describe(problem, entry.ModifyPath ?? string.Empty);
        }

        public ActionCheck CheckMsi(ApplicationInfo application, MsiMode mode)
        {
            var entry = Find(application);
            if (entry == null) return new ActionCheck(false, string.Empty, Strings.Action_NotInScan);

            var problem = SingleEntryActions.CheckMsi(new[] { entry }, false, out _);
            return Describe(problem, SingleEntryActions.GetMsiCommandLine(entry, ToEngine(mode)));
        }

        private ActionCheck Describe(SingleEntryActionProblem problem, string commandLine)
        {
            switch (problem)
            {
                case SingleEntryActionProblem.None:
                    // The engine starts the program as a child of this program, with the rights of this program
                    return _seams.IsElevated()
                        ? new ActionCheck(true, commandLine, string.Empty)
                        : new ActionCheck(false, commandLine, Strings.Action_NeedsAdministrator);
                case SingleEntryActionProblem.ProtectedEntry:
                    return new ActionCheck(false, string.Empty, Strings.Action_Protected);
                case SingleEntryActionProblem.ModifyCommandMissing:
                    return new ActionCheck(false, string.Empty, Strings.Modify_NoCommand);
                case SingleEntryActionProblem.MsiGuidMissing:
                    return new ActionCheck(false, string.Empty, Strings.Msi_NoProductCode);
                default:
                    return new ActionCheck(false, string.Empty, Strings.Action_NotInScan);
            }
        }

        internal static MsiUninstallModes ToEngine(MsiMode mode)
        {
            return mode switch
            {
                MsiMode.InstallOrConfigure => MsiUninstallModes.InstallModify,
                MsiMode.QuietUninstall => MsiUninstallModes.QuietUninstall,
                _ => MsiUninstallModes.Uninstall
            };
        }

        public Task<ActionResult> ModifyAsync(ApplicationInfo application, CancellationToken cancellationToken)
        {
            var check = CheckModify(application);
            if (!check.Allowed) return Task.FromResult(new ActionResult(false, check.Problem));

            var entry = Find(application)!;
            return RunAsync(() => _seams.Modify(entry), cancellationToken);
        }

        public Task<ActionResult> RunMsiAsync(ApplicationInfo application, MsiMode mode, CancellationToken cancellationToken)
        {
            var check = CheckMsi(application, mode);
            if (!check.Allowed) return Task.FromResult(new ActionResult(false, check.Problem));

            var entry = Find(application)!;
            var engineMode = ToEngine(mode);
            return RunAsync(() => _seams.RunMsi(entry, engineMode), cancellationToken);
        }

        private static async Task<ActionResult> RunAsync(Func<int> run, CancellationToken cancellationToken)
        {
            // The engine waits for the end of the program on its thread. A cancel only ends the wait here.
            var task = Task.Run(run);
            try
            {
                var exitCode = await task.WaitAsync(cancellationToken).ConfigureAwait(false);
                return exitCode == -1
                    ? new ActionResult(false, string.Format(CultureInfo.CurrentCulture, Strings.Action_NotStarted, Strings.Action_NoCommand))
                    : new ActionResult(true, string.Format(CultureInfo.CurrentCulture, Strings.Action_Ended, exitCode));
            }
            catch (OperationCanceledException)
            {
                // The result of the program is not needed any more. An error of it is observed and dropped.
                _ = task.ContinueWith(x => x.Exception, TaskScheduler.Default);
                return new ActionResult(true, Strings.Action_StillRuns);
            }
            catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException or FormatException
                                           or UnauthorizedAccessException)
            {
                return new ActionResult(false, string.Format(CultureInfo.CurrentCulture, Strings.Action_NotStarted, ex.Message));
            }
        }

        // ---- Properties ----

        internal static AppPropertiesText PropertiesText()
        {
            return new AppPropertiesText
            {
                Name = Strings.Properties_Name,
                Value = Strings.Properties_Value,
                Error = Strings.Properties_Error,
                ErrorNoCertificate = Strings.Properties_NoCertificate,
                ErrorMissingUninstaller = Strings.Properties_NoUninstaller,
                ErrorMsi = Strings.Properties_Msi,
                ErrorDoesntExist = Strings.Properties_FileMissing,
                ErrorMissingRegistry = Strings.Properties_NoRegistry,
                CertificatePropertyName = CertificatePropertyName
            };
        }

        /// <summary>The shown name of a property of the certificate: the string "Certificate_" and the name.</summary>
        internal static string CertificatePropertyName(string propertyName)
        {
            return Strings.ResourceManager.GetString("Certificate_" + propertyName, Strings.Culture) ?? propertyName;
        }

        public Task<IReadOnlyList<PropertyRow>> GetPropertiesAsync(ApplicationInfo application, PropertyPage page,
            CancellationToken cancellationToken)
        {
            var entry = Find(application);
            if (entry == null)
            {
                return Task.FromResult<IReadOnlyList<PropertyRow>>(new[] { new PropertyRow(Strings.Properties_Error, Strings.Action_NotInScan) });
            }

            var infoType = page switch
            {
                PropertyPage.UninstallerFile => InfoType.FileInfo,
                PropertyPage.Certificate => InfoType.Certificate,
                PropertyPage.Registry => InfoType.Registry,
                _ => InfoType.Overview
            };

            // The certificate page reads the uninstaller file, which can take a moment
            return Task.Run<IReadOnlyList<PropertyRow>>(() =>
            {
                using var table = _seams.GetInfo(entry, infoType, PropertiesText());
                return table.Rows.Cast<DataRow>()
                    .Select(x => new PropertyRow(System.Convert.ToString(x[0], CultureInfo.CurrentCulture) ?? string.Empty,
                        System.Convert.ToString(x[1], CultureInfo.CurrentCulture) ?? string.Empty))
                    .ToList();
            }, cancellationToken);
        }

        // ---- Scripts ----

        public ExportResult ExportScript(IReadOnlyList<ApplicationInfo> applications, string file, ScriptKind kind)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));

            if (string.IsNullOrWhiteSpace(file) || !Path.IsPathFullyQualified(file))
                return new ExportResult(false, 0, Strings.Export_NoFile);

            var entries = applications.Select(Find).Where(x => x != null).Select(x => x!).ToList();

            string[] lines;
            int count;
            if (kind == ScriptKind.StoreAppRemove)
            {
                // The name of the package is in the comment of a Store app entry. It becomes a part of a command.
                var storeApps = entries
                    .Where(x => x.UninstallerKind == UninstallerType.StoreApp && PackageFullName.IsMatch(x.Comment ?? string.Empty))
                    .ToList();
                lines = StoreAppFactory.ToPowerShellRemoveCommands(storeApps);
                count = lines.Length;
                if (count == 0) return new ExportResult(false, 0, Strings.Script_NoStoreApps);
            }
            else
            {
                lines = UninstallScriptExport.ToBatchUninstallScript(entries);
                // The script has two lines before the commands and two after them
                count = lines.Length - 4;
                if (count <= 0) return new ExportResult(false, 0, Strings.Script_NoCommands);
            }

            try
            {
                _seams.WriteLines(file, lines);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
                                           or ArgumentException or System.Security.SecurityException)
            {
                return new ExportResult(false, 0, ex.Message);
            }

            var skipped = applications.Count - count;
            return new ExportResult(true, count, skipped <= 0
                ? string.Empty
                : string.Format(CultureInfo.CurrentCulture, Strings.Script_Skipped, skipped));
        }

        // ---- Lookup ----

        public Task<LookupResult> FindApplicationsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken)
        {
            if (paths == null) throw new ArgumentNullException(nameof(paths));

            return Task.Run(() => FindApplications(paths, cancellationToken), cancellationToken);
        }

        private LookupResult FindApplications(IReadOnlyList<string> paths, CancellationToken cancellationToken)
        {
            var culture = CultureInfo.CurrentCulture;
            var notes = new List<string>();
            var directories = new List<DirectoryInfo>();
            foreach (var path in paths)
            {
                if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)) continue;

                string? folder = null;
                if (_seams.DirectoryExists(path)) folder = path;
                else if (_seams.FileExists(path)) folder = Path.GetDirectoryName(path);

                if (string.IsNullOrEmpty(folder))
                    notes.Add(string.Format(culture, Strings.Lookup_NotFound, path));
                // A drive or a folder of Windows belongs to no application, and a scan of it finds parts of Windows
                else if (!PathTools.IsUsableInstallLocation(folder) || UninstallToolsGlobalConfig.IsSystemDirectory(folder))
                    notes.Add(string.Format(culture, Strings.Lookup_SystemFolder, folder));
                else
                    directories.Add(new DirectoryInfo(folder));
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (directories.Count == 0) return new LookupResult(Array.Empty<ApplicationInfo>(), notes);

            var found = _seams.FindInDirectories(_session.Installed, directories,
                directory => notes.Add(string.Format(culture, Strings.Lookup_NothingIn, directory.FullName)));
            cancellationToken.ThrowIfCancellationRequested();

            var applications = new List<ApplicationInfo>(found.Count);
            foreach (var entry in found.Distinct())
            {
                // An application of the scan keeps its key. A new one gets a key, so that an uninstall finds it.
                var id = _session.IdOf(entry) ?? _session.AddFound(entry);
                applications.Add(EngineApplicationSource.Convert(entry, null, false) with { Id = id });
            }
            return new LookupResult(applications, notes);
        }

        // ---- Manual ----

        private string ManualPath => Path.Combine(_seams.ProgramFolder, ManualFileName);

        public bool CanOpenManual => _seams.FileExists(ManualPath);

        public string? OpenManual()
        {
            var path = ManualPath;
            if (!_seams.FileExists(path)) return Strings.Manual_Missing;

            try
            {
                // The file is a part of this program. Windows opens it in the browser of the user.
                _seams.StartProcess(new ProcessStartInfo(path) { UseShellExecute = true });
                return null;
            }
            catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException or UnauthorizedAccessException)
            {
                return ex.Message;
            }
        }
    }

    /// <summary>
    ///     Lists the main windows of the programs that run. It reads the process list of Windows and changes
    ///     nothing. A program whose file cannot be read, such as a program of another user, is not listed.
    /// </summary>
    public sealed class SystemWindowPicker : IWindowPicker
    {
        public IReadOnlyList<OpenWindowInfo> ListWindows()
        {
            var own = Environment.ProcessId;
            var result = new List<OpenWindowInfo>();
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        if (process.Id == own || process.MainWindowHandle == IntPtr.Zero) continue;

                        var title = process.MainWindowTitle;
                        var file = process.MainModule?.FileName;
                        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrEmpty(file)) continue;

                        result.Add(new OpenWindowInfo(process.Id, title, process.ProcessName, file));
                    }
                    catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
                    {
                        // The process ended, or its file is not readable with the rights of this program
                    }
                }
            }

            return result.OrderBy(x => x.Title, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.ProcessId).ToList();
        }
    }
}
