/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Xml.Serialization;
using Klocman.Tools;
using UninstallTools.Startup;
using UninstallTools.Startup.Browser;
using UninstallTools.Startup.Normal;
using UninstallTools.Startup.Service;
using UninstallTools.Startup.Task;

namespace UninstallTools
{
    public sealed class ApplicationEntrySerializer
    {
        private static readonly PropertyInfo[] SanitizableProperties = typeof(ApplicationUninstallerEntry)
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(x => x.CanRead && x.CanWrite && x.GetIndexParameters().Length == 0 &&
                        (x.PropertyType == typeof(string) || x.PropertyType == typeof(string[])))
            .ToArray();
        private static readonly MethodInfo MemberwiseCloneMethod = typeof(object)
            .GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo[] SanitizableFields = typeof(ApplicationUninstallerEntry)
            .GetFields(BindingFlags.Instance | BindingFlags.Public)
            .Where(x => x.FieldType == typeof(string) || x.FieldType == typeof(string[]))
            .ToArray();

        /// <summary>
        ///     Serializer for exported lists. It also writes the winget and Store app data of the entries. The default serializer
        ///     leaves that data out, so that it never reaches the uninstaller cache.
        /// </summary>
        private static readonly Lazy<XmlSerializer> ExportSerializer = new(() =>
        {
            var overrides = new XmlAttributeOverrides();
            foreach (var name in new[]
                     {
                         nameof(ApplicationUninstallerEntry.WingetId),
                         nameof(ApplicationUninstallerEntry.WingetSource),
                         nameof(ApplicationUninstallerEntry.WingetAvailableVersion),
                         nameof(ApplicationUninstallerEntry.StoreAppScope),
                         nameof(ApplicationUninstallerEntry.StoreAppPackageType),
                         nameof(ApplicationUninstallerEntry.StoreAppFamilyName),
                         nameof(ApplicationUninstallerEntry.StoreAppDataSize)
                     })
                overrides.Add(typeof(ApplicationUninstallerEntry), name, new XmlAttributes { XmlIgnore = false });

            return new XmlSerializer(typeof(ApplicationEntrySerializer), overrides);
        });

        public static void SerializeApplicationEntries(string filename, IEnumerable<ApplicationUninstallerEntry> items)
        {
            var sanitizedItems = items?
                .Select(CloneAndSanitizeForXmlExport)
                .ToList() ?? new List<ApplicationUninstallerEntry>();

            using (var writer = new StreamWriter(filename))
            {
                ExportSerializer.Value.Serialize(writer.BaseStream, new ApplicationEntrySerializer(sanitizedItems));
            }
        }

        public static string SerializeApplicationEntriesToXml(IEnumerable<ApplicationUninstallerEntry> items)
        {
            var sanitizedItems = items?
                .Select(CloneAndSanitizeForXmlExport)
                .ToList() ?? new List<ApplicationUninstallerEntry>();

            using (var writer = new Utf8StringWriter())
            {
                ExportSerializer.Value.Serialize(writer, new ApplicationEntrySerializer(sanitizedItems));
                return writer.ToString();
            }
        }

        private sealed class Utf8StringWriter : StringWriter
        {
            public Utf8StringWriter() : base(CultureInfo.InvariantCulture)
            {
            }

            public override Encoding Encoding => new UTF8Encoding(false);
        }

        public static void SerializeApplicationEntriesToJson(string filename, IEnumerable<ApplicationUninstallerEntry> items)
        {
            File.WriteAllText(filename, SerializeApplicationEntriesToJson(items), new UTF8Encoding(false));
        }

