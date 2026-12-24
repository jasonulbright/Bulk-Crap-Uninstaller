using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleCommandLineTests
    {
        [TestMethod]
        [DataRow(new string[0], false, StartupAction.ShowHelp)]
        [DataRow(new[] { "help" }, false, StartupAction.ShowHelp)]
        [DataRow(new[] { "HELP" }, false, StartupAction.ShowHelp)]
        [DataRow(new[] { "/?" }, false, StartupAction.ShowHelp)]
        [DataRow(new[] { "uninstall", "/?" }, false, StartupAction.ShowHelp)]
        [DataRow(new[] { "--version" }, false, StartupAction.ShowVersion)]
        [DataRow(new[] { "--VERSION" }, false, StartupAction.ShowVersion)]
        [DataRow(new[] { "list" }, false, StartupAction.Run)]
        [DataRow(new[] { "LIST", "/F=json" }, false, StartupAction.Run)]
        [DataRow(new[] { "export", "out.xml" }, false, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "a.bcul", "/N" }, false, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "a.bcul", "--dry-run" }, false, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "a.bcul" }, false, StartupAction.NotElevated)]
        [DataRow(new[] { "uninstall", "a.bcul", "/U", "/J=Good" }, false, StartupAction.NotElevated)]
        [DataRow(new[] { "uninstall", "a.bcul" }, true, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "--name", "/N" }, false, StartupAction.NotElevated)]
        [DataRow(new[] { "uninstall", "--name", "--dry-run" }, false, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "--name", "help" }, false, StartupAction.NotElevated)]
        [DataRow(new[] { "uninstall", "--name", "help" }, true, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "--name", "Edge", "/N" }, false, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "help" }, true, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "help" }, false, StartupAction.NotElevated)]
        [DataRow(new[] { "list", "help" }, false, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "a.bcul", "--bogus" }, false, StartupAction.Run)]
        [DataRow(new[] { "uninstall", "a.bcul", "--dry-run=maybe" }, false, StartupAction.Run)]
        [DataRow(new[] { "frobnicate" }, false, StartupAction.UnknownCommand)]
        [DataRow(new[] { "frobnicate" }, true, StartupAction.UnknownCommand)]
        public void Decide_ReturnsExpectedAction(string[] args, bool isElevated, StartupAction expected)
        {
            Assert.AreEqual(expected, CommandLine.Decide(args, isElevated));
        }

        [TestMethod]
        public void Decide_HelpWinsOverVersion()
        {
            Assert.AreEqual(StartupAction.ShowHelp, CommandLine.Decide(new[] { "--version", "help" }, false));
        }

        [TestMethod]
        [DataRow(new[] { "list" }, false)]
        [DataRow(new[] { "export", "a.xml" }, false)]
        [DataRow(new[] { "uninstall", "a.bcul", "/N" }, false)]
        [DataRow(new[] { "uninstall", "a.bcul" }, true)]
        public void RequiresElevation_OnlyForRealUninstall(string[] args, bool expected)
        {
            Assert.AreEqual(expected, CommandLine.RequiresElevation(args));
        }
    }
}
