using System;
using System.Drawing;
using Klocman.Forms.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ThemeColorsTests
    {
        // Values of the dark system color set of .NET 10 (SystemColors with the alternative color set)
        private static readonly Color DarkWindow = Color.FromArgb(50, 50, 50);
        private static readonly Color DarkControl = Color.FromArgb(32, 32, 32);
        private static readonly Color DarkControlLightLight = Color.FromArgb(31, 31, 31);
        private static readonly Color DarkGrayText = Color.FromArgb(150, 150, 150);

        private static readonly Color LightMainInstruction = Color.FromArgb(0, 51, 153);
        private static readonly Color FirstStartLogoGray = Color.FromArgb(64, 64, 64);

        private static double Luminance(Color color)
        {
            static double Linear(byte channel)
            {
                var c = channel / 255.0;
                return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            }

            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }

        private static double Contrast(Color first, Color second)
        {
            var l1 = Luminance(first);
            var l2 = Luminance(second);
            return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
        }

        [TestMethod]
        public void IsDark_SeparatesLightAndDarkBackgrounds()
        {
            Assert.IsTrue(ThemeColors.IsDark(DarkWindow));
            Assert.IsTrue(ThemeColors.IsDark(DarkControl));
            Assert.IsTrue(ThemeColors.IsDark(Color.Black));
            Assert.IsFalse(ThemeColors.IsDark(Color.White));
            Assert.IsFalse(ThemeColors.IsDark(Color.FromArgb(240, 240, 240)));
        }

        [TestMethod]
        public void MainInstructionColor_KeepsTheBlueOnLightBackground()
        {
            Assert.AreEqual(LightMainInstruction.ToArgb(), ThemeColors.MainInstructionColor(Color.White).ToArgb());
        }

        [TestMethod]
        public void MainInstructionColor_IsReadableOnDarkBackground()
        {
            // The defect: the fixed dark blue on the dark window color
            Assert.IsLessThan(4.5, Contrast(LightMainInstruction, DarkWindow));

            Assert.IsGreaterThanOrEqualTo(4.5, Contrast(ThemeColors.MainInstructionColor(DarkWindow), DarkWindow));
        }

        [TestMethod]
        public void SecondaryTextColor_KeepsTheDesignColorOnLightBackground()
        {
            Assert.AreEqual(FirstStartLogoGray.ToArgb(), ThemeColors.SecondaryTextColor(FirstStartLogoGray, Color.White).ToArgb());
        }

        [TestMethod]
        public void SecondaryTextColor_UsesSystemGrayTextOnDarkBackground()
        {
            // The defect: the fixed dark gray on the dark wizard background
            Assert.IsLessThan(4.5, Contrast(FirstStartLogoGray, DarkControlLightLight));

            Assert.AreEqual(SystemColors.GrayText, ThemeColors.SecondaryTextColor(FirstStartLogoGray, DarkControlLightLight));
            Assert.IsGreaterThanOrEqualTo(4.5, Contrast(DarkGrayText, DarkControlLightLight));
        }

        [TestMethod]
        public void WarningTextColor_IsReadableOnLightAndDarkBackgrounds()
        {
            // The defect: OrangeRed on the light window colors
            Assert.IsLessThan(4.5, Contrast(Color.OrangeRed, Color.White));

            foreach (var background in new[] { Color.White, Color.FromArgb(240, 240, 240), DarkWindow, DarkControl, DarkControlLightLight })
                Assert.IsGreaterThanOrEqualTo(4.5, Contrast(ThemeColors.WarningTextColor(background), background), background.ToString());
        }

        [TestMethod]
        public void SeparatorColors_KeepTheFixedColorsOnLightBackground()
        {
            Assert.AreEqual(Color.DarkGray, ThemeColors.SeparatorShadowColor(Color.White));
            Assert.AreEqual(Color.White, ThemeColors.SeparatorHighlightColor(Color.White));
        }

        [TestMethod]
        public void SeparatorColors_UseSystemColorsOnDarkBackground()
        {
            Assert.AreEqual(SystemColors.ControlDark, ThemeColors.SeparatorShadowColor(DarkControl));
            Assert.AreEqual(SystemColors.ControlLight, ThemeColors.SeparatorHighlightColor(DarkControl));
        }

        [TestMethod]
        public void LinkColors_AreReadableOnEveryBackground()
        {
            // The defect: the fixed blue (0, 0, 255) on the dark control color
            Assert.IsLessThan(4.5, Contrast(Color.FromArgb(0, 0, 255), DarkControl));

            foreach (var background in new[] { Color.White, Color.FromArgb(240, 240, 240), DarkWindow, DarkControl, DarkControlLightLight })
            {
                Assert.IsGreaterThanOrEqualTo(4.5, Contrast(ThemeColors.LinkColor(background), background), background.ToString());
                Assert.IsGreaterThanOrEqualTo(4.5, Contrast(ThemeColors.VisitedLinkColor(background), background), background.ToString());
            }
        }

        [TestMethod]
        public void ApplyLinkColors_SetsEveryLinkLabelInTheTree()
        {
            using var root = new System.Windows.Forms.Panel { BackColor = DarkControl };
            using var inner = new System.Windows.Forms.Panel();
            using var link = new System.Windows.Forms.LinkLabel { BackColor = Color.Transparent };
            inner.Controls.Add(link);
            root.Controls.Add(inner);

            ThemeColors.ApplyLinkColors(root);

            Assert.AreEqual(ThemeColors.LinkColor(DarkControl).ToArgb(), link.LinkColor.ToArgb());
            Assert.AreEqual(ThemeColors.ActiveLinkColor(DarkControl).ToArgb(), link.ActiveLinkColor.ToArgb());
            Assert.AreEqual(ThemeColors.VisitedLinkColor(DarkControl).ToArgb(), link.VisitedLinkColor.ToArgb());
            Assert.IsGreaterThanOrEqualTo(4.5, Contrast(link.LinkColor, DarkControl));
        }

        [TestMethod]
        public void StoreScanNoticeLabel_UsesThemeLinkColors()
        {
            using var strip = new System.Windows.Forms.StatusStrip { BackColor = DarkControl };
            var notice = new BulkCrapUninstaller.Functions.ApplicationList.StoreScanNotice(strip);

            Assert.IsGreaterThanOrEqualTo(4.5, Contrast(notice.Label.LinkColor, DarkControl));
            Assert.IsGreaterThanOrEqualTo(4.5, Contrast(notice.Label.VisitedLinkColor, DarkControl));
        }

        [TestMethod]
        public void ApplyLinkColors_KeepsTheDefaultsOnLightColors()
        {
            using var root = new System.Windows.Forms.Panel { BackColor = Color.FromArgb(240, 240, 240) };
            using var link = new System.Windows.Forms.LinkLabel();
            var defaults = (link.LinkColor.ToArgb(), link.ActiveLinkColor.ToArgb(), link.VisitedLinkColor.ToArgb(), link.DisabledLinkColor.ToArgb());
            root.Controls.Add(link);

            ThemeColors.ApplyLinkColors(root);

            Assert.AreEqual(defaults, (link.LinkColor.ToArgb(), link.ActiveLinkColor.ToArgb(), link.VisitedLinkColor.ToArgb(), link.DisabledLinkColor.ToArgb()));
        }

        [TestMethod]
        public void ApplyLinkColors_DarkColorsAlsoCoverActiveAndDisabledLinks()
        {
            using var root = new System.Windows.Forms.Panel { BackColor = DarkControl };
            using var link = new System.Windows.Forms.LinkLabel();
            root.Controls.Add(link);

            ThemeColors.ApplyLinkColors(root);

            Assert.IsGreaterThanOrEqualTo(4.5, Contrast(link.ActiveLinkColor, DarkControl));
            Assert.IsGreaterThanOrEqualTo(4.5, Contrast(link.DisabledLinkColor, DarkControl));
        }
    }
}
