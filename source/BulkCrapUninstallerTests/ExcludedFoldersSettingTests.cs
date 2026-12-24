using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Functions.Tools;
using BulkCrapUninstaller.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ExcludedFoldersSettingTests
    {
        [TestMethod]
        public void ParseFolderList_TrimsQuotesAndBlankLines()
        {
            var result = SettingTools.ParseFolderList("  D:\\Music \r\n\r\n\"E:\\Old Files\"\n   \n\"\"\r\nF:\\");

            CollectionAssert.AreEqual(new[] { "D:\\Music", "E:\\Old Files", "F:\\" }, result);
        }

        [TestMethod]
        public void ParseFolderList_EmptyValue_ReturnsEmptyList()
        {
            Assert.IsEmpty(SettingTools.ParseFolderList(null));
            Assert.IsEmpty(SettingTools.ParseFolderList(string.Empty));
            Assert.IsEmpty(SettingTools.ParseFolderList(" \r\n "));
        }

        [TestMethod]
        public void FoldersExcludedDirs_DefaultIsEmpty()
        {
            var property = typeof(Settings).GetProperty(nameof(Settings.FoldersExcludedDirs));
            Assert.IsNotNull(property);

            var defaultValue = property.GetCustomAttributes(typeof(System.Configuration.DefaultSettingValueAttribute), false)
                .Cast<System.Configuration.DefaultSettingValueAttribute>().Single();
            Assert.AreEqual(string.Empty, defaultValue.Value);
        }

        [TestMethod]
        public void SettingsWindow_FoldersTab_ShowsExcludedFoldersBelowProgramFolders()
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    using var window = new SettingsWindow();

                    var excluded = window.Controls.Find("textBoxExcludedFolders", true).OfType<TextBox>().Single();
                    var label = window.Controls.Find("labelExcludedFolders", true).OfType<Label>().Single();
                    var programFolders = window.Controls.Find("textBoxProgramFolders", true).OfType<TextBox>().Single();

                    Assert.AreSame(programFolders.Parent, excluded.Parent);
                    Assert.AreSame(programFolders.Parent, label.Parent);
                    Assert.IsTrue(excluded.Multiline);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(label.Text));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(excluded.AccessibleName));

                    // Top to bottom: program folders, label, excluded folders. No control covers another one.
                    Assert.IsTrue(programFolders.Bottom <= label.Top, $"{programFolders.Bounds} {label.Bounds}");
                    Assert.IsTrue(label.Bottom <= excluded.Top, $"{label.Bounds} {excluded.Bounds}");
                    Assert.IsTrue(excluded.Bottom <= excluded.Parent.ClientSize.Height, $"{excluded.Bounds} {excluded.Parent.ClientSize}");
                    Assert.IsTrue(programFolders.Height >= programFolders.Font.Height * 3, $"{programFolders.Bounds}");
                    Assert.IsTrue(excluded.Height >= excluded.Font.Height * 3, $"{excluded.Bounds}");
                    Assert.IsTrue(programFolders.TabIndex < excluded.TabIndex);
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
    }
}
