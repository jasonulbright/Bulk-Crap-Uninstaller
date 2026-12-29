/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml.Serialization;
using Klocman.Extensions;
using Klocman.IO;
using Klocman.Localising;
using Klocman.Tools;
using Microsoft.Win32;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Lists;
using UninstallTools.Properties;
using UninstallTools.Startup;

namespace UninstallTools
{
    public class ApplicationUninstallerEntry
    {
        /// <summary>
        /// List of properties that migh have changed by updating the key property
        /// IMPORTANT: Keep up to date!
        /// </summary>
        internal static readonly ILookup<string, string> PropertyRelationships = new Dictionary<string, List<string>>
        {
            {
                nameof(UninstallString),
                new List<string>
                {
                    nameof(UninstallerLocation),
                    nameof(UninstallerFullFilename)
                }
            },
            {
                nameof(UninstallerFullFilename),
                new List<string> {nameof(UninstallerLocation)}
            },
            {
                nameof(RawDisplayName),
                new List<string> {nameof(DisplayName)}
            },
            {
                nameof(RegistryKeyName),
                new List<string> {nameof(RatingId)}
            },
        }.SelectMany(x => x.Value.Select(y => new { x.Key, Value = y })).ToLookup(x => x.Key, x => x.Value);

        internal static readonly IEnumerable<string> CompanyNameEndTrimmers =
            new[] { "corp", "corporation", "limited", "inc", "incorporated" };

        private X509Certificate2 _certificate;
        private bool _certificateGotten;
        private bool? _certificateValid;
        private string _ratingId;
        private string _installLocation;
        private string _installSource;
        private string _modifyPath;
        private string _displayIcon;
        private string _uninstallString;
        private string _uninstallerFullFilename;

