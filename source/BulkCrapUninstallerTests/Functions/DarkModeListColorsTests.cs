using System.Collections.Generic;
using System.Drawing;
using BrightIdeasSoftware;
using BulkCrapUninstaller.Functions.ApplicationList;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class DarkModeListColorsTests
    {
        // Values of the dark system color set of .NET 10 (SystemColors with the alternative color set)
        private static readonly Color DarkWindow = Color.FromArgb(50, 50, 50);
        private static readonly Color DarkWindowText = Color.FromArgb(240, 240, 240);
        private static readonly Color DarkHighlight = Color.FromArgb(40, 100, 180);
        private static readonly Color DarkHighlightText = Color.Black;

        private static IEnumerable<Color> All(ApplicationListColors colors)
        {
            yield return colors.VerifiedColor;
            yield return colors.UnverifiedColor;
            yield return colors.InvalidColor;
            yield return colors.UnregisteredColor;
            yield return colors.WindowsFeatureColor;
            yield return colors.WindowsStoreAppColor;
        }

        [TestMethod]
        public void ContrastRatio_MatchesKnownValues()
        {
            Assert.AreEqual(21.0, DarkModeColors.ContrastRatio(Color.Black, Color.White), 0.001);
            Assert.AreEqual(21.0, DarkModeColors.ContrastRatio(Color.White, Color.Black), 0.001);
            Assert.AreEqual(1.0, DarkModeColors.ContrastRatio(Color.Red, Color.Red), 0.001);
            // WCAG reference pair: #767676 on white is the lightest gray that passes 4.5
            Assert.AreEqual(4.54, DarkModeColors.ContrastRatio(Color.FromArgb(0x76, 0x76, 0x76), Color.White), 0.01);
        }

        [TestMethod]
        public void IsDarkBackground_SeparatesLightAndDarkWindowColors()
        {
            Assert.IsTrue(DarkModeColors.IsDarkBackground(DarkWindow));
            Assert.IsTrue(DarkModeColors.IsDarkBackground(Color.Black));
            Assert.IsFalse(DarkModeColors.IsDarkBackground(Color.White));
            Assert.IsFalse(DarkModeColors.IsDarkBackground(Color.FromArgb(240, 240, 240)));
        }

        [TestMethod]
        public void Get_KeepsLightColorsOnLightList()
        {
            Assert.AreSame(ApplicationListColors.Normal, ApplicationListColors.Get(false, false));
            Assert.AreSame(ApplicationListColors.ColorBlind, ApplicationListColors.Get(true, false));
        }

        [TestMethod]
        public void Get_UsesDarkTintsOnDarkList()
        {
            Assert.AreSame(ApplicationListColors.NormalDark, ApplicationListColors.Get(false, true));
            Assert.AreSame(ApplicationListColors.ColorBlind, ApplicationListColors.Get(true, true));
        }

        [TestMethod]
        public void LightColors_AreUnreadableWithDarkListText()
        {
            // The reason for the dark tints: the default text of a dark list on the light row colors
            foreach (var rowColor in All(ApplicationListColors.Normal))
                Assert.IsLessThan(DarkModeColors.MinimumTextContrast,
                    DarkModeColors.ContrastRatio(DarkWindowText, rowColor), rowColor.ToString());
        }

        [TestMethod]
        public void DarkTints_AreReadableWithDarkListText()
        {
            foreach (var rowColor in All(ApplicationListColors.NormalDark))
            {
                Assert.IsGreaterThanOrEqualTo(7.0, DarkModeColors.ContrastRatio(DarkWindowText, rowColor), rowColor.ToString());
                Assert.AreEqual(Color.White.ToArgb(), ApplicationListConstants.GetRowTextColor(rowColor, true).ToArgb());
            }
        }

        [TestMethod]
        public void DarkTints_DifferFromListBackgroundAndFromEachOther()
        {
            var seen = new HashSet<int> { DarkWindow.ToArgb() };
            foreach (var rowColor in All(ApplicationListColors.NormalDark))
                Assert.IsTrue(seen.Add(rowColor.ToArgb()), rowColor.ToString());
        }

        [TestMethod]
        public void GetRowTextColor_IsReadableOnEveryRowColorOfADarkList()
        {
            foreach (var colors in new[] { ApplicationListColors.NormalDark, ApplicationListColors.ColorBlind })
            foreach (var rowColor in All(colors))
            {
                var textColor = ApplicationListConstants.GetRowTextColor(rowColor, true);
                Assert.IsFalse(textColor.IsEmpty);
                Assert.IsGreaterThanOrEqualTo(DarkModeColors.MinimumTextContrast,
                    DarkModeColors.ContrastRatio(textColor, rowColor), rowColor.ToString());
            }
        }

        [TestMethod]
        public void GetRowTextColor_KeepsDefaultTextOnLightListAndOnPlainRows()
        {
            Assert.IsTrue(ApplicationListConstants.GetRowTextColor(ApplicationListColors.Normal.VerifiedColor, false).IsEmpty);
            Assert.IsTrue(ApplicationListConstants.GetRowTextColor(Color.Empty, true).IsEmpty);
        }

        [TestMethod]
        public void ReadableLinkColor_ReplacesDefaultLinkColorsOnDarkRows()
        {
            var backgrounds = new List<Color>(All(ApplicationListColors.NormalDark)) { DarkWindow };
            foreach (var background in backgrounds)
            {
                Assert.IsLessThan(DarkModeColors.MinimumTextContrast, DarkModeColors.ContrastRatio(Color.Blue, background));

                var link = DarkModeColors.ReadableLinkColor(Color.Blue, false, background, DarkWindowText);
                var visited = DarkModeColors.ReadableLinkColor(Color.Purple, true, background, DarkWindowText);

                Assert.AreEqual(DarkModeColors.Link.ToArgb(), link.ToArgb(), background.ToString());
                Assert.AreEqual(DarkModeColors.VisitedLink.ToArgb(), visited.ToArgb(), background.ToString());
                Assert.IsGreaterThanOrEqualTo(DarkModeColors.MinimumTextContrast, DarkModeColors.ContrastRatio(link, background));
                Assert.IsGreaterThanOrEqualTo(DarkModeColors.MinimumTextContrast, DarkModeColors.ContrastRatio(visited, background));
            }
        }

        [TestMethod]
        public void ReadableLinkColor_KeepsStyleColorWhenReadable()
        {
            Assert.AreEqual(Color.Blue.ToArgb(),
                DarkModeColors.ReadableLinkColor(Color.Blue, false, Color.White, Color.Black).ToArgb());
        }

        [TestMethod]
        public void ReadableLinkColor_IsReadableOnEveryColorBlindRowColor()
        {
            foreach (var background in All(ApplicationListColors.ColorBlind))
            {
                var rowText = ApplicationListConstants.GetRowTextColor(background, true);
                foreach (var visited in new[] { false, true })
                {
                    var link = DarkModeColors.ReadableLinkColor(visited ? Color.Purple : Color.Blue, visited, background, rowText);
                    Assert.IsGreaterThanOrEqualTo(DarkModeColors.MinimumTextContrast,
                        DarkModeColors.ContrastRatio(link, background), background.ToString());
                }
            }
        }

        [TestMethod]
        public void EnsureReadable_ReplacesDarkHighlightText()
        {
            Assert.IsLessThan(DarkModeColors.MinimumTextContrast, DarkModeColors.ContrastRatio(DarkHighlightText, DarkHighlight));

            var result = DarkModeColors.EnsureReadable(DarkHighlightText, DarkHighlight);

            Assert.AreEqual(Color.White.ToArgb(), result.ToArgb());
            Assert.IsGreaterThanOrEqualTo(DarkModeColors.MinimumTextContrast, DarkModeColors.ContrastRatio(result, DarkHighlight));
        }

        [TestMethod]
        public void EnsureReadable_KeepsReadableColor()
        {
            Assert.AreEqual(Color.White.ToArgb(),
                DarkModeColors.EnsureReadable(Color.White, Color.Navy).ToArgb());
        }
    }
}
