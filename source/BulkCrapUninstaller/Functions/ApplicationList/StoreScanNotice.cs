using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using BulkCrapUninstaller.Properties;
using Klocman.Forms.Tools;

namespace BulkCrapUninstaller.Functions.ApplicationList
{
    /// <summary>
    ///     Shows the problems of the last Store app and winget scans in the status bar. The item is only visible while there
    ///     is something to report, it never takes the focus and it does not stop the user from working.
    ///     A menu item and a click on the notice open a window with the full text.
    /// </summary>
    internal sealed class StoreScanNotice
    {
        internal const int MaximumTextLength = 90;

        /// <summary>
        ///     The notice never takes more than this share of the width of the status bar, so the items after it stay visible.
        /// </summary>
        internal const int WidthDivisor = 4;

        internal const int MinimumWidth = 120;

        private readonly IWin32Window _owner;
        private readonly StatusStrip _statusStrip;
        private string _fullText = string.Empty;
        private IReadOnlyList<string> _messages = [];
        private Form _window;

        /// <param name="statusStrip">Status bar that gets the notice.</param>
        /// <param name="menu">Menu that gets an item to read the messages. The status bar cannot be reached with the keyboard.</param>
        /// <param name="owner">Owner of the window that lists the messages.</param>
        public StoreScanNotice(StatusStrip statusStrip, ToolStripMenuItem menu = null, IWin32Window owner = null)
        {
            if (statusStrip == null) throw new ArgumentNullException(nameof(statusStrip));
            _owner = owner;
            _statusStrip = statusStrip;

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
                AutoSize = false,
                IsLink = true,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Visible = false
            };
            // Light colors keep the defaults of the control
            if (ThemeColors.IsDark(statusStrip.BackColor))
            {
                Label.LinkColor = ThemeColors.LinkColor(statusStrip.BackColor);
                Label.ActiveLinkColor = ThemeColors.ActiveLinkColor(statusStrip.BackColor);
                Label.VisitedLinkColor = ThemeColors.VisitedLinkColor(statusStrip.BackColor);
            }
            Label.Click += (_, _) => ShowMessages();

            MenuItem = new ToolStripMenuItem
            {
                Name = "storeScanNoticesToolStripMenuItem",
                Text = Localisable.StoreScanNotice_MenuItem,
                Visible = false
            };
            MenuItem.Click += (_, _) => ShowMessages();
            menu?.DropDownItems.Add(MenuItem);

            // The full text of the messages is in the tool tip
            statusStrip.ShowItemToolTips = true;
            // After the first item, which is the status text that takes the free space
            statusStrip.Items.Insert(Math.Min(1, statusStrip.Items.Count), Label);
            statusStrip.SizeChanged += (_, _) => FitToStatusBar();
        }

        public ToolStripStatusLabel Label { get; }

        /// <summary>
        ///     Menu item that opens the list of messages. Only visible while there are messages.
        /// </summary>
        public ToolStripMenuItem MenuItem { get; }

        /// <summary>
        ///     Show the messages, or hide the item if there are none.
        /// </summary>
        public void Update(IEnumerable<string> messages)
        {
            var list = (messages ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();

            var fullText = string.Join(Environment.NewLine, list);
            _fullText = GetText(list);
            FitToStatusBar();
            Label.ToolTipText = fullText;
            Label.AccessibleDescription = fullText;
            Label.Visible = list.Count > 0;
            MenuItem.Visible = list.Count > 0;

            _messages = list;
            if (_window is { IsDisposed: false })
            {
                if (list.Count > 0) _window.Controls[0].Text = FormatWindowText(list);
                else _window.Close();
            }
        }

        /// <summary>
        ///     Show as much of the text as fits in the share of the status bar that the notice may use, and size the
        ///     item to the text. The full text stays in the tool tip and in the message window.
        /// </summary>
        private void FitToStatusBar()
        {
            var imageWidth = Label.Image == null ? 0 : _statusStrip.ImageScalingSize.Width;
            var extra = imageWidth + Label.Padding.Horizontal + Label.Margin.Horizontal + 8;
            var limit = Math.Max(MinimumWidth, _statusStrip.Width / WidthDivisor);
            var font = Label.Font;

            var text = _fullText;
            var textLimit = Math.Max(1, limit - extra);
            if (MeasureText(text, font) > textLimit)
            {
                while (text.Length > 1 && MeasureText(text + "...", font) > textLimit)
                    text = text.Substring(0, text.Length - 1);
                text = text.TrimEnd() + "...";
            }

            Label.Text = text;
            Label.Width = Math.Min(limit, MeasureText(text, font) + extra);
        }

        private static int MeasureText(string text, Font font) =>
            TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;

        /// <summary>
        ///     Open the window with the full text of all messages, or bring it to the front.
        ///     The window is not modal: the main window stays usable.
        /// </summary>
        public void ShowMessages()
        {
            if (_messages.Count == 0) return;

            if (_window is { IsDisposed: false })
            {
                _window.Activate();
                return;
            }

            _window = CreateMessageWindow(_messages);
            if (_owner != null) _window.Show(_owner);
            else _window.Show();
        }

        /// <summary>
        ///     Text of the message window: one paragraph per message. Used when the window opens and when it refreshes.
        /// </summary>
        internal static string FormatWindowText(IEnumerable<string> messages) =>
            string.Join(Environment.NewLine + Environment.NewLine, messages);

        /// <summary>
        ///     Window with one read-only text box that holds every message. Escape closes it.
        /// </summary>
        internal static Form CreateMessageWindow(IReadOnlyList<string> messages)
        {
            var textBox = new TextBox
            {
                AccessibleName = Localisable.StoreScanNotice_AccessibleName,
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Text = FormatWindowText(messages)
            };
            textBox.Select(0, 0);

            var window = new Form
            {
                Text = Localisable.StoreScanNotice_AccessibleName,
                ClientSize = new Size(560, 240),
                MinimumSize = new Size(320, 160),
                StartPosition = FormStartPosition.CenterParent,
                ShowInTaskbar = false,
                ShowIcon = false,
                MinimizeBox = false,
                MaximizeBox = false,
                KeyPreview = true,
                Padding = new Padding(8)
            };
            window.Controls.Add(textBox);
            window.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Escape) window.Close();
            };
            return window;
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
