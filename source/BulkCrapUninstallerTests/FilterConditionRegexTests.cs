using System;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Lists;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class FilterConditionRegexTests
    {
        private static readonly string LongRun = new string('a', 5000) + "!";

        private static ApplicationUninstallerEntry Entry(string name, string publisher = null)
        {
            return new ApplicationUninstallerEntry { RawDisplayName = name, Publisher = publisher };
        }

        private static FilterCondition Condition(string pattern, string property = nameof(ApplicationUninstallerEntry.DisplayName))
        {
            return new FilterCondition(pattern, ComparisonMethod.Regex, property);
        }

        [TestMethod]
        [DataRow("^Mozilla", "Mozilla Firefox", true)]
        [DataRow("^Mozilla", "The Mozilla", false)]
        [DataRow("fire.ox$", "Mozilla Firefox", false)]
        [DataRow("Fire.ox$", "Mozilla Firefox", true)]
        [DataRow("(?i)fire.ox$", "Mozilla Firefox", true)]
        [DataRow(@"\d{4}", "Visual C++ 2022", true)]
        [DataRow(@"^\w+ \w+$", "Mozilla Firefox", true)]
        [DataRow(@"^\w+ \w+$", "Visual C++ 2022", false)]
        [DataRow("a|b", "xbx", true)]
        [DataRow("", "anything", true)]
        // Constructs that the engine can only run with backtracking
        [DataRow(@"^(\w)\1", "aab", true)]
        [DataRow(@"^(\w)\1", "abb", false)]
        [DataRow("Fire(?=fox)", "Mozilla Firefox", true)]
        [DataRow("Fire(?!fox)", "Mozilla Firefox", false)]
        [DataRow("(?<=Mozilla )Firefox", "Mozilla Firefox", true)]
        [DataRow("(?>a+)b", "aaab", true)]
        public void Regex_ValidPattern_GivesTheResultOfRegexIsMatch(string pattern, string name, bool expected)
        {
            var condition = Condition(pattern);

            Assert.AreEqual(expected, condition.TestEntry(Entry(name)));
            Assert.AreEqual(expected,
                System.Text.RegularExpressions.Regex.IsMatch(name, pattern, System.Text.RegularExpressions.RegexOptions.CultureInvariant),
                "the test data agrees with Regex.IsMatch, which the condition called before");
            Assert.AreEqual(0, condition.RegexTimeouts);
            Assert.AreEqual(!expected, new FilterCondition(pattern, ComparisonMethod.Regex, nameof(ApplicationUninstallerEntry.DisplayName))
            {
                InvertResults = true
            }.TestEntry(Entry(name)));
        }

        [TestMethod]
        [DataRow("(")]
        [DataRow("[a")]
        [DataRow(@"\")]
        [DataRow("*a")]
        public void Regex_PatternThatIsNotValid_GivesNoResultAndDoesNotThrow(string pattern)
        {
            var condition = Condition(pattern);

            Assert.IsNull(condition.TestEntry(Entry("Mozilla Firefox")));
            Assert.IsNull(condition.TestEntry(Entry("Mozilla Firefox")), "the second test of the same pattern");
            Assert.AreEqual(0, condition.RegexTimeouts);
        }

        [TestMethod]
        public void Regex_AllProperties_MatchesWhenOnePropertyMatches()
        {
            var condition = Condition("^Example Software$", null);

            Assert.AreEqual(true, condition.TestEntry(Entry("Tool", "Example Software")));
            Assert.AreEqual(false, condition.TestEntry(Entry("Tool", "Other")));
        }

        [TestMethod]
        public void Regex_MorePatternsThanTheCacheHolds_GiveTheRightResults()
        {
            var entry = Entry("Tool 150");

            // Two passes: in the second one a part of the patterns is no longer in the cache
            for (var pass = 0; pass < 2; pass++)
            {
                for (var i = 0; i < 400; i++)
                {
                    Assert.AreEqual(i == 150, Condition("^Tool " + i + "$").TestEntry(entry), "pattern " + i);
                }
            }
        }

        [TestMethod]
        public void Regex_NestedQuantifier_EndsFastWithNoTimeout()
        {
            var condition = Condition("^(a+)+$");
            var watch = Stopwatch.StartNew();

            Assert.AreEqual(false, condition.TestEntry(Entry(LongRun)));
            Assert.AreEqual(true, condition.TestEntry(Entry(new string('a', 5000))));
            watch.Stop();

            Assert.AreEqual(0, condition.RegexTimeouts);
            Assert.IsTrue(watch.Elapsed < TimeSpan.FromSeconds(5), watch.Elapsed.ToString());
        }

        [TestMethod]
        public void Regex_BacktrackingPatternThatTakesTooLong_GivesNoResultAndCountsTheTimeout()
        {
            // The lookahead needs backtracking. The nested quantifier then needs a time that doubles with each character.
            var condition = Condition("^(?=a)(a+)+$");
            var watch = Stopwatch.StartNew();

            Assert.IsNull(condition.TestEntry(Entry(LongRun)));
            watch.Stop();

            Assert.AreEqual(1, condition.RegexTimeouts);
            Assert.IsTrue(watch.Elapsed >= FilterCondition.RegexMatchTimeout - TimeSpan.FromMilliseconds(50), watch.Elapsed.ToString());
            Assert.IsTrue(watch.Elapsed < TimeSpan.FromSeconds(10), watch.Elapsed.ToString());
            // The pattern still gives a result for a value that it can test in time
            Assert.AreEqual(true, condition.TestEntry(Entry("aaaa")));
            Assert.AreEqual(false, condition.TestEntry(Entry("aaab")));
            Assert.AreEqual(1, condition.RegexTimeouts);
        }

        [TestMethod]
        public void Regex_TimeoutWithInvertedResult_StaysWithoutResult()
        {
            var condition = Condition("^(?=a)(a+)+$");
            condition.InvertResults = true;

            Assert.IsNull(condition.TestEntry(Entry(LongRun)), "a test that did not end is not a match and not the inverse of one");
        }

        [TestMethod]
        public void Regex_MaxRegexTimeouts_StopsTheTestsOfTheCondition()
        {
            var limited = Condition("^(?=a)(a+)+$");
            limited.MaxRegexTimeouts = 2;
            Assert.AreEqual(0, Condition("a").MaxRegexTimeouts, "no limit by default");

            Assert.IsNull(limited.TestEntry(Entry(LongRun)));
            Assert.AreEqual(true, limited.TestEntry(Entry("aaaa")), "below the limit the pattern is tested");
            Assert.IsNull(limited.TestEntry(Entry(LongRun)));
            Assert.AreEqual(2, limited.RegexTimeouts);

            var watch = Stopwatch.StartNew();
            Assert.IsNull(limited.TestEntry(Entry(LongRun)));
            Assert.IsNull(limited.TestEntry(Entry("aaaa")), "at the limit the pattern is not tested again");
            watch.Stop();
            Assert.AreEqual(2, limited.RegexTimeouts);
            Assert.IsTrue(watch.Elapsed < FilterCondition.RegexMatchTimeout, watch.Elapsed.ToString());
        }

        [TestMethod]
        public void Regex_Timeouts_AreNotWrittenToAnUninstallListFile()
        {
            var condition = Condition("^(?=a)(a+)+$");
            condition.MaxRegexTimeouts = 3;
            Assert.IsNull(condition.TestEntry(Entry(LongRun)));
            var list = new UninstallList();
            list.Add(new Filter("Slow", false, condition));
            var folder = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "filter-regex-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var path = Path.Combine(folder, "list.bcul");
                list.SaveToFile(path);
                var text = File.ReadAllText(path);

                Assert.IsFalse(text.Contains("Timeout", StringComparison.OrdinalIgnoreCase), text);
                var read = UninstallList.ReadFromFile(path).Filters[0].ComparisonEntries[0];
                Assert.AreEqual("^(?=a)(a+)+$", read.FilterText);
                Assert.AreEqual(ComparisonMethod.Regex, read.ComparisonMethod);
                Assert.AreEqual(0, read.RegexTimeouts);
                Assert.AreEqual(0, read.MaxRegexTimeouts);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}
