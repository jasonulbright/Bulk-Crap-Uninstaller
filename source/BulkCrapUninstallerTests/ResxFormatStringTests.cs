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

        [TestMethod]
        public void NoResxFile_RepeatsAResourceName()
        {
            var errors = new List<string>();

            foreach (var file in EnumerateResxFiles(FindSourceDirectory()))
            {
                var repeated = XDocument.Load(file).Root!.Elements("data")
                    .Select(d => d.Attribute("name")?.Value)
                    .Where(n => n != null)
                    .GroupBy(n => n)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                // The build keeps the first entry and drops the others with warning MSB3568, so a repeated name hides a translation.
                errors.AddRange(repeated.Select(n => $"{Path.GetFileName(file)}: '{n}' is defined more than once"));
            }

            Assert.AreEqual(0, errors.Count, string.Join(Environment.NewLine, errors));
        }

        [TestMethod]
        public void EveryMainWindowLanguage_TranslatesTheMainMenuHeadings()
        {
            var windowsDir = Path.Combine(FindSourceDirectory(), "BulkCrapUninstaller", "Forms", "Windows");
            var headings = new[]
            {
                "fileToolStripMenuItem.Text", "viewToolStripMenuItem.Text", "basicOperationsToolStripMenuItem.Text",
                "advancedOperationsToolStripMenuItem.Text", "toolsToolStripMenuItem.Text", "helpToolStripMenuItem.Text"
            };
            var files = Directory.GetFiles(windowsDir, "MainWindow.*.resx");
            Assert.IsTrue(files.Length > 20, "Language files of the main window were not found");

            var errors = new List<string>();
            foreach (var file in files)
            {
                var strings = ReadStrings(file);
                errors.AddRange(headings.Where(h => !strings.TryGetValue(h, out var text) || string.IsNullOrWhiteSpace(text))
                    .Select(h => $"{Path.GetFileName(file)}: '{h}' is missing, so the menu heading is shown in English"));
            }

            Assert.AreEqual(0, errors.Count, string.Join(Environment.NewLine, errors));
        }

        [TestMethod]
        public void EveryLanguageFile_KeepsTheResourceNamesOfTheBaseline()
        {
            var sourceDir = FindSourceDirectory();
            var baselinePath = Path.Combine(sourceDir, "BulkCrapUninstallerTests", "ResxKeyBaseline.txt");

            if (Environment.GetEnvironmentVariable("BCU_UPDATE_RESX_BASELINE") == "1")
                File.WriteAllText(baselinePath, BuildKeyBaseline(sourceDir));

            var errors = new List<string>();
            string neutralPath = null;
            HashSet<string> neutralNames = null;
            var languageNames = new Dictionary<string, HashSet<string>>();
            var entries = 0;

            foreach (var line in File.ReadLines(baselinePath))
            {
                if (line.StartsWith("# ", StringComparison.Ordinal))
                {
                    var candidate = Path.Combine(sourceDir, line.Substring(2).Replace('/', Path.DirectorySeparatorChar));
                    if (!candidate.EndsWith(".resx", StringComparison.OrdinalIgnoreCase)) continue;
                    neutralPath = candidate;
                    neutralNames = File.Exists(neutralPath) ? ReadNames(neutralPath) : null;
                    languageNames.Clear();
                    continue;
                }

                var tab = line.IndexOf('\t');
                if (tab < 0 || neutralPath == null) continue;
                entries++;
                var name = line.Substring(0, tab);
                // A name that the neutral file no longer has is not needed in the language files.
                if (neutralNames == null || !neutralNames.Contains(name)) continue;

                foreach (var language in line.Substring(tab + 1).Split(','))
                {
                    var languagePath = Path.ChangeExtension(neutralPath, null) + "." + language + ".resx";
                    if (!languageNames.TryGetValue(language, out var names))
                    {
                        names = File.Exists(languagePath) ? ReadNames(languagePath) : new HashSet<string>();
                        languageNames.Add(language, names);
                    }

                    if (!names.Contains(name))
                        errors.Add($"{Path.GetFileName(languagePath)}: '{name}' was removed, so its text is shown in English");
                }
            }

            Assert.IsTrue(entries > 1000, "The baseline of resource names was not read");
            Assert.AreEqual(0, errors.Count, string.Join(Environment.NewLine, errors.Take(50)));
        }

        private static HashSet<string> ReadNames(string path)
        {
            return XDocument.Load(path).Root!.Elements("data")
                .Select(d => d.Attribute("name")?.Value)
                .Where(n => n != null)
                .ToHashSet();
        }

        private static string BuildKeyBaseline(string sourceDir)
        {
            var sections = new SortedDictionary<string, SortedDictionary<string, SortedSet<string>>>(StringComparer.Ordinal);
            foreach (var file in EnumerateResxFiles(sourceDir))
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                var dot = stem.LastIndexOf('.');
                if (dot < 0) continue;
                var neutralPath = Path.Combine(Path.GetDirectoryName(file)!, stem.Substring(0, dot) + ".resx");
                if (!File.Exists(neutralPath)) continue;

                var section = Path.GetRelativePath(sourceDir, neutralPath).Replace(Path.DirectorySeparatorChar, '/');
                if (!sections.TryGetValue(section, out var names))
                    sections.Add(section, names = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal));
                foreach (var name in ReadNames(file))
                {
                    if (!names.TryGetValue(name, out var languages))
                        names.Add(name, languages = new SortedSet<string>(StringComparer.Ordinal));
                    languages.Add(stem.Substring(dot + 1));
                }
            }

            var lines = new List<string>
            {
                "# Resource names that each language file must keep while the neutral file has them.",
                "# Format: a line \"# <neutral file>\" starts a section; then \"<name><TAB><languages>\".",
                "# Regenerate: run the test ResxFormatStringTests.EveryLanguageFile_KeepsTheResourceNamesOfTheBaseline with BCU_UPDATE_RESX_BASELINE=1."
            };
            foreach (var section in sections)
            {
                lines.Add("# " + section.Key);
                lines.AddRange(section.Value.Select(x => x.Key + "\t" + string.Join(",", x.Value)));
            }

            return string.Join("\n", lines) + "\n";
        }

        private static IEnumerable<string> EnumerateResxFiles(string sourceDir)
        {
            return Directory.EnumerateFiles(sourceDir, "*.resx", SearchOption.AllDirectories)
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                            && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));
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
