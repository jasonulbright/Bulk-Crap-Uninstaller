using System;
using System.Configuration;
using System.IO;
using System.Xml;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PortableSettingsProvider;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class SettingsRecoveryTests
    {
        private const string AppName = "RecoveryTests";
        private string _dir = null!;
        private string? _oldPath;
        private string? _oldName;

        [TestInitialize]
        public void Init()
        {
            _dir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "settings-recovery", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _oldPath = PortableSettingsProvider.PortableSettingsProvider.AppSettingsPathOverride;
            _oldName = PortableSettingsProvider.PortableSettingsProvider.ApplicationNameOverride;
            PortableSettingsProvider.PortableSettingsProvider.AppSettingsPathOverride = _dir;
            PortableSettingsProvider.PortableSettingsProvider.ApplicationNameOverride = AppName;
        }

        [TestCleanup]
        public void Cleanup()
        {
            PortableSettingsProvider.PortableSettingsProvider.AppSettingsPathOverride = _oldPath;
            PortableSettingsProvider.PortableSettingsProvider.ApplicationNameOverride = _oldName;
            try { Directory.Delete(_dir, true); } catch (IOException) { }
        }

        [SettingsProvider(typeof(PortableSettingsProvider.PortableSettingsProvider))]
        private sealed class TestSettings : ApplicationSettingsBase
        {
            [UserScopedSetting, SettingsManageability(SettingsManageability.Roaming), DefaultSettingValue("Light")]
            public AppColorMode Mode
            {
                get => (AppColorMode)this[nameof(Mode)];
                set => this[nameof(Mode)] = value;
            }

            [UserScopedSetting, SettingsManageability(SettingsManageability.Roaming), DefaultSettingValue("x")]
            public string Text
            {
                get => (string)this[nameof(Text)];
                set => this[nameof(Text)] = value;
            }
        }

        private string FilePath => Path.Combine(_dir, AppName + ".settings");

        [TestMethod]
        public void UndefinedEnumValue_IsResetToDefault_AndSaveWorks()
        {
            File.WriteAllText(FilePath, "<Settings><Mode>7</Mode></Settings>");
            var settings = new TestSettings();
            Assert.AreEqual((AppColorMode)7, settings.Mode);

            SettingsEnumGuard.ResetUndefinedValues(settings);

            Assert.AreEqual(AppColorMode.Light, settings.Mode);
            settings.Text = "changed";
            settings.Save();
            StringAssert.Contains(File.ReadAllText(FilePath), "<Mode>Light</Mode>");
        }

        [TestMethod]
        public void UndefinedEnumValue_WithoutReset_SaveThrows()
        {
            File.WriteAllText(FilePath, "<Settings><Mode>7</Mode></Settings>");
            var settings = new TestSettings();
            Assert.AreEqual((AppColorMode)7, settings.Mode);
            settings.Text = "changed";

            Assert.Throws<ArgumentNullException>(() => settings.Save());
        }

        [TestMethod]
        public void DefinedEnumValue_IsKept()
        {
            File.WriteAllText(FilePath, "<Settings><Mode>Dark</Mode></Settings>");
            var settings = new TestSettings();

            SettingsEnumGuard.ResetUndefinedValues(settings);

            Assert.AreEqual(AppColorMode.Dark, settings.Mode);
        }

        [TestMethod]
        public void RealSettings_UndefinedColorMode_IsReset()
        {
            var settings = Settings.Default;
            var old = settings.WindowColorMode;
            try
            {
                settings.WindowColorMode = (AppColorMode)7;
                SettingsEnumGuard.ResetUndefinedValues(settings);
                Assert.AreEqual(AppColorMode.System, settings.WindowColorMode);
            }
            finally
            {
                settings.WindowColorMode = old;
            }
        }

        [TestMethod]
        [DataRow("<Settings><Text>abc")]
        [DataRow("<Other><Text>abc</Text></Other>")]
        [DataRow("")]
        [DataRow("not xml at all")]
        public void DamagedFile_SaveRewritesAValidFile(string content)
        {
            File.WriteAllText(FilePath, content);
            var settings = new TestSettings();
            settings.Text = "changed";

            settings.Save();

            var doc = new XmlDocument();
            doc.Load(FilePath);
            Assert.AreEqual("changed", doc.SelectSingleNode("Settings/Text")?.InnerText);
        }
    }
}
