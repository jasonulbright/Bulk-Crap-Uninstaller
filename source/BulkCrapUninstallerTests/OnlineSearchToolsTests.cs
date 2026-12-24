using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Functions.Tools;
using BulkCrapUninstaller.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class OnlineSearchToolsTests
    {
        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public void BuildSearchUrl_NoCustomAddress_UsesDefault(string customUrl)
        {
            Assert.AreEqual("https://www.google.com/search?q=Example+App+1.0", OnlineSearchTools.BuildSearchUrl(customUrl, "Example App 1.0"));
        }

        [TestMethod]
        public void BuildSearchUrl_AddressWithoutPlaceholder_AppendsTerm()
        {
            Assert.AreEqual("https://kagi.com/search?q=Example+App",
                OnlineSearchTools.BuildSearchUrl(" https://kagi.com/search?q= ", "Example App"));
        }

        [TestMethod]
        public void BuildSearchUrl_AddressWithPlaceholder_ReplacesIt()
        {
            Assert.AreEqual("https://duckduckgo.com/?q=Example+App&ia=web",
                OnlineSearchTools.BuildSearchUrl("https://duckduckgo.com/?q=%s&ia=web", "Example App"));
        }

        [TestMethod]
        public void BuildSearchUrl_EncodesReservedCharacters()
        {
            var result = OnlineSearchTools.BuildSearchUrl("https://example.org/find?q=%s&x=1", "A&B #1 \"C\" %s");

            Assert.AreEqual("https://example.org/find?q=A%26B+%231+%22C%22+%25s&x=1", result);
        }

        [TestMethod]
        [DataRow("calc.exe")]
        [DataRow("C:\\Windows\\System32\\calc.exe")]
        [DataRow("file:///C:/Windows/System32/calc.exe?q=")]
        [DataRow("ms-settings:%s")]
        [DataRow("javascript:alert(1)")]
        [DataRow("ftp://example.org/?q=")]
        [DataRow("https://")]
        [DataRow("\\\\server\\share\\tool.exe")]
        public void BuildSearchUrl_AddressThatIsNotAWebAddress_UsesDefault(string customUrl)
        {
            Assert.IsFalse(OnlineSearchTools.IsValidSearchUrl(customUrl));
            Assert.AreEqual(OnlineSearchTools.DefaultSearchUrl + "Example", OnlineSearchTools.BuildSearchUrl(customUrl, "Example"));
        }

        [TestMethod]
        [DataRow("https://kagi.com/search?q=")]
        [DataRow("http://search.example.org/?query=%s")]
        [DataRow("HTTPS://Example.org/%s/results")]
        public void IsValidSearchUrl_WebAddress_ReturnsTrue(string customUrl)
        {
            Assert.IsTrue(OnlineSearchTools.IsValidSearchUrl(customUrl));
        }

        [TestMethod]
        public void MiscSearchEngineUrl_DefaultIsEmpty()
        {
            var property = typeof(Settings).GetProperty(nameof(Settings.MiscSearchEngineUrl));
            Assert.IsNotNull(property);

            var defaultValue = property.GetCustomAttributes(typeof(System.Configuration.DefaultSettingValueAttribute), false)
                .Cast<System.Configuration.DefaultSettingValueAttribute>().Single();
            Assert.AreEqual(string.Empty, defaultValue.Value);
        }

        [TestMethod]
        public void SettingsWindow_LastTab_ShowsSearchAddressBoxBelowTheOtherBoxes()
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    using var window = new SettingsWindow();

                    var textBox = window.Controls.Find("textBoxSearchUrl", true).OfType<TextBox>().Single();
                    var groupBox = window.Controls.Find("groupBoxSearchUrl", true).OfType<GroupBox>().Single();
                    var page = groupBox.Parent;

                    Assert.AreSame(groupBox, textBox.Parent);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(groupBox.Text));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(textBox.AccessibleName));

                    var others = page.Controls.Cast<Control>().Where(x => x != groupBox).ToList();
                    Assert.IsNotEmpty(others);
                    Assert.IsTrue(others.All(x => x.Bottom <= groupBox.Top), string.Join(" ", others.Select(x => x.Bounds)) + " " + groupBox.Bounds);
                    Assert.IsTrue(groupBox.Bottom <= page.ClientSize.Height, $"{groupBox.Bounds} {page.ClientSize}");

                    // The text box is fully inside the group box and has the height of one line
                    Assert.IsTrue(textBox.Top >= 0 && textBox.Bottom <= groupBox.ClientSize.Height, $"{textBox.Bounds} {groupBox.ClientSize}");
                    Assert.IsTrue(textBox.Height >= textBox.Font.Height, $"{textBox.Bounds}");
                    Assert.IsTrue(textBox.Width > 200, $"{textBox.Bounds}");
                }
                catch (Exception e)
                {
                    failure = e;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (failure != null)
                Assert.Fail(failure.ToString());
        }
    }
}
