using System;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using BrightIdeasSoftware;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Functions.ApplicationList;
using BulkCrapUninstaller.Properties;
using Klocman.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Lists;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class StoreAppDisplayTests
    {
        private const string Me = "S-1-5-21-1000-1000-1000-1001";
        private const string Other = "S-1-5-21-1000-1000-1000-1002";
        private const string Third = "S-1-5-21-1000-1000-1000-1003";

        private static PackageRecord Package(params PackageUser[] users) => new()
        {
            FullName = "Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe",
            FamilyName = "Contoso.Notes_8wekyb3d8bbwe",
            Users = users
        };

        private static PackageUser Installed(string sid) => new(sid, "Installed");

        [TestMethod]
        public void GetScopeText_OnlyTheCurrentUser()
        {
            Assert.AreEqual("This user", StoreAppDisplay.GetScopeText(Package(Installed(Me)), Me));
        }

        [TestMethod]
        public void GetScopeText_CurrentUserAndOthers_CountsTheOthers()
        {
            var package = Package(Installed(Me), Installed(Other), Installed(Third), Installed(Other));

            Assert.AreEqual("This user and 2 more", StoreAppDisplay.GetScopeText(package, Me.ToLowerInvariant()));
        }

        [TestMethod]
        public void GetScopeText_OnlyOtherUsers()
        {
            Assert.AreEqual("Other users (2)", StoreAppDisplay.GetScopeText(Package(Installed(Other), Installed(Third)), Me));
        }

        [TestMethod]
        public void GetScopeText_StagedOnly_IsNotInstalledForAnyUser()
        {
            var package = Package(new PackageUser("S-1-5-18", "Staged"), new PackageUser(Me, "Staged"));

            Assert.AreEqual("Not installed for any user (staged)", StoreAppDisplay.GetScopeText(package, Me));
        }

        [TestMethod]
        public void GetScopeText_StagedForTheCurrentUser_DoesNotCountAsInstalled()
        {
            var package = Package(new PackageUser(Me, "Staged"), Installed(Other));

            Assert.AreEqual("Other users (1)", StoreAppDisplay.GetScopeText(package, Me));
        }

        [TestMethod]
        public void GetScopeText_Provisioned_AddsNewUsers()
        {
            var package = Package(Installed(Me)) with { IsProvisioned = true };

            Assert.AreEqual("This user, and new users", StoreAppDisplay.GetScopeText(package, Me));
        }

        [TestMethod]
        public void GetScopeText_UnknownUsers_IsEmpty()
        {
            Assert.AreEqual(string.Empty, StoreAppDisplay.GetScopeText(Package(), Me));
            Assert.AreEqual(string.Empty, StoreAppDisplay.GetScopeText(Package() with { IsProvisioned = true }, Me));
            Assert.AreEqual(string.Empty, StoreAppDisplay.GetScopeText(Package() with { Users = null }, Me));
            Assert.AreEqual(string.Empty, StoreAppDisplay.GetScopeText(null, Me));
        }

        [TestMethod]
        public void GetScopeText_UnknownCurrentUser_ListsTheUsersAsOthers()
        {
            Assert.AreEqual("Other users (1)", StoreAppDisplay.GetScopeText(Package(Installed(Me)), null));
        }

        [TestMethod]
        [DataRow(PackageKind.Main, "App")]
        [DataRow(PackageKind.Framework, "Framework")]
        [DataRow(PackageKind.Resource, "Resource package")]
        [DataRow(PackageKind.Optional, "Optional package")]
        [DataRow(PackageKind.Bundle, "Bundle")]
        public void GetPackageTypeText_NamesEveryKind(PackageKind kind, string expected)
        {
            Assert.AreEqual(expected, StoreAppDisplay.GetPackageTypeText(Package() with { Kind = kind }));
        }

        [TestMethod]
        public void GetPackageTypeText_DevelopmentModeAndNull()
        {
            Assert.AreEqual("App (development mode)", StoreAppDisplay.GetPackageTypeText(Package() with { IsDevelopmentMode = true }));
            Assert.AreEqual(string.Empty, StoreAppDisplay.GetPackageTypeText(null));
        }

        [TestMethod]
        public void GetDataFolder_IsTheFamilyFolderInsidePackages()
        {
            Assert.AreEqual(@"C:\Users\a\AppData\Local\Packages\Contoso.Notes_8wekyb3d8bbwe",
                StoreAppDisplay.GetDataFolder(Package(), @"C:\Users\a\AppData\Local"));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("  ")]
        [DataRow("..")]
        [DataRow(".")]
        [DataRow(@"..\..\Windows")]
        [DataRow("a/b")]
        [DataRow(@"C:\Windows")]
        [DataRow("a:b")]
        public void GetDataFolder_FamilyNameThatIsNotAFolderName_IsRefused(string family)
        {
            Assert.IsNull(StoreAppDisplay.GetDataFolder(Package() with { FamilyName = family }, @"C:\Users\a\AppData\Local"));
        }

        [TestMethod]
        public void GetDataFolder_WithoutLocalApplicationData_IsNull()
        {
            Assert.IsNull(StoreAppDisplay.GetDataFolder(Package(), null));
            Assert.IsNull(StoreAppDisplay.GetDataFolder(Package(), ""));
            Assert.IsNull(StoreAppDisplay.GetDataFolder(null, @"C:\x"));
        }

        [TestMethod]
        public void DataSizeGenerator_MeasuresTheDataFolderOfTheFamily()
        {
            var root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "gui", Guid.NewGuid().ToString("N"));
            try
            {
                var state = Path.Combine(root, "Packages", "Contoso.Notes_8wekyb3d8bbwe", "LocalState");
                Directory.CreateDirectory(state);
                File.WriteAllBytes(Path.Combine(state, "notes.db"), new byte[5 * 1024]);
                File.WriteAllBytes(Path.Combine(state, "..", "settings.dat"), new byte[3 * 1024]);
                // Data of another family must not be counted
                var otherFamily = Path.Combine(root, "Packages", "Fabrikam.Game_abc123def456");
                Directory.CreateDirectory(otherFamily);
                File.WriteAllBytes(Path.Combine(otherFamily, "big.bin"), new byte[64 * 1024]);

                var generator = new StoreAppDataSizeGenerator(() => root, DirectorySizeTools.GetDirectorySizeInBytes);
                var entry = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.StoreApp, StorePackage = Package() };

                generator.AddMissingInformation(entry);

                Assert.AreEqual(8, entry.StoreAppDataSize.GetKbSize());
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void DataSizeGenerator_LeavesTheSizeEmpty_WhenThereIsNothingToMeasure()
        {
            var measured = 0;
            var generator = new StoreAppDataSizeGenerator(
                () => Path.Combine(Path.GetTempPath(), "bcu-fixtures", "gui", "missing-" + Guid.NewGuid().ToString("N")),
                _ => { measured++; return 4096; });

            var noFolder = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.StoreApp, StorePackage = Package() };
            var notAStoreApp = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.Nsis, StorePackage = Package() };
            var noPackage = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.StoreApp };
            foreach (var entry in new[] { noFolder, notAStoreApp, noPackage })
            {
                generator.AddMissingInformation(entry);
                Assert.AreEqual(FileSize.Empty, entry.StoreAppDataSize);
            }
            Assert.AreEqual(0, measured);
        }

        [TestMethod]
        public void DataSizeGenerator_SizeErrors_AreNotFatal()
        {
            var root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "gui", Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "Packages", "Contoso.Notes_8wekyb3d8bbwe"));
                var generator = new StoreAppDataSizeGenerator(() => root, _ => throw new UnauthorizedAccessException());
                var entry = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.StoreApp, StorePackage = Package() };

                generator.AddMissingInformation(entry);

                Assert.AreEqual(FileSize.Empty, entry.StoreAppDataSize);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void Entry_StoreProperties_AreEmptyForOtherEntries()
        {
            var entry = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.Nsis };

            Assert.AreEqual(string.Empty, entry.StoreAppScope);
            Assert.AreEqual(string.Empty, entry.StoreAppPackageType);
            Assert.AreEqual(string.Empty, entry.StoreAppFamilyName);
            Assert.AreEqual(FileSize.Empty, entry.StoreAppDataSize);
        }

        [TestMethod]
        public void Entry_StoreProperties_ComeFromThePackage()
        {
            var fixture = PackageFixture.Load();
            var framework = new ApplicationUninstallerEntry { StorePackage = fixture.Get("Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe") };
            var staged = new ApplicationUninstallerEntry { StorePackage = fixture.Get("Contoso.Notes_2.0.0.0_x64__8wekyb3d8bbwe") };

            Assert.AreEqual("Framework", framework.StoreAppPackageType);
            Assert.AreEqual(framework.StorePackage.FamilyName, framework.StoreAppFamilyName);
            Assert.AreEqual("Not installed for any user (staged)", staged.StoreAppScope);
        }

        [TestMethod]
        public void Filters_CanCompareTheStoreFields()
        {
            var targets = ComparisonTargetInfo.ComparisonTargets.ToDictionary(x => x.Id, x => x.DisplayName);

            Assert.AreEqual("Store app scope", targets[nameof(ApplicationUninstallerEntry.StoreAppScope)]);
            Assert.AreEqual("Store package type", targets[nameof(ApplicationUninstallerEntry.StoreAppPackageType)]);
            Assert.AreEqual("Store package family", targets[nameof(ApplicationUninstallerEntry.StoreAppFamilyName)]);
        }

        [TestMethod]
        public void Columns_AreAppendedHiddenAndNamed()
        {
            using var list = new ObjectListView();
            list.AllColumns.Add(new OLVColumn { Text = "Name" });

            var columns = StoreAppListColumns.Add(list);

            Assert.HasCount(5, list.AllColumns);
            Assert.AreEqual("Name", list.AllColumns[0].Text);
            CollectionAssert.AreEqual(
                new[] { "Store app scope", "Store package type", "Store app data size (this user)", "Store package family" },
                columns.Select(x => x.Text).ToArray());
            Assert.IsTrue(columns.All(x => !x.IsVisible));
            Assert.IsEmpty(list.Columns);
        }

        [TestMethod]
        public void Columns_ShowThePackageDetails()
        {
            using var list = new ObjectListView();
            var columns = StoreAppListColumns.Add(list);
            var package = PackageFixture.Load().Get("Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe");
            var entry = new ApplicationUninstallerEntry
            {
                UninstallerKind = UninstallerType.StoreApp,
                StorePackage = package,
                StoreAppDataSize = FileSize.FromKilobytes(2048)
            };
            var other = new ApplicationUninstallerEntry();

            Assert.AreEqual("Framework", columns[1].GetValue(entry));
            Assert.AreEqual(2048L, columns[2].GetValue(entry));
            Assert.AreEqual(new FileSize(2048).ToString(), columns[2].GetStringValue(entry));
            Assert.AreEqual(package.FamilyName, columns[3].GetValue(entry));
            // Both versions of an app are in the same group of the family column
            Assert.AreEqual(columns[3].GetGroupKey(entry), columns[3].GetGroupKey(new ApplicationUninstallerEntry { StorePackage = package with { Version = "0.9.0.0" } }));

            Assert.AreEqual(string.Empty, columns[0].GetValue(other));
            Assert.AreEqual(string.Empty, columns[2].GetStringValue(other));
            Assert.AreEqual(string.Empty, columns[3].GetValue(other));
        }

        [TestMethod]
        public void ScanNotice_IsHiddenUntilThereIsAMessage()
        {
            using var strip = new StatusStrip { Width = 2000 };
            strip.Items.Add(new ToolStripStatusLabel("Ready"));
            strip.Items.Add(new ToolStripStatusLabel("Size"));

            var notice = new StoreScanNotice(strip);

            Assert.AreSame(notice.Label, strip.Items[1]);
            Assert.IsTrue(strip.ShowItemToolTips);
            Assert.IsFalse(notice.Label.Available);
            Assert.IsFalse(string.IsNullOrWhiteSpace(notice.Label.AccessibleName));

            notice.Update([]);
            Assert.IsFalse(notice.Label.Available);

            notice.Update(["The scan of Store apps did not finish in time."]);
            Assert.IsTrue(notice.Label.Available);
            Assert.AreEqual("Scan notice: The scan of Store apps did not finish in time.", notice.Label.Text);
            Assert.AreEqual("The scan of Store apps did not finish in time.", notice.Label.ToolTipText);
            Assert.AreEqual(notice.Label.ToolTipText, notice.Label.AccessibleDescription);

            notice.Update(null);
            Assert.IsFalse(notice.Label.Available);
            Assert.AreEqual(string.Empty, notice.Label.Text);
        }

        [TestMethod]
        public void ScanNotice_SeveralMessages_ShowsTheCountAndKeepsTheFullText()
        {
            using var strip = new StatusStrip();
            var notice = new StoreScanNotice(strip);

            notice.Update(["First problem", " ", "Second problem", "First problem"]);

            Assert.AreEqual("Scan: 2 notices", notice.Label.Text);
            Assert.AreEqual("First problem" + Environment.NewLine + "Second problem", notice.Label.ToolTipText);
        }

        [TestMethod]
        public void ScanNotice_MenuItem_GivesKeyboardAccessToTheFullText()
        {
            using var strip = new StatusStrip();
            using var menu = new ToolStripMenuItem("View");
            menu.DropDownItems.Add(new ToolStripMenuItem("Existing"));

            var notice = new StoreScanNotice(strip, menu);

            Assert.AreSame(notice.MenuItem, menu.DropDownItems[menu.DropDownItems.Count - 1]);
            Assert.IsFalse(string.IsNullOrWhiteSpace(notice.MenuItem.Text));
            Assert.IsFalse(notice.MenuItem.Available);

            notice.Update(["First problem", "Second problem"]);
            Assert.IsTrue(notice.MenuItem.Available);

            notice.Update([]);
            Assert.IsFalse(notice.MenuItem.Available);
            // Nothing to show, so no window opens
            notice.ShowMessages();
            Assert.IsEmpty(Application.OpenForms.Cast<Form>().Where(x => x.Text == "Scan notices").ToList());
        }

        [TestMethod]
        public void ScanNotice_MessageWindow_HoldsEveryMessageInAReadOnlyTextBox()
        {
            using var window = StoreScanNotice.CreateMessageWindow(["First problem", "Second problem"]);

            var textBox = (TextBox)window.Controls.Cast<Control>().Single();
            Assert.IsTrue(textBox.ReadOnly);
            Assert.IsTrue(textBox.TabStop);
            Assert.IsTrue(textBox.Multiline);
            StringAssert.Contains(textBox.Text, "First problem");
            StringAssert.Contains(textBox.Text, "Second problem");
            Assert.IsFalse(string.IsNullOrWhiteSpace(textBox.AccessibleName));
            Assert.AreEqual("Scan notices", window.Text);
            Assert.IsFalse(window.Modal);
        }

        [TestMethod]
        public void ScanNotice_MessageWindowAndRefresh_UseTheSameFormat()
        {
            string[] messages = ["First problem", "Second problem"];
            using var window = StoreScanNotice.CreateMessageWindow(messages);

            Assert.AreEqual(StoreScanNotice.FormatWindowText(messages), window.Controls[0].Text);
            Assert.AreEqual("First problem" + Environment.NewLine + Environment.NewLine + "Second problem",
                StoreScanNotice.FormatWindowText(messages));
        }

        [TestMethod]
        public void DataSize_CopiedFromAnEarlierScan_IsMeasuredAgain()
        {
            var root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "gui", Guid.NewGuid().ToString("N"));
            try
            {
                var data = Path.Combine(root, "Packages", "Contoso.Notes_8wekyb3d8bbwe");
                Directory.CreateDirectory(data);
                File.WriteAllBytes(Path.Combine(data, "notes.db"), new byte[4 * 1024]);
                var generator = new StoreAppDataSizeGenerator(() => root, DirectorySizeTools.GetDirectorySizeInBytes);

                var manager = new InfoAdderManager();
                var earlier = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.StoreApp, StorePackage = Package() };
                generator.AddMissingInformation(earlier);
                Assert.AreEqual(4, earlier.StoreAppDataSize.GetKbSize());

                // The next scan in the same session takes missing values from the earlier entry
                File.WriteAllBytes(Path.Combine(data, "more.db"), new byte[6 * 1024]);
                var current = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.StoreApp, StorePackage = Package() };
                manager.CopyMissingInformation(current, earlier);
                Assert.AreEqual(4, current.StoreAppDataSize.GetKbSize());

                Assert.IsTrue(generator.AlwaysRun);
                generator.AddMissingInformation(current);
                Assert.AreEqual(10, current.StoreAppDataSize.GetKbSize());

                // The data folder is gone: the old size must not stay
                Directory.Delete(data, true);
                generator.AddMissingInformation(current);
                Assert.AreEqual(FileSize.Empty, current.StoreAppDataSize);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void DataSize_IsNotWrittenToTheCache()
        {
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = "Contoso Notes",
                UninstallerKind = UninstallerType.StoreApp,
                StoreAppDataSize = FileSize.FromKilobytes(2048)
            };

            using var writer = new StringWriter();
            new System.Xml.Serialization.XmlSerializer(typeof(ApplicationUninstallerEntry)).Serialize(writer, entry);

            Assert.DoesNotContain("StoreAppDataSize", writer.ToString());
            StringAssert.Contains(writer.ToString(), "Contoso Notes");
        }

        [TestMethod]
        public void ScanNotice_LongMessage_IsShortenedInTheBarOnly()
        {
            using var strip = new StatusStrip();
            var notice = new StoreScanNotice(strip);
            var message = "Administrator rights are needed to list the Store apps of all users. " + new string('x', 200);

            notice.Update([message]);

            Assert.IsTrue(notice.Label.Text.EndsWith("...", StringComparison.Ordinal));
            Assert.IsLessThanOrEqualTo("Scan notice: ".Length + StoreScanNotice.MaximumTextLength, notice.Label.Text.Length);
            Assert.AreEqual(message, notice.Label.ToolTipText);
        }

        [TestMethod]
        public void Settings_Defaults_MatchTheScanDefaults()
        {
            Assert.AreEqual("True", DefaultOf(nameof(Settings.ScanStoreAppsAllUsers)));
            Assert.AreEqual("False", DefaultOf(nameof(Settings.ScanStoreAppComponents)));
        }

        [TestMethod]
        public void SettingsWindow_HasTheStoreAppOptionsBelowTheStoreAppsCheckBox()
        {
            using var window = new SettingsWindow();
            var group = window.StoreAppsCheckBox.Parent;
            var before = group.Controls.Count;

            window.CreateStoreAppSettings();
            window.CreateStoreAppSettings();

            Assert.AreEqual(before + 3, group.Controls.Count);
            // A higher child index is higher on the screen
            var storeApps = group.Controls.GetChildIndex(window.StoreAppsCheckBox);
            Assert.AreEqual(storeApps - 1, group.Controls.GetChildIndex(window.checkBoxScanStoreAppsAllUsers));
            Assert.AreEqual(storeApps - 2, group.Controls.GetChildIndex(window.checkBoxScanStoreAppComponents));
            Assert.AreEqual(storeApps - 3, group.Controls.GetChildIndex(window.labelScanStoreAppsInfo));

            Assert.IsFalse(string.IsNullOrWhiteSpace(window.checkBoxScanStoreAppsAllUsers.Text));
            Assert.IsFalse(string.IsNullOrWhiteSpace(window.checkBoxScanStoreAppComponents.Text));
            Assert.AreEqual(window.labelScanStoreAppsInfo.Text, window.checkBoxScanStoreAppsAllUsers.AccessibleDescription);

            // The keyboard order follows the screen order and has no duplicates
            var tabOrder = group.Controls.Cast<Control>().Reverse().Select(x => x.TabIndex).ToArray();
            CollectionAssert.AreEqual(Enumerable.Range(0, tabOrder.Length).ToArray(), tabOrder);
        }

        private static string DefaultOf(string settingName)
        {
            var attribute = (DefaultSettingValueAttribute)typeof(Settings).GetProperty(settingName)!
                .GetCustomAttributes(typeof(DefaultSettingValueAttribute), false).Single();
            return attribute.Value;
        }
    }
}
