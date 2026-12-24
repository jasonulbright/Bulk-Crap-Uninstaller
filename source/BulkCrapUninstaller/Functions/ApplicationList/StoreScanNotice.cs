using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using BulkCrapUninstaller.Properties;

namespace BulkCrapUninstaller.Functions.ApplicationList
{
    /// <summary>
    ///     Shows the problems of the last Store app scan in the status bar. The item is only visible while there
    ///     is something to report, it never takes the focus and it does not stop the user from working.
    /// </summary>
    internal sealed class StoreScanNotice
    {
        internal const int MaximumTextLength = 90;

        public StoreScanNotice(StatusStrip statusStrip)
        {
            if (statusStrip == null) throw new ArgumentNullException(nameof(statusStrip));

            Label = new ToolStripStatusLabel
            {
                Name = "toolStripLabelStoreScanNotice",
                AccessibleName = Localisable.StoreScanNotice_AccessibleName,
                BorderSides = ToolStripStatusLabelBorderSides.All,
                BorderStyle = Border3DStyle.Sunken,
                Image = SystemIcons.Warning.ToBitmap(),
                ImageScaling = ToolStripItemImageScaling.SizeToFit,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoToolTip = false,
                Visible = false
            };

            // The full text of the messages is in the tool tip
            statusStrip.ShowItemToolTips = true;
            // After the first item, which is the status text that takes the free space
            statusStrip.Items.Insert(Math.Min(1, statusStrip.Items.Count), Label);
        }

        public ToolStripStatusLabel Label { get; }

        /// <summary>
        ///     Show the messages, or hide the item if there are none.
        /// </summary>
        public void Update(IEnumerable<string> messages)
        {
            var list = (messages ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();

            var fullText = string.Join(Environment.NewLine, list);
            Label.Text = GetText(list);
            Label.ToolTipText = fullText;
            Label.AccessibleDescription = fullText;
            Label.Visible = list.Count > 0;
        }

        /// <summary>
        ///     Short text for the status bar: the message itself if it is the only one, otherwise the count.
        /// </summary>
        internal static string GetText(IReadOnlyList<string> messages)
        {
            if (messages == null || messages.Count == 0) return string.Empty;

            if (messages.Count > 1)
                return string.Format(CultureInfo.CurrentCulture, Localisable.StoreScanNotice_Many, messages.Count);

            var message = messages[0].ReplaceLineEndings(" ");
            if (message.Length > MaximumTextLength)
                message = message.Substring(0, MaximumTextLength - 3).TrimEnd() + "...";
            return string.Format(CultureInfo.CurrentCulture, Localisable.StoreScanNotice_One, message);
        }
    }
}
