using System.Globalization;
using System.Linq;
using System.Threading;
using BulkCrapUninstaller.Functions;
using Klocman.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class StatusBarTextTests
    {
        private static readonly string[] Cultures =
        [
            "en", "ar", "cs", "de", "el", "es", "fr", "hu", "id", "it", "ja", "ko", "nl", "pl", "pt-BR", "pt", "ru", "sl",
            "sv", "tr", "uk", "vi", "zh-Hans", "zh-Hant"
        ];

        private CultureInfo _previousCulture;
        private CultureInfo _previousUiCulture;

        [TestInitialize]
        public void SaveCulture()
        {
            _previousCulture = Thread.CurrentThread.CurrentCulture;
            _previousUiCulture = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        }

        [TestCleanup]
        public void RestoreCulture()
        {
            Thread.CurrentThread.CurrentCulture = _previousCulture;
            Thread.CurrentThread.CurrentUICulture = _previousUiCulture;
        }

        [TestMethod]
        public void Selection_IsEmptyWhenNothingIsSelected()
        {
            Assert.AreEqual(string.Empty, StatusBarText.GetSelectionText(0));
            Assert.AreEqual(string.Empty, StatusBarText.GetSelectionText(-1));
            Assert.AreEqual("1 uninstallers selected", StatusBarText.GetSelectionText(1));
            Assert.AreEqual("12 uninstallers selected", StatusBarText.GetSelectionText(12));
        }

        [TestMethod]
        public void SelectedSize_IsEmptyWhenNothingIsSelected()
        {
            var size = FileSize.FromKilobytes(5929);

            // A size that is left over from an entry that is no longer in the list is not shown
            Assert.AreEqual(string.Empty, StatusBarText.GetSelectedSizeText(0, size));
            Assert.AreEqual(size.ToString(), StatusBarText.GetSelectedSizeText(1, size));
            Assert.AreEqual(string.Empty, StatusBarText.GetSelectedSizeText(1, FileSize.Empty));
        }

        [TestMethod]
        public void Total_OfAnEmptyListHasNoDanglingSeparator()
        {
            Assert.AreEqual("0 uninstallers in total, 0 KB", StatusBarText.GetTotalText(0, FileSize.Empty));
            Assert.AreEqual("3 uninstallers in total, " + FileSize.FromKilobytes(5929),
                StatusBarText.GetTotalText(3, FileSize.FromKilobytes(5929)));
        }

        [TestMethod]
        public void Total_EndsWithTheSizeInEveryLanguage()
        {
            foreach (var culture in Cultures)
            {
                Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

                var empty = StatusBarText.GetTotalText(0, FileSize.Empty);
                Assert.IsTrue(empty.Contains('0'), culture + ": " + empty);
                Assert.IsTrue(char.IsLetterOrDigit(empty.Last()), culture + ": '" + empty + "'");

                var filled = StatusBarText.GetTotalText(7, FileSize.FromKilobytes(2048));
                Assert.IsTrue(filled.EndsWith(FileSize.FromKilobytes(2048).ToString(), System.StringComparison.Ordinal),
                    culture + ": '" + filled + "'");
            }
        }
    }
}
