using System.Configuration;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using BrightIdeasSoftware;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Functions.ApplicationList;
using BulkCrapUninstaller.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Lists;

namespace BulkCrapUninstallerTests.Winget
{
    [TestClass]
    public class WingetDisplayTests
    {
        private static ApplicationUninstallerEntry MatchedEntry() => new()
        {
            RawDisplayName = "Git",
            WingetProductCode = "git.git_microsoft.winget.source_8wekyb3d8bbwe",
            WingetId = "Git.Git",
            WingetSource = "winget",
            WingetAvailableVersion = "2.99.1"
        };

        [TestMethod]
        public void Add_AppendsHiddenColumnsWithNames()
        {
            using var list = new ObjectListView();
            list.AllColumns.Add(new OLVColumn { Text = "Name" });

            var columns = WingetListColumns.Add(list);

            Assert.HasCount(3, columns);
            Assert.HasCount(4, list.AllColumns);
            Assert.AreEqual("Name", list.AllColumns[0].Text);
            CollectionAssert.AreEqual(new[] { "Winget ID", "Winget available version", "Winget source" },
                columns.Select(x => x.Text).ToArray());
            Assert.IsTrue(columns.All(x => !x.IsVisible));
            Assert.IsEmpty(list.Columns);
        }

        [TestMethod]
        public void Columns_ShowTheWingetDataOfAnEntry()
        {
            using var list = new ObjectListView();
            var columns = WingetListColumns.Add(list);
            var entry = MatchedEntry();

            CollectionAssert.AreEqual(new object[] { "Git.Git", "2.99.1", "winget" },
                columns.Select(x => x.GetValue(entry)).ToArray());
        }

        [TestMethod]
        public void Columns_AreEmptyForAnEntryWithoutWingetData()
        {
            using var list = new ObjectListView();
            var columns = WingetListColumns.Add(list);

            Assert.IsTrue(columns.All(x => (string)x.GetValue(new ApplicationUninstallerEntry()) == string.Empty));
            Assert.IsTrue(columns.All(x => (string)x.GetValue("not an entry") == string.Empty));
        }

        [TestMethod]
        public void RestoreState_SavedBeforeTheColumnsExisted_KeepsTheOldLayoutAndHidesTheNewColumns()
        {
            byte[] oldState;
            using (var oldList = new ObjectListView())
            {
                oldList.AllColumns.Add(new OLVColumn { Text = "Name", Width = 321 });
                oldList.AllColumns.Add(new OLVColumn { Text = "Publisher", Width = 123, IsVisible = false });
                oldList.RebuildColumns();
                oldState = oldList.SaveState();
            }

            using var list = new ObjectListView();
            list.AllColumns.Add(new OLVColumn { Text = "Name", Width = 50 });
            list.AllColumns.Add(new OLVColumn { Text = "Publisher", Width = 50 });
            var added = WingetListColumns.Add(list);
            list.RebuildColumns();

            Assert.IsTrue(list.RestoreState(oldState));

            Assert.AreEqual(321, list.AllColumns[0].Width);
            Assert.IsTrue(list.AllColumns[0].IsVisible);
            Assert.AreEqual(123, list.AllColumns[1].Width);
            Assert.IsFalse(list.AllColumns[1].IsVisible);
            Assert.IsTrue(added.All(x => !x.IsVisible));
            Assert.HasCount(1, list.Columns);
        }

        [TestMethod]
        public void RestoreState_WithMoreColumnsThanTheList_IsRejected()
        {
            byte[] state;
            using (var bigList = new ObjectListView())
            {
                bigList.AllColumns.Add(new OLVColumn { Text = "Name", Width = 321 });
                bigList.AllColumns.Add(new OLVColumn { Text = "Publisher", Width = 123 });
                bigList.RebuildColumns();
                state = bigList.SaveState();
            }

            using var list = new ObjectListView();
            list.AllColumns.Add(new OLVColumn { Text = "Name", Width = 50 });
            list.RebuildColumns();

            Assert.IsFalse(list.RestoreState(state));
            Assert.AreEqual(50, list.AllColumns[0].Width);
        }

        [TestMethod]
        public void RestoreState_WithTheSameColumns_StillWorks()
        {
            using var list = new ObjectListView();
            list.AllColumns.Add(new OLVColumn { Text = "Name", Width = 321 });
            var added = WingetListColumns.Add(list);
            added[0].IsVisible = true;
            added[0].Width = 77;
            list.RebuildColumns();
            var state = list.SaveState();

            using var other = new ObjectListView();
            other.AllColumns.Add(new OLVColumn { Text = "Name", Width = 50 });
            var otherAdded = WingetListColumns.Add(other);
            other.RebuildColumns();

            Assert.IsTrue(other.RestoreState(state));
            Assert.IsTrue(otherAdded[0].IsVisible);
            Assert.AreEqual(77, otherAdded[0].Width);
            Assert.IsFalse(otherAdded[1].IsVisible);
        }

