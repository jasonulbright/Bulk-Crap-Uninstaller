using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Application actions for tests, for the designer and for the sample data and demo switches. It starts
    ///     no program, writes no file and reads nothing from the computer. It keeps what it was asked to do.
    /// </summary>
    public sealed class FakeApplicationActions : IApplicationActions
    {
        public sealed record MsiRequest(ApplicationInfo Application, MsiMode Mode);

        public sealed record ScriptRequest(IReadOnlyList<ApplicationInfo> Applications, string File, ScriptKind Kind);

        public List<ApplicationInfo> Modified { get; } = new();
        public List<MsiRequest> MsiRuns { get; } = new();
        public List<ScriptRequest> Scripts { get; } = new();
        public List<IReadOnlyList<string>> Lookups { get; } = new();
        public int ManualOpened { get; private set; }

        /// <summary>When set, an action that starts a program is refused with this text.</summary>
        public string? ActionProblem { get; set; }

        /// <summary>When set, the action waits for it. A test completes it, or cancels the wait.</summary>
        public TaskCompletionSource<bool>? ActionGate { get; set; }

        /// <summary>When set, a script export fails with this text.</summary>
        public string? ScriptProblem { get; set; }

        /// <summary>The applications that a lookup can find: one whose install folder holds the path is found.</summary>
        public IReadOnlyList<ApplicationInfo> Known { get; set; } = Array.Empty<ApplicationInfo>();

        /// <summary>When set, the rows of each page of the properties.</summary>
        public Func<ApplicationInfo, PropertyPage, IReadOnlyList<PropertyRow>>? Properties { get; set; }

        public bool HasManual { get; set; } = true;

        public ActionCheck CheckModify(ApplicationInfo application)
        {
            if (application == null) throw new ArgumentNullException(nameof(application));
            if (application.IsProtected) return new ActionCheck(false, string.Empty, Strings.Action_Protected);
            if (string.IsNullOrEmpty(application.ModifyCommand)) return new ActionCheck(false, string.Empty, Strings.Modify_NoCommand);
            return ActionProblem != null
                ? new ActionCheck(false, application.ModifyCommand, ActionProblem)
                : new ActionCheck(true, application.ModifyCommand, string.Empty);
        }

        public async Task<ActionResult> ModifyAsync(ApplicationInfo application, CancellationToken cancellationToken)
        {
            var check = CheckModify(application);
            if (!check.Allowed) return new ActionResult(false, check.Problem);

            Modified.Add(application);
            return await EndAsync(cancellationToken).ConfigureAwait(false);
        }

        public static string MsiCommandLine(string productCode, MsiMode mode)
        {
            return mode switch
            {
                MsiMode.InstallOrConfigure => "MsiExec.exe /I" + productCode,
                MsiMode.QuietUninstall => "MsiExec.exe /qb /X" + productCode + " REBOOT=ReallySuppress /norestart",
                _ => "MsiExec.exe /X" + productCode
            };
        }

        public ActionCheck CheckMsi(ApplicationInfo application, MsiMode mode)
        {
            if (application == null) throw new ArgumentNullException(nameof(application));
            if (application.IsProtected) return new ActionCheck(false, string.Empty, Strings.Action_Protected);
            if (string.IsNullOrEmpty(application.ProductCode)) return new ActionCheck(false, string.Empty, Strings.Msi_NoProductCode);

            var commandLine = MsiCommandLine(application.ProductCode, mode);
            return ActionProblem != null
                ? new ActionCheck(false, commandLine, ActionProblem)
                : new ActionCheck(true, commandLine, string.Empty);
        }

        public async Task<ActionResult> RunMsiAsync(ApplicationInfo application, MsiMode mode, CancellationToken cancellationToken)
        {
            var check = CheckMsi(application, mode);
            if (!check.Allowed) return new ActionResult(false, check.Problem);

            MsiRuns.Add(new MsiRequest(application, mode));
            return await EndAsync(cancellationToken).ConfigureAwait(false);
        }

        private async Task<ActionResult> EndAsync(CancellationToken cancellationToken)
        {
            var gate = ActionGate;
            if (gate != null)
            {
                try
                {
                    await gate.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return new ActionResult(true, Strings.Action_StillRuns);
                }
            }

            return new ActionResult(true, Strings.Action_SampleNote);
        }

        public Task<IReadOnlyList<PropertyRow>> GetPropertiesAsync(ApplicationInfo application, PropertyPage page,
            CancellationToken cancellationToken)
        {
            if (application == null) throw new ArgumentNullException(nameof(application));
            return Task.FromResult(Properties?.Invoke(application, page) ?? SampleProperties(application, page));
        }

        /// <summary>Rows that stand for the pages of the engine, built from the values of the application.</summary>
        public static IReadOnlyList<PropertyRow> SampleProperties(ApplicationInfo application, PropertyPage page)
        {
            var rows = new List<PropertyRow>();

            void Add(string name, string? value)
            {
                if (!string.IsNullOrEmpty(value)) rows.Add(new PropertyRow(name, value));
            }

            var isStore = application.Certificate == CertificateState.StoreApp;
            switch (page)
            {
                case PropertyPage.UninstallerFile:
                    if (string.IsNullOrEmpty(application.UninstallCommand) || isStore)
                    {
                        Add(Strings.Properties_Error, Strings.Properties_NoUninstaller);
                        break;
                    }
                    Add("Company name", application.Publisher);
                    Add("File description", application.Name + " uninstaller");
                    Add("File name", application.UninstallCommand.Trim('"'));
                    Add("File version", application.Version);
                    Add("Product name", application.Name);
                    break;

                case PropertyPage.Certificate:
                    if (application.Certificate != CertificateState.Verified && application.Certificate != CertificateState.Unverified)
                    {
                        Add(Strings.Properties_Error, Strings.Properties_NoCertificate);
                        break;
                    }
                    var subject = "CN=" + (string.IsNullOrEmpty(application.Publisher) ? application.Name : application.Publisher);
                    Add(Strings.Certificate_Issuer, "CN=Example Code Signing CA, O=Example Trust Services, C=US");
                    Add(Strings.Certificate_NotBefore, new DateTime(2025, 3, 1).ToString("d", CultureInfo.CurrentCulture));
                    Add(Strings.Certificate_NotAfter, new DateTime(2028, 3, 1).ToString("d", CultureInfo.CurrentCulture));
                    Add(Strings.Certificate_SerialNumber, "0A1B2C3D4E5F60718293A4B5C6D7E8F9");
                    Add(Strings.Certificate_SignatureAlgorithm, "sha256RSA");
                    Add(Strings.Certificate_Subject, subject);
                    Add(Strings.Certificate_Thumbprint, "5F3A9C0D7B1E4826A1C09E77D2B4F6083C5A91EE");
                    Add(Strings.Certificate_Version, "3");
                    break;

                case PropertyPage.Registry:
                    if (string.IsNullOrEmpty(application.RegistryPath))
                    {
                        Add(Strings.Properties_Error, Strings.Properties_NoRegistry);
                        break;
                    }
                    Add("DisplayName", application.Name);
                    Add("DisplayVersion", application.Version);
                    Add("InstallLocation", application.InstallLocation);
                    Add("ModifyPath", application.ModifyCommand);
                    Add("Publisher", application.Publisher);
                    Add("UninstallString", application.UninstallCommand);
                    Add("URLInfoAbout", application.AboutUrl);
                    break;

                default:
                    Add("About URL", application.AboutUrl);
                    Add("Architecture", application.Architecture);
                    Add("Display name", application.Name);
                    Add("Display version", application.Version);
                    Add("Install date", application.InstallDate?.ToString("d", CultureInfo.CurrentCulture));
                    Add("Install location", application.InstallLocation);
                    Add("Install source", application.InstallSource);
                    Add("Modify path", application.ModifyCommand);
                    Add("Product code", application.ProductCode);
                    Add("Protected", application.IsProtected ? "Yes" : "No");
                    Add("Publisher", application.Publisher);
                    Add("Quiet uninstall possible", application.QuietUninstallPossible ? "Yes" : "No");
                    Add("Registry path", application.RegistryPath);
                    Add("System component", application.IsSystemComponent ? "Yes" : "No");
                    Add("Uninstall string", application.UninstallCommand);
                    Add("Uninstaller type", application.UninstallerKind);
                    break;
            }

            return rows;
        }

        public ScriptCheck CheckScript(IReadOnlyList<ApplicationInfo> applications, ScriptKind kind)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));

            var count = kind == ScriptKind.StoreAppRemove
                ? applications.Count(x => x.Certificate == CertificateState.StoreApp)
                : applications.Count(x => !string.IsNullOrEmpty(x.UninstallCommand));
            return count == 0
                ? new ScriptCheck(0, applications.Count, kind == ScriptKind.StoreAppRemove ? Strings.Script_NoStoreApps : Strings.Script_NoCommands)
                : new ScriptCheck(count, applications.Count - count, string.Empty);
        }

        public ExportResult ExportScript(IReadOnlyList<ApplicationInfo> applications, string file, ScriptKind kind)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));
            Scripts.Add(new ScriptRequest(applications.ToList(), file, kind));
            if (ScriptProblem != null) return new ExportResult(false, 0, ScriptProblem);

            var check = CheckScript(applications, kind);
            return check.Possible
                ? new ExportResult(true, check.Count, Strings.Export_SampleNote)
                : new ExportResult(false, 0, check.Problem);
        }

        /// <summary>When set, a lookup waits for it. A test completes it, or cancels the lookup.</summary>
        public TaskCompletionSource<bool>? LookupGate { get; set; }

        public async Task<LookupResult> FindApplicationsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken)
        {
            if (paths == null) throw new ArgumentNullException(nameof(paths));
            Lookups.Add(paths.ToList());
            var gate = LookupGate;
            if (gate != null) await gate.Task.WaitAsync(cancellationToken).ConfigureAwait(false);

            var found = new List<ApplicationInfo>();
            var notes = new List<string>();
            foreach (var path in paths)
            {
                var matches = Known.Where(x => !string.IsNullOrEmpty(x.InstallLocation) &&
                                               (path + "\\").StartsWith(x.InstallLocation.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (matches.Count == 0) notes.Add(string.Format(CultureInfo.CurrentCulture, Strings.Lookup_NothingIn, path));
                found.AddRange(matches.Where(x => !found.Contains(x)));
            }

            return new LookupResult(found, notes);
        }

        public Task<LookupResult> FindInstalledApplicationsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken)
        {
            // The fake has only listed applications. Like the engine, it gives an application only for a folder that is
            // its install folder or is inside it. A folder that holds applications gives them as candidates, and none is chosen.
            return FindInstalledCoreAsync(paths, cancellationToken);
        }

        private async Task<LookupResult> FindInstalledCoreAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken)
        {
            var result = await FindApplicationsAsync(paths, cancellationToken).ConfigureAwait(false);
            if (result.Applications.Count > 0) return result;

            var candidates = new List<ApplicationInfo>();
            foreach (var path in paths)
            {
                var folder = System.IO.Path.HasExtension(path) ? System.IO.Path.GetDirectoryName(path) ?? path : path;
                candidates.AddRange(Known.Where(x => !string.IsNullOrEmpty(x.InstallLocation) && !candidates.Contains(x)
                                                     && (x.InstallLocation.TrimEnd('\\') + "\\").StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)));
            }

            return result with { Candidates = candidates };
        }

        public bool CanOpenManual => HasManual;

        public string? OpenManual()
        {
            if (!HasManual) return Strings.Manual_Missing;
            ManualOpened++;
            return null;
        }
    }

    /// <summary>A fixed list of windows for tests and for the sample data and demo switches.</summary>
    public sealed class FakeWindowPicker : IWindowPicker
    {
        public FakeWindowPicker() : this(null)
        {
        }

        public FakeWindowPicker(IReadOnlyList<OpenWindowInfo>? windows)
        {
            Windows = windows ?? new[]
            {
                new OpenWindowInfo(4012, "Example Media Player - Holiday.mp4", "mediaplayer", @"C:\Program Files\Example Media Player\mediaplayer.exe"),
                new OpenWindowInfo(5120, "Git Bash", "mintty", @"C:\Program Files\Git\usr\bin\mintty.exe"),
                new OpenWindowInfo(6244, "new 1 - Notepad++", "notepad++", @"C:\Program Files\Notepad++\notepad++.exe"),
                new OpenWindowInfo(7308, "Untitled - Zeta Archive Viewer", "zeta", @"C:\Tools\Zeta\zeta.exe"),
                new OpenWindowInfo(8416, "Portable Tool", "tool", @"D:\Portable\Tool\tool.exe")
            };
        }

        public IReadOnlyList<OpenWindowInfo> Windows { get; set; }

        public int ListCount { get; private set; }

        public IReadOnlyList<OpenWindowInfo> ListWindows()
        {
            ListCount++;
            return Windows;
        }
    }
}
