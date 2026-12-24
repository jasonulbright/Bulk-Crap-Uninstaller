using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ResxFormatStringTests
    {
        [TestMethod]
        [DataRow("{0)", false)]
        [DataRow("{0}", true)]
        [DataRow("{{0}", false)]
        [DataRow("{{0}}", true)]
        [DataRow("a {0,5:N2} b", true)]
        [DataRow("{x}", false)]
        [DataRow("}", false)]
        [DataRow("{", false)]
        public void TryGetArgumentCount_ValidatesCompositeFormat(string value, bool valid)
        {
            Assert.AreEqual(valid, TryGetMaxArgumentIndex(value, out _));
        }

        [TestMethod]
        public void EveryLocalisedResxValue_IsValidCompositeFormat()
        {
            var sourceDir = FindSourceDirectory();
            var errors = new List<string>();

            foreach (var file in Directory.EnumerateFiles(sourceDir, "*.resx", SearchOption.AllDirectories)
                         .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                                     && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var dot = name.LastIndexOf('.');
                if (dot < 0) continue;
                var baseName = name.Substring(0, dot);
                var neutralPath = Path.Combine(Path.GetDirectoryName(file)!, baseName + ".resx");
                if (!File.Exists(neutralPath)) continue;

                var neutral = ReadStrings(neutralPath);
                foreach (var pair in ReadStrings(file))
                {
                    if (!TryGetMaxArgumentIndex(pair.Value, out var max))
                    {
                        errors.Add($"{Path.GetFileName(file)}: '{pair.Key}' is not a valid format string: {pair.Value}");
                        continue;
                    }

                    if (neutral.TryGetValue(pair.Key, out var english)
                        && TryGetMaxArgumentIndex(english, out var englishMax) && max > englishMax)
                    {
                        errors.Add($"{Path.GetFileName(file)}: '{pair.Key}' uses argument {{{max}}} but the neutral value has {englishMax + 1} argument(s)");
                    }
                }
            }

            Assert.AreEqual(0, errors.Count, string.Join(Environment.NewLine, errors));
        }

        private static Dictionary<string, string> ReadStrings(string path)
        {
            return XDocument.Load(path).Root!.Elements("data")
                .Where(d => d.Attribute("type") == null && d.Attribute("mimetype") == null)
                .Where(d => d.Attribute("name") != null && d.Element("value") != null)
                .GroupBy(d => d.Attribute("name")!.Value)
                .ToDictionary(g => g.Key, g => g.First().Element("value")!.Value);
        }

        /// <summary>
        /// Parses a composite format string. Returns false for unbalanced braces or malformed items.
        /// maxIndex is -1 when the string has no format items.
        /// </summary>
        private static bool TryGetMaxArgumentIndex(string value, out int maxIndex)
        {
            maxIndex = -1;
            var i = 0;
            while (i < value.Length)
            {
                var c = value[i];
                if (c == '{')
                {
                    if (i + 1 < value.Length && value[i + 1] == '{') { i += 2; continue; }
                    var close = value.IndexOf('}', i);
                    if (close < 0) return false;
                    var item = value.Substring(i + 1, close - i - 1);
                    if (item.Contains('{')) return false;
                    var end = item.IndexOfAny(new[] { ',', ':' });
                    var indexText = end < 0 ? item : item.Substring(0, end);
                    if (indexText.Length == 0 || !indexText.All(char.IsAsciiDigit)) return false;
                    maxIndex = Math.Max(maxIndex, int.Parse(indexText));
                    i = close + 1;
                }
                else if (c == '}')
                {
                    if (i + 1 < value.Length && value[i + 1] == '}') { i += 2; continue; }
                    return false;
                }
                else i++;
            }
            return true;
        }

        private static string FindSourceDirectory()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "BulkCrapUninstaller.sln"))) return dir.FullName;
                dir = dir.Parent;
            }
            Assert.Fail("source directory not found");
            return null!;
        }
    }
}
