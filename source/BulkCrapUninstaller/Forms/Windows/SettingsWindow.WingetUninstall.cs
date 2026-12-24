using System.Windows.Forms;
using BulkCrapUninstaller.Properties;

namespace BulkCrapUninstaller.Forms
{
    public partial class SettingsWindow
    {
        internal GroupBox groupBoxWingetUninstall;
        internal CheckBox checkBoxWingetPreferForPortable;
        internal Label labelWingetPreferForPortableInfo;

        /// <summary>
        ///     Add the option for uninstalling portable packages with winget at the end of the detection page.
        /// </summary>
        internal void CreateWingetUninstallSettings()
        {
            if (groupBoxWingetUninstall != null) return;

            labelWingetPreferForPortableInfo = new Label
            {
                Text = Localisable.Settings_WingetPreferForPortableInfo,
                AutoSize = true,
                Dock = DockStyle.Top,
                Font = labelWinUpdateInfo.Font,
                Margin = labelWinUpdateInfo.Margin,
                MaximumSize = labelWinUpdateInfo.MaximumSize,
                Padding = labelWinUpdateInfo.Padding,
                TabIndex = 1
            };

            checkBoxWingetPreferForPortable = new CheckBox
            {
                Text = Localisable.Settings_WingetPreferForPortable,
                AccessibleDescription = labelWingetPreferForPortableInfo.Text,
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = checkBoxScanStoreApps.Margin,
                Padding = checkBoxScanStoreApps.Padding,
                UseVisualStyleBackColor = true,
                TabIndex = 0
            };

            groupBoxWingetUninstall = new GroupBox
            {
                Name = nameof(groupBoxWingetUninstall),
                Text = Localisable.Settings_WingetUninstallGroup,
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = groupBoxAppStores.Margin,
                Padding = groupBoxAppStores.Padding,
                TabIndex = groupBoxAppStores.TabIndex + 2
            };

            // Controls docked to the top are laid out from the last child to the first
            groupBoxWingetUninstall.SuspendLayout();
            groupBoxWingetUninstall.Controls.Add(labelWingetPreferForPortableInfo);
            groupBoxWingetUninstall.Controls.Add(checkBoxWingetPreferForPortable);
            groupBoxWingetUninstall.ResumeLayout(false);

            tabPageDetection.SuspendLayout();
            tabPageDetection.Controls.Add(groupBoxWingetUninstall);
            tabPageDetection.Controls.SetChildIndex(groupBoxWingetUninstall, 0);
            tabPageDetection.ResumeLayout(true);
        }

        private void SetupWingetUninstallSettings()
        {
            CreateWingetUninstallSettings();

            _settings.BindControl(checkBoxWingetPreferForPortable, x => x.WingetPreferForPortable, this);
        }
    }
}
