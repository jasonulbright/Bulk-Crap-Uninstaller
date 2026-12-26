/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using Klocman.Extensions;
using Klocman.IO;
using Klocman.Localising;

namespace UninstallTools
{
    using SingleProperty = KeyValuePair<string, object>;

    public enum InfoType
    {
        Invalid = 0,
        Overview,
        FileInfo,
        Certificate,
        Registry
    }

    /// <summary>
    ///     The texts of a property table. The user interface supplies them, so that this assembly needs no
    ///     resources of a user interface.
    /// </summary>
    public sealed class AppPropertiesText
    {
        /// <summary>Name of the first column.</summary>
        public string Name { get; set; } = "Name";

        /// <summary>Name of the second column.</summary>
        public string Value { get; set; } = "Value";

        /// <summary>Name of the row that holds an error text.</summary>
        public string Error { get; set; } = "Error";

        public string ErrorNoCertificate { get; set; } = string.Empty;
        public string ErrorMissingUninstaller { get; set; } = string.Empty;
        public string ErrorMsi { get; set; } = string.Empty;
        public string ErrorDoesntExist { get; set; } = string.Empty;
        public string ErrorMissingRegistry { get; set; } = string.Empty;

        /// <summary>
        ///     The shown name of a property of <see cref="CertificateProperties" />. The argument is the name of
        ///     the property in the code.
        /// </summary>
        public Func<string, string> CertificatePropertyName { get; set; } = name => name;
    }

    public static class AppPropertiesGatherer
    {
        public static DataTable GetInfo(ApplicationUninstallerEntry entry, InfoType infoType, AppPropertiesText text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));

            try
            {
                switch (infoType)
                {
                    case InfoType.Overview:
                        return ExtractOverview(entry, text);

                    case InfoType.FileInfo:
                        return ExtractFileInfo(entry, text);

                    case InfoType.Registry:
                        return ExtractRegistryInfo(entry, text);

                    case InfoType.Certificate:
                        return ExtractCertificateInfo(entry, text);

                    default:
                        throw new InvalidOperationException("Selected tab is invalid or not supported.");
                }
            }
            catch (Exception ex)
            {
                return GetError(ex.Message, text);
            }
        }

        private static void ConvertPropertiesIntoDataTable(IEnumerable<SingleProperty> lq, DataTable dt)
        {
            foreach (var kvp in lq.OrderBy(x => x.Key))
            {
                if (kvp.Value == null)
                    continue;

                if (kvp.Value is Guid guid && guid.IsEmpty())
                    continue;

                if (kvp.Value is DateTime time && time.IsDefault())
                    continue;

                if ((kvp.Value as Version)?.IsZeroOrNull() ?? false)
                    continue;

                string result;

                if (kvp.Value is bool b)
                    result = b.ToYesNo();
                else if (kvp.Value is Enum e)
                    result = e.GetLocalisedName();
                else if (kvp.Value is ICollection c)
                    result = string.Join(" | ", c.Cast<object>().Select(x => x.ToString()).ToArray());
                else
                    result = kvp.Value.ToString();

                if (!string.IsNullOrEmpty(result))
                    dt.Rows.Add(kvp.Key, result);
            }
        }

        private static DataTable ExtractCertificateInfo(ApplicationUninstallerEntry tag, AppPropertiesText text)
        {
            var cert = tag.GetCertificate();

            if (cert == null)
                return GetError(text.ErrorNoCertificate, text);

            var localizedCert = new CertificateProperties(cert);

            // Extract required data
            var lq = from property in typeof(CertificateProperties).GetProperties()
                     select new SingleProperty(text.CertificatePropertyName(property.Name), property.GetValue(localizedCert, new object[] { }));

            // Create and return the table
            var dt = GetCleanDataTable(text);
            ConvertPropertiesIntoDataTable(lq.ToList(), dt);
            return dt;
        }

        private static DataTable ExtractFileInfo(ApplicationUninstallerEntry tag, AppPropertiesText text)
        {
            if (string.IsNullOrEmpty(tag.UninstallerFullFilename))
                throw new InvalidOperationException(text.ErrorMissingUninstaller);

            if (!File.Exists(tag.UninstallerFullFilename))
            {
                if (tag.UninstallerKind == UninstallerType.Msiexec)
                    throw new NotSupportedException(text.ErrorMsi);
                throw new IOException(text.ErrorDoesntExist);
            }

            var fi = AdvancedFileInfo.FromPath(tag.UninstallerFullFilename);

            var lq = from property in typeof(AdvancedFileInfo).GetProperties()
                     select new SingleProperty(property.GetLocalisedName(), property.GetValue(fi, new object[] { }));

            // Create and return the table
            var dt = GetCleanDataTable(text);
            ConvertPropertiesIntoDataTable(lq, dt);
            return dt;
        }

        private static DataTable ExtractOverview(ApplicationUninstallerEntry tag, AppPropertiesText text)
        {
            var lq = from property in typeof(ApplicationUninstallerEntry).GetProperties()
                     select new SingleProperty(property.GetLocalisedName(), property.GetValue(tag, new object[] { }));

            // Create and return the table
            var dt = GetCleanDataTable(text);
            ConvertPropertiesIntoDataTable(lq, dt);
            return dt;
        }

        private static DataTable ExtractRegistryInfo(ApplicationUninstallerEntry tag, AppPropertiesText text)
        {
            if (!tag.IsRegistered)
                throw new InvalidOperationException(text.ErrorMissingRegistry);

            var targetKey = tag.OpenRegKey();
            var dt = GetCleanDataTable(text);

            var valueNames = targetKey.GetValueNames();
            foreach (var valueName in valueNames)
            {
                dt.Rows.Add(valueName, targetKey.GetValue(valueName));
            }

            targetKey.Close();
            return dt;
        }

        private static DataTable GetCleanDataTable(AppPropertiesText text)
        {
            var dt = new DataTable {Locale = CultureInfo.InvariantCulture};
            dt.Columns.Add(text.Name, typeof(string));
            dt.Columns.Add(text.Value, typeof(string));
            return dt;
        }

        private static DataTable GetError(string message, AppPropertiesText text)
        {
            return GetMessage(text.Error, message, text);
        }

        private static DataTable GetMessage(string name, string message, AppPropertiesText text)
        {
            var dt = GetCleanDataTable(text);
            dt.Rows.Add(name, message);
            return dt;
        }
    }
}
