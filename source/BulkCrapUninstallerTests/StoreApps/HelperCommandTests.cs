using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class HelperCommandTests
    {
        [TestMethod]
        public void Parse_AcceptsTheOriginalVerbs()
        {
            Assert.AreEqual(HelperVerb.LegacyQuery, HelperCommand.Parse(["/query"]).Verb);
            Assert.AreEqual(HelperVerb.LegacyQuery, HelperCommand.Parse(["/QUERY"]).Verb);

            var uninstall = HelperCommand.Parse(["/uninstall", "Contoso.Notes_1.0.0.0_x64__abc"]);
            Assert.AreEqual(HelperVerb.LegacyUninstall, uninstall.Verb);
            Assert.AreEqual("Contoso.Notes_1.0.0.0_x64__abc", uninstall.FullName);
        }

        [TestMethod]
        public void Parse_QueryDefaultsToCurrentUserMainPackages()
        {
            var command = HelperCommand.Parse(["query"]);

            Assert.AreEqual(HelperVerb.Query, command.Verb);
            Assert.AreEqual(QueryScope.CurrentUser, command.Scope);
            Assert.IsFalse(command.IncludeComponents);
        }

        [TestMethod]
        public void Parse_QueryReadsScopeAndComponentsOptions()
        {
            var command = HelperCommand.Parse(["query", "--scope", "all", "--components"]);

            Assert.AreEqual(QueryScope.AllUsers, command.Scope);
            Assert.IsTrue(command.IncludeComponents);
        }

        [TestMethod]
        [DataRow(new string[0])]
        [DataRow(new[] { "frobnicate" })]
        [DataRow(new[] { "query", "--scope" })]
        [DataRow(new[] { "query", "--scope", "everyone" })]
        [DataRow(new[] { "query", "--bogus" })]
        [DataRow(new[] { "/uninstall" })]
        [DataRow(new[] { "/uninstall", " " })]
        [DataRow(new[] { "/query", "extra" })]
        public void Parse_RejectsInvalidCommandLines(string[] args)
        {
            var command = HelperCommand.Parse(args);

            Assert.AreEqual(HelperVerb.Invalid, command.Verb);
            Assert.IsFalse(string.IsNullOrEmpty(command.Problem));
        }

        [TestMethod]
        public void Parse_RemoveReadsNameScopeAndTimeout()
        {
            var command = HelperCommand.Parse(["remove", "--full-name", "A_1.0.0.0_x64__b", "--scope", "all", "--timeout-seconds", "90"]);

            Assert.AreEqual(HelperVerb.Remove, command.Verb);
            Assert.AreEqual("A_1.0.0.0_x64__b", command.FullName);
            Assert.AreEqual(RemovalScope.AllUsers, command.RemovalScope);
            Assert.AreEqual(TimeSpan.FromSeconds(90), command.Timeout);
        }

        [TestMethod]
        public void Parse_RemoveDefaultsToTheCurrentUserAndTheDefaultTimeout()
        {
            var command = HelperCommand.Parse(["remove", "--full-name", "A_1.0.0.0_x64__b"]);

            Assert.AreEqual(RemovalScope.CurrentUser, command.RemovalScope);
            Assert.AreEqual(HelperCommand.DefaultRemovalTimeout, command.Timeout);
        }

        [TestMethod]
        public void Parse_PlanUsesTheSameOptions()
        {
            var command = HelperCommand.Parse(["plan", "--full-name", "A_1.0.0.0_x64__b", "--scope", "user"]);

            Assert.AreEqual(HelperVerb.Plan, command.Verb);
            Assert.AreEqual(RemovalScope.CurrentUser, command.RemovalScope);
        }

        [TestMethod]
        [DataRow(new[] { "remove" })]
        [DataRow(new[] { "remove", "--scope", "all" })]
        [DataRow(new[] { "remove", "--full-name" })]
        [DataRow(new[] { "remove", "--full-name", "A", "--scope", "everyone" })]
        [DataRow(new[] { "remove", "--full-name", "A", "--timeout-seconds", "0" })]
        [DataRow(new[] { "remove", "--full-name", "A", "--timeout-seconds", "abc" })]
        [DataRow(new[] { "remove", "--full-name", "A", "--timeout-seconds", "-5" })]
        [DataRow(new[] { "remove", "--full-name", "A", "--timeout-seconds", "2147484" })]
        [DataRow(new[] { "remove", "--full-name", "A", "--timeout-seconds", "2147483648" })]
        [DataRow(new[] { "remove", "--full-name", "A", "--deprovision-everything" })]
        [DataRow(new[] { "plan" })]
        public void Parse_RejectsInvalidRemoveCommandLines(string[] args)
        {
            Assert.AreEqual(HelperVerb.Invalid, HelperCommand.Parse(args).Verb);
        }

        [TestMethod]
        public void Parse_RemoveAcceptsTheLargestTimeoutThatAWaitCanTake()
        {
            var command = HelperCommand.Parse(["remove", "--full-name", "A", "--timeout-seconds", HelperCommand.MaxTimeoutSeconds.ToString()]);

            Assert.AreEqual(HelperVerb.Remove, command.Verb);
            Assert.IsTrue(command.Timeout.TotalMilliseconds <= int.MaxValue);
        }

        [TestMethod]
        public void ClampWaitTimeout_LimitsTheTimeoutToWhatAWaitHandleTakes()
        {
            var tooLong = TimeSpan.FromMilliseconds((double)int.MaxValue + 1);

            Assert.AreEqual(TimeSpan.FromMilliseconds(int.MaxValue), HelperCommand.ClampWaitTimeout(tooLong));
            Assert.AreEqual(TimeSpan.FromMilliseconds(int.MaxValue), HelperCommand.ClampWaitTimeout(TimeSpan.MaxValue));
            Assert.AreEqual(TimeSpan.FromMilliseconds(int.MaxValue), HelperCommand.ClampWaitTimeout(TimeSpan.FromMilliseconds(int.MaxValue)));
            Assert.AreEqual(TimeSpan.FromMinutes(10), HelperCommand.ClampWaitTimeout(TimeSpan.FromMinutes(10)));
            Assert.AreEqual(TimeSpan.FromSeconds(1), HelperCommand.ClampWaitTimeout(TimeSpan.FromSeconds(1)));
        }

        [TestMethod]
        public void Parse_RemoveAcceptsDeprovisionForAllUsers()
        {
            var command = HelperCommand.Parse(["remove", "--full-name", "A_1.0.0.0_x64__b", "--scope", "all", "--deprovision"]);

            Assert.AreEqual(HelperVerb.Remove, command.Verb);
            Assert.IsTrue(command.Deprovision);
            Assert.IsFalse(HelperCommand.Parse(["remove", "--full-name", "A_1.0.0.0_x64__b", "--scope", "all"]).Deprovision);
        }

        [TestMethod]
        [DataRow(new[] { "remove", "--full-name", "A", "--deprovision" })]
        [DataRow(new[] { "remove", "--full-name", "A", "--scope", "user", "--deprovision" })]
        [DataRow(new[] { "plan", "--full-name", "A", "--scope", "all", "--deprovision" })]
        public void Parse_RejectsDeprovisionWithoutRemovalForAllUsers(string[] args)
        {
            Assert.AreEqual(HelperVerb.Invalid, HelperCommand.Parse(args).Verb);
        }

        [TestMethod]
        public void Parse_RejectsNull()
        {
            Assert.AreEqual(HelperVerb.Invalid, HelperCommand.Parse(null).Verb);
        }
    }
}
