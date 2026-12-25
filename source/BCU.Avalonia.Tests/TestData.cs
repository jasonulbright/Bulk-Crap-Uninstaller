using System;
using System.Collections.Generic;
using System.Linq;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;

namespace BCU.AvaloniaUI.Tests
{
    internal static class TestData
    {
        public static ApplicationInfo App(string name, CertificateState certificate = CertificateState.Verified,
            string publisher = "Example Software", string version = "1.0", long sizeBytes = 1024 * 1024,
            bool isSystemComponent = false, bool isProtected = false, bool isTweak = false, string kind = "NSIS",
            bool quiet = false, bool validUninstaller = true)
        {
            return new ApplicationInfo
            {
                Id = name,
                Name = name,
                QuietUninstallPossible = quiet,
                HasValidUninstaller = validUninstaller,
                Publisher = publisher,
                Version = version,
                SizeBytes = sizeBytes,
                Certificate = certificate,
                UninstallerKind = kind,
                IsSystemComponent = isSystemComponent,
                IsProtected = isProtected,
                IsTweak = isTweak
            };
        }

        /// <summary>A view model that has loaded the applications. The fake source completes at once.</summary>
        public static MainWindowViewModel Loaded(IUninstallService uninstallService, params ApplicationInfo[] applications)
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(applications), uninstallService);
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            return viewModel;
        }

        public static MainWindowViewModel Loaded(params ApplicationInfo[] applications)
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(applications));
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            return viewModel;
        }

        public static string[] Names(this MainWindowViewModel viewModel)
        {
            return viewModel.VisibleRows.Select(x => x.Name).ToArray();
        }

        /// <summary>The list as text: a header is "[A]", an application is its name.</summary>
        public static string[] Lines(this MainWindowViewModel viewModel)
        {
            return viewModel.Entries
                .Select(x => x is GroupHeaderViewModel header ? "[" + header.Title + "]" : ((ApplicationRowViewModel)x).Name)
                .ToArray();
        }

        public static FilterChipViewModel Chip(this MainWindowViewModel viewModel, CertificateState? state)
        {
            return viewModel.Chips.Single(x => x.State == state);
        }
    }

    /// <summary>A scan that runs until the test completes it. It ignores cancellation, as a busy engine thread does.</summary>
    internal sealed class PendingSource : IApplicationSource
    {
        private readonly System.Threading.Tasks.TaskCompletionSource<ApplicationScanResult> _completion = new();

        public System.Threading.CancellationToken Token { get; private set; }
        public IProgress<string>? Progress { get; private set; }

        public System.Threading.Tasks.Task<ApplicationScanResult> GetApplicationsAsync(IProgress<string>? progress,
            System.Threading.CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            Progress = progress;
            return _completion.Task;
        }

        public void Complete(params ApplicationInfo[] applications)
        {
            _completion.SetResult(new ApplicationScanResult(applications));
        }
    }

    internal sealed class ThrowingSource : IApplicationSource
    {
        public System.Threading.Tasks.Task<ApplicationScanResult> GetApplicationsAsync(IProgress<string>? progress,
            System.Threading.CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("scan failed");
        }
    }
}