        /// <summary>
        /// Junk specified during creation of the entry that would not be detected afterwards. It's added to the results during junk scan.
        /// </summary>
        [XmlIgnore]
        internal readonly List<Junk.Containers.IJunkResult> AdditionalJunk = new();

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.DisplayName))]
        public string DisplayName
        {
            get { return (string.IsNullOrEmpty(RawDisplayName) ? RegistryKeyName : RawDisplayName) ?? string.Empty; }
            set { RawDisplayName = value; }
        }

        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.DisplayNameTrimmed))]
        public string DisplayNameTrimmed => StringTools.StripStringFromVersionNumber(DisplayName);

        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.PublisherTrimmed))]
        public string PublisherTrimmed => string.IsNullOrEmpty(Publisher)
            ? string.Empty
            : Publisher.Replace("(R)", string.Empty)
                .ExtendedTrimEndAny(CompanyNameEndTrimmers, StringComparison.CurrentCultureIgnoreCase);

        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.QuietUninstallPossible))]
        public bool QuietUninstallPossible => !string.IsNullOrEmpty(QuietUninstallString) ||
                                              (UninstallerKind == UninstallerType.Msiexec &&
                                               BundleProviderKey != Guid.Empty);

        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallPossible))]
        public bool UninstallPossible => !string.IsNullOrEmpty(UninstallString);

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.AboutUrl))]
        public string AboutUrl { get; set; }

        /// <summary>
        ///     The support link of the application: the HelpLink value of its uninstall key. Null when the key has none or
        ///     the entry has no uninstall key. The property is internal (the Avalonia window and the tests see it), so the
        ///     parts of the Windows Forms program that list the public properties by reflection (the properties dialog, the
        ///     copy to the clipboard, the export and the cache in XML) do not change. It is not a comparison target. A merge
        ///     of two entries copies it like the other values.
        /// </summary>
        internal string SupportLink { get; set; }

        /// <summary>
        ///     The update link of the application: the URLUpdateInfo value of its uninstall key. Null when the key has none
        ///     or the entry has no uninstall key. Internal for the same reason as <see cref="SupportLink" />.
        /// </summary>
        internal string UpdateLink { get; set; }

        /// <summary>
        ///     The DisplayIcon value of the uninstall key as it is in the registry: the path of the icon file and, after a
        ///     comma, the index of the icon (<c>C:\App\app.exe,1</c>). <see cref="DisplayIcon" /> cuts the index, because its
        ///     setter keeps only the file name. Internal for the same reason as <see cref="SupportLink" />.
        /// </summary>
        internal string DisplayIconRaw { get; set; }

        /// <summary>
        ///     The estimated time of the last use of the application in UTC, or null when no source has a date. See
        ///     <see cref="LastUsedEstimator" />: it is a best effort estimate from the UserAssist list of the current user or the Prefetch
        ///     folder, and it can be wrong or missing. It is set only by the estimator, never
        ///     by the scan. Internal for the same reason as <see cref="SupportLink" />: the Avalonia window and the console see it, and the
        ///     parts of the Windows Forms program that list the public properties by reflection do not change. It is not a comparison target.
        /// </summary>
        internal DateTime? LastUsedEstimate { get; set; }

        /// <summary>The source that gave <see cref="LastUsedEstimate" />. <see cref="LastUsedSource.None" /> when there is no estimate.</summary>
        internal LastUsedSource LastUsedSource { get; set; }

        /// <summary>
        ///     Product code used by msiexec. If it wasn't found, returns Guid.Empty.
        /// </summary>
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.BundleProviderKey))]
        public Guid BundleProviderKey { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.Comment))]
        public string Comment { get; set; }

        /// <summary>
        ///     Product code that winget uses to find this package, for example Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe.
        ///     Empty if the entry is not uninstalled through winget.
        /// </summary>
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.WingetProductCode))]
        public string WingetProductCode { get; set; }

        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.CustomNote))]
        public string CustomNote
        {
            get => CustomNotesManager.GetNote(GetCacheId());
            set => CustomNotesManager.SetNote(GetCacheId(), value);
        }

        [LocalisedName(typeof(Localisation), nameof(Localisation.DisplayIcon))]
        public string DisplayIcon
        {
            get { return _displayIcon; }
            set { _displayIcon = CleanupPath(value, true); }
        }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.DisplayVersion))]
        public string DisplayVersion { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.EstimatedSize))]
        public FileSize EstimatedSize { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.InstallDate))]
        public DateTime InstallDate { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.InstallLocation))]
        public string InstallLocation
        {
            get { return _installLocation; }
            set { _installLocation = CleanupPath(value); }
        }

        /// <summary>
        ///     True when <see cref="InstallLocation" /> was derived by BCU (from the packages of a Burn bundle) and is
        ///     not a value that the application registered. The trust of such a location is never higher than weak.
        /// </summary>
        public bool InstallLocationDerived { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.InstallSource))]
        public string InstallSource
        {
            get { return _installSource; }
            set { _installSource = CleanupPath(value); }
        }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.Is64Bit))]
        public MachineType Is64Bit { get; set; }

        /// <summary>
        ///     Package details of a Store app entry, including the users that have it. Null for other entries.
        /// </summary>
        [XmlIgnore]
        public StoreApps.PackageRecord StorePackage { get; set; }

        /// <summary>
        ///     Who has the Store app installed. Empty for other entries, or if the scan could not tell.
        /// </summary>
        [XmlIgnore]
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.StoreAppScope))]
        public string StoreAppScope
        {
            get => _storeAppScopeText ?? StoreAppDisplay.GetScopeText(StorePackage, CurrentUserSid.Value);
            set => _storeAppScopeText = value;
        }

        private string _storeAppScopeText;

        /// <summary>
        ///     Only the list export writes this value to XML, see <see cref="ApplicationEntrySerializer" />.
        /// </summary>
        public bool ShouldSerializeStoreAppScope() => !string.IsNullOrEmpty(StoreAppScope);

        /// <summary>
        ///     Role of the Store package, for example app or framework. Empty for other entries.
        /// </summary>
        [XmlIgnore]
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.StoreAppPackageType))]
        public string StoreAppPackageType
        {
            get => _storeAppPackageTypeText ?? StoreAppDisplay.GetPackageTypeText(StorePackage);
            set => _storeAppPackageTypeText = value;
        }

        private string _storeAppPackageTypeText;

        public bool ShouldSerializeStoreAppPackageType() => !string.IsNullOrEmpty(StoreAppPackageType);

        /// <summary>
        ///     Family name of the Store package. All versions of one app share it. Empty for other entries.
        /// </summary>
        [XmlIgnore]
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.StoreAppFamilyName))]
        public string StoreAppFamilyName
        {
            get => _storeAppFamilyName ?? StorePackage?.FamilyName ?? string.Empty;
            set => _storeAppFamilyName = value;
        }

        private string _storeAppFamilyName;

        public bool ShouldSerializeStoreAppFamilyName() => !string.IsNullOrEmpty(StoreAppFamilyName);

        /// <summary>
        ///     Size of the data that the Store app keeps for the current user. Empty if unknown or not a Store app.
        ///     It is measured again in each scan and is not written to the cache: a cached size goes stale and
        ///     can belong to another account.
        /// </summary>
        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.StoreAppDataSize))]
        public FileSize StoreAppDataSize { get; set; }

        public bool ShouldSerializeStoreAppDataSize() => StoreAppDataSize.GetKbSize() > 0;

        private static readonly Lazy<string> CurrentUserSid = new(() =>
        {
            try
            {
                using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
                return identity.User?.Value ?? string.Empty;
            }
            catch (System.Security.SecurityException)
            {
                return string.Empty;
            }
        });

        /// <summary>
        ///     Protection from uninstalling.
        /// </summary>
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.IsProtected))]
        public bool IsProtected { get; set; }

        /// <summary>
        ///     The application's uniunstaller is mentioned in the registry (if it's not normal uninstallers will not see it)
        /// </summary>
        [LocalisedName(typeof(Localisation), nameof(Localisation.IsRegistered))]
        public bool IsRegistered { get; set; }

        /// <summary>
        ///     The application is present on the drive, but not in any of the application listings
        /// </summary>
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.IsOrphaned))]
        public bool IsOrphaned { get; set; }

        /// <summary>
        ///     True if this is an update for another product
        /// </summary>
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.IsUpdate))]
        public bool IsUpdate { get; set; }

        [XmlIgnore]
        [ComparisonTarget]
        public bool IsScriptTweak => !string.IsNullOrEmpty(RatingId) &&
                                     RatingId.StartsWith("Tweak-", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        ///     True if the application can be uninstalled. False if the uninstaller is missing or is otherwise invalid.
        /// </summary>
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.IsValid))]
        public bool IsValid { get; set; }

        /// <summary>
        ///     True if the application is listed as a web browser.
        /// </summary>
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.IsWebBrowser))]
        public bool IsWebBrowser { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.ModifyPath))]
        public string ModifyPath
        {
            get { return _modifyPath; }
            set { _modifyPath = CleanupPath(value); }
        }

        [LocalisedName(typeof(Localisation), nameof(Localisation.ParentKeyName))]
        public string ParentKeyName { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.Publisher))]
        public string Publisher { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.QuietUninstallString))]
        public string QuietUninstallString { get; set; }

        /// <summary>
        /// Get a unique cache ID of this item. 
        /// Returns null if there isn't enough information to get a reasonably unique key.
        /// </summary>
        public string GetCacheId()
        {
            if (!string.IsNullOrEmpty(CacheIdOverride))
                return CacheIdOverride;

            var rid = RatingId;
            if (!string.IsNullOrEmpty(rid))
                return rid;

            if (!string.IsNullOrEmpty(DisplayName) && !string.IsNullOrEmpty(InstallLocation))
                return DisplayName + InstallLocation;// + DisplayVersion + InstallDate + EstimatedSize;

            return null;
        }

        public string CacheIdOverride;

        public string RatingId
        {
            get
            {
                if (!string.IsNullOrEmpty(_ratingId))
                    return _ratingId;
                if (!string.IsNullOrEmpty(RegistryKeyName))
                    return RegistryKeyName;
                //if (BundleProviderKey != Guid.Empty)
                //    return BundleProviderKey.ToString();
                return null;
            }
            set { _ratingId = value; }
        }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.RegistryKeyName))]
        public string RegistryKeyName { get; set; }

        /// <summary>
        ///     The DisplayName value of the uninstall key, as the installer wrote it. Null when the entry has no
        ///     uninstall key or the key has no such value. <see cref="DisplayName" /> can be another text: a longer
        ///     name from the program files of the application replaces it when the scan results are merged.
        /// </summary>
        public string RegistryDisplayName { get; set; }

        /// <summary>
        ///     Full registry path of this entry
        /// </summary>
        [LocalisedName(typeof(Localisation), nameof(Localisation.RegistryPath))]
        public string RegistryPath { get; set; }

        /// <summary>
        ///     Installer type that winget reports for the matching package, for example portable, exe or msi.
        ///     Empty if winget has no matching package.
        /// </summary>
        [XmlIgnore]
        public string WingetInstallerType { get; set; }

        /// <summary>
        ///     Id of the package in the winget source, for example Git.Git. Empty if winget has no matching package.
        /// </summary>
        [XmlIgnore]
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.WingetId))]
        public string WingetId { get; set; }

        /// <summary>
        ///     Name of the winget source that has the package. Empty if winget has no matching package.
        /// </summary>
        [XmlIgnore]
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.WingetSource))]
        public string WingetSource { get; set; }

        /// <summary>
        ///     Newest version of the package in the winget source. Empty if unknown.
        /// </summary>
        [XmlIgnore]
        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.WingetAvailableVersion))]
        public string WingetAvailableVersion { get; set; }

        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.StartupEntries))]
        public IEnumerable<StartupEntryBase> StartupEntries { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.HasStartupEntries))]
        public bool HasStartups => StartupEntries != null && StartupEntries.Any();

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.SystemComponent))]
        public bool SystemComponent { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerFullFilename))]
        public string UninstallerFullFilename
        {
            get { return _uninstallerFullFilename; }
            set
            {
                _uninstallerFullFilename = value;

                UninstallerLocation = ApplicationEntryTools.ExtractDirectoryName(UninstallerFullFilename)
                                      ?? UninstallerLocation ?? string.Empty;
            }
        }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerKind))]
        public UninstallerType UninstallerKind { get; set; }

        //[LocalisedName(typeof(Localisation), nameof(Localisation.IsInstalled))]
        //public bool IsInstalled { get; internal set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerLocation))]
        public string UninstallerLocation { get; set; }

        [ComparisonTarget]
        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallString))]
        public string UninstallString
        {
            get { return _uninstallString; }
            set
            {
                _uninstallString = value;

                UninstallerFullFilename = ApplicationEntryTools.ExtractFullFilename(value)
                    ?? UninstallerFullFilename ?? string.Empty;
            }
        }

        internal string RawDisplayName { get; set; }

        internal Icon IconBitmap { get; set; }

        /// <summary>
        ///     Check if the install location is not empty and is not a system directory
        /// </summary>
        public bool IsInstallLocationValid()
        {
            if (string.IsNullOrEmpty(InstallLocation?.Trim()))
                return false;
            if (PathTools.IsDriveRoot(InstallLocation))
                return false;
            return !UninstallToolsGlobalConfig.GetAllProgramFiles().Any(x => PathTools.PathsEqual(x, InstallLocation));
        }

        /// <summary>
        ///     How far the install location can be trusted as the folder of this application alone.
        ///     Computed once and remembered; a junk scan prepares it for all entries so that shared folders are recognized.
        /// </summary>
        public Junk.InstallLocationTrust GetInstallLocationTrust()
        {
            return Junk.InstallLocationTrustClassifier.GetTrust(this);
        }

        /*/// <summary>
        ///     Get the certificate associated to the uninstaller or application.
        /// </summary>
        /// <param name="onlyStored">If true only return the stored value, otherwise generate it if needed.</param>
        public X509Certificate2 GetCertificate(bool onlyStored)
        {
            return onlyStored ? _certificate : GetCertificate();
        }*/

        /// <summary>
        ///     Get the certificate associated to the uninstaller or application.
        /// </summary>
        public X509Certificate2 GetCertificate()
        {
            if (!_certificateGotten)
            {
                _certificateGotten = true;
                _certificate = CertificateGetter.TryGetCertificate(this);

                if (_certificate != null)
                    _certificateValid = _certificate.Verify();
            }
            return _certificate;
        }

        public void SetCertificate(X509Certificate2 c)
        {
            _certificateGotten = true;
            _certificate = c;

            if (_certificate != null)
                _certificateValid = _certificate.Verify();
        }

        public void SetCertificate(X509Certificate2 c, bool v)
        {
            _certificateGotten = true;
            _certificate = c;
            _certificateValid = v;
        }

        public Icon GetIcon()
        {
            return IconBitmap;
        }

        /// <summary>
        ///     Ordered collection of filenames that could be the main executable of the application.
        ///     The most likely files are first, the least likely are last.
        /// </summary>
        internal string[] SortedExecutables { get; set; }

        public IEnumerable<string> GetSortedExecutables()
        {
            if (SortedExecutables == null)
                return Enumerable.Empty<string>();
            var output = SortedExecutables.AsEnumerable();
            if (!string.IsNullOrEmpty(UninstallerFullFilename))
                output = output.OrderBy(x => x.Equals(UninstallerFullFilename, StringComparison.InvariantCultureIgnoreCase));
            return output;
        }

        public Uri GetAboutUri()
        {
            var temp = AboutUrl;
            if (!temp.IsNotEmpty()) return null;

            temp = temp.ToLowerInvariant().Replace("www.",
                temp.StartsWith("www.", StringComparison.InvariantCulture) ? @"http://www." : string.Empty);

            try
            {
                return new Uri(temp, UriKind.Absolute);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        ///     Check if certificate is valid. It returns null if the certificate is missing or GetCertificate has not
        ///     been ran yet and onlyStored is set to true.
        /// </summary>
        public bool? IsCertificateValid(bool onlyStored)
        {
            if (!onlyStored && !_certificateGotten)
                GetCertificate();

            return _certificateValid;
        }

        /// <summary>
        ///     Opens a new read-only instance of registry key used by this uninstaller. Remember to close it!
        /// </summary>
        public RegistryKey OpenRegKey()
        {
            return RegistryPath != null ? RegistryTools.OpenRegistryKey(RegistryPath) : null;
        }

        /// <summary>
        ///     Opens a new instance of registry key used by this uninstaller. Remember to close it!
        /// </summary>
        /// <exception cref="System.Security.SecurityException">
        ///     The user does not have the permissions required to access the registry key in the
        ///     specified mode.
        /// </exception>
        public RegistryKey OpenRegKey(bool writable)
        {
            return RegistryTools.OpenRegistryKey(RegistryPath, writable);
        }

        /// <summary>
        ///     Check if entry has not been uninstalled already (check registry key)
        /// </summary>
        /// <returns></returns>
        public bool RegKeyStillExists()
        {
            if (string.IsNullOrEmpty(RegistryPath))
                return false;
            try
            {
                using (var key = OpenRegKey())
                    return key != null;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        ///     False only if the entry is registered by a registry key that no longer exists, which means that it was
        ///     uninstalled. An entry without a registry key (Steam, Store, Scoop, Chocolatey, portable) cannot be checked
        ///     that way, so it is assumed to be present and keeps protecting its folders.
        /// </summary>
        public bool IsStillPresent()
        {
            return string.IsNullOrEmpty(RegistryPath) || RegKeyStillExists();
        }

        public string ToLongString()
        {
            var sb = new StringBuilder();
            sb.Append(DisplayName);
            sb.AppendFormat(" | {0}", Publisher);
            sb.AppendFormat(" | {0}", DisplayVersion);
            sb.AppendFormat(" | {0}", GetInstallDateString());
            sb.AppendFormat(" | {0}", EstimatedSize);
            sb.AppendFormat(" | {0}", RegistryPath);
            sb.AppendFormat(" | {0}", UninstallerKind);
            sb.AppendFormat(" | {0}", UninstallString);
            sb.AppendFormat(" | {0}", QuietUninstallString);
            sb.AppendFormat(" | {0}", Comment);

            return sb.ToString();
        }

        private string GetInstallDateString()
        {
            try
            {
                return DateTime.MinValue.Equals(InstallDate) ? string.Empty : InstallDate.ToShortDateString();
            }
            catch (SystemException)
            {
                return string.Empty;
            }
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append(DisplayName);
            sb.AppendFormat(" | {0}", Publisher);
            sb.AppendFormat(" | {0}", DisplayVersion);
            sb.AppendFormat(" | {0}", UninstallString);
            sb.AppendFormat(" | {0}", Comment);

            return sb.ToString();
        }

        private static readonly char[] InvalidPathChars = Path.GetInvalidPathChars();
        private static string CleanupPath(string path, bool isFilename = false)
        {
            if (string.IsNullOrEmpty(path)) return null;

            if (!isFilename)
            {
                // Try the fast method first for directories
                var trimmed = path.Trim('"', ' ', '\'', '\\', '/');

                if (!trimmed.ContainsAny(InvalidPathChars))
                    return trimmed;
            }

            try
            {
                path = ProcessTools.SeparateArgsFromCommand(path).FileName;
                if (!isFilename && path.Contains('.') && !Directory.Exists(path))
                    return Path.GetDirectoryName(path);
            }
            catch
            {
                // If sanitization failed just leave it be, it will be handled afterwards
            }
            return path.TrimEnd('\\');
        }
    }
}
