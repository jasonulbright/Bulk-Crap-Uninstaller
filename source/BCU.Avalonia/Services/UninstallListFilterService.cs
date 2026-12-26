using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security;
using System.Threading;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using Klocman.IO;
using Klocman.Localising;
using Klocman.Tools;
using UninstallTools;
using UninstallTools.Lists;
using UninstallTools.Startup;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The advanced filtering with the uninstall list of the engine (<see cref="UninstallList" />). The file
    ///     format and the result of each test are those of the Windows Forms window and of BCU-console.
    /// </summary>
    public sealed class UninstallListFilterService : IListFilterService
    {
        private readonly Func<ApplicationInfo, ApplicationUninstallerEntry?> _resolve;
        private readonly Lazy<IReadOnlyList<FilterProperty>> _properties = new(ReadProperties);

        /// <summary>Tests the applications of the last scan of the engine.</summary>
        public UninstallListFilterService(EngineSession session)
        {
            ArgumentNullException.ThrowIfNull(session);
            _resolve = application => session.TryGet(application.Id, out var entry) ? entry : null;
        }

        /// <summary>
        ///     Tests applications that did not come from the engine (the built-in data and the tests). Each
        ///     application becomes an engine entry with the same values, so the filters give the same result as
        ///     for a scanned application. Nothing is read from the computer.
        /// </summary>
        public UninstallListFilterService()
        {
            _resolve = ToEntry;
        }

        /// <summary>
        ///     The largest uninstall list file that is read. A list with some hundred filters is below 100 KB. A larger
        ///     file is not an uninstall list, and the read of it would use memory and time for no result.
        /// </summary>
        internal const long MaximumFileLength = 1024 * 1024;

        /// <summary>
        ///     After this number of tests of one condition that reached the time limit of a regular expression, the
        ///     condition is not tested again in the same run. So one slow pattern costs a bounded time, not a time
        ///     for each application and each property.
        /// </summary>
        internal const int MaximumTimeoutsPerCondition = 2;

        public IReadOnlyList<FilterProperty> Properties => _properties.Value;

        public FilterListModel? Load(string path, out string problem)
        {
            problem = string.Empty;
            try
            {
                var file = new FileInfo(path);
                if (file.Exists && file.Length > MaximumFileLength)
                {
                    problem = string.Format(CultureInfo.CurrentCulture, Strings.Filter_FileTooLarge, MaximumFileLength / 1024);
                    return null;
                }
                return ToModel(UninstallList.ReadFromFile(path));
            }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                problem = ex.Message;
                return null;
            }
        }

        public string? Save(string path, FilterListModel list)
        {
            try
            {
                ToEngine(list).SaveToFile(path);
                return null;
            }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                return ex.Message;
            }
        }

        public FilterMatchResult Match(FilterListModel list, IReadOnlyList<ApplicationInfo> applications,
            CancellationToken cancellation = default)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            if (list == null || applications == null) return FilterMatchResult.Empty;

            var engineList = ToEngine(list);
            foreach (var condition in engineList.Filters.SelectMany(x => x.ComparisonEntries))
                condition.MaxRegexTimeouts = MaximumTimeoutsPerCondition;

            foreach (var application in applications)
            {
                cancellation.ThrowIfCancellationRequested();
                var entry = _resolve(application);
                if (entry == null) continue;

                bool? test;
                try
                {
                    test = engineList.TestEntry(entry);
                }
                catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
                {
                    // A condition that the engine cannot evaluate shows nothing. It does not stop the list.
                    test = null;
                }

                if (test == true) result.Add(application.Id);
            }

            var timedOut = engineList.Filters
                .Where(x => x.ComparisonEntries.Any(c => c.RegexTimeouts > 0))
                .Select(x => x.Name ?? string.Empty)
                .ToList();
            return new FilterMatchResult(result, timedOut);
        }

        private static bool IsFileProblem(Exception ex)
        {
            return ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException
                or NotSupportedException or InvalidOperationException or InvalidDataException or System.Xml.XmlException;
        }

        internal static UninstallList ToEngine(FilterListModel list)
        {
            var result = new UninstallList();
            foreach (var rule in list.Rules)
            {
                var conditions = rule.Conditions.Select(x => new FilterCondition(x.Text, ToEngine(x.Comparison), x.Property)
                {
                    InvertResults = x.Invert,
                    Enabled = x.Enabled
                }).ToArray();
                result.Add(new Filter(rule.Name, rule.Exclude, conditions) { Enabled = rule.Enabled });
            }
            return result;
        }

        internal static FilterListModel ToModel(UninstallList list)
        {
            return new FilterListModel
            {
                Rules = (list.Filters ?? new List<Filter>()).Where(x => x != null).Select(x => new FilterRuleModel
                {
                    Name = x.Name ?? string.Empty,
                    Exclude = x.Exclude,
                    Enabled = x.Enabled,
                    Conditions = (x.ComparisonEntries ?? new List<FilterCondition>()).Where(c => c != null).Select(c =>
                        new FilterConditionModel
                        {
                            Text = c.FilterText ?? string.Empty,
                            Comparison = ToModel(c.ComparisonMethod),
                            Property = c.TargetPropertyId ?? string.Empty,
                            Invert = c.InvertResults,
                            Enabled = c.Enabled
                        }).ToList()
                }).ToList()
            };
        }

        // The two enumerations have the same names. A value that one of them does not have becomes "Any".
        private static ComparisonMethod ToEngine(FilterComparison value)
        {
            return Enum.TryParse<ComparisonMethod>(value.ToString(), out var result) && Enum.IsDefined(result)
                ? result
                : ComparisonMethod.Any;
        }

        private static FilterComparison ToModel(ComparisonMethod value)
        {
            return Enum.TryParse<FilterComparison>(value.ToString(), out var result) && Enum.IsDefined(result)
                ? result
                : FilterComparison.Any;
        }

        /// <summary>
        ///     The properties of an engine entry that the engine marks as a target of a comparison. The engine
        ///     keeps its own list internal, so the mark is read here in the same way.
        /// </summary>
        private static IReadOnlyList<FilterProperty> ReadProperties()
        {
            var result = new List<FilterProperty> { new(string.Empty, Strings.Filter_AllProperties, null) };
            var booleans = new[] { bool.TrueString, bool.FalseString };
            var properties = typeof(ApplicationUninstallerEntry)
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.GetCustomAttributes(false).Any(a => a.GetType().Name == "ComparisonTargetAttribute"));

            foreach (var property in properties)
            {
                IReadOnlyList<string>? values = null;
                if (property.PropertyType == typeof(bool)) values = booleans;
                else if (property.PropertyType.IsEnum) values = Enum.GetNames(property.PropertyType).OrderBy(x => x, StringComparer.Ordinal).ToArray();

                string label;
                try
                {
                    label = property.GetLocalisedName();
                }
                catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or MissingMemberException)
                {
                    label = property.Name;
                }
                result.Add(new FilterProperty(property.Name, string.IsNullOrWhiteSpace(label) ? property.Name : label, values));
            }

            return result.Take(1).Concat(result.Skip(1).OrderBy(x => x.Label, StringComparer.CurrentCultureIgnoreCase)).ToList();
        }

        /// <summary>An engine entry with the values of an application of the built-in data. It is only compared, never run.</summary>
        internal static ApplicationUninstallerEntry ToEntry(ApplicationInfo application)
        {
            var entry = new ApplicationUninstallerEntry
            {
                DisplayName = application.Name,
                Publisher = application.Publisher,
                DisplayVersion = application.Version,
                InstallDate = application.InstallDate ?? DateTime.MinValue,
                EstimatedSize = FileSize.FromBytes(application.SizeBytes),
                AboutUrl = application.AboutUrl,
                QuietUninstallString = application.QuietUninstallCommand,
                UninstallString = application.UninstallCommand,
                IsProtected = application.IsProtected,
                SystemComponent = application.IsSystemComponent,
                IsValid = application.HasValidUninstaller,
                IsRegistered = application.IsRegistered,
                IsOrphaned = !application.IsRegistered,
                IsWebBrowser = application.IsWebBrowser,
                RatingId = application.IsTweak ? "Tweak-" + application.Name : null,
                UninstallerKind = application.Certificate == CertificateState.StoreApp ? UninstallerType.StoreApp : UninstallerType.Unknown,
                Is64Bit = Enum.TryParse<MachineType>(application.Architecture, true, out var machine) ? machine : MachineType.Unknown,
                StartupEntries = Enumerable.Range(0, Math.Max(0, application.StartupEntryCount)).Select(_ => (StartupEntryBase)new NoStartup()).ToList()
            };
            if (Guid.TryParse(application.ProductCode, out var productCode)) entry.BundleProviderKey = productCode;
            // The path setters of the engine clean the text and read nothing from the drive
            if (!string.IsNullOrEmpty(application.InstallLocation)) entry.InstallLocation = application.InstallLocation;
            if (!string.IsNullOrEmpty(application.InstallSource)) entry.InstallSource = application.InstallSource;
            return entry;
        }

        /// <summary>Stands for a startup entry of the built-in data, so that "started automatically" is true. It changes nothing.</summary>
        private sealed class NoStartup : StartupEntryBase
        {
            public override bool Disabled
            {
                get => false;
                set { }
            }

            public override void Delete()
            {
            }

            public override bool StillExists() => false;

            public override void CreateBackup(string backupPath)
            {
            }
        }
    }
}
