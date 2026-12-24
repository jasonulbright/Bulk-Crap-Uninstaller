using System;
using Klocman.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Lists;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class FilterConditionOrderTests
    {
        private static ApplicationUninstallerEntry Entry(string name = "Example", string version = null,
            long sizeKb = 0, DateTime installDate = default)
        {
            return new ApplicationUninstallerEntry
            {
                RawDisplayName = name,
                DisplayVersion = version,
                EstimatedSize = FileSize.FromKilobytes(sizeKb),
                InstallDate = installDate
            };
        }

        private static bool? Test(ApplicationUninstallerEntry entry, ComparisonMethod method, string text, string property)
        {
            return new FilterCondition(text, method, property).TestEntry(entry);
        }

        [TestMethod]
        [DataRow("500 MB", true)]
        [DataRow("500", true)]
        [DataRow("0.5 GB", true)]
        [DataRow("0,5gb", true)]
        [DataRow("600000 KB", true)]
        [DataRow("1 GB", false)]
        [DataRow("700", false)]
        public void GreaterThan_Size_ComparesInUnits(string filterText, bool expected)
        {
            var entry = Entry(sizeKb: 650 * 1024);

            Assert.AreEqual(expected, Test(entry, ComparisonMethod.GreaterThan, filterText, nameof(ApplicationUninstallerEntry.EstimatedSize)));
            Assert.AreEqual(!expected, Test(entry, ComparisonMethod.LessThan, filterText, nameof(ApplicationUninstallerEntry.EstimatedSize)));
        }

        [TestMethod]
        public void Size_UnknownSizeOrBadText_IsUndetermined()
        {
            Assert.IsNull(Test(Entry(), ComparisonMethod.LessThan, "10 MB", nameof(ApplicationUninstallerEntry.EstimatedSize)));
            Assert.IsNull(Test(Entry(sizeKb: 10), ComparisonMethod.LessThan, "big", nameof(ApplicationUninstallerEntry.EstimatedSize)));
            Assert.IsNull(Test(Entry(sizeKb: 10), ComparisonMethod.LessThan, "10 XB", nameof(ApplicationUninstallerEntry.EstimatedSize)));
        }

        [TestMethod]
        public void Date_ComparesByDay()
        {
            var entry = Entry(installDate: new DateTime(2024, 5, 20, 13, 30, 0));
            const string property = nameof(ApplicationUninstallerEntry.InstallDate);

            Assert.IsTrue(Test(entry, ComparisonMethod.GreaterThan, "2024-01-01", property));
            Assert.IsFalse(Test(entry, ComparisonMethod.LessThan, "2024-01-01", property));
            Assert.IsTrue(Test(entry, ComparisonMethod.LessThan, "2025-01-01", property));
            Assert.IsFalse(Test(entry, ComparisonMethod.GreaterThan, "2024-05-20", property));
            Assert.IsFalse(Test(entry, ComparisonMethod.LessThan, "2024-05-20", property));
        }

        [TestMethod]
        public void Date_UnknownDateOrBadText_IsUndetermined()
        {
            const string property = nameof(ApplicationUninstallerEntry.InstallDate);

            Assert.IsNull(Test(Entry(), ComparisonMethod.LessThan, "2024-01-01", property));
            Assert.IsNull(Test(Entry(installDate: new DateTime(2024, 5, 20)), ComparisonMethod.LessThan, "not a date", property));
        }

        [TestMethod]
        [DataRow("1.10.0", "1.9", true)]
        [DataRow("1.9", "1.10.0", false)]
        [DataRow("10", "9.5", true)]
        [DataRow("5", "5.1", false)]
        [DataRow("120.0.6099.71", "100", true)]
        [DataRow("10.0-beta", "9.5", true)]
        [DataRow("9.5", "10.0-beta", false)]
        [DataRow("v2.10 (64-bit)", "2.9", true)]
        [DataRow("1.2.3.4.5", "1.2.3.10", false)]
        [DataRow("3.0rc1", "3.0", false)]
        public void GreaterThan_Version_ComparesByParts(string version, string filterText, bool expected)
        {
            var entry = Entry(version: version);

            Assert.AreEqual(expected, Test(entry, ComparisonMethod.GreaterThan, filterText, nameof(ApplicationUninstallerEntry.DisplayVersion)));
        }

        [TestMethod]
        public void Text_OneProperty_ComparesAlphabetically()
        {
            var entry = Entry(name: "Mango");

            Assert.IsTrue(Test(entry, ComparisonMethod.GreaterThan, "apple", nameof(ApplicationUninstallerEntry.DisplayName)));
            Assert.IsTrue(Test(entry, ComparisonMethod.LessThan, "zebra", nameof(ApplicationUninstallerEntry.DisplayName)));
            Assert.IsFalse(Test(entry, ComparisonMethod.LessThan, "apple", nameof(ApplicationUninstallerEntry.DisplayName)));
        }

        [TestMethod]
        public void InvertResults_NegatesOrder()
        {
            var condition = new FilterCondition("500 MB", ComparisonMethod.GreaterThan, nameof(ApplicationUninstallerEntry.EstimatedSize))
            {
                InvertResults = true
            };

            Assert.IsFalse(condition.TestEntry(Entry(sizeKb: 650 * 1024)));
            Assert.IsTrue(condition.TestEntry(Entry(sizeKb: 100 * 1024)));
        }

        [TestMethod]
        public void AllProperties_Order_TestsOnlySizeAndDate()
        {
            var entry = Entry(name: "Zebra", version: "900.0", sizeKb: 650 * 1024, installDate: new DateTime(2024, 5, 20));

            Assert.IsTrue(Test(entry, ComparisonMethod.GreaterThan, "500 MB", null));
            Assert.IsFalse(Test(entry, ComparisonMethod.GreaterThan, "800", null));
            Assert.IsTrue(Test(entry, ComparisonMethod.GreaterThan, "2024-01-01", null));
            Assert.IsNull(Test(entry, ComparisonMethod.GreaterThan, "apple", null));
        }

        [TestMethod]
        [DataRow("1.5")]
        [DataRow("1,5")]
        public void AllProperties_TextThatIsSizeAndDate_IsReadAsSizeOnly(string filterText)
        {
            var previous = System.Threading.Thread.CurrentThread.CurrentCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            try
            {
                // 1 MB, installed next year: later than every date the text could mean, but smaller than 1.5 MB
                var entry = Entry(sizeKb: 1024, installDate: new DateTime(DateTime.Now.Year + 1, 6, 1));

                Assert.IsFalse(Test(entry, ComparisonMethod.GreaterThan, filterText, null));
                Assert.IsTrue(Test(entry, ComparisonMethod.LessThan, filterText, null));
                Assert.IsNull(Test(Entry(installDate: new DateTime(DateTime.Now.Year + 1, 6, 1)), ComparisonMethod.GreaterThan, filterText, null));
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [TestMethod]
        public void AllProperties_TextSearch_DoesNotMatchSizeOrDateText()
        {
            var entry = Entry(name: "Example", sizeKb: 650 * 1024, installDate: new DateTime(2024, 5, 20));

            Assert.AreNotEqual(true, Test(entry, ComparisonMethod.Contains, entry.EstimatedSize.ToString(), null));
            Assert.AreNotEqual(true, Test(entry, ComparisonMethod.Contains, "2024", null));
            Assert.IsTrue(Test(entry, ComparisonMethod.Contains, "Exam", null));
        }

        [TestMethod]
        public void ComparisonMethod_NewValues_KeepExistingNumbers()
        {
            Assert.AreEqual(5, (int)ComparisonMethod.Regex);
            Assert.AreEqual(6, (int)ComparisonMethod.GreaterThan);
            Assert.AreEqual(7, (int)ComparisonMethod.LessThan);
        }
    }
}
