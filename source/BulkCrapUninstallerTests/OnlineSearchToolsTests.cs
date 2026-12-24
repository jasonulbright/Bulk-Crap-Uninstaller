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
        [DataRow("https://example.org/?q=\" & calc.exe \"")]
        [DataRow("https://example.org/?q=\r\ncalc.exe")]
        [DataRow("https://example.org/\t?q=")]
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
        [DataRow("https://example.org/find it?q=", "a b\"c", "https://example.org/find%20it?q=a+b%22c")]
        [DataRow("https://example.org/?q=%s&l=<x>", "a", "https://example.org/?q=a&l=%3Cx%3E")]
        [DataRow("HTTPS://Example.ORG/?q=", "a", "https://example.org/?q=a")]
        [DataRow(null, "a b\"c\r\n", "https://www.google.com/search?q=a+b%22c%0d%0a")]
        public void BuildSearchUrl_ReturnsEscapedAddressWithoutRawCharacters(string customUrl, string term, string expected)
        {
            var result = OnlineSearchTools.BuildSearchUrl(customUrl, term);

            Assert.AreEqual(expected, result);
            Assert.IsFalse(result.Any(x => x == ' ' || x == '"' || char.IsControl(x)));
            Assert.IsTrue(Uri.IsWellFormedUriString(result, UriKind.Absolute));
        }

        [TestMethod]
        public void SettingsWindow_InvalidSearchAddress_KeepsStoredValueAndShowsHint()
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    using var window = new SettingsWindow();
                    window.EnsureSearchUrlBox();
                    var hint = window.Controls.Find("labelSearchUrlInvalid", true).OfType<Label>().Single();
                    var textBox = window.Controls.Find("textBoxSearchUrl", true).OfType<TextBox>().Single();
                    string stored = "https://kagi.com/search?q=";
                    var writes = 0;
                    void Store(string x) { stored = x; writes++; }

                    Assert.IsFalse(string.IsNullOrWhiteSpace(hint.Text));
                    Assert.AreSame(textBox.Parent, hint.Parent);
                    Assert.IsFalse(IsShown(hint));

                    Assert.IsFalse(window.UpdateSearchUrl("calc.exe", Store));
                    Assert.AreEqual("https://kagi.com/search?q=", stored);
                    Assert.AreEqual(0, writes);
                    Assert.IsTrue(IsShown(hint));

                    Assert.IsTrue(window.UpdateSearchUrl(" https://duckduckgo.com/?q=%s ", Store));
                    Assert.AreEqual("https://duckduckgo.com/?q=%s", stored);
                    Assert.IsFalse(IsShown(hint));

                    Assert.IsFalse(window.UpdateSearchUrl("file:///C:/x.exe", Store));
                    Assert.IsTrue(IsShown(hint));

                    Assert.IsTrue(window.UpdateSearchUrl("  ", Store));
                    Assert.AreEqual(string.Empty, stored);
                    Assert.IsFalse(IsShown(hint));
                    Assert.AreEqual(2, writes);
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

        // Control.Visible is false while a parent is not shown, so the flag of the control itself is read
        private static bool IsShown(Control control)
        {
            return (bool)typeof(Control).GetMethod("GetState", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(control, [2]);
        }

        [DataTestMethod]
        [DataRow(null, "Google")]
        [DataRow("", "Google")]
        [DataRow("   ", "Google")]
        [DataRow("calc.exe", "Google")]
        [DataRow("file:///C:/x.exe", "Google")]
        [DataRow("https://duckduckgo.com/?q=%s", "duckduckgo.com")]
        [DataRow(" https://www.bing.com/search?q= ", "bing.com")]
        [DataRow("https://search.example.org:8443/q/%s/x", "search.example.org")]
        public void GetSearchEngineName_IsNeutralAndFollowsTheConfiguredHost(string customUrl, string expected)
        {
            Assert.AreEqual(expected, OnlineSearchTools.GetSearchEngineName(customUrl));
        }

        [TestMethod]
        public void SettingsWindow_StoredInvalidSearchAddress_ShowsHintAndKeepsTheValue()
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    using var window = new SettingsWindow();
                    window.EnsureSearchUrlBox();
                    var hint = window.Controls.Find("labelSearchUrlInvalid", true).OfType<Label>().Single();
                    var textBox = window.Controls.Find("textBoxSearchUrl", true).OfType<TextBox>().Single();

                    window.ShowStoredSearchUrl("calc.exe");
                    Assert.IsTrue(IsShown(hint));
                    Assert.AreEqual("calc.exe", textBox.Text);

                    window.ShowStoredSearchUrl("https://kagi.com/search?q=");
                    Assert.IsFalse(IsShown(hint));

                    window.ShowStoredSearchUrl("");
                    Assert.IsFalse(IsShown(hint));

                    window.ShowStoredSearchUrl(null);
                    Assert.IsFalse(IsShown(hint));
                    Assert.AreEqual(string.Empty, textBox.Text);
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
                    window.EnsureSearchUrlBox();
                    window.EnsureSearchUrlBox();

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
