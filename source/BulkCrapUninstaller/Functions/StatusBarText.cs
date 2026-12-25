using System.Globalization;
using BulkCrapUninstaller.Properties;
using Klocman.IO;
using Klocman.Properties;

namespace BulkCrapUninstaller.Functions
{
    /// <summary>
    /// Texts of the main window status bar, made from the state of the application list.
    /// </summary>
    internal static class StatusBarText
    {
        /// <summary>
        /// Text of the selection item. Empty when nothing is selected, the status bar then shows its idle text.
        /// </summary>
        public static string GetSelectionText(int selectedCount)
        {
            return selectedCount > 0
                ? string.Format(CultureInfo.CurrentCulture, Localisable.MainWindow_Statusbar_StatusSelection, selectedCount)
                : string.Empty;
        }

        /// <summary>
        /// Text of the selected size item. Empty when nothing is selected or the size is not known.
        /// </summary>
        public static string GetSelectedSizeText(int selectedCount, FileSize selectedSize)
        {
            return selectedCount > 0 ? selectedSize.ToString() : string.Empty;
        }

        /// <summary>
        /// Text of the total item. A size of zero has no text of its own, so it is written as zero kilobytes
        /// to keep the sentence complete.
        /// </summary>
        public static string GetTotalText(int totalCount, FileSize totalSize)
        {
            var sizeText = totalSize.ToString();
            if (string.IsNullOrEmpty(sizeText))
                sizeText = "0 " + Localisation.FileSize_KB_Short;

            return string.Format(CultureInfo.CurrentCulture, Localisable.MainWindow_Statusbar_Total,
                totalCount < 0 ? 0 : totalCount, sizeText);
        }
    }
}
