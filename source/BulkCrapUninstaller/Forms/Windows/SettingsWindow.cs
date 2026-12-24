/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using Klocman;
using Klocman.Binding.Settings;
using Klocman.Forms.Tools;
using Klocman.Localising;

namespace BulkCrapUninstaller.Forms
{
    public partial class SettingsWindow : Form
    {
        private readonly SettingBinder<Settings> _settings = Settings.Default.SettingBinder;
        private bool _restartNeeded;
        private ComboBox _comboBoxColorMode;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int OpenedTab { get { return tabControl.SelectedIndex; } set { tabControl.SelectedIndex = value; } }

        private readonly TextBox _textBoxExcludedFolders;

        public SettingsWindow()
        {
            InitializeComponent();

            _textBoxExcludedFolders = AddExcludedFoldersBox();
        }

        /// <summary>
        ///     Add the list of excluded folders below the list of program folders.
        ///     The last added control is docked first, so the text box takes the bottom edge and the label sits above it.
        /// </summary>
        private TextBox AddExcludedFoldersBox()
        {
            var label = new Label
            {
                Name = "labelExcludedFolders",
                Text = Localisable.SettingsWindow_ExcludedFolders,
                AutoSize = true,
                Dock = DockStyle.Bottom,
                MaximumSize = labelProgramFolders.MaximumSize,
                Padding = new Padding(0, 5, 0, 5)
            };
            var textBox = new TextBox
            {
                Name = "textBoxExcludedFolders",
                AccessibleName = Localisable.SettingsWindow_ExcludedFolders,
                Multiline = true,
                AcceptsReturn = true,
                WordWrap = false,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Bottom,
                Height = textBoxProgramFolders.Font.Height * 4 + 8
            };

            groupBoxProgramFolders.SuspendLayout();
            groupBoxProgramFolders.Controls.Add(label);
            groupBoxProgramFolders.Controls.Add(textBox);
            label.TabIndex = textBoxProgramFolders.TabIndex + 1;
            textBox.TabIndex = textBoxProgramFolders.TabIndex + 2;
            groupBoxProgramFolders.ResumeLayout(true);

            // The window has a fixed size. If the labels and the excluded folders box take too much room, for
            // example with a large display scale or a long translation, the tab scrolls instead of squeezing the
            // program folders box.
            tabPageFolders.AutoScroll = true;
            groupBoxProgramFolders.Layout += (_, _) => UpdateFoldersTabMinimumHeight();
            tabPageFolders.FontChanged += (_, _) => UpdateFoldersTabMinimumHeight();
            UpdateFoldersTabMinimumHeight();

            return textBox;
        }

        /// <summary>
        ///     Lines of the program folders box that stay visible before the folders tab starts to scroll.
        /// </summary>
        internal const int MinimumProgramFolderLines = 5;

