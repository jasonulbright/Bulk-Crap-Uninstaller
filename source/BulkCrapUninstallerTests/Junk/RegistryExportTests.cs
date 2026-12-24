using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests.Junk
{
    [TestClass]
    public class RegistryExportTests
    {
        /// <summary>
        /// Reads name and string data lines of a .reg file the way regedit does: quoted strings use backslash escapes, @ is the default value.
        /// </summary>
        private static List<KeyValuePair<string, string>> ParseStringValues(string regText)
        {
            var result = new List<KeyValuePair<string, string>>();
            foreach (var line in regText.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.StartsWith("Windows Registry") || line.StartsWith("[")) continue;

                var pos = 0;
                string name;
                if (line[0] == '@') { name = string.Empty; pos = 1; }
                else name = ReadQuoted(line, ref pos);

                Assert.AreEqual('=', line[pos], "Expected = after the value name in: " + line);
                pos++;
                var data = ReadQuoted(line, ref pos);
                Assert.AreEqual(line.Length, pos, "Unexpected text after the value data in: " + line);
                result.Add(new KeyValuePair<string, string>(name, data));
            }
            return result;
        }

        private static string ReadQuoted(string line, ref int pos)
        {
            Assert.AreEqual('"', line[pos], "Expected an opening quote in: " + line);
            pos++;
            var sb = new StringBuilder();
            while (true)
            {
                Assert.IsTrue(pos < line.Length, "Unterminated string in: " + line);
                var c = line[pos++];
                if (c == '\\') sb.Append(line[pos++]);
                else if (c == '"') return sb.ToString();
                else sb.Append(c);
            }
        }

        [TestMethod]
        [DataRow(@"C:\Program Files\Contoso\app.exe", @"C:\Program Files\Contoso\app.exe")]
        [DataRow(@"C:\Users\x\Desktop\my ""quoted"" app.exe", @"RUNASADMIN ""x""")]
        [DataRow("plain", "")]
        [DataRow(@"trailing\", @"\\server\share\")]
        public void StringValueExport_RoundTripsNamesAndData(string name, string data)
        {
            var text = RegistryTools.CreateStringValuesExport(@"HKEY_CURRENT_USER\Software\Contoso",
                new KeyValuePair<string, string>(name, data));

            var parsed = ParseStringValues(text).Single();
            Assert.AreEqual(name, parsed.Key);
            Assert.AreEqual(data, parsed.Value);
        }

        [TestMethod]
        public void StringValueExport_WritesDefaultValueAsAt()
        {
            var text = RegistryTools.CreateStringValuesExport(@"HKEY_CURRENT_USER\Software\Contoso",
                new KeyValuePair<string, string>(string.Empty, "x"));

            StringAssert.Contains(text, "\r\n@=\"x\"");
            Assert.AreEqual(string.Empty, ParseStringValues(text).Single().Key);
        }

        [TestMethod]
        public void StringValueExport_EscapesPathNamesAsRegeditDoes()
        {
            var text = RegistryTools.CreateStringValuesExport(@"HKEY_CURRENT_USER\Software\Contoso",
                new KeyValuePair<string, string>(@"C:\Program Files\Contoso\app.exe", "~ RUNASADMIN"));

            StringAssert.Contains(text, "\"C:\\\\Program Files\\\\Contoso\\\\app.exe\"=\"~ RUNASADMIN\"");
        }

        [TestMethod]
        public void ExportRegistryStringValues_WritesUnicodeFile()
        {
            var dir = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var file = Path.Combine(dir, "values.reg");
                RegistryTools.ExportRegistryStringValues(file, @"HKEY_CURRENT_USER\Software\Contoso",
                    new KeyValuePair<string, string>(@"D:\Příklad\app.exe", "ž"));

                var parsed = ParseStringValues(File.ReadAllText(file, Encoding.Unicode)).Single();
                Assert.AreEqual(@"D:\Příklad\app.exe", parsed.Key);
                Assert.AreEqual("ž", parsed.Value);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [TestMethod]
        [DataRow(@"%SystemRoot%\System32\app.dll")]
        [DataRow(@"%ProgramFiles%\Contoso\a ""b"".exe,-100")]
        [DataRow("")]
        public void ExpandStringExport_KeepsVariablesAndWritesHex2WithTerminator(string value)
        {
            var text = RegistryValueJunk.CreateBinaryValueExport(@"HKEY_CURRENT_USER\Software\Contoso",
                @"C:\Program Files\Contoso\app.exe", Microsoft.Win32.RegistryValueKind.ExpandString,
                RegistryValueJunk.CreateExpandStringBytes(value));

            var line = text.Split("\r\n").Single(x => x.Contains("=hex(2):"));
            StringAssert.StartsWith(line, "\"C:\\\\Program Files\\\\Contoso\\\\app.exe\"=hex(2):");
            var hex = line.Substring(line.IndexOf("hex(2):", StringComparison.Ordinal) + "hex(2):".Length);
            var bytes = hex.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(h => Convert.ToByte(h, 16)).ToArray();

            Assert.AreEqual(value.Length * 2 + 2, bytes.Length);
            CollectionAssert.AreEqual(new byte[] { 0, 0 }, bytes[^2..]);
            Assert.AreEqual(value, Encoding.Unicode.GetString(bytes, 0, bytes.Length - 2));
        }

        [TestMethod]
        public void BinaryExport_StillRejectsOtherKinds()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => RegistryValueJunk.CreateBinaryValueExport(
                @"HKEY_CURRENT_USER\Software\Contoso", "a", Microsoft.Win32.RegistryValueKind.String, [1]));
        }

        [TestMethod]
        public void RegistryKeyBackup_FailsWhenNothingIsExported()
        {
            var dir = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var entry = new ApplicationUninstallerEntry { RawDisplayName = "Contoso" };
                var missingKey = @"HKEY_CURRENT_USER\Software\BcuTestsMissing-" + Guid.NewGuid().ToString("N");
                var junk = new RegistryKeyJunk(missingKey, entry, null);

                Assert.ThrowsExactly<IOException>(() => junk.Backup(dir));
                Assert.AreEqual(0, Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }
    }
}
