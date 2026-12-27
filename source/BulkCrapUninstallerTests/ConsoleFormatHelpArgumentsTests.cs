using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleFormatHelpArgumentsTests
    {
        [TestMethod]
        [DataRow("/F", "json")]
        [DataRow("/f", "JSON")]
        [DataRow("--format", "json")]
        [DataRow("/F=json", null)]
        public void Parse_FormatAsNextArgumentOrWithEquals_IsAccepted(string option, string value)
        {
            var args = value == null ? new[] { "list", option } : new[] { "list", option, value };

            var result = ArgumentParser.Parse(args);

            Assert.IsTrue(result.IsValid, result.Error);
            Assert.AreEqual(OutputFormat.Json, result.Format);
            Assert.AreEqual(OutputFormat.Json, ArgumentParser.PeekFormat(args));
        }

        [TestMethod]
        public void Parse_FormatWithoutValue_SaysAValueIsNeeded()
        {
            var result = ArgumentParser.Parse(new[] { "list", "/F" });

            Assert.IsFalse(result.IsValid);
            StringAssert.Contains(result.Error, "needs a value");
        }

        [TestMethod]
        [DataRow("/quiet")]
        [DataRow("/N")]
        [DataRow("/u")]
        [DataRow("--quiet")]
        [DataRow("/J=Good")]
        public void Parse_FormatFollowedByAnotherOption_SaysAValueIsNeeded(string next)
        {
            var result = ArgumentParser.Parse(new[] { "list", "/F", next });

            Assert.IsFalse(result.IsValid);
            StringAssert.Contains(result.Error, "needs a value");
        }

        [TestMethod]
        public void Parse_FormatFollowedByAnotherOption_KeepsTheOption()
        {
            var result = ArgumentParser.Parse(new[] { "list", "/F=json", "/N" });

            Assert.IsTrue(result.DryRun);
        }

        [TestMethod]
        public void Parse_FormatWithUnknownValue_NamesTheValue()
        {
            var result = ArgumentParser.Parse(new[] { "list", "/F", "yaml" });

            StringAssert.Contains(result.Error, "yaml");
        }

        [TestMethod]
        [DataRow("--help")]
        [DataRow("-h")]
        [DataRow("-H")]
        public void Decide_HelpOptions_ShowHelp(string option)
        {
            Assert.AreEqual(StartupAction.ShowHelp, CommandLine.Decide(new[] { option }, false));
            Assert.AreEqual(StartupAction.ShowHelp, CommandLine.Decide(new[] { "list", option }, false));
        }
    }
}
