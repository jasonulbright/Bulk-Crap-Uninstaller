/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Web;
using BulkCrapUninstaller.Properties;
using Klocman.Tools;
using UninstallTools;

namespace BulkCrapUninstaller.Functions.Tools
{
    public static class OnlineSearchTools
    {
        internal const string DefaultSearchUrl = @"https://www.google.com/search?q=";

        /// <summary>
        ///     Search with the address from the settings. Without a valid address the search uses Google.
        /// </summary>
        public static void SearchGoogle(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers)
        {
            var customUrl = Settings.Default.MiscSearchEngineUrl;
            SearchOnline(selectedUninstallers, x => BuildSearchUrl(customUrl, x), GetFullName);
        }

        internal const string DefaultSearchName = "Google";

        /// <summary>
        ///     Name of the search engine for a menu item: the host name of a valid custom address, otherwise Google.
        /// </summary>
        internal static string GetSearchEngineName(string customUrl)
        {
            if (!IsValidSearchUrl(customUrl)) return DefaultSearchName;

            var address = customUrl.Trim().Replace(SearchTermPlaceholder, "x", StringComparison.Ordinal);
            if (!TryGetWebAddress(address, out var parsed)) return DefaultSearchName;

            var host = new Uri(parsed).Host;
            if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) && host.Length > 4)
                host = host.Substring(4);
            return host;
        }

        /// <summary>
        ///     Check if the text is a web address that the search can open. Other schemes are refused,
        ///     because the address is started through the shell and could start a program or open a file.
        /// </summary>
        internal static bool IsValidSearchUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;

            url = url.Trim();
            if (url.Any(x => char.IsControl(x) || x == '"')) return false;

            return TryGetWebAddress(url.Replace(SearchTermPlaceholder, "x", StringComparison.Ordinal), out _);
        }

        /// <summary>
        ///     Parse the text and return the escaped form of the address if it is an absolute http or https address.
        /// </summary>
        private static bool TryGetWebAddress(string text, out string address)
        {
            address = null;
            if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
                || string.IsNullOrEmpty(uri.Host))
                return false;

            address = uri.AbsoluteUri;
            return true;
        }

        internal const string SearchTermPlaceholder = "%s";

        /// <summary>
        ///     Build the address of a search for the term. The encoded term replaces every %s in the custom address.
        ///     Without %s the term is added at the end. An invalid custom address gives the default search address.
        ///     The result is parsed again and returned in its escaped form, so that no raw text from the setting reaches the shell.
        /// </summary>
        internal static string BuildSearchUrl(string customUrl, string searchTerm)
        {
            var encoded = HttpUtility.UrlEncode(searchTerm ?? string.Empty);

            if (IsValidSearchUrl(customUrl))
            {
                customUrl = customUrl.Trim();
                var custom = customUrl.Contains(SearchTermPlaceholder, StringComparison.Ordinal)
                    ? customUrl.Replace(SearchTermPlaceholder, encoded, StringComparison.Ordinal)
                    : customUrl + encoded;

                if (TryGetWebAddress(custom, out var customAddress))
                    return customAddress;
            }

            return new Uri(DefaultSearchUrl + encoded).AbsoluteUri;
        }
        public static void SearchFilehippo(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers)
        {
            SearchOnline(selectedUninstallers, @"http://filehippo.com/search?q=", GetTrimmedName, SearchSeparatorType.Plus);
        }
        public static void SearchSourceforge(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers)
        {
            SearchOnline(selectedUninstallers, @"https://sourceforge.net/directory/?q=", GetTrimmedName, SearchSeparatorType.Escaped);
        }

        public static void SearchFosshub(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers)
        {
            SearchOnline(selectedUninstallers, @"https://www.fosshub.com/search/", GetTrimmedName, SearchSeparatorType.Escaped);
        }

        public static void SearchAlternativeTo(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers)
        {
            SearchOnline(selectedUninstallers, @"https://alternativeto.net/browse/search/?q=", GetTrimmedName, SearchSeparatorType.Plus);
        }

        public static void SearchGithub(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers)
        {
            SearchOnline(selectedUninstallers, @"https://github.com/search?q=", GetTrimmedName, SearchSeparatorType.Plus);
        }

        public static void SearchSlantCo(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers)
        {
            SearchOnline(selectedUninstallers, @"https://www.slant.co/search?query=", GetTrimmedName, SearchSeparatorType.Escaped);
        }

        private static string GetTrimmedName(ApplicationUninstallerEntry entry)
        {
            var displayNameTrimmed = entry.DisplayNameTrimmed;
            return displayNameTrimmed.Length > 3 ? displayNameTrimmed : entry.DisplayName;
        }

        private static string GetFullName(ApplicationUninstallerEntry entry)
        {
            return entry.DisplayName;
        }

        public static void SearchOnline(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers, string searchString, Func<ApplicationUninstallerEntry, string> searchStringGetter, SearchSeparatorType spaceReplacement)
        {
            SearchOnline(selectedUninstallers, str =>
            {
                switch (spaceReplacement)
                {
                    case SearchSeparatorType.Plus:
                        return string.Concat(searchString, HttpUtility.UrlEncode(str));
                    case SearchSeparatorType.Escaped:
                        return string.Concat(searchString, HttpUtility.UrlEncode(str).Replace("+", "%20"));
                    default:
                        throw new ArgumentOutOfRangeException(nameof(spaceReplacement), spaceReplacement, null);
                }
            }, searchStringGetter);
        }

        private static void SearchOnline(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers, Func<string, string> urlBuilder, Func<ApplicationUninstallerEntry, string> searchStringGetter)
        {
            if (WindowsTools.IsNetworkAvailable())
            {
                var items = selectedUninstallers
                    .Select(searchStringGetter)
                    .Where(x => !string.IsNullOrEmpty(x))
                    .Select(urlBuilder).ToList();

                if (MessageBoxes.SearchOnlineMessageBox(items.Count) == MessageBoxes.PressedButton.Yes)
                {
                    try
                    {
                        items.ForEach(x => Process.Start(new ProcessStartInfo(x) { UseShellExecute = true }));
                    }
                    catch (Exception ex)
                    {
                        MessageBoxes.SearchOnlineError(ex);
                    }
                }
            }
            else
                MessageBoxes.NoNetworkConnected();
        }

        public enum SearchSeparatorType
        {
            Plus,
            Escaped
        }
    }
}