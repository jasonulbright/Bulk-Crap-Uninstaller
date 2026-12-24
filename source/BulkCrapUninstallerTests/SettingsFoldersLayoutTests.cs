using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class SettingsFoldersLayoutTests
    {
        private static void RunOnStaThread(Action action)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    action();
                }
                catch (Exception e)
                {
                    failure = e;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (failure != null)
                Assert.Fail(failure.ToString());
        }

        /// <summary>
        ///     The scale steps stand for 100%, 125%, 150% and 200% display scaling: the controls and the font grow together.
        /// </summary>
        [DataTestMethod]
        [DataRow(1.0f, false)]
        [DataRow(1.25f, false)]
        [DataRow(1.5f, false)]
        [DataRow(1.0f, true)]
        [DataRow(1.25f, true)]
        [DataRow(1.5f, true)]
        public void FoldersTab_ProgramFoldersBox_StaysUsable(float scale, bool longLabels)
        {
            RunOnStaThread(() =>
            {
                using var window = new SettingsWindow();
                var tabPage = window.Controls.Find("tabPageFolders", true).OfType<TabPage>().Single();
                var programFolders = window.Controls.Find("textBoxProgramFolders", true).OfType<TextBox>().Single();
                var label = window.Controls.Find("labelExcludedFolders", true).OfType<Label>().Single();
                var programLabel = window.Controls.Find("labelProgramFolders", true).OfType<Label>().Single();

                if (longLabels)
                {
                    label.Text = string.Join(" ", Enumerable.Repeat("Folders that are never searched for programs.", 6));
                    programLabel.Text = string.Join(" ", Enumerable.Repeat("Folders that are searched for programs.", 6));
                }

                if (scale != 1.0f)
                    window.Scale(new SizeF(scale, scale));

                window.CreateControl();
                window.PerformLayout();
                tabPage.PerformLayout();

                Assert.IsTrue(tabPage.AutoScroll, "The tab scrolls if the content does not fit");
                Assert.IsGreaterThanOrEqualTo(programFolders.Font.Height * 5, programFolders.Height,
                    $"{programFolders.Bounds} tab {tabPage.ClientSize} min {tabPage.AutoScrollMinSize}");
            });
        }
    }
}
