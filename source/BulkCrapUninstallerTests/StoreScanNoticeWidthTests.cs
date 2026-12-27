using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using BulkCrapUninstaller.Functions.ApplicationList;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class StoreScanNoticeWidthTests
    {
        private static readonly string[] Cultures =
        [
            "en", "ar", "cs", "de", "el", "es", "fr", "hu", "id", "it", "ja", "ko", "nl", "pl", "pt-BR", "pt", "ru", "sl",
            "sv", "tr", "uk", "vi", "zh-Hans", "zh-Hant"
        ];

        private const string LongMessage =
            "Administrator rights are needed to list the Store apps of all users. The list shows only the apps of the current user.";

        private static List<string> Measure(string culture, int stripWidth)
        {
            var problems = new List<string>();
            Exception failure = null;
            var thread = new Thread(() =>
            {
                // An exception that leaves the thread ends the test host, so the test thread gets it
                try
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                    foreach (var messages in new[] { new[] { LongMessage }, new[] { "one", "two", "three" } })
                    {
                        using var strip = new StatusStrip { Width = stripWidth };
                        var status = new ToolStripStatusLabel("Ready") { Spring = true };
                        var size = new ToolStripStatusLabel("Selected size: 123.4 GB");
                        var total = new ToolStripStatusLabel("Total: 1234 programs");
                        strip.Items.AddRange([status, size, total]);
                        var notice = new StoreScanNotice(strip);

                        notice.Update(messages);
                        strip.PerformLayout();

                        var share = Math.Max(120, stripWidth / 4);
                        if (notice.Label.Width > share)
                            problems.Add($"{culture} ({messages.Length}): notice {notice.Label.Width} px > {share} px");
                        foreach (var item in new[] { size, total })
                            if (item.Placement != ToolStripItemPlacement.Main)
                                problems.Add($"{culture} ({messages.Length}): '{item.Text}' is {item.Placement}");
                        if (notice.Label.ToolTipText != string.Join(Environment.NewLine, messages))
                            problems.Add($"{culture}: the tool tip lost the full text");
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
        public void Notice_KeepsItsShareOfTheStatusBarInEveryLanguage()
        {
            var problems = Cultures.SelectMany(x => Measure(x, 900)).ToList();
            Assert.IsEmpty(problems, string.Join(Environment.NewLine, problems));
        }
    }
}
