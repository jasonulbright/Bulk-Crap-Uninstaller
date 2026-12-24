using System;
using System.Collections.Generic;
using BrightIdeasSoftware;
using Klocman.Localising;
using UninstallTools;

namespace BulkCrapUninstaller.Functions.ApplicationList
{
    /// <summary>
    ///     List columns for the data that the winget scan adds to the entries.
    /// </summary>
    internal static class WingetListColumns
    {
        /// <summary>
        ///     Append the columns to the list. They are hidden until the user turns them on.
        ///     Saved list states store columns by position, so this must run before a saved state is restored
        ///     and the columns must stay after the ones that existed before.
        /// </summary>
        public static IReadOnlyList<OLVColumn> Add(ObjectListView listView)
        {
            if (listView == null) throw new ArgumentNullException(nameof(listView));

            return
            [
                Add(listView, nameof(ApplicationUninstallerEntry.WingetId), 160, x => x.WingetId),
                Add(listView, nameof(ApplicationUninstallerEntry.WingetAvailableVersion), 120, x => x.WingetAvailableVersion),
                Add(listView, nameof(ApplicationUninstallerEntry.WingetSource), 90, x => x.WingetSource)
            ];
        }

        private static OLVColumn Add(ObjectListView listView, string propertyName, int width,
            Func<ApplicationUninstallerEntry, string> getter)
        {
            var column = new OLVColumn
            {
                Name = "olvColumn" + propertyName,
                Text = typeof(ApplicationUninstallerEntry).GetProperty(propertyName).GetLocalisedName(),
                Width = width,
                IsVisible = false,
                IsEditable = false,
                LastDisplayIndex = listView.AllColumns.Count,
                // An empty string keeps entries without winget data in one group and sorts them together
                AspectGetter = x => x is ApplicationUninstallerEntry entry ? getter(entry) ?? string.Empty : string.Empty
            };
            listView.AllColumns.Add(column);
            return column;
        }
    }
}
