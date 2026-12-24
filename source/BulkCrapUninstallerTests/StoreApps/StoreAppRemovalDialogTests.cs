using System.Linq;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class StoreAppRemovalDialogTests
    {
        private static readonly PackageFixture Fixture = PackageFixture.Load();

        private static ApplicationUninstallerEntry StoreEntry(string fullName)
        {
            var package = Fixture.Get(fullName);
            var entry = StoreAppFactory.CreateEntry(package, @"C:\BCU\StoreAppHelper.exe", @"C:\Windows", _ => true);
            entry.StorePackage = package;
            return entry;
        }

        private static System.Collections.Generic.IEnumerable<Control> AllControls(Control parent) =>
            parent.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(AllControls(c)));

        [TestMethod]
        public void Dialog_DefaultsToTheCurrentAccountAndListsTheUsers()
        {
            using var dialog = new StoreAppRemovalDialog([StoreEntry("Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe")]);

            Assert.AreEqual(RemovalScope.CurrentUser, dialog.SelectedScope);
            StringAssert.Contains(dialog.AppListText, "Contoso Notes");
            StringAssert.Contains(dialog.AppListText, "S-1-5-21-1000-1000-1000-1001");
            StringAssert.Contains(dialog.AppListText, "S-1-5-21-1000-1000-1000-1002");
        }

        [TestMethod]
        public void Dialog_HasAcceptAndCancelButtonsAndAccessibleNames()
        {
            using var dialog = new StoreAppRemovalDialog([StoreEntry("Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe")]);

            Assert.IsNotNull(dialog.AcceptButton);
            Assert.IsNotNull(dialog.CancelButton);
            Assert.AreEqual(DialogResult.Cancel, ((Button)dialog.CancelButton).DialogResult);
            var radios = AllControls(dialog).OfType<RadioButton>().ToList();
            Assert.AreEqual(2, radios.Count);
            Assert.AreEqual(1, radios.Count(r => r.Checked));
            Assert.IsFalse(string.IsNullOrWhiteSpace(dialog.Text));
        }

        [TestMethod]
        public void Dialog_DeprovisionIsOffAndNeedsAllUsers()
        {
            using var dialog = new StoreAppRemovalDialog([StoreEntry("Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe")]);
            var checkBox = AllControls(dialog).OfType<CheckBox>().Single();
            var allUsers = AllControls(dialog).OfType<RadioButton>().Single(r => !r.Checked);

            Assert.IsFalse(checkBox.Checked);
            Assert.IsFalse(checkBox.Enabled);
            Assert.IsFalse(dialog.Deprovision);

            allUsers.Checked = true;
            Assert.IsTrue(checkBox.Enabled);
            checkBox.Checked = true;
            Assert.IsTrue(dialog.Deprovision);

            AllControls(dialog).OfType<RadioButton>().Single(r => !r.Checked).Checked = true;
            Assert.IsFalse(checkBox.Checked);
            Assert.IsFalse(dialog.Deprovision);
        }

        [TestMethod]
        public void Dialog_HidesDeprovisionWhenNoAppIsProvisioned()
        {
            var entry = StoreEntry("Contoso.Notes_2.0.0.0_x64__8wekyb3d8bbwe");

            using var dialog = new StoreAppRemovalDialog([entry]);

            Assert.IsFalse(AllControls(dialog).OfType<CheckBox>().Single().Visible);
        }

        [TestMethod]
        public void AskAndApply_SkipsTheDialogWhenThereAreNoRemovableStoreApps()
        {
            var other = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.Nsis, UninstallString = "x /u" };
            var protectedStoreEntry = StoreEntry("Microsoft.WindowsStore_22601.1401.5.0_x64__8wekyb3d8bbwe");
            var before = protectedStoreEntry.UninstallString;
            var tasks = new[]
            {
                new BulkUninstallEntry(other, true, UninstallStatus.Waiting),
                new BulkUninstallEntry(protectedStoreEntry, true, UninstallStatus.Protected)
            };

            Assert.IsTrue(StoreAppRemovalDialog.AskAndApply(null, tasks));
            Assert.AreEqual(before, protectedStoreEntry.UninstallString);
        }
    }
}
