using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using Klocman.Tools;
using UninstallTools;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The parts of <see cref="EngineApplicationTools" /> that write a file or start a program. A test
    ///     replaces them.
    /// </summary>
    internal sealed class ToolSeams
    {
        public Func<string, bool> DirectoryExists { get; init; } = Directory.Exists;

        public string WindowsFolder { get; init; } = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

        /// <summary>Starts the program of the start data.</summary>
        public Action<ProcessStartInfo> StartProcess { get; init; } = info =>
        {
            using var process = Process.Start(info);
        };

        /// <summary>The registry editor code of the engine, as the Windows Forms window uses it.</summary>
        public Action<string> OpenRegistryKey { get; init; } = RegistryTools.OpenRegKeyInRegedit;

        public Action<string, string, Encoding> WriteFile { get; init; } = File.WriteAllText;
    }

    /// <summary>
    ///     Exports the list with the serializer of the engine and shows folders and registry keys with the
    ///     programs of Windows. It works on the applications of the last scan and changes none of them.
    /// </summary>
    public sealed class EngineApplicationTools : IApplicationTools
    {
        private readonly EngineSession _session;
        private readonly ToolSeams _seams;

        public EngineApplicationTools(EngineSession session) : this(session, null)
        {
        }

        internal EngineApplicationTools(EngineSession session, ToolSeams? seams)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _seams = seams ?? new ToolSeams();
        }

        public ExportResult Export(IReadOnlyList<ApplicationInfo> applications, string file, ExportFormat format)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));

            if (string.IsNullOrWhiteSpace(file) || !Path.IsPathFullyQualified(file))
                return new ExportResult(false, 0, Strings.Export_NoFile);

            // An application of an earlier scan is not in the session any more
            var entries = new List<ApplicationUninstallerEntry>(applications.Count);
            foreach (var application in applications)
            {
                if (application != null && _session.TryGet(application.Id, out var entry) && entry != null) entries.Add(entry);
            }
            if (entries.Count == 0) return new ExportResult(false, 0, Strings.Export_Nothing);

            try
            {
                if (format == ExportFormat.Csv)
                {
                    // The fields are the ones of the JSON export. The byte order mark lets a spreadsheet
                    // program read the text as UTF-8.
                    var rows = JsonSerializer.SerializeToElement(ApplicationEntrySerializer.ToJsonModel(entries));
                    _seams.WriteFile(file, ListCsv.Write(rows), new UTF8Encoding(true));
                }
                else
                {
                    _seams.WriteFile(file, ApplicationEntrySerializer.SerializeApplicationEntriesToJson(entries), new UTF8Encoding(false));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
                                           or ArgumentException or System.Security.SecurityException)
            {
                return new ExportResult(false, 0, ex.Message);
            }

            var skipped = applications.Count - entries.Count;
            return new ExportResult(true, entries.Count, skipped == 0
                ? string.Empty
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, Strings.Export_Skipped, skipped));
        }

        private ApplicationUninstallerEntry? Find(ApplicationInfo application)
        {
            return application != null && _session.TryGet(application.Id, out var entry) ? entry : null;
        }

        public bool CanOpenInstallFolder(ApplicationInfo application)
        {
            // The check that reads the disk runs when the user asks for the folder
            return SafeLauncher.CheckFolder(Find(application)?.InstallLocation, _ => true, out _) != null;
        }

        public string? OpenInstallFolder(ApplicationInfo application)
        {
            var folder = SafeLauncher.CheckFolder(Find(application)?.InstallLocation, _seams.DirectoryExists, out var problem);
            if (folder == null) return problem;

            return Try(() => _seams.StartProcess(SafeLauncher.ExplorerStartInfo(folder, _seams.WindowsFolder)));
        }

        public bool CanOpenRegistryKey(ApplicationInfo application)
        {
            return SafeLauncher.CheckRegistryPath(Find(application)?.RegistryPath, out _) != null;
        }

        public string? OpenRegistryKey(ApplicationInfo application)
        {
            var key = SafeLauncher.CheckRegistryPath(Find(application)?.RegistryPath, out var problem);
            if (key == null) return problem;

            return Try(() => _seams.OpenRegistryKey(key));
        }

        public bool CanOpenWebsite(ApplicationInfo application)
        {
            return SafeLauncher.CheckUrl(Find(application)?.AboutUrl, out _) != null;
        }

        public string? OpenWebsite(ApplicationInfo application)
        {
            var address = SafeLauncher.CheckUrl(Find(application)?.AboutUrl, out var problem);
            if (address == null) return problem;

            return Try(() => _seams.StartProcess(SafeLauncher.BrowserStartInfo(address)));
        }

        public bool CanOpenLink(ApplicationInfo application, ApplicationLink link)
        {
            return SafeLauncher.CheckUrl(ApplicationLinks.Text(application, link), out _) != null;
        }

        public string? OpenLink(ApplicationInfo application, ApplicationLink link)
        {
            var address = SafeLauncher.CheckUrl(ApplicationLinks.Text(application, link), out var problem);
            if (address == null) return problem;

            return Try(() => _seams.StartProcess(SafeLauncher.BrowserStartInfo(address)));
        }

        private static string? Try(Action action)
        {
            try
            {
                action();
                return null;
            }
            catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException
                                           or UnauthorizedAccessException or System.Security.SecurityException)
            {
                var inner = ex.InnerException?.Message;
                return string.IsNullOrEmpty(inner) ? ex.Message : ex.Message + " " + inner;
            }
        }
    }
}