        [TestMethod]
        public void JsonExport_HasTheWingetFields()
        {
            var json = ApplicationEntrySerializer.SerializeApplicationEntriesToJson([MatchedEntry(), new ApplicationUninstallerEntry()]);

            using var document = JsonDocument.Parse(json);
            var matched = document.RootElement[0];
            Assert.AreEqual("git.git_microsoft.winget.source_8wekyb3d8bbwe", matched.GetProperty("WingetProductCode").GetString());
            Assert.AreEqual("Git.Git", matched.GetProperty("WingetId").GetString());
            Assert.AreEqual("winget", matched.GetProperty("WingetSource").GetString());
            Assert.AreEqual("2.99.1", matched.GetProperty("WingetAvailableVersion").GetString());

            var other = document.RootElement[1];
            Assert.AreEqual(JsonValueKind.Null, other.GetProperty("WingetId").ValueKind);
        }

        [TestMethod]
        public void XmlExport_HasTheWingetFields()
        {
            var xml = ApplicationEntrySerializer.SerializeApplicationEntriesToXml([MatchedEntry()]);

            StringAssert.Contains(xml, "<WingetId>Git.Git</WingetId>");
            StringAssert.Contains(xml, "<WingetSource>winget</WingetSource>");
            StringAssert.Contains(xml, "<WingetAvailableVersion>2.99.1</WingetAvailableVersion>");
        }

        [TestMethod]
        public void XmlExport_ToFile_HasTheWingetFields_AndLeavesThemOutWhenUnknown()
        {
            var path = Path.GetTempFileName();
            try
            {
                ApplicationEntrySerializer.SerializeApplicationEntries(path, [MatchedEntry(), new ApplicationUninstallerEntry { RawDisplayName = "Other" }]);
                var xml = File.ReadAllText(path);

                Assert.AreEqual(1, CountOf(xml, "<WingetId>"));
                StringAssert.Contains(xml, "<WingetId>Git.Git</WingetId>");
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestMethod]
        public void Filters_CanCompareTheWingetFields()
        {
            var ids = ComparisonTargetInfo.ComparisonTargets.Select(x => x.Id).ToList();

            CollectionAssert.Contains(ids, nameof(ApplicationUninstallerEntry.WingetId));
            CollectionAssert.Contains(ids, nameof(ApplicationUninstallerEntry.WingetSource));
            CollectionAssert.Contains(ids, nameof(ApplicationUninstallerEntry.WingetAvailableVersion));

            var target = ComparisonTargetInfo.ComparisonTargets.Single(x => x.Id == nameof(ApplicationUninstallerEntry.WingetId));
            Assert.AreEqual("Winget ID", target.DisplayName);
            Assert.AreEqual("Git.Git", target.Getter(MatchedEntry()));
        }

        [TestMethod]
        public void Settings_WingetScanAndSourceAgreements_AreOffByDefault()
        {
            Assert.AreEqual("False", DefaultOf(nameof(Settings.ScanWinget)));
            Assert.AreEqual("False", DefaultOf(nameof(Settings.WingetAcceptSourceAgreements)));
        }

        [TestMethod]
        public void SettingsWindow_HasWingetCheckBoxesWithExplanations()
        {
            using var window = new SettingsWindow();
            window.CreateWingetSettings();
            window.CreateWingetSettings();

            Assert.AreEqual(1, window.DetectionPage.Controls.OfType<GroupBox>().Count(x => x == window.groupBoxWinget));
            // The last child is docked first, so index 0 is the lowest group on the page
            Assert.AreEqual(0, window.DetectionPage.Controls.GetChildIndex(window.groupBoxWinget));

            Assert.IsFalse(window.checkBoxScanWinget.Checked);
            Assert.IsFalse(window.checkBoxWingetAcceptSourceAgreements.Checked);
            Assert.IsFalse(string.IsNullOrWhiteSpace(window.checkBoxScanWinget.Text));
            Assert.IsFalse(string.IsNullOrWhiteSpace(window.checkBoxWingetAcceptSourceAgreements.Text));

            StringAssert.Contains(window.labelWingetAcceptSourceAgreementsInfo.Text, "--accept-source-agreements");
            StringAssert.Contains(window.labelWingetAcceptSourceAgreementsInfo.Text, "Off by default");
            Assert.AreEqual(window.labelWingetAcceptSourceAgreementsInfo.Text, window.checkBoxWingetAcceptSourceAgreements.AccessibleDescription);
            Assert.AreEqual(window.labelScanWingetInfo.Text, window.checkBoxScanWinget.AccessibleDescription);

            // Top to bottom: scan, its text, agreements, its text
            var order = window.groupBoxWinget.Controls.Cast<Control>().Reverse().ToArray();
            CollectionAssert.AreEqual(new Control[]
            {
                window.checkBoxScanWinget, window.labelScanWingetInfo,
                window.checkBoxWingetAcceptSourceAgreements, window.labelWingetAcceptSourceAgreementsInfo
            }, order);
        }

        private static string DefaultOf(string settingName)
        {
            var attribute = (DefaultSettingValueAttribute)typeof(Settings).GetProperty(settingName)!
                .GetCustomAttributes(typeof(DefaultSettingValueAttribute), false).Single();
            return attribute.Value;
        }

        private static int CountOf(string text, string part)
        {
            var count = 0;
            for (var index = text.IndexOf(part, System.StringComparison.Ordinal); index >= 0;
                 index = text.IndexOf(part, index + part.Length, System.StringComparison.Ordinal))
                count++;
            return count;
        }
    }
}