        private void UpdateFoldersTabMinimumHeight()
        {
            var docked = groupBoxProgramFolders.Controls.Cast<Control>()
                .Where(x => x != textBoxProgramFolders && x.Dock is DockStyle.Top or DockStyle.Bottom)
                .Sum(x => x.Height + x.Margin.Vertical);
            var chrome = groupBoxProgramFolders.Height - groupBoxProgramFolders.DisplayRectangle.Height;
            var minimum = tabPageFolders.Padding.Vertical + chrome + docked +
                          textBoxProgramFolders.Font.Height * MinimumProgramFolderLines + 8;

            if (tabPageFolders.AutoScrollMinSize.Height != minimum)
                tabPageFolders.AutoScrollMinSize = new Size(0, minimum);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (DesignMode) return;

            Icon = Resources.Icon_Logo;

            _settings.BindControl(checkBoxLoud, x => x.MessagesAskRemoveLoudItems, this);
            _settings.BindControl(checkBoxShowAllBadJunk, x => x.MessagesShowAllBadJunk, this);
            _settings.BindControl(checkBoxNeverFeedback, x => x.MiscFeedbackNagNeverShow, this);
            _settings.BindControl(checkBoxUpdateSearch, x => x.MiscCheckForUpdates, this);
            _settings.BindControl(checkBoxSendStats, x => x.MiscSendStatistics, this);
            _settings.BindControl(checkBoxAutoLoad, x => x.MiscAutoLoadDefaultList, this);
            _settings.BindControl(checkBoxRatings, x => x.MiscUserRatings, this);
            _settings.BindControl(checkBoxColorblind, x => x.MiscColorblind, this);
            _settings.BindControl(checkBoxDpiaware, x => x.WindowDpiAware, this);

            _settings.BindControl(checkBoxEnableExternal, x => x.ExternalEnable, this);
            _settings.BindControl(textBoxPreUninstall, x => x.ExternalPreCommands, this);
            _settings.BindControl(textBoxPostUninstall, x => x.ExternalPostCommands, this);

            _settings.BindControl(textBoxProgramFolders, x => x.FoldersCustomProgramDirs, this);
            _settings.BindControl(_textBoxExcludedFolders, x => x.FoldersExcludedDirs, this);
            _settings.BindControl(checkBoxAutoInstallFolderDetect, x => x.FoldersAutoDetect, this);
            _settings.BindControl(checkBoxRemovable, x => x.FoldersScanRemovable, this);
            _settings.Subscribe((x, y) => checkBoxRemovable.Enabled = y.NewValue, x => x.FoldersAutoDetect, this);

            _settings.BindControl(checkBoxChoco, x => x.ScanChocolatey, this);
            _settings.BindControl(checkBoxScoop, x => x.ScanScoop, this);
            SetupWingetSettings();
            _settings.BindControl(checkBoxScanSteam, x => x.ScanSteam, this);
            _settings.BindControl(checkBoxScanStoreApps, x => x.ScanStoreApps, this);
            _settings.BindControl(checkBoxOculus, x => x.ScanOculus, this);
            _settings.BindControl(checkBoxScanWinFeatures, x => x.ScanWinFeatures, this);
            _settings.BindControl(checkBoxScanWinUpdates, x => x.ScanWinUpdates, this);
            SetupStoreAppSettings();

            _settings.BindControl(checkBoxScanDrives, x => x.ScanDrives, this);
            _settings.BindControl(checkBoxScanRegistry, x => x.ScanRegistry, this);
            _settings.BindControl(checkBoxPreDefined, x => x.ScanPreDefined, this);
            SetupWingetUninstallSettings();

            foreach (YesNoAsk value in Enum.GetValues(typeof(YesNoAsk)))
            {
                var wrapper = new LocalisedEnumWrapper(value);
                comboBoxJunk.Items.Add(wrapper);
                comboBoxRestore.Items.Add(wrapper);
            }
            _settings.Subscribe(JunkSettingChanged, x => x.MessagesRemoveJunk, this);
            _settings.Subscribe(RestoreSettingChanged, x => x.MessagesRestorePoints, this);

            foreach (UninstallerListDoubleClickAction value in Enum.GetValues(typeof(UninstallerListDoubleClickAction)))
            {
                var wrapper = new LocalisedEnumWrapper(value);
                comboBoxDoubleClick.Items.Add(wrapper);
            }
            _settings.Subscribe(DoubleClickSettingChanged, x => x.UninstallerListDoubleClickAction, this);

            _comboBoxColorMode = AddColorModeRow(groupBoxMisc, panel5, label3, comboBoxDoubleClick);
            _comboBoxColorMode.SelectedIndexChanged += comboBoxColorMode_SelectedIndexChanged;
            _settings.Subscribe(ColorModeSettingChanged, x => x.WindowColorMode, this);

            comboBoxLanguage.Items.Add(Localisable.DefaultLanguage);
            foreach (var languageCode in CultureConfigurator.SupportedLanguages.OrderBy(x => x.DisplayName))
            {
                comboBoxLanguage.Items.Add(new ComboBoxWrapper<CultureInfo>(languageCode, x => x.DisplayName));
            }
            _settings.Subscribe(LanguageSettingChanged, x => x.Language, this);

            _settings.Subscribe(BackupSettingChanged, x => x.BackupLeftovers, this);
            _settings.BindProperty(directorySelectBoxBackup,
                box => box.DirectoryPath, nameof(directorySelectBoxBackup.DirectoryPathChanged),
                settings => settings.BackupLeftoversDirectory, this);

            EnsureSearchUrlBox();
            ShowStoredSearchUrl(_settings.Settings.MiscSearchEngineUrl);
            _textBoxSearchUrl.TextChanged += (sender, args) =>
                UpdateSearchUrl(_textBoxSearchUrl.Text, x => _settings.Settings.MiscSearchEngineUrl = x);

            _settings.SendUpdates(this);

            _restartNeeded = false;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Close();

            if (_restartNeeded && MessageBoxes.RestartNeededForSettingChangeQuestion())
            {
                EntryPoint.Restart();
            }
        }

