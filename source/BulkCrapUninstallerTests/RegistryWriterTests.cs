using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;
using ScriptHelper;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class RegistryWriterTests
    {
        private string _fixturePath;

        [TestInitialize]
        public void CreateFixtureKey()
        {
            _fixturePath = @"Software\BcuTests-" + Guid.NewGuid().ToString("N");
            Registry.CurrentUser.CreateSubKey(_fixturePath + @"\Target").Dispose();
        }

        [TestCleanup]
        public void DeleteFixtureKey()
        {
            Registry.CurrentUser.DeleteSubKeyTree(_fixturePath, false);
        }

        [TestMethod]
        public void SetValues_ExistingKey_WritesAllValuesWithGivenKinds()
        {
            var written = RegistryWriter.SetValues(Registry.CurrentUser, _fixturePath + @"\Target",
                ("Number", 7, RegistryValueKind.DWord),
                ("Text", "506", RegistryValueKind.String));

            Assert.IsTrue(written);
            using var key = Registry.CurrentUser.OpenSubKey(_fixturePath + @"\Target");
            Assert.AreEqual(7, key.GetValue("Number"));
            Assert.AreEqual(RegistryValueKind.DWord, key.GetValueKind("Number"));
            Assert.AreEqual("506", key.GetValue("Text"));
            Assert.AreEqual(RegistryValueKind.String, key.GetValueKind("Text"));
        }

        [TestMethod]
        public void SetValues_ExistingValue_IsOverwritten()
        {
            RegistryWriter.SetValues(Registry.CurrentUser, _fixturePath + @"\Target", ("Number", 100, RegistryValueKind.DWord));
            RegistryWriter.SetValues(Registry.CurrentUser, _fixturePath + @"\Target", ("Number", 0, RegistryValueKind.DWord));

            using var key = Registry.CurrentUser.OpenSubKey(_fixturePath + @"\Target");
            Assert.AreEqual(0, key.GetValue("Number"));
        }

        [TestMethod]
        public void SetValues_MissingKey_ReturnsFalseAndCreatesNothing()
        {
            var written = RegistryWriter.SetValues(Registry.CurrentUser, _fixturePath + @"\Missing", ("Number", 1, RegistryValueKind.DWord));

            Assert.IsFalse(written);
            using var key = Registry.CurrentUser.OpenSubKey(_fixturePath + @"\Missing");
            Assert.IsNull(key);
        }
    }
}
