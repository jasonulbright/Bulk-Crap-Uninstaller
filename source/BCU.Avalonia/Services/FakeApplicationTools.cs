using System;
using System.Collections.Generic;
using System.Linq;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Application tools for tests, for the designer and for the sample data switch. It writes no file and
    ///     starts no program. It keeps what it was asked to do.
    /// </summary>
    public sealed class FakeApplicationTools : IApplicationTools
    {
        public sealed record ExportRequest(IReadOnlyList<ApplicationInfo> Applications, string File, ExportFormat Format);

        public List<ExportRequest> Exports { get; } = new();
        public List<ApplicationInfo> OpenedFolders { get; } = new();
        public List<ApplicationInfo> OpenedRegistryKeys { get; } = new();
        public List<ApplicationInfo> OpenedWebsites { get; } = new();

        /// <summary>When set, an export fails with this text.</summary>
        public string? ExportProblem { get; set; }

        /// <summary>When set, a folder or a registry key is not shown and this text is the reason.</summary>
        public string? OpenProblem { get; set; }

        public ExportResult Export(IReadOnlyList<ApplicationInfo> applications, string file, ExportFormat format)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));
            Exports.Add(new ExportRequest(applications.ToList(), file, format));

            return ExportProblem != null
                ? new ExportResult(false, 0, ExportProblem)
                : new ExportResult(true, applications.Count, Strings.Export_SampleNote);
        }

        public bool CanOpenInstallFolder(ApplicationInfo application) => !string.IsNullOrWhiteSpace(application?.InstallLocation);

        public string? OpenInstallFolder(ApplicationInfo application)
        {
            if (!CanOpenInstallFolder(application)) return Strings.Open_NoFolder;
            OpenedFolders.Add(application);
            return OpenProblem;
        }

        public bool CanOpenRegistryKey(ApplicationInfo application) => !string.IsNullOrWhiteSpace(application?.RegistryPath);

        public string? OpenRegistryKey(ApplicationInfo application)
        {
            if (!CanOpenRegistryKey(application)) return Strings.Open_NoRegistryKey;
            OpenedRegistryKeys.Add(application);
            return OpenProblem;
        }

        public bool CanOpenWebsite(ApplicationInfo application) => SafeLauncher.CheckUrl(application?.AboutUrl, out _) != null;

        public string? OpenWebsite(ApplicationInfo application)
        {
            if (SafeLauncher.CheckUrl(application?.AboutUrl, out var problem) == null) return problem;
            OpenedWebsites.Add(application!);
            return OpenProblem;
        }

        /// <summary>The links that were opened, with the application and the kind of link. Only a checked address is recorded.</summary>
        public List<(ApplicationInfo Application, ApplicationLink Link)> OpenedLinks { get; } = new();

        public bool CanOpenLink(ApplicationInfo application, ApplicationLink link) =>
            SafeLauncher.CheckUrl(ApplicationLinks.Text(application, link), out _) != null;

        public string? OpenLink(ApplicationInfo application, ApplicationLink link)
        {
            if (SafeLauncher.CheckUrl(ApplicationLinks.Text(application, link), out var problem) == null) return problem;
            OpenedLinks.Add((application, link));
            return OpenProblem;
        }
    }
}
