/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using BulkCrapUninstaller.Properties;
using UninstallTools;

namespace BulkCrapUninstaller.Functions
{
    /// <summary>
    ///     The texts of this window for the property tables of <see cref="AppPropertiesGatherer" />.
    /// </summary>
    internal static class AppPropertiesTexts
    {
        /// <summary>Prefix of the resource names that hold the shown names of the certificate properties.</summary>
        internal const string CertificateResourcePrefix = "LocalizedX509Certificate2_";

        public static AppPropertiesText Create()
        {
            return new AppPropertiesText
            {
                Name = Localisable.PropertiesWindow_Table_Name,
                Value = Localisable.PropertiesWindow_Table_Value,
                Error = Localisable.PropertiesWindow_Table_Error,
                ErrorNoCertificate = Localisable.PropertiesWindow_Table_ErrorNoCertificate,
                ErrorMissingUninstaller = Localisable.PropertiesWindow_Table_ErrorMissingUninstaller,
                ErrorMsi = Localisable.PropertiesWindow_Table_ErrorMsi,
                ErrorDoesntExist = Localisable.PropertiesWindow_Table_ErrorDoesntExist,
                ErrorMissingRegistry = Localisable.PropertiesWindow_Table_ErrorMissingRegistry,
                CertificatePropertyName = CertificatePropertyName
            };
        }

        internal static string CertificatePropertyName(string propertyName)
        {
            return Localisable.ResourceManager.GetString(CertificateResourcePrefix + propertyName, Localisable.Culture) ?? propertyName;
        }
    }
}