        public static string SerializeApplicationEntriesToJson(IEnumerable<ApplicationUninstallerEntry> items)
        {
            return JsonSerializer.Serialize(ToJsonModel(items), new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>
        ///     The fields written for each application in JSON output. The objects are meant for a JSON serializer.
        /// </summary>
        /// <param name="isProtected">
        ///     The value of IsProtected for an application. The value that the scan gave the entry if null. A caller
        ///     that protects more entries than the scan marks passes its own rule, so that its output states it.
        /// </param>
        public static IEnumerable<object> ToJsonModel(IEnumerable<ApplicationUninstallerEntry> items,
            Func<ApplicationUninstallerEntry, bool> isProtected = null)
        {
            return (items ?? Enumerable.Empty<ApplicationUninstallerEntry>()).Select(x => (object)new
            {
                x.DisplayName,
                x.DisplayVersion,
                x.Publisher,
                x.Comment,
                x.AboutUrl,
                x.InstallLocation,
                x.InstallSource,
                InstallDate = x.InstallDate == default ? null : x.InstallDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                EstimatedSizeKb = x.EstimatedSize.GetKbSize(),
                x.UninstallString,
                x.QuietUninstallString,
                UninstallerKind = x.UninstallerKind.ToString(),
                x.UninstallerLocation,
                Is64Bit = x.Is64Bit.ToString(),
                IsProtected = isProtected?.Invoke(x) ?? x.IsProtected,
                x.IsRegistered,
                x.IsOrphaned,
                x.IsUpdate,
                x.IsValid,
                x.IsWebBrowser,
                x.SystemComponent,
                x.RegistryKeyName,
                x.RegistryPath,
                x.RegistryDisplayName,
                x.ParentKeyName,
                BundleProviderKey = x.BundleProviderKey == Guid.Empty ? null : x.BundleProviderKey.ToString(),
                x.QuietUninstallPossible,
                x.UninstallPossible,
                x.WingetProductCode,
                x.WingetId,
                x.WingetSource,
                x.WingetAvailableVersion,
                x.StoreAppScope,
                x.StoreAppPackageType,
                x.StoreAppFamilyName,
                StoreAppDataSizeKb = x.StoreAppDataSize.GetKbSize(),
                StartupEntries = ToStartupModel(x.StartupEntries),
                // Added after the existing fields, so that the order of the fields of older versions stays
                x.SupportLink,
                x.UpdateLink,
                // The estimate of the last use, ISO 8601 in UTC, or null. It is empty unless LastUsedEstimator ran for the entries.
                LastUsedEstimate = LastUsedEstimator.ToIso(x.LastUsedEstimate),
            }).ToList();
        }

        /// <summary>
        ///     The startup items that the scan assigned to an application: a run key or startup folder item
        ///     (Startup), a scheduled task (Task), a browser helper (BrowserHelper) or a service (Service). The
        ///     location of a task is its path in the library, and a service has none.
        ///     Only text that is already in the entry is read, so no query of Windows runs for the model.
        /// </summary>
        public static List<object> ToStartupModel(IEnumerable<StartupEntryBase> entries)
        {
            return (entries ?? Enumerable.Empty<StartupEntryBase>()).Where(x => x != null).Select(x => (object)new
            {
                Type = x switch
                {
                    ServiceEntry => "Service",
                    TaskEntry => "Task",
                    BrowserHelperEntry => "BrowserHelper",
                    StartupEntry => "Startup",
                    _ => "Other"
                },
                Name = x.ProgramName,
                x.Command,
                x.CommandFilePath,
                // The parent name of a service or a task starts with a localised word, so it is not a location.
                // A task is named by its path in the Task Scheduler library, which does not depend on the language
                Location = x switch
                {
                    ServiceEntry => null,
                    ITaskStartupEntry task => task.TaskPath,
                    _ => x.FullLongName
                }
            }).ToList();
        }

        public ApplicationEntrySerializer(IEnumerable<ApplicationUninstallerEntry> items)
        {
            Items = items.ToList();
        }

        // Needed for serialization
        public ApplicationEntrySerializer()
        {
        }

        public List<ApplicationUninstallerEntry> Items { get; set; }

        private static ApplicationUninstallerEntry CloneAndSanitizeForXmlExport(ApplicationUninstallerEntry item)
        {
            if (item == null)
                return null;

            var clone = (ApplicationUninstallerEntry)MemberwiseCloneMethod.Invoke(item, null);
            // The Store values are computed from the package, which the XML does not carry. Pin them on the copy.
            clone.StoreAppScope = item.StoreAppScope;
            clone.StoreAppPackageType = item.StoreAppPackageType;
            clone.StoreAppFamilyName = item.StoreAppFamilyName;
            SanitizeForXmlExport(clone);
            return clone;
        }

        private static void SanitizeForXmlExport(ApplicationUninstallerEntry item)
        {
            foreach (var property in SanitizableProperties)
            {
                if (property.PropertyType == typeof(string))
                {
                    var currentValue = property.GetValue(item) as string;
                    var sanitizedValue = SerializationTools.SanitizeInvalidXmlCharacters(currentValue);
                    if (!string.Equals(currentValue, sanitizedValue, System.StringComparison.Ordinal))
                        property.SetValue(item, sanitizedValue);
                }
                else if (property.PropertyType == typeof(string[]))
                {
                    var currentValue = property.GetValue(item) as string[];
                    if (currentValue == null)
                        continue;

                    var sanitizedValue = currentValue
                        .Select(SerializationTools.SanitizeInvalidXmlCharacters)
                        .ToArray();

                    if (!currentValue.SequenceEqual(sanitizedValue, System.StringComparer.Ordinal))
                        property.SetValue(item, sanitizedValue);
                }
            }

            foreach (var field in SanitizableFields)
            {
                if (field.FieldType == typeof(string))
                {
                    var currentValue = field.GetValue(item) as string;
                    var sanitizedValue = SerializationTools.SanitizeInvalidXmlCharacters(currentValue);
                    if (!string.Equals(currentValue, sanitizedValue, System.StringComparison.Ordinal))
                        field.SetValue(item, sanitizedValue);
                }
                else if (field.FieldType == typeof(string[]))
                {
                    var currentValue = field.GetValue(item) as string[];
                    if (currentValue == null)
                        continue;

                    var sanitizedValue = currentValue
                        .Select(SerializationTools.SanitizeInvalidXmlCharacters)
                        .ToArray();

                    if (!currentValue.SequenceEqual(sanitizedValue, System.StringComparer.Ordinal))
                        field.SetValue(item, sanitizedValue);
                }
            }
        }
    }
}
