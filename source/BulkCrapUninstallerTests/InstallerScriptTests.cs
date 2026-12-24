using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class InstallerScriptTests
    {
        // The LZMA dictionary is allocated in full by the setup program when it extracts files
        private const int MaxDictionarySizeKb = 65536;

        private static string FindScript()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "installer", "BcuSetup.iss");
                if (File.Exists(candidate))
                    return candidate;
            }

            Assert.Inconclusive("installer\\BcuSetup.iss was not found above the test output folder");
            return null;
        }

        [TestMethod]
        public void LzmaDictionarySize_IsAtMost64MB()
        {
            var line = File.ReadLines(FindScript())
                .Select(x => x.Trim())
                .FirstOrDefault(x => x.StartsWith("LZMADictionarySize=", StringComparison.OrdinalIgnoreCase));

            Assert.IsNotNull(line, "LZMADictionarySize is not set");
            var sizeKb = int.Parse(line.Substring(line.IndexOf('=') + 1).Trim());
            Assert.IsLessThanOrEqualTo(MaxDictionarySizeKb, sizeKb);
        }

        [TestMethod]
        public void Compression_StaysLzma2Ultra()
        {
            var line = File.ReadLines(FindScript())
                .Select(x => x.Trim())
                .First(x => x.StartsWith("Compression=", StringComparison.OrdinalIgnoreCase));

            Assert.AreEqual("Compression=lzma2/ultra", line);
        }
    }
}
