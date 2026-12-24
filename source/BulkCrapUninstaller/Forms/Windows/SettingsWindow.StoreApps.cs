using System.Linq;
using System.Windows.Forms;
using BulkCrapUninstaller.Properties;

namespace BulkCrapUninstaller.Forms
{
    public partial class SettingsWindow
    {
        internal CheckBox checkBoxScanStoreAppsAllUsers;
        internal CheckBox checkBoxScanStoreAppComponents;
        internal Label labelScanStoreAppsInfo;

        internal CheckBox StoreAppsCheckBox => checkBoxScanStoreApps;

        /// <summary>
        ///     Add the Store app scan options directly below the Store apps check box.
        /// </summary>
        internal void CreateStoreAppSettings()
        {
            if (checkBoxScanStoreAppsAllUsers != null) return;

            var indent = checkBoxScanStoreApps.Padding;
            indent.Left = labelWinUpdateInfo.Padding.Left;

            checkBoxScanStoreAppsAllUsers = CreateStoreAppOption(Localisable.Settings_ScanStoreAppsAllUsers, indent);
            checkBoxScanStoreAppComponents = CreateStoreAppOption(Localisable.Settings_ScanStoreAppComponents, indent);
            labelScanStoreAppsInfo = new Label
            {
                Text = Localisable.Settings_ScanStoreAppsInfo,
                AutoSize = true,
                Dock = DockStyle.Top,
                Font = labelWinUpdateInfo.Font,
                Margin = labelWinUpdateInfo.Margin,
                MaximumSize = labelWinUpdateInfo.MaximumSize,
                Padding = labelWinUpdateInfo.Padding
            };
            checkBoxScanStoreAppsAllUsers.AccessibleDescription = labelScanStoreAppsInfo.Text;
            checkBoxScanStoreAppComponents.AccessibleDescription = labelScanStoreAppsInfo.Text;

            var controls = groupBoxAppStores.Controls;
            groupBoxAppStores.SuspendLayout();
            // Controls docked to the top are laid out from the last child to the first. A control that takes the
            // index of the one above it pushes that one a step up in the collection and lands right below it.
            Control above = checkBoxScanStoreApps;
            foreach (var control in new Control[] { checkBoxScanStoreAppsAllUsers, checkBoxScanStoreAppComponents, labelScanStoreAppsInfo })
            {
                controls.Add(control);
                controls.SetChildIndex(control, controls.GetChildIndex(above));
                above = control;
            }

            // Keep the keyboard order equal to the order on the screen
            var tabIndex = 0;
            foreach (var control in controls.Cast<Control>().Reverse())
                control.TabIndex = tabIndex++;
            groupBoxAppStores.ResumeLayout(true);
        }

        private void SetupStoreAppSettings()
        {
            CreateStoreAppSettings();

            _settings.BindControl(checkBoxScanStoreAppsAllUsers, x => x.ScanStoreAppsAllUsers, this);
            _settings.BindControl(checkBoxScanStoreAppComponents, x => x.ScanStoreAppComponents, this);
            _settings.Subscribe((x, y) =>
            {
                checkBoxScanStoreAppsAllUsers.Enabled = y.NewValue;
                checkBoxScanStoreAppComponents.Enabled = y.NewValue;
            }, x => x.ScanStoreApps, this);
        }

        private static CheckBox CreateStoreAppOption(string text, Padding padding)
        {
            var box = new CheckBox
            {
                Text = text,
                AutoSize = true,
                Dock = DockStyle.Top,
                Padding = padding,
                UseVisualStyleBackColor = true
            };
            WrapToParentWidth(box);
            return box;
        }

        /// <summary>
        ///     An auto sized check box that is docked to the top does not wrap its text, so a long caption is
        ///     clipped. The box gets the width of the parent and a height that fits the wrapped caption.
        /// </summary>
        internal static void WrapToParentWidth(CheckBox box)
        {
            box.AutoSize = false;

            void Update()
            {
                if (box.Parent == null) return;
                // Check glyph, its gap and some room for the rendering differences. The glyph grows with the DPI.
                var glyphWidth = (int)System.Math.Ceiling(20 * (box.DeviceDpi / 96.0));
                var oneLine = box.GetPreferredSize(System.Drawing.Size.Empty).Height;
                var textWidth = System.Math.Max(1, box.Parent.DisplayRectangle.Width - box.Margin.Horizontal - box.Padding.Horizontal - glyphWidth);
                var textHeight = TextRenderer.MeasureText(box.Text, box.Font,
                    new System.Drawing.Size(textWidth, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
                var height = System.Math.Max(oneLine, textHeight + box.Padding.Vertical + 2);
                if (box.Height != height) box.Height = height;
            }

            System.EventHandler changed = (_, _) => Update();
            box.TextChanged += changed;
            box.FontChanged += changed;
            box.ParentChanged += (_, _) =>
            {
                Update();
                if (box.Parent != null) box.Parent.ClientSizeChanged += changed;
            };
            box.Disposed += (_, _) =>
            {
                if (box.Parent != null) box.Parent.ClientSizeChanged -= changed;
            };
        }
    }
}
