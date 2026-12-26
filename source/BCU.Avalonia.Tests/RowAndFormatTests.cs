using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BCU.AvaloniaUI.Tests
{
    [TestClass]
    public class RowAndFormatTests
    {
        private CultureInfo _culture = CultureInfo.InvariantCulture;
        private CultureInfo _uiCulture = CultureInfo.InvariantCulture;

        [TestInitialize]
        public void SetCulture()
        {
            _culture = CultureInfo.CurrentCulture;
            _uiCulture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        }

        [TestCleanup]
        public void RestoreCulture()
        {
            CultureInfo.CurrentCulture = _culture;
            CultureInfo.CurrentUICulture = _uiCulture;
        }

        [TestMethod]
        [DataRow(0L, "—")]
        [DataRow(-5L, "—")]
        [DataRow(1L, "1 KB")]
        [DataRow(1024L, "1 KB")]
        [DataRow(835584L, "816 KB")]
        [DataRow(5899264L, "5.6 MB")]
        [DataRow(1048576000L, "0.98 GB")]
        [DataRow(4088205312L, "3.81 GB")]
        // The rounding comes first: a size that rounds up to the next unit shows in that unit
        [DataRow(1023487L, "999 KB")]
        [DataRow(1023488L, "1.0 MB")]
        [DataRow(1023999L, "1.0 MB")]
        [DataRow(1024000L, "1.0 MB")]
        [DataRow(1048472000L, "999.9 MB")]
        [DataRow(1048524800L, "0.98 GB")]
        [DataRow(1048575999L, "0.98 GB")]
        [DataRow(1048576001L, "0.98 GB")]
        public void Size_text(long bytes, string expected)
        {
            Assert.AreEqual(expected, DisplayFormat.Size(bytes));
        }

        [TestMethod]
        public void The_accessible_name_of_a_row_leaves_out_the_empty_values()
        {
            var empty = new ApplicationRowViewModel(TestData.App("Git", publisher: "", version: "", sizeBytes: 0));
            Assert.AreEqual("Git, " + empty.CertificateText, empty.AccessibleName);
            Assert.IsFalse(empty.AccessibleName.Contains(Strings.Value_Empty));

            var full = new ApplicationRowViewModel(TestData.App("Git", publisher: "Example", version: "2.1", sizeBytes: 5899264));
            Assert.AreEqual(string.Join(", ", "Git", full.CertificateText, "Example", "2.1", "5.6 MB"), full.AccessibleName);

            var noVersion = new ApplicationRowViewModel(TestData.App("Git", publisher: "Example", version: " ", sizeBytes: 5899264));
            Assert.AreEqual(string.Join(", ", "Git", noVersion.CertificateText, "Example", "5.6 MB"), noVersion.AccessibleName);
        }

        [TestMethod]
        public void Every_certificate_state_has_its_own_text()
        {
            var names = Enum.GetValues<CertificateState>().Select(DisplayFormat.CertificateName).ToList();

            CollectionAssert.AllItemsAreUnique(names);
            Assert.IsTrue(names.All(x => !string.IsNullOrWhiteSpace(x)));
        }

        [TestMethod]
        public void Row_shows_a_mark_for_missing_values()
        {
            var row = new ApplicationRowViewModel(new ApplicationInfo { Name = "Tool" });

            Assert.AreEqual(Strings.Value_Empty, row.Publisher);
            Assert.AreEqual(Strings.Value_Empty, row.Version);
            Assert.AreEqual(Strings.Value_Empty, row.InstallDate);
            Assert.AreEqual(Strings.Value_Empty, row.Size);
            Assert.AreEqual(Strings.Value_Empty, row.InstallLocation);
            Assert.AreEqual(Strings.Details_StartupNone, row.Startup);
            Assert.AreEqual(Strings.Details_QuietNotAvailable, row.QuietMode);
        }

        [TestMethod]
        public void Row_shows_the_values_of_the_application()
        {
            var row = new ApplicationRowViewModel(new ApplicationInfo
            {
                Name = "git",
                Publisher = "Community",
                Version = "2.0",
                InstallDate = new DateTime(2026, 12, 20),
                SizeBytes = 3 * 1024 * 1024,
                Certificate = CertificateState.Unverified,
                QuietUninstallPossible = true,
                StartupEntryCount = 2
            });

            Assert.AreEqual("G", row.Initial);
            Assert.AreEqual("12/20/2026", row.InstallDate);
            Assert.AreEqual("3.0 MB", row.Size);
            Assert.AreEqual(Strings.Certificate_Unverified, row.CertificateText);
            Assert.IsTrue(row.IsUnverified);
            Assert.IsFalse(row.IsVerified || row.IsUnregistered || row.IsStoreApp || row.HasNoCertificate);
            Assert.AreEqual(Strings.Details_QuietSupported, row.QuietMode);
            Assert.AreEqual(string.Format(Strings.Details_StartupCount, 2), row.Startup);
            StringAssert.Contains(row.AccessibleName, Strings.Certificate_Unverified);
        }

        [TestMethod]
        public void Exactly_one_state_flag_is_set_for_each_certificate_state()
        {
            foreach (var state in Enum.GetValues<CertificateState>())
            {
                var row = new ApplicationRowViewModel(new ApplicationInfo { Name = "x", Certificate = state });
                var flags = new[] { row.IsVerified, row.IsUnverified, row.IsUnregistered, row.IsStoreApp, row.HasNoCertificate, row.IsCheckFailed };

                Assert.AreEqual(1, flags.Count(x => x), state.ToString());
            }
        }

        [TestMethod]
        public void Tile_color_is_stable_and_valid()
        {
            var first = new ApplicationRowViewModel(new ApplicationInfo { Name = "Git" }).TileIndex;
            var second = new ApplicationRowViewModel(new ApplicationInfo { Name = "Git" }).TileIndex;
            var empty = new ApplicationRowViewModel(new ApplicationInfo()).TileIndex;

            Assert.AreEqual(first, second);
            Assert.IsTrue(first >= 0 && first < ApplicationRowViewModel.TileCount);
            Assert.IsTrue(empty >= 0 && empty < ApplicationRowViewModel.TileCount);
        }

        [TestMethod]
        public void Checking_a_row_calls_back_once_for_each_change()
        {
            var calls = 0;
            var row = new ApplicationRowViewModel(new ApplicationInfo { Name = "Git" }, _ => calls++);

            row.IsChecked = true;
            row.IsChecked = true;
            row.IsChecked = false;

            Assert.AreEqual(2, calls);
        }

        [TestMethod]
        [DataRow("Git", "G")]
        [DataRow("git", "G")]
        [DataRow("  (R) Tool", "R")]
        [DataRow("Éclair", "É")]
        public void Group_of_a_name_is_its_first_letter(string name, string expected)
        {
            Assert.AreEqual(expected, GroupKey.FromName(name).Title);
        }

        [TestMethod]
        public void Group_of_digits_and_of_names_without_letters()
        {
            Assert.AreEqual(Strings.Group_Digits, GroupKey.FromName("7-Zip").Title);
            Assert.AreEqual(GroupKey.FromName("7-Zip"), GroupKey.FromName("3D Viewer"));
            Assert.AreEqual(Strings.Group_Other, GroupKey.FromName("***").Title);
            Assert.AreEqual(Strings.Group_Other, GroupKey.FromName(string.Empty).Title);
            Assert.AreEqual(Strings.Group_Other, GroupKey.FromName(null).Title);
        }

        [TestMethod]
        public void Groups_sort_other_then_digits_then_letters()
        {
            var sorted = new[] { "b", "A", "9", "*" }.Select(GroupKey.FromName).OrderBy(x => x, GroupKey.Comparer).Select(x => x.Title).ToArray();

            CollectionAssert.AreEqual(new[] { Strings.Group_Other, Strings.Group_Digits, "A", "B" }, sorted);
        }

        [TestMethod]
        public void Engine_state_maps_to_the_certificate_state()
        {
            Assert.AreEqual(CertificateState.StoreApp, EngineApplicationSource.GetCertificateState(UninstallerType.StoreApp, false, true));
            Assert.AreEqual(CertificateState.StoreApp, EngineApplicationSource.GetCertificateState(UninstallerType.StoreApp, true, null));
            Assert.AreEqual(CertificateState.Unregistered, EngineApplicationSource.GetCertificateState(UninstallerType.Nsis, true, true));
            Assert.AreEqual(CertificateState.Verified, EngineApplicationSource.GetCertificateState(UninstallerType.Nsis, false, true));
            Assert.AreEqual(CertificateState.Unverified, EngineApplicationSource.GetCertificateState(UninstallerType.Msiexec, false, false));
            Assert.AreEqual(CertificateState.NoCertificate, EngineApplicationSource.GetCertificateState(UninstallerType.Msiexec, false, null));
        }

        [TestMethod]
        public void Failed_certificate_check_is_not_shown_as_a_missing_certificate()
        {
            Assert.AreEqual(CertificateState.CheckFailed, EngineApplicationSource.GetCertificateState(UninstallerType.Nsis, false, null, true));
            Assert.AreEqual(CertificateState.StoreApp, EngineApplicationSource.GetCertificateState(UninstallerType.StoreApp, false, null, true));
            Assert.AreEqual(CertificateState.Unregistered, EngineApplicationSource.GetCertificateState(UninstallerType.Nsis, true, null, true));

            var row = new ApplicationRowViewModel(new ApplicationInfo { Name = "x", Certificate = CertificateState.CheckFailed });
            Assert.AreEqual(Strings.Certificate_CheckFailed, row.CertificateText);
            Assert.AreNotEqual(Strings.Certificate_NoCertificate, row.CertificateText);
            Assert.IsFalse(row.HasNoCertificate);
        }

        [TestMethod]
        public void Every_string_property_has_a_resource()
        {
            var properties = typeof(Strings)
                .GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(x => x.PropertyType == typeof(string))
                .ToList();

            Assert.IsTrue(properties.Count > 50);
            foreach (var property in properties)
                Assert.IsFalse(string.IsNullOrEmpty((string?)property.GetValue(null)), property.Name);
        }

        [TestMethod]
        public void Every_resource_has_a_string_property()
        {
            var resources = Strings.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
            var names = resources.Cast<System.Collections.DictionaryEntry>().Select(x => (string)x.Key).ToList();

            Assert.IsTrue(names.Count > 50);
            foreach (var name in names)
                Assert.IsNotNull(typeof(Strings).GetProperty(name, BindingFlags.Public | BindingFlags.Static), name);
        }
    }
}
