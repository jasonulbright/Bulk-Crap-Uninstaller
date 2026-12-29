using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using Klocman.Localising;
using Klocman.Tools;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Reads the installed applications with the UninstallTools engine. It only reads: it starts no uninstaller
    ///     and removes nothing.
    /// </summary>
    public sealed class EngineApplicationSource : IApplicationSource
    {
        private readonly bool _checkCertificates;
        private readonly EngineSession? _session;
        private volatile bool _estimateLastUsed;

        /// <param name="checkCertificates">
        ///     Read and verify the certificate of each uninstaller after the scan. Without it every registered
        ///     application has the state <see cref="CertificateState.NoCertificate" />.
        /// </param>
        /// <param name="session">Receives the applications of each scan for the uninstall service. Can be null.</param>
        public EngineApplicationSource(bool checkCertificates = true, EngineSession? session = null)
        {
            _checkCertificates = checkCertificates;
            _session = session;
        }

        public bool EstimatesLastUsedOnRequest => true;

        public bool EstimateLastUsed
        {
            get => _estimateLastUsed;
            set => _estimateLastUsed = value;
        }

        public Task<ApplicationScanResult> GetApplicationsAsync(IProgress<string>? progress, CancellationToken cancellationToken)
        {
            // The choice is read once, on the thread of the caller: a change during the scan applies to the next scan
            var estimate = _estimateLastUsed;
            return Task.Run(() => Scan(progress, estimate, cancellationToken), cancellationToken);
        }

        private ApplicationScanResult Scan(IProgress<string>? progress, bool estimateLastUsed, CancellationToken cancellationToken)
        {
            // The default reporter of the engine opens a Windows Forms dialog. Errors of a scan go to the trace output instead.
            UninstallToolsGlobalConfig.SuppressDialogs = true;
            UninstallToolsGlobalConfig.ErrorReporter = new TraceErrorReporter();

            var failures = new List<FactoryFailure>();
            var entries = ApplicationUninstallerFactory.GetUninstallerEntries(report =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(DescribeProgress(report));
            }, failures);

            foreach (var failure in failures)
                Trace.WriteLine("Application source failed: " + failure.Source + ": " + failure.Error);

            var notChecked = estimateLastUsed ? EstimateLastUsedOf(entries, progress, cancellationToken) : 0;

            var result = new List<ApplicationInfo>(entries.Count);
            var ids = new List<string>(entries.Count);
            var scan = Guid.NewGuid().ToString("N");
            for (var i = 0; i < entries.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var entry = entries[i];

                bool? certificateValid = null;
                var checkFailed = false;
                if (_checkCertificates && NeedsCertificate(entry))
                {
                    progress?.Report(string.Format(Strings.Status_CheckingCertificates, i + 1, entries.Count));
                    try
                    {
                        certificateValid = entry.IsCertificateValid(false);
                    }
                    catch (SystemException ex)
                    {
                        // A failed check is not the same as a missing certificate, so it gets its own state.
                        checkFailed = true;
                        Trace.WriteLine("Certificate check failed for " + entry.DisplayName + ": " + ex.Message);
                    }
                }

                ids.Add(scan + "-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                result.Add(Convert(entry, certificateValid, checkFailed) with { Id = ids[i] });
            }

            cancellationToken.ThrowIfCancellationRequested();
            _session?.SetScan(ids, entries, failures);

            var missing = HelperPrograms.FindMissing(EngineFolder());
            foreach (var file in missing)
                Trace.WriteLine("Helper program is missing: " + file);

            return new ApplicationScanResult(result, failures.Select(x => x.Source).Distinct().ToList(), missing) { LastUsedNotChecked = notChecked };
        }

        /// <summary>
        ///     Estimates the last use of each application (see <see cref="LastUsedEstimator" />). It runs here, on the thread of the scan and
        ///     not on the user interface thread. It only reads, its work is limited, and a failure is traced and ignored: the column is
        ///     empty then.
        /// </summary>
        private static int EstimateLastUsedOf(IEnumerable<ApplicationUninstallerEntry> entries, IProgress<string>? progress, CancellationToken cancellationToken)
        {
            try
            {
                progress?.Report(Strings.Status_EstimatingLastUse);
                return LastUsedEstimator.EstimateAll(entries, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Trace.WriteLine("Last use not estimated: " + ex.Message);
                return 0;
            }
        }

        /// <summary>The folder where the engine looks for the helper programs: the folder of its assembly.</summary>
        private static string EngineFolder()
        {
            var location = typeof(UninstallToolsGlobalConfig).Assembly.Location;
            return string.IsNullOrEmpty(location) ? AppContext.BaseDirectory : System.IO.Path.GetDirectoryName(location) ?? AppContext.BaseDirectory;
        }

        private static bool NeedsCertificate(ApplicationUninstallerEntry entry)
        {
            return entry.UninstallerKind != UninstallerType.StoreApp && !IsUnregistered(entry);
        }

        private static bool IsUnregistered(ApplicationUninstallerEntry entry)
        {
            return entry.IsOrphaned || !entry.IsRegistered;
        }

        private static string DescribeProgress(ListGenerationProgress report)
        {
            var inner = report.Inner?.Message;
            return string.IsNullOrEmpty(inner) ? report.Message ?? string.Empty : report.Message + " - " + inner;
        }

        internal static CertificateState GetCertificateState(UninstallerType kind, bool unregistered, bool? certificateValid,
            bool checkFailed = false)
        {
            if (kind == UninstallerType.StoreApp) return CertificateState.StoreApp;
            if (unregistered) return CertificateState.Unregistered;
            if (checkFailed) return CertificateState.CheckFailed;
            if (!certificateValid.HasValue) return CertificateState.NoCertificate;
            return certificateValid.Value ? CertificateState.Verified : CertificateState.Unverified;
        }

        internal static ApplicationInfo Convert(ApplicationUninstallerEntry entry, bool? certificateValid, bool checkFailed)
        {
            // The plan and the runner share the engine entry. Use the native switch without enabling dialog automation.
            if (entry.UninstallerKind == UninstallerType.Nsis && !entry.QuietUninstallPossible &&
                !string.IsNullOrWhiteSpace(entry.UninstallString) &&
                NsisQuietUninstallStringGenerator.GetSilentCommand(entry.UninstallString) is { } command)
                entry.QuietUninstallString = command;

            var sizeKb = entry.EstimatedSize.GetKbSize();
            return new ApplicationInfo
            {
                Name = entry.DisplayName ?? string.Empty,
                Publisher = entry.Publisher ?? string.Empty,
                Version = entry.DisplayVersion ?? string.Empty,
                InstallDate = entry.InstallDate > DateTime.MinValue ? entry.InstallDate : null,
                SizeBytes = sizeKb > 0 ? sizeKb * 1024 : 0,
                Certificate = GetCertificateState(entry.UninstallerKind, IsUnregistered(entry), certificateValid, checkFailed),
                UninstallerKind = entry.UninstallerKind.GetLocalisedName(),
                QuietUninstallPossible = entry.QuietUninstallPossible,
                IsSystemComponent = entry.SystemComponent,
                IsProtected = entry.IsProtected,
                IsTweak = entry.IsScriptTweak,
                HasValidUninstaller = entry.IsValid,
                InstallLocation = entry.InstallLocation ?? string.Empty,
                InstallSource = entry.InstallSource ?? string.Empty,
                UninstallCommand = entry.UninstallString ?? string.Empty,
                ModifyCommand = entry.ModifyPath ?? string.Empty,
                ProductCode = entry.BundleProviderKey == Guid.Empty ? string.Empty : entry.BundleProviderKey.ToString("B"),
                RegistryPath = entry.RegistryPath ?? string.Empty,
                AboutUrl = entry.AboutUrl ?? string.Empty,
                SupportLink = entry.SupportLink?.Trim() ?? string.Empty,
                UpdateLink = entry.UpdateLink?.Trim() ?? string.Empty,
                LastUsedEstimate = entry.LastUsedEstimate,
                LastUsedSource = entry.LastUsedEstimate == null && entry.LastUsedSource != LastUsedSource.NotChecked
                    ? LastUsedSourceKind.None
                    : (LastUsedSourceKind)(int)entry.LastUsedSource,
                IconPath = ApplicationIcons.Choose(entry.DisplayIconRaw, entry.DisplayIcon),
                Architecture = entry.Is64Bit == MachineType.Unknown ? string.Empty : entry.Is64Bit.ToString(),
                StartupEntryCount = entry.StartupEntries?.Count() ?? 0,
                IsRegistered = !IsUnregistered(entry),
                IsWebBrowser = entry.IsWebBrowser,

                QuietUninstallCommand = entry.QuietUninstallString ?? string.Empty,
                CustomNote = ReadNote(entry)
            };
        }

        /// <summary>The note of the Windows Forms window. It is only read. A note file that cannot be read gives no note.</summary>
        private static string ReadNote(ApplicationUninstallerEntry entry)
        {
            try
            {
                return entry.CustomNote ?? string.Empty;
            }
            catch (Exception ex) when (ex is TypeInitializationException or System.IO.IOException or UnauthorizedAccessException
                                           or InvalidOperationException)
            {
                Trace.WriteLine("Custom note not read for " + entry.DisplayName + ": " + ex.Message);
                return string.Empty;
            }
        }

        private sealed class TraceErrorReporter : IErrorReporter
        {
            public void Report(Exception ex)
            {
                Trace.WriteLine("Engine error: " + ex);
            }
        }
    }
}
