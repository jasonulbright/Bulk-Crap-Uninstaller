using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Security.Principal;
using System.Windows.Forms;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using StoreApps;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstaller.Forms
{
    /// <summary>
    /// Asks for whom Store apps are removed. Removing an app for all users also removes it for people who are not
    /// at the keyboard, so the users are listed and the default is the current account.
    /// </summary>
    internal sealed class StoreAppRemovalDialog : Form
    {
        private readonly RadioButton _thisUser = new();
        private readonly RadioButton _allUsers = new();
        private readonly CheckBox _deprovision = new();
        private readonly Label _deprovisionWarning = new();

        internal StoreAppRemovalDialog(IReadOnlyCollection<ApplicationUninstallerEntry> storeEntries)
        {
            Text = Localisable.StoreRemoval_Title;
            AutoScaleMode = AutoScaleMode.Font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Icon = MessageBoxes.DefaultOwner?.Icon;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Padding = new Padding(12)
            };

            var intro = new Label
            {
                Text = Localisable.StoreRemoval_Intro,
                AutoSize = true,
                MaximumSize = new Size(480, 0),
                Margin = new Padding(0, 0, 0, 8)
            };

            var appsLabel = new Label { Text = Localisable.StoreRemoval_AppsLabel, AutoSize = true, Name = "appsLabel" };
            var apps = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Width = 480,
                Height = 110,
                Text = string.Join(Environment.NewLine, storeEntries.Select(DescribeEntry)),
                Name = "appList",
                AccessibleName = Localisable.StoreRemoval_AppsLabel,
                Margin = new Padding(0, 0, 0, 8)
            };
            appsLabel.Margin = new Padding(0, 0, 0, 2);

            _thisUser.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture,
                Localisable.StoreRemoval_ThisUser, WindowsIdentity.GetCurrent().Name);
            _thisUser.Checked = true;
            _thisUser.AutoSize = true;
            _thisUser.MaximumSize = new Size(480, 0);
            _allUsers.Text = Localisable.StoreRemoval_AllUsers;
            _allUsers.AutoSize = true;

            var anyProvisioned = storeEntries.Any(x => x.StorePackage?.IsProvisioned == true);
            _deprovision.Text = Localisable.StoreRemoval_Deprovision;
            _deprovision.AutoSize = true;
            _deprovision.Enabled = false;
            _deprovision.Visible = anyProvisioned;
            _deprovision.Margin = new Padding(20, 3, 3, 0);
            _deprovisionWarning.Text = Localisable.StoreRemoval_DeprovisionWarning;
            _deprovisionWarning.AutoSize = true;
            _deprovisionWarning.MaximumSize = new Size(460, 0);
            _deprovisionWarning.Visible = anyProvisioned;
            _deprovisionWarning.Margin = new Padding(36, 0, 3, 3);
            _allUsers.CheckedChanged += (_, _) =>
            {
                _deprovision.Enabled = _allUsers.Checked;
                if (!_allUsers.Checked) _deprovision.Checked = false;
            };

            var ok = new Button { Text = Localisable.StoreRemoval_Remove, DialogResult = DialogResult.OK, AutoSize = true };
            var cancel = new Button { Text = Localisable.StoreRemoval_Cancel, DialogResult = DialogResult.Cancel, AutoSize = true };
            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 8, 0, 0)
            };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);

            AcceptButton = ok;
            CancelButton = cancel;

            layout.Controls.Add(intro);
            layout.Controls.Add(appsLabel);
            layout.Controls.Add(apps);
            layout.Controls.Add(_thisUser);
            layout.Controls.Add(_allUsers);
            layout.Controls.Add(_deprovision);
            layout.Controls.Add(_deprovisionWarning);
            layout.Controls.Add(buttons);
            Controls.Add(layout);

            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
        }

        internal RemovalScope SelectedScope => _allUsers.Checked ? RemovalScope.AllUsers : RemovalScope.CurrentUser;

        /// <summary>Deprovisioning is only ever chosen together with removal for all users.</summary>
        internal bool Deprovision => _allUsers.Checked && _deprovision.Checked;

        internal string AppListText => Controls.Find("appList", true).OfType<TextBox>().Single().Text;

        private static string DescribeEntry(ApplicationUninstallerEntry entry)
        {
            var users = entry.StorePackage?.Users;
            var userText = users == null || users.Count == 0
                ? Localisable.StoreRemoval_NoUsers
                : string.Join(", ", users.Select(u => TranslateSid(u.Sid)).Distinct());
            return string.Format(System.Globalization.CultureInfo.CurrentCulture, Localisable.StoreRemoval_AppLine,
                entry.DisplayName, entry.DisplayVersion, userText).Replace("  ", " ");
        }

        private static string TranslateSid(string sid)
        {
            try
            {
                return new SecurityIdentifier(sid).Translate(typeof(NTAccount)).Value;
            }
            catch (Exception ex) when (ex is ArgumentException or SystemException)
            {
                return sid;
            }
        }

        /// <summary>
        /// If the entries contain Store apps, ask for the removal scope and apply it to them.
        /// Returns false if the user cancelled.
        /// </summary>
        public static bool AskAndApply(IWin32Window owner, IEnumerable<BulkUninstallEntry> taskEntries)
        {
            var storeEntries = taskEntries.Select(x => x.UninstallerEntry)
                .Where(x => x.UninstallerKind == UninstallerType.StoreApp && !x.IsProtected)
                .ToList();
            if (storeEntries.Count == 0) return true;

            using var dialog = new StoreAppRemovalDialog(storeEntries);
            if (dialog.ShowDialog(owner) != DialogResult.OK) return false;

            var scope = dialog.SelectedScope;
            foreach (var entry in storeEntries)
                StoreAppFactory.SetRemovalScope(entry, scope, dialog.Deprovision);
            return true;
        }
    }
}
