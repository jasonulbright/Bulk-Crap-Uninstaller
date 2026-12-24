using System.Linq;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class UninstallProgressAutoCloseTests
    {
        private static readonly UninstallStatus[] AllDone = [UninstallStatus.Completed, UninstallStatus.Skipped, UninstallStatus.Invalid, UninstallStatus.Protected];

        [TestMethod]
        public void ShouldAutoClose_OptionOff_ReturnsFalse()
        {
            Assert.IsFalse(UninstallProgressWindow.ShouldAutoClose(false, false, false, AllDone));
        }

        [TestMethod]
        public void ShouldAutoClose_OptionOnAndAllDone_ReturnsTrue()
        {
            Assert.IsTrue(UninstallProgressWindow.ShouldAutoClose(true, false, false, AllDone));
            Assert.IsTrue(UninstallProgressWindow.ShouldAutoClose(true, false, false, []));
        }

        [TestMethod]
        [DataRow(UninstallStatus.Failed)]
        [DataRow(UninstallStatus.Waiting)]
        [DataRow(UninstallStatus.Uninstalling)]
        public void ShouldAutoClose_FailedOrUnfinishedEntry_ReturnsFalse(UninstallStatus status)
        {
            Assert.IsFalse(UninstallProgressWindow.ShouldAutoClose(true, false, false, AllDone.Append(status)));
        }

        [TestMethod]
        public void ShouldAutoClose_Aborted_ReturnsFalse()
        {
            Assert.IsFalse(UninstallProgressWindow.ShouldAutoClose(true, false, true, AllDone));
        }

        [TestMethod]
        public void ShouldAutoClose_SleepWhenDone_ReturnsFalse()
        {
            Assert.IsFalse(UninstallProgressWindow.ShouldAutoClose(true, true, false, AllDone));
        }

        [TestMethod]
        public void AutoCloseCheckBox_HasTextAndIsOffByDefault()
        {
            using var checkBox = UninstallProgressWindow.CreateAutoCloseCheckBox();

            Assert.IsFalse(string.IsNullOrWhiteSpace(checkBox.Text));
            Assert.AreEqual(Localisable.UninstallProgressWindow_AutoClose, checkBox.Text);
            Assert.IsTrue(checkBox.AutoSize);
            Assert.IsFalse(checkBox.Checked);
        }

        [TestMethod]
        public void AutoCloseCheckBox_IsLastInTabOrderOfItsPanel()
        {
            using var panel = new System.Windows.Forms.FlowLayoutPanel();
            using var closeButton = new System.Windows.Forms.Button { TabIndex = 2 };
            using var sleepCheckBox = new System.Windows.Forms.CheckBox { TabIndex = 3 };
            panel.Controls.Add(closeButton);
            panel.Controls.Add(sleepCheckBox);
            using var checkBox = UninstallProgressWindow.CreateAutoCloseCheckBox();

            UninstallProgressWindow.AddAfterExistingControls(panel, checkBox);

            Assert.AreSame(panel, checkBox.Parent);
            Assert.AreEqual(4, checkBox.TabIndex);
            Assert.IsTrue(closeButton.TabIndex < checkBox.TabIndex && sleepCheckBox.TabIndex < checkBox.TabIndex);
        }

        [TestMethod]
        public void UninstallAutoCloseProgress_DefaultIsFalse()
        {
            var property = typeof(Settings).GetProperty(nameof(Settings.UninstallAutoCloseProgress));
            Assert.IsNotNull(property);

            var defaultValue = property.GetCustomAttributes(typeof(System.Configuration.DefaultSettingValueAttribute), false)
                .Cast<System.Configuration.DefaultSettingValueAttribute>().Single();
            Assert.AreEqual("False", defaultValue.Value);
        }
    }
}
