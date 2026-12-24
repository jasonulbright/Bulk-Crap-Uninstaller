using System.Windows.Forms;
using BulkCrapUninstaller.Properties;

namespace BulkCrapUninstaller.Forms
{
    public partial class SettingsWindow
    {
        internal GroupBox groupBoxWinget;
        internal CheckBox checkBoxScanWinget;
        internal Label labelScanWingetInfo;
        internal CheckBox checkBoxWingetAcceptSourceAgreements;
        internal Label labelWingetAcceptSourceAgreementsInfo;

        internal TabPage DetectionPage => tabPageDetection;

        /// <summary>
        ///     Add the winget settings below the application stores on the detection page.
        /// </summary>
        internal void CreateWingetSettings()
        {
            if (groupBoxWinget != null) return;

            checkBoxScanWinget = CreateWingetCheckBox(Localisable.Settings_ScanWinget);
            labelScanWingetInfo = CreateWingetInfoLabel(Localisable.Settings_ScanWingetInfo);
            checkBoxScanWinget.AccessibleDescription = labelScanWingetInfo.Text;

            checkBoxWingetAcceptSourceAgreements = CreateWingetCheckBox(Localisable.Settings_WingetAcceptSourceAgreements);
            labelWingetAcceptSourceAgreementsInfo = CreateWingetInfoLabel(Localisable.Settings_WingetAcceptSourceAgreementsInfo);
            checkBoxWingetAcceptSourceAgreements.AccessibleDescription = labelWingetAcceptSourceAgreementsInfo.Text;

            groupBoxWinget = new GroupBox
            {
                Name = nameof(groupBoxWinget),
                Text = Localisable.Settings_WingetGroup,
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = groupBoxAppStores.Margin,
                Padding = groupBoxAppStores.Padding,
                TabIndex = groupBoxAppStores.TabIndex + 1
            };

            // Controls docked to the top are laid out from the last child to the first
            Control[] topToBottom =
            [
                checkBoxScanWinget, labelScanWingetInfo,
                checkBoxWingetAcceptSourceAgreements, labelWingetAcceptSourceAgreementsInfo
            ];
            groupBoxWinget.SuspendLayout();
            for (var i = topToBottom.Length - 1; i >= 0; i--)
            {
                topToBottom[i].TabIndex = i;
                groupBoxWinget.Controls.Add(topToBottom[i]);
            }
            groupBoxWinget.ResumeLayout(false);

            tabPageDetection.SuspendLayout();
            tabPageDetection.Controls.Add(groupBoxWinget);
            tabPageDetection.Controls.SetChildIndex(groupBoxWinget, 0);
            tabPageDetection.ResumeLayout(true);
        }

        private void SetupWingetSettings()
        {
            CreateWingetSettings();

            _settings.BindControl(checkBoxScanWinget, x => x.ScanWinget, this);
            _settings.BindControl(checkBoxWingetAcceptSourceAgreements, x => x.WingetAcceptSourceAgreements, this);
        }

        private CheckBox CreateWingetCheckBox(string text)
        {
            var box = new CheckBox
            {
                Text = text,
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = checkBoxScanStoreApps.Margin,
                Padding = checkBoxScanStoreApps.Padding,
                UseVisualStyleBackColor = true
            };
            WrapToParentWidth(box);
            return box;
        }

        private Label CreateWingetInfoLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Dock = DockStyle.Top,
                Font = labelWinUpdateInfo.Font,
                Margin = labelWinUpdateInfo.Margin,
                MaximumSize = labelWinUpdateInfo.MaximumSize,
                Padding = labelWinUpdateInfo.Padding
            };
        }
    }
}
