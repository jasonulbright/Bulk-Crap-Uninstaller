using System;
using System.Collections.Generic;
using System.Text;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Junk.Confidence;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleArgumentsTests
    {
        [TestMethod]
        [DataRow("VeryGood", ConfidenceLevel.VeryGood)]
        [DataRow("verygood", ConfidenceLevel.VeryGood)]
        [DataRow("GOOD", ConfidenceLevel.Good)]
        [DataRow("Questionable", ConfidenceLevel.Questionable)]
        [DataRow("bad", ConfidenceLevel.Bad)]
        [DataRow("Unknown", ConfidenceLevel.Unknown)]
        public void TryParseJunkLevel_Names_AreCaseInsensitive(string text, ConfidenceLevel expected)
        {
            Assert.IsTrue(ArgumentParser.TryParseJunkLevel(text, out var level));
            Assert.AreEqual(expected, level);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow(null)]
        [DataRow("9")]
        [DataRow("12")]
        [DataRow("0")]
        [DataRow("-1")]
        [DataRow("Good,Bad")]
        [DataRow(" Good")]
        [DataRow("Excellent")]
        public void TryParseJunkLevel_NumbersListsAndUnknownNames_AreRejected(string text)
        {
            Assert.IsFalse(ArgumentParser.TryParseJunkLevel(text, out _));
        }

        [TestMethod]
        public void Parse_JunkSwitchWithoutLevel_DefaultsToVeryGood()
        {
            var result = ArgumentParser.Parse(new[] { "uninstall", "a.bcul", "/J" });

            Assert.IsTrue(result.IsValid);
            Assert.AreEqual(ConfidenceLevel.VeryGood, result.JunkLevel);
        }

        [TestMethod]
        public void Parse_NumericJunkLevel_IsInvalid()
        {
            var result = ArgumentParser.Parse(new[] { "uninstall", "a.bcul", "/J=9" });

            Assert.IsFalse(result.IsValid);
            StringAssert.Contains(result.Error, "VeryGood");
        }

        [TestMethod]
        public void Parse_LongJunkSwitch_IsCaseInsensitive()
        {
            var result = ArgumentParser.Parse(new[] { "uninstall", "a.bcul", "--junk=good" });

            Assert.AreEqual(ConfidenceLevel.Good, result.JunkLevel);
        }

        [TestMethod]
        public void Parse_AllSwitchesInBothSpellings()
        {
            var result = ArgumentParser.Parse(new[] { "uninstall", "a.bcul", "/q", "/U", "/v", "--dry-run", "--quiet", "/F=JSON" });

            Assert.IsTrue(result.IsValid);
            Assert.AreEqual("uninstall", result.Command);
            CollectionAssert.AreEqual(new[] { "a.bcul" }, result.Positionals);
            Assert.IsTrue(result.PreferQuietUninstallers);
            Assert.IsTrue(result.Unattended);
            Assert.IsTrue(result.Verbose);
            Assert.IsTrue(result.DryRun);
            Assert.IsTrue(result.Quiet);
            Assert.AreEqual(OutputFormat.Json, result.Format);
        }

        [TestMethod]
        public void Parse_QuietIsNotPreferQuietUninstallers()
        {
            var result = ArgumentParser.Parse(new[] { "list", "--quiet" });

            Assert.IsTrue(result.Quiet);
            Assert.IsFalse(result.PreferQuietUninstallers);
        }

        [TestMethod]
        public void Parse_UnknownSwitch_IsInvalid()
        {
            var result = ArgumentParser.Parse(new[] { "uninstall", "a.bcul", "--yes" });

            Assert.IsFalse(result.IsValid);
            StringAssert.Contains(result.Error, "--yes");
        }

        [TestMethod]
        public void Parse_FlagWithValue_IsInvalid()
        {
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list", "/N=1" }).IsValid);
        }

        [TestMethod]
        public void Parse_UnsupportedFormat_IsInvalid()
        {
            var result = ArgumentParser.Parse(new[] { "list", "--format=yaml" });

            Assert.IsFalse(result.IsValid);
            StringAssert.Contains(result.Error, "yaml");
        }

        [TestMethod]
        public void Parse_FirstErrorIsKept()
        {
            var result = ArgumentParser.Parse(new[] { "list", "--first", "--second" });

            StringAssert.Contains(result.Error, "--first");
        }

        [TestMethod]
        public void PeekFormat_FindsFormatEvenWhenLineIsInvalid()
        {
            Assert.AreEqual(OutputFormat.Json, ArgumentParser.PeekFormat(new[] { "list", "--bogus", "--format=json" }));
            Assert.AreEqual(OutputFormat.None, ArgumentParser.PeekFormat(new[] { "list" }));
        }

        [TestMethod]
        public void ChooseEncoding_RedirectedOrMachineReadable_IsUtf8WithoutBom()
        {
            foreach (var (output, error, machine) in new[] { (true, false, false), (false, true, false), (false, false, true) })
            {
                var encoding = ConsoleEncoding.Choose(output, error, machine);

                Assert.AreEqual(Encoding.UTF8.CodePage, encoding.CodePage);
                Assert.AreEqual(0, encoding.GetPreamble().Length);
            }
        }

        [TestMethod]
        public void ChooseEncoding_Interactive_KeepsUnicode()
        {
            Assert.AreEqual(Encoding.Unicode.CodePage, ConsoleEncoding.Choose(false, false, false).CodePage);
        }
    }

    [TestClass]
    public class ConsoleExitCodeTests
    {
        private static IReadOnlyCollection<UninstallStatus> S(params UninstallStatus[] statuses) => statuses;

        [TestMethod]
        public void Codes_KeepDocumentedValues()
        {
            Assert.AreEqual(0, ExitCodes.Success);
            Assert.AreEqual(2, ExitCodes.SomeFailed);
            Assert.AreEqual(3, ExitCodes.AllFailed);
            Assert.AreEqual(4, ExitCodes.AmbiguousMatch);
            Assert.AreEqual(13, ExitCodes.UnexpectedError);
            Assert.AreEqual(87, ExitCodes.InvalidSyntax);
            Assert.AreEqual(740, ExitCodes.NotElevated);
            Assert.AreEqual(1168, ExitCodes.NoMatch);
            Assert.AreEqual(1223, ExitCodes.Cancelled);
        }

        [TestMethod]
        public void Codes_AreDistinct()
        {
            var codes = new[]
            {
                ExitCodes.Success, ExitCodes.SomeFailed, ExitCodes.AllFailed, ExitCodes.AmbiguousMatch, ExitCodes.UnexpectedError,
                ExitCodes.InvalidSyntax, ExitCodes.NotElevated, ExitCodes.NoMatch, ExitCodes.Cancelled
            };

            Assert.AreEqual(codes.Length, new HashSet<int>(codes).Count);
        }

        [TestMethod]
        public void ForUninstall_AllCompleted_IsSuccess()
        {
            Assert.AreEqual(ExitCodes.Success,
                ExitCodes.ForUninstall(S(UninstallStatus.Completed, UninstallStatus.Completed), false, 0));
        }

        [TestMethod]
        public void ForUninstall_SomeFailed()
        {
            Assert.AreEqual(ExitCodes.SomeFailed,
                ExitCodes.ForUninstall(S(UninstallStatus.Completed, UninstallStatus.Failed), false, 0));
        }

        [TestMethod]
        public void ForUninstall_AllFailed()
        {
            Assert.AreEqual(ExitCodes.AllFailed,
                ExitCodes.ForUninstall(S(UninstallStatus.Failed, UninstallStatus.Invalid), false, 0));
        }

        [TestMethod]
        [DataRow(UninstallStatus.Skipped)]
        [DataRow(UninstallStatus.Protected)]
        [DataRow(UninstallStatus.Invalid)]
        public void ForUninstall_AnythingButCompleted_CountsAsFailure(UninstallStatus status)
        {
            Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.ForUninstall(S(status), false, 0));
        }

        [TestMethod]
        public void ForUninstall_JunkFailureAfterCompletedUninstall_IsSomeFailed()
        {
            Assert.AreEqual(ExitCodes.SomeFailed,
                ExitCodes.ForUninstall(S(UninstallStatus.Completed), false, 1));
        }

        [TestMethod]
        public void ForUninstall_NothingMatched_IsNoMatch()
        {
            Assert.AreEqual(ExitCodes.NoMatch, ExitCodes.ForUninstall(S(), false, 0));
        }

        [TestMethod]
        public void ForUninstall_Cancelled_WinsOverEverything()
        {
            Assert.AreEqual(ExitCodes.Cancelled,
                ExitCodes.ForUninstall(S(UninstallStatus.Failed), true, 3));
            Assert.AreEqual(ExitCodes.Cancelled, ExitCodes.ForUninstall(S(), true, 0));
        }

        [TestMethod]
        public void Describe_NamesEveryCode()
        {
            foreach (var code in new[] { 0, 2, 3, 4, 13, 87, 740, 1168, 1223 })
                Assert.AreNotEqual("Unknown", ExitCodes.Describe(code));
            Assert.AreEqual("Unknown", ExitCodes.Describe(99));
        }
    }
}
