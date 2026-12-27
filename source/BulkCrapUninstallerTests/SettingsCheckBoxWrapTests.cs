using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class SettingsCheckBoxWrapTests
    {
        private static readonly string[] Cultures =
        [
            "en", "ar", "cs", "de", "el", "es", "fr", "hu", "id", "it", "ja", "ko", "nl", "pl", "pt-BR", "pt", "ru", "sl",
            "sv", "tr", "uk", "vi", "zh-Hans", "zh-Hant"
        ];

        private static List<string> Measure(string culture)
        {
            var problems = new List<string>();
            Exception failure = null;
            var thread = new Thread(() =>
            {
                // An exception that leaves the thread ends the test host, so the test thread gets it
                try
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                    using var window = new SettingsWindow();
                    window.CreateStoreAppSettings();
                    window.CreateWingetSettings();
                    window.CreateControl();
                    window.PerformLayout();
                    window.DetectionPage.PerformLayout();

                    var boxes = new[]
                    {
                        window.checkBoxScanStoreAppsAllUsers, window.checkBoxScanStoreAppComponents,
                        window.checkBoxScanWinget, window.checkBoxWingetAcceptSourceAgreements
                    };
                    foreach (var box in boxes)
                    {
                        var available = box.Parent.DisplayRectangle.Width;
                        // The check glyph and its gap take about 16 pixels
                        var textWidth = box.Width - box.Padding.Horizontal - 16;
                        var needed = TextRenderer.MeasureText(box.Text, box.Font,
                            new System.Drawing.Size(textWidth, int.MaxValue),
                            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
                        if (box.Right > box.Parent.DisplayRectangle.Right || box.Width > available)
                            problems.Add($"{culture} {box.Name}: width {box.Width} > {available}");
                        if (box.Height - box.Padding.Vertical < needed)
                            problems.Add($"{culture} max {box.MaximumSize} size {box.Size} {box.Text.Length} chars: height {box.Height} < needed {needed} in width {textWidth}");
                    }
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null)
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            return problems;
        }

        [TestMethod]
        public void StoreAndWingetCheckBoxes_WrapInEveryLanguage()
        {
            var problems = Cultures.SelectMany(Measure).ToList();
            Assert.IsEmpty(problems, string.Join(Environment.NewLine, problems));
        }
    }
}
