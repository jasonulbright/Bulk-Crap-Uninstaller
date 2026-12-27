using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     Two findings of the real window checks on a GitHub-hosted runner (tools/ci/real-window-check.ps1): the three caption
    ///     buttons were stops of the Tab key, and UI Automation measured the column header buttons 1 pixel too low at 150 %.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        [TestMethod]
        public Task The_caption_buttons_of_the_window_are_not_stops_of_the_Tab_key()
        {
            return _session!.DispatchSafe(() =>
            {
                // The headless window has no caption buttons of its own, so the control that the platform window of Windows adds is put in a window here
                var caption = new CaptionButtons();
                var window = new Window { Content = caption, Width = 300, Height = 100 };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    caption.ApplyTemplate();
                    var buttons = caption.GetVisualDescendants().OfType<Button>().ToList();
                    Assert.IsTrue(buttons.Count >= 3, "The caption buttons have " + buttons.Count + " buttons (minimize, maximize or restore, close).");
                    foreach (var button in buttons)
                    {
                        Assert.IsFalse(button.IsTabStop, "The caption button " + button.Name + " is a stop of the Tab key.");
                        Assert.IsTrue(button.IsEffectivelyEnabled, "The caption button " + button.Name + " must stay usable with the pointer.");
                    }
                }
                finally
                {
                    window.Close();
                }
            }, CancellationToken.None);
        }

        [DataTestMethod]
        [DataRow(1d)]
        [DataRow(1.25d)]
        [DataRow(1.5d)]
        [DataRow(2d)]
        public Task The_column_header_buttons_are_24_DIP_high_in_whole_device_pixels(double scale)
        {
            return RunDemo(1440, 900, (window, _, _) =>
            {
                DisplayScale.Apply(window, scale);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var expected = Math.Round(24 * scale);
                foreach (var name in new[] { "NameHeader", "PublisherHeader", "VersionHeader", "InstalledHeader", "CertificateHeader", "SizeHeader" })
                {
                    var button = window.FindControl<Button>(name)!;
                    Assert.IsTrue(button.IsEffectivelyVisible, name + " is not visible");
                    var height = button.Bounds.Height * scale;
                    var top = button.TranslatePoint(default, window)!.Value.Y * scale;
                    Assert.AreEqual(expected, height, 0.001, name + " is " + button.Bounds.Height + " DIP high = " + height + " device pixels at the scale " + scale);
                    Assert.AreEqual(Math.Round(top), top, 0.001, name + " starts at " + top + " device pixels at the scale " + scale);
                }
            });
        }
    }
}
