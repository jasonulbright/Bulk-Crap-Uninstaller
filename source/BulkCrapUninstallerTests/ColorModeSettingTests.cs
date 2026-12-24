using System.Linq;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using Klocman.Localising;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ColorModeSettingTests
    {
        [TestMethod]
        [DataRow(AppColorMode.System, SystemColorMode.System)]
        [DataRow(AppColorMode.Light, SystemColorMode.Classic)]
        [DataRow(AppColorMode.Dark, SystemColorMode.Dark)]
        public void ToSystemColorMode_MapsEachSettingValue(AppColorMode setting, SystemColorMode expected)
        {
            Assert.AreEqual(expected, ColorModeConfigurator.ToSystemColorMode(setting));
        }

        [TestMethod]
        public void ToSystemColorMode_UnknownValueFollowsWindows()
        {
            Assert.AreEqual(SystemColorMode.System, ColorModeConfigurator.ToSystemColorMode((AppColorMode)99));
        }

        [TestMethod]
        [DataRow(99)]
        [DataRow(-1)]
        [DataRow(3)]
        public void SelectColorMode_UnknownValue_ShowsSystem(int value)
        {
            using var comboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (AppColorMode mode in System.Enum.GetValues(typeof(AppColorMode)))
                comboBox.Items.Add(new LocalisedEnumWrapper(mode));
            SettingsWindow.SelectColorMode(comboBox, AppColorMode.Dark);

            SettingsWindow.SelectColorMode(comboBox, (AppColorMode)value);

            Assert.AreEqual(AppColorMode.System, ((LocalisedEnumWrapper)comboBox.SelectedItem!).TargetEnum);
        }

        [TestMethod]
        public void SelectColorMode_UnknownValueOnAnEmptyCombo_ShowsSystem()
        {
            using var comboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (AppColorMode mode in System.Enum.GetValues(typeof(AppColorMode)))
                comboBox.Items.Add(new LocalisedEnumWrapper(mode));
            Assert.IsNull(comboBox.SelectedItem);

            SettingsWindow.SelectColorMode(comboBox, (AppColorMode)99);

            Assert.AreEqual(AppColorMode.System, ((LocalisedEnumWrapper)comboBox.SelectedItem!).TargetEnum);
        }

        [TestMethod]
        [DataRow(AppColorMode.Light)]
        [DataRow(AppColorMode.Dark)]
        public void SelectColorMode_KnownValue_IsSelected(AppColorMode mode)
        {
            using var comboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (AppColorMode value in System.Enum.GetValues(typeof(AppColorMode)))
                comboBox.Items.Add(new LocalisedEnumWrapper(value));

            SettingsWindow.SelectColorMode(comboBox, mode);

            Assert.AreEqual(mode, ((LocalisedEnumWrapper)comboBox.SelectedItem!).TargetEnum);
        }

        [TestMethod]
        public void WindowColorMode_DefaultFollowsWindows()
        {
            var property = typeof(Settings).GetProperty(nameof(Settings.WindowColorMode));
            var attribute = (System.Configuration.DefaultSettingValueAttribute)property!
                .GetCustomAttributes(typeof(System.Configuration.DefaultSettingValueAttribute), false).Single();

            Assert.AreEqual(nameof(AppColorMode.System), attribute.Value);
        }

        [TestMethod]
        public void EveryColorMode_HasLocalisedName()
        {
            foreach (AppColorMode value in System.Enum.GetValues(typeof(AppColorMode)))
            {
                var name = new LocalisedEnumWrapper(value).ToString();
                Assert.IsFalse(string.IsNullOrWhiteSpace(name), value.ToString());
            }
        }

        [TestMethod]
        public void AddColorModeRow_AddsRowBelowTemplateAndGrowsContainer()
        {
            using var container = new GroupBox { AutoSize = true, Dock = DockStyle.Top, Width = 413 };
            using var filler = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
            filler.Controls.Add(new CheckBox { AutoSize = true, Text = "a" });
            using var templateRow = new Panel
            {
                AutoSize = true,
                Dock = DockStyle.Top,
                MinimumSize = new System.Drawing.Size(117, 27),
                Size = new System.Drawing.Size(405, 27)
            };
            using var templateLabel = new Label { AutoSize = true, Dock = DockStyle.Left, Text = "template" };
            using var templateComboBox = new ComboBox { Dock = DockStyle.Right, Size = new System.Drawing.Size(139, 23) };
            templateRow.Controls.Add(templateComboBox);
            templateRow.Controls.Add(templateLabel);
            container.Controls.Add(filler);
            container.Controls.Add(templateRow);
            var heightBefore = container.GetPreferredSize(System.Drawing.Size.Empty).Height;

            var comboBox = SettingsWindow.AddColorModeRow(container, templateRow, templateLabel, templateComboBox);

            var row = comboBox.Parent;
            Assert.AreSame(container, row!.Parent);
            // A lower child index docks later, so the new row is placed below the template row
            Assert.AreEqual(container.Controls.GetChildIndex(templateRow) - 1, container.Controls.GetChildIndex(row));
            Assert.AreEqual(0, container.Controls.GetChildIndex(filler));
            Assert.AreEqual(DockStyle.Top, row.Dock);
            Assert.IsGreaterThanOrEqualTo(heightBefore + templateRow.MinimumSize.Height,
                container.GetPreferredSize(System.Drawing.Size.Empty).Height);

            CollectionAssert.AreEqual(
                new[] { AppColorMode.System, AppColorMode.Light, AppColorMode.Dark },
                comboBox.Items.Cast<LocalisedEnumWrapper>().Select(x => (AppColorMode)x.TargetEnum).ToArray());
            Assert.AreEqual(ComboBoxStyle.DropDownList, comboBox.DropDownStyle);
            Assert.IsFalse(string.IsNullOrWhiteSpace(comboBox.AccessibleName));
            Assert.AreEqual(1, row.Controls.OfType<Label>().Count());
        }
    }
}