        private void checkBoxEnableExternal_CheckedChanged(object sender, EventArgs e)
        {
            splitContainer1.Enabled = checkBoxEnableExternal.Checked;
            //textBoxPreUninstall.Enabled = checkBoxEnableExternal.Checked;
            //textBoxPostUninstall.Enabled = checkBoxEnableExternal.Checked;
        }

        private void comboBoxJunk_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxJunk.SelectedItem is LocalisedEnumWrapper wrapper)
            {
                _settings.Settings.MessagesRemoveJunk = (YesNoAsk)wrapper.TargetEnum;
            }
        }

        private void comboBoxLanguage_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxLanguage.SelectedItem is ComboBoxWrapper<CultureInfo> wrapper)
            {
                _settings.Settings.Language = wrapper.WrappedObject.Name;
                _restartNeeded = true;
            }
            else if (comboBoxLanguage.SelectedItem is string)
            {
                _settings.Settings.Language = string.Empty;
                _restartNeeded = true;
            }
        }

        private void comboBoxRestore_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxRestore.SelectedItem is LocalisedEnumWrapper wrapper)
            {
                _settings.Settings.MessagesRestorePoints = (YesNoAsk)wrapper.TargetEnum;
            }
        }

        private void JunkSettingChanged(object sender, SettingChangedEventArgs<YesNoAsk> args)
        {
            var newSelection =
                comboBoxJunk.Items.Cast<LocalisedEnumWrapper>().FirstOrDefault(x => x.TargetEnum.Equals(args.NewValue));
            if (newSelection == null || newSelection.Equals(comboBoxJunk.SelectedItem))
                return;

            comboBoxJunk.SelectedItem = newSelection;
        }

        private void LanguageSettingChanged(object sender, SettingChangedEventArgs<string> args)
        {
            if (!string.IsNullOrEmpty(args.NewValue))
            {
                var selectedItem = comboBoxLanguage.Items.OfType<ComboBoxWrapper<CultureInfo>>()
                    .FirstOrDefault(x => x.WrappedObject.Name.Equals(args.NewValue));
                if (selectedItem != null)
                {
                    comboBoxLanguage.SelectedItem = selectedItem;
                    return;
                }
            }
            comboBoxLanguage.SelectedIndex = 0;
        }

        private void RestoreSettingChanged(object sender, SettingChangedEventArgs<YesNoAsk> args)
        {
            var newSelection =
                comboBoxRestore.Items.Cast<LocalisedEnumWrapper>()
                    .FirstOrDefault(x => x.TargetEnum.Equals(args.NewValue));
            if (newSelection == null || newSelection.Equals(comboBoxRestore.SelectedItem))
                return;

            comboBoxRestore.SelectedItem = newSelection;
        }

        private void SettingsWindow_FormClosing(object sender, FormClosingEventArgs e)
        {
            _settings.RemoveHandlers(this);
        }

        private void tabControl_SelectedIndexChanged(object sender, EventArgs e)
        {
        }

        private void radioButtonBackup_CheckedChanged(object sender, EventArgs e)
        {
            directorySelectBoxBackup.Enabled = false;

            if (radioButtonBackupAsk.Checked)
                _settings.Settings.BackupLeftovers = YesNoAsk.Ask;
            else if (radioButtonBackupAuto.Checked)
            {
                _settings.Settings.BackupLeftovers = YesNoAsk.Yes;
                directorySelectBoxBackup.Enabled = true;
            }
            else if (radioButtonBackupNever.Checked)
                _settings.Settings.BackupLeftovers = YesNoAsk.No;
            else
                throw new InvalidOperationException();
        }

        private void BackupSettingChanged(object sender, SettingChangedEventArgs<YesNoAsk> args)
        {
            switch (args.NewValue)
            {
                case YesNoAsk.Ask:
                    radioButtonBackupAsk.Checked = true;
                    break;
                case YesNoAsk.Yes:
                    radioButtonBackupAuto.Checked = true;
                    break;
                case YesNoAsk.No:
                    radioButtonBackupNever.Checked = true;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(args), args.NewValue, "Unknown value");
            }
        }

        private void comboBoxDoubleClick_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxDoubleClick.SelectedItem is LocalisedEnumWrapper wrapper)
            {
                _settings.Settings.UninstallerListDoubleClickAction = (UninstallerListDoubleClickAction)wrapper.TargetEnum;
            }
        }

        private void DoubleClickSettingChanged(object sender, SettingChangedEventArgs<UninstallerListDoubleClickAction> args)
        {
            var newSelection = comboBoxDoubleClick.Items.Cast<LocalisedEnumWrapper>().FirstOrDefault(x => x.TargetEnum.Equals(args.NewValue));
            if (newSelection == null || newSelection.Equals(comboBoxDoubleClick.SelectedItem))
                return;

            comboBoxDoubleClick.SelectedItem = newSelection;
        }

        /// <summary>
        /// Add a label and a selection box for the color mode below the template row.
        /// The row copies the layout of the template controls.
        /// </summary>
        internal static ComboBox AddColorModeRow(Control container, Control templateRow, Label templateLabel, ComboBox templateComboBox)
        {
            var label = new Label
            {
                Name = "labelColorMode",
                AutoSize = templateLabel.AutoSize,
                Dock = templateLabel.Dock,
                Margin = templateLabel.Margin,
                Padding = templateLabel.Padding,
                Text = Localisable.SettingsWindow_ColorModeLabel,
                TabIndex = 0
            };

            var comboBox = new ComboBox
            {
                Name = "comboBoxColorMode",
                DropDownStyle = ComboBoxStyle.DropDownList,
                FormattingEnabled = true,
                Dock = templateComboBox.Dock,
                Margin = templateComboBox.Margin,
                Size = templateComboBox.Size,
                AccessibleName = Localisable.SettingsWindow_ColorModeLabel,
                TabIndex = 1
            };
            foreach (AppColorMode value in Enum.GetValues(typeof(AppColorMode)))
                comboBox.Items.Add(new LocalisedEnumWrapper(value));

            var row = new Panel
            {
                Name = "panelColorMode",
                AutoSize = templateRow.AutoSize,
                Dock = templateRow.Dock,
                Margin = templateRow.Margin,
                MinimumSize = templateRow.MinimumSize,
                Padding = templateRow.Padding,
                Size = templateRow.Size,
                TabIndex = templateRow.TabIndex + 1
            };
            row.Controls.Add(comboBox);
            row.Controls.Add(label);

            // Docking runs from the last child to the first, so the new row goes directly before the template row
            container.Controls.Add(row);
            container.Controls.SetChildIndex(row, container.Controls.GetChildIndex(templateRow));

            return comboBox;
        }

        private void comboBoxColorMode_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_showingColorMode) return;

            if (_comboBoxColorMode.SelectedItem is LocalisedEnumWrapper wrapper)
            {
                var newValue = (AppColorMode)wrapper.TargetEnum;
                if (_settings.Settings.WindowColorMode == newValue)
                    return;

                _settings.Settings.WindowColorMode = newValue;
                _restartNeeded = true;
            }
        }

        private bool _showingColorMode;

        private void ColorModeSettingChanged(object sender, SettingChangedEventArgs<AppColorMode> args)
        {
            // Showing a stored value is not a choice of the user, so it is neither written back nor needs a restart
            _showingColorMode = true;
            try
            {
                SelectColorMode(_comboBoxColorMode, args.NewValue);
            }
            finally
            {
                _showingColorMode = false;
            }
        }

        /// <summary>
        ///     Select the entry of the mode. A value that is not a known mode, for example one from a hand-edited
        ///     settings file, is shown as System, which is also what the application uses for it.
        /// </summary>
        internal static void SelectColorMode(ComboBox comboBox, AppColorMode mode)
        {
            if (!Enum.IsDefined(typeof(AppColorMode), mode))
                mode = AppColorMode.System;

            var newSelection = comboBox.Items.Cast<LocalisedEnumWrapper>().FirstOrDefault(x => x.TargetEnum.Equals(mode));
            if (newSelection == null || newSelection.Equals(comboBox.SelectedItem))
                return;

            comboBox.SelectedItem = newSelection;
        }

        private TextBox _textBoxSearchUrl;
        private Label _labelSearchUrlInvalid;

        /// <summary>
        ///     Add the box with the custom search address below the other boxes of the last tab.
        ///     The control at the front is docked last, so it takes the place below the others.
        /// </summary>
        internal void EnsureSearchUrlBox()
        {
            if (_textBoxSearchUrl != null) return;

            _textBoxSearchUrl = new TextBox
            {
                Name = "textBoxSearchUrl",
                AccessibleName = Localisable.SettingsWindow_SearchUrl,
                Dock = DockStyle.Top,
                MaxLength = 2000
            };
            _labelSearchUrlInvalid = new Label
            {
                Name = "labelSearchUrlInvalid",
                Text = Localisable.SettingsWindow_SearchUrlInvalid,
                AutoSize = true,
                Dock = DockStyle.Top,
                Padding = new Padding(0, 3, 0, 0),
                Visible = false
            };
            var groupBox = new GroupBox
            {
                Name = "groupBoxSearchUrl",
                Text = Localisable.SettingsWindow_SearchUrl,
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = groupBox3.Margin,
                Padding = groupBox3.Padding
            };
            // The last added control is docked first, so the text box is above the hint
            groupBox.Controls.Add(_labelSearchUrlInvalid);
            groupBox.Controls.Add(_textBoxSearchUrl);

            tabPageMisc.SuspendLayout();
            tabPageMisc.Controls.Add(groupBox);
            groupBox.BringToFront();
            groupBox.TabIndex = tabPageMisc.Controls.Cast<Control>().Max(x => x.TabIndex) + 1;
            // A larger font or a longer translation can make the boxes higher than the page
            tabPageMisc.AutoScroll = true;
            tabPageMisc.ResumeLayout(true);
        }

        /// <summary>
        ///     Show the stored search address. A stored value that is not a valid address, for example one that
        ///     was edited by hand, gets the same hint as typed input. The stored value is not changed.
        /// </summary>
        internal void ShowStoredSearchUrl(string stored)
        {
            _textBoxSearchUrl.Text = stored ?? string.Empty;
            var trimmed = _textBoxSearchUrl.Text.Trim();
            _labelSearchUrlInvalid.Visible = trimmed.Length > 0 && !Functions.Tools.OnlineSearchTools.IsValidSearchUrl(trimmed);
        }

        /// <summary>
        ///     Store the typed search address if it is empty or a valid web address.
        ///     Otherwise keep the stored address and show the hint below the text box.
        /// </summary>
        /// <returns>True if the address was stored.</returns>
        internal bool UpdateSearchUrl(string text, Action<string> store)
        {
            var trimmed = (text ?? string.Empty).Trim();
            var accepted = trimmed.Length == 0 || Functions.Tools.OnlineSearchTools.IsValidSearchUrl(trimmed);

            if (accepted)
                store(trimmed);

            _labelSearchUrlInvalid.Visible = !accepted;
            return accepted;
        }
    }
}