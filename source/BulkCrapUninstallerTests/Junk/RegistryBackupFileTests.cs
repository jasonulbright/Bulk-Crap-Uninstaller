using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests.Junk
{
    [TestClass]
    public class RegistryBackupFileTests
    {
        private static readonly ApplicationUninstallerEntry Entry = new() { RawDisplayName = "Contoso" };

        private string _dir;

        [TestInitialize]
        public void Initialize()
        {
            _dir = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_dir, true);
        }

        [TestMethod]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Vendor\App", @"HKEY_LOCAL_MACHINE\SOFTWARE\Vendor_App")]
        [DataRow(@"HKEY_CURRENT_USER\Software\A\B_C", @"HKEY_CURRENT_USER\Software\A_B\C")]
        public void KeyBackupNames_DifferForKeysThatSanitizeToTheSameText(string first, string second)
        {
            var firstName = new RegistryKeyJunk(first, Entry, null).GetBackupFileName();
            var secondName = new RegistryKeyJunk(second, Entry, null).GetBackupFileName();

            Assert.AreNotEqual(firstName, secondName, true);
        }

        [TestMethod]
        [DataRow("foo.exe", "foo_exe")]
        [DataRow(@"C:\Apps\tool.exe", "C_Apps_tool_exe")]
        public void ValueBackupNames_DifferForValuesThatSanitizeToTheSameText(string first, string second)
        {
            const string key = @"HKEY_CURRENT_USER\Software\Contoso\Compat";
            var firstName = new RegistryValueJunk(key, first, Entry, null).GetBackupFileName();
            var secondName = new RegistryValueJunk(key, second, Entry, null).GetBackupFileName();

            Assert.AreNotEqual(firstName, secondName, true);
        }

        [TestMethod]
        public void BackupNames_DifferForAKeyAndAValueOfTheSameText()
        {
            var keyName = new RegistryKeyJunk(@"HKEY_CURRENT_USER\Software\Contoso - Run", Entry, null).GetBackupFileName();
            var valueName = new RegistryValueJunk(@"HKEY_CURRENT_USER\Software\Contoso", "Run", Entry, null).GetBackupFileName();

            Assert.AreNotEqual(keyName, valueName, true);
        }

        [TestMethod]
        public void BackupName_IsStableReadableAndAValidFileName()
        {
            const string key = @"HKEY_LOCAL_MACHINE\SOFTWARE\Vendor\App";
            var name = RegistryBackupFile.CreateFileName(key);

            Assert.AreEqual(name, RegistryBackupFile.CreateFileName(key));
            StringAssert.EndsWith(RegistryBackupFile.CreateFileName(key.ToLowerInvariant()), name.Substring(name.LastIndexOf('_')),
                "Registry paths are not case sensitive, so the hash does not depend on the case");
            StringAssert.StartsWith(name, "HKEY_LOCAL_MACHINE_SOFTWARE_Vendor_App_");
            StringAssert.EndsWith(name, ".reg");
            Assert.AreEqual(-1, name.IndexOfAny(Path.GetInvalidFileNameChars()));
        }

        [TestMethod]
        public void BackupName_OfALongKeyStaysShortAndUnique()
        {
            var longKey = @"HKEY_CURRENT_USER\Software\" + string.Join(@"\", Enumerable.Repeat("VeryLongKeyNameSegment", 30));

            var first = RegistryBackupFile.CreateFileName(longKey + @"\A", "value.one");
            var second = RegistryBackupFile.CreateFileName(longKey + @"\B", "value.one");

            Assert.IsTrue(first.Length <= RegistryBackupFile.MaxReadableLength + 20, first);
            Assert.AreNotEqual(first, second, true);
        }

        [TestMethod]
        public void Write_DoesNotOverwriteAnExistingBackup()
        {
            var first = RegistryBackupFile.Write(_dir, "key.reg", file => { File.WriteAllText(file, "first"); return true; });
            var second = RegistryBackupFile.Write(_dir, "key.reg", file => { File.WriteAllText(file, "second"); return true; });

            Assert.AreNotEqual(first, second, true);
            Assert.AreEqual("first", File.ReadAllText(first));
            Assert.AreEqual("second", File.ReadAllText(second));
            Assert.AreEqual(".reg", Path.GetExtension(second));
            Assert.AreEqual(2, Directory.GetFiles(_dir).Length);
        }

        [TestMethod]
        public void Write_LeavesNoFileWhenNothingIsWritten()
        {
            Assert.IsNull(RegistryBackupFile.Write(_dir, "key.reg", _ => false));
            Assert.ThrowsExactly<IOException>(() => RegistryBackupFile.Write(_dir, "key.reg", _ => throw new IOException("disk")));

            Assert.AreEqual(0, Directory.GetFiles(_dir).Length);
        }
    }
}
