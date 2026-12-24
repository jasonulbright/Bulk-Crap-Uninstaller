using System;
using System.Collections.Generic;
using System.Windows.Forms;
using BrightIdeasSoftware;
using Klocman.IO;
using Klocman.Localising;
using UninstallTools;

namespace BulkCrapUninstaller.Functions.ApplicationList
{
    /// <summary>
    ///     List columns for the details of Store apps.
    /// </summary>
    internal static class StoreAppListColumns
    {
        /// <summary>
        ///     Append the columns to the list. They are hidden until the user turns them on.
        ///     Saved list states store columns by position, so this must run before a saved state is restored
        ///     and the columns must stay after the ones that existed before.
        /// </summary>
        public static IReadOnlyList<OLVColumn> Add(ObjectListView listView)
        {
            if (listView == null) throw new ArgumentNullException(nameof(listView));

            var scope = AddText(listView, nameof(ApplicationUninstallerEntry.StoreAppScope), 150, x => x.StoreAppScope);
            var type = AddText(listView, nameof(ApplicationUninstallerEntry.StoreAppPackageType), 120, x => x.StoreAppPackageType);

            var dataSize = Create(listView, nameof(ApplicationUninstallerEntry.StoreAppDataSize), 110);
            dataSize.TextAlign = HorizontalAlignment.Right;
            dataSize.AspectGetter = x => x is ApplicationUninstallerEntry entry ? entry.StoreAppDataSize.GetKbSize() : 0L;
            dataSize.AspectToStringConverter = x => x is long size and > 0 ? new FileSize(size).ToString() : string.Empty;
            dataSize.GroupKeyGetter = x => x is ApplicationUninstallerEntry entry ? entry.StoreAppDataSize.GetRoundedKbSize() : 0L;
            dataSize.GroupKeyToTitleConverter = x => x is long size and > 0 ? FileSize.GetUnitName(size) : string.Empty;

            // Sorting or grouping by the family puts all versions and architectures of one app together
            var family = AddText(listView, nameof(ApplicationUninstallerEntry.StoreAppFamilyName), 220, x => x.StoreAppFamilyName);

            return [scope, type, dataSize, family];
        }

        private static OLVColumn AddText(ObjectListView listView, string propertyName, int width,
            Func<ApplicationUninstallerEntry, string> getter)
        {
            var column = Create(listView, propertyName, width);
            // An empty string keeps the entries that are not Store apps in one group and sorts them together
            column.AspectGetter = x => x is ApplicationUninstallerEntry entry ? getter(entry) ?? string.Empty : string.Empty;
            return column;
        }

        private static OLVColumn Create(ObjectListView listView, string propertyName, int width)
        {
            var column = new OLVColumn
            {
                Name = "olvColumn" + propertyName,
                Text = typeof(ApplicationUninstallerEntry).GetProperty(propertyName).GetLocalisedName(),
                Width = width,
                IsVisible = false,
                IsEditable = false,
                LastDisplayIndex = listView.AllColumns.Count
            };
            listView.AllColumns.Add(column);
            return column;
        }
    }
}
