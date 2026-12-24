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
        public void Parse_RejectsNull()
        {
            Assert.AreEqual(HelperVerb.Invalid, HelperCommand.Parse(null).Verb);
        }
    }
}
