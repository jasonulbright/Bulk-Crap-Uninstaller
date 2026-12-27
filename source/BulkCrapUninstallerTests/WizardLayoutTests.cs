using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class WizardLayoutTests
    {
        private static readonly string[] Cultures =
        [
            "en", "ar", "cs", "de", "el", "es", "fr", "hu", "id", "it", "ja", "ko", "nl", "pl", "pt-BR", "pt", "ru", "sl",
            "sv", "tr", "uk", "vi", "zh-Hans", "zh-Hant"
        ];

        [TestMethod]
        [DataRow(0, 6, "1 / 6")]
        [DataRow(1, 6, "2 / 6")]
        [DataRow(5, 6, "6 / 6")]
        [DataRow(0, 4, "1 / 4")]
        [DataRow(3, 4, "4 / 4")]
        [DataRow(9, 4, "4 / 4")]
        [DataRow(-1, 4, "1 / 4")]
        [DataRow(0, 0, "1 / 1")]
        public void FirstStartProgressText_UsesTheRealPageCount(int pageIndex, int pageCount, string expected)
        {
            Assert.AreEqual(expected, FirstStartBox.GetProgressText(pageIndex, pageCount));
        }

        /// <summary>
        /// Lays out the final page of the uninstall wizard without a window and returns the labels of the
        /// summary table that do not show their whole text.
        /// </summary>
        private static List<string> MeasureSummaryTable(string culture, float scale)
        {
            var problems = new List<string>();
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                    using var window = new BeginUninstallTaskWizard();

                    // The form is scaled by hand, the same way the framework does it for a monitor DPI:
                    // control sizes, margins and fixed row heights by the factor, and a font of the same factor
                    window.AutoScaleMode = AutoScaleMode.None;
                    using var font = new Font(window.Font.FontFamily, window.Font.SizeInPoints * scale);
                    window.Font = font;
                    var unscaledPageSize = window.SummaryTable.Parent.Parent.Size;
                    window.Scale(new SizeF(scale, scale));

                    var table = window.SummaryTable;
                    var page = table.Parent;
                    // A form never grows past the screen, so on a small display (the hosted CI runner is 1024x768)
                    // the scaled form is cut and so is its page. The page gets its scaled design size instead,
                    // so the result does not depend on the screen of the machine that runs the test
                    var tabs = page.Parent;
                    tabs.Dock = DockStyle.None;
                    tabs.Size = new Size((int)Math.Round(unscaledPageSize.Width * scale), (int)Math.Round(unscaledPageSize.Height * scale));
                    page.Bounds = new Rectangle(Point.Empty, tabs.Size);
                    page.PerformLayout();
                    table.PerformLayout();

                    var rowHeights = table.GetRowHeights();
                    foreach (var label in table.Controls.OfType<Label>())
                    {
                        var id = $"{culture} x{scale} {label.Name}";
                        // The label measures its own text, wrapped at the width it has in the cell
                        var needed = label.GetPreferredSize(new Size(label.Width, 0)).Height;
                        if (label.Height < needed)
                            problems.Add($"{id}: height {label.Height} < text height {needed} in width {label.Width}");

                        var rowHeight = rowHeights[table.GetRow(label)];
                        if (rowHeight < label.Height)
                            problems.Add($"{id}: row height {rowHeight} < label height {label.Height}");

                        if (label.Bottom > table.ClientSize.Height - table.Padding.Bottom)
                            problems.Add($"{id}: bottom {label.Bottom} is below the table content, height {table.ClientSize.Height}");

                        if (label.Left < 0 || label.Right > table.ClientSize.Width)
                            problems.Add($"{id}: {label.Bounds} is outside the table width {table.ClientSize.Width}");
                    }
                }
                catch (Exception e)
                {
                    failure = e;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (failure != null) problems.Add($"{culture} x{scale}: {failure}");
            return problems;
        }

        [TestMethod]
        [DataRow(1f)]
        [DataRow(1.5f)]
        [DataRow(2f)]
        [DataRow(4f)]
        public void UninstallWizardSummary_ShowsWholeLabelTextInEveryLanguage(float scale)
        {
            var problems = Cultures.SelectMany(x => MeasureSummaryTable(x, scale)).ToList();
            Assert.IsEmpty(problems, string.Join(Environment.NewLine, problems));
        }

        [TestMethod]
        public void UninstallWizardSummary_RowsOfWrappedLabelsGrow()
        {
            // The English caption of the running processes row needs two lines at the default window size
            var problems = MeasureSummaryTable("en", 1f);
            Assert.IsEmpty(problems, string.Join(Environment.NewLine, problems));
        }
        [TestMethod]
        [DataRow(0, 6, false)]
        [DataRow(4, 6, false)]
        [DataRow(5, 6, true)]
        [DataRow(6, 6, false)]
        [DataRow(0, 1, true)]
        [DataRow(0, 0, false)]
        public void FirstStartBox_IsLastPage_MatchesTheZeroBasedLastPage(int pageNumber, int pageCount, bool expected)
        {
            Assert.AreEqual(expected, FirstStartBox.IsLastPage(pageNumber, pageCount));
        }
    }
}
