using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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

        private static readonly string[] VerbKeys =
        {
            @"Software\Classes\Directory\shell\BCUninstallerUninstall",
            @"Software\Classes\Directory\Background\shell\BCUninstallerUninstall",
            @"Software\Classes\exefile\shell\BCUninstallerUninstall"
        };

        private static List<string> RegistryLines() => File.ReadLines(FindScript())
            .Where(x => x.StartsWith("Root:", StringComparison.Ordinal) && x.Contains("BCUninstallerUninstall"))
            .ToList();

        private static string Subkey(string line) => Regex.Match(line, "Subkey: \"([^\"]+)\"").Groups[1].Value;

        private static string ValueData(string line) =>
            Regex.Match(line, "ValueData: \"((?:[^\"]|\"\")*)\"(?:;|$)").Groups[1].Value.Replace("\"\"", "\"");

        [TestMethod]
        public void ShellMenuTask_IsOptionalAndOffByDefault()
        {
            var task = File.ReadLines(FindScript()).Single(x => x.StartsWith("Name: \"shellmenu\"", StringComparison.Ordinal));

            StringAssert.Contains(task, "Flags: unchecked");
            StringAssert.Contains(task, "Check: IsNotPortable");
        }

        [TestMethod]
        public void ShellMenuVerbs_AreRegisteredPerMachineAndOnlyWithTheTask()
        {
            var lines = RegistryLines();

            Assert.AreEqual(9, lines.Count, "three verbs, each with a name, an icon and a command");
            foreach (var line in lines)
            {
                StringAssert.StartsWith(line, "Root: HKLM;", "per machine, not per user: " + line);
                StringAssert.Contains(line, "Tasks: shellmenu", line);
                StringAssert.Contains(line, "Check: IsNotPortable", line);
            }
            CollectionAssert.AreEquivalent(VerbKeys, lines.Select(Subkey).Where(x => !x.EndsWith("\\command")).Distinct().ToArray());
        }

        [TestMethod]
        public void ShellMenuVerbs_AreRemovedWhenBcuIsUninstalled()
        {
            foreach (var key in VerbKeys)
            {
                var nameLine = RegistryLines().Single(x => Subkey(x) == key && x.Contains("ValueName: \"\""));
                StringAssert.Contains(nameLine, "uninsdeletekey", "the key stays after the uninstall: " + key);
            }
        }

        [TestMethod]
        public void ShellMenuVerbs_HaveTheIconOfBcuAndANameFromTheMessages()
        {
            foreach (var key in VerbKeys)
            {
                var icon = RegistryLines().Single(x => Subkey(x) == key && x.Contains("ValueName: \"Icon\""));
                StringAssert.Contains(ValueData(icon), "{app}\\{#MyAppExeName}\"");
                var name = RegistryLines().Single(x => Subkey(x) == key && x.Contains("ValueName: \"\""));
                StringAssert.Contains(ValueData(name), "{cm:ShellMenuVerb}");
            }
            StringAssert.Contains(File.ReadAllText(FindScript()), "ShellMenuVerb=Uninstall with BCU");
            // The icon is the one of the program that the start menu shows
            StringAssert.Contains(File.ReadAllText(FindScript()), "#define MyAppExeName       \"BCUninstaller.exe\"");
        }

        [TestMethod]
        [DataRow(@"Software\Classes\Directory\shell\BCUninstallerUninstall", "--folder", "%1")]
        [DataRow(@"Software\Classes\Directory\Background\shell\BCUninstallerUninstall", "--folder", "%V")]
        [DataRow(@"Software\Classes\exefile\shell\BCUninstallerUninstall", "--exe", "%1")]
        public void ShellMenuCommand_QuotesBothPathsAndPutsThePathLast(string key, string option, string placeholder)
        {
            var command = ValueData(RegistryLines().Single(x => Subkey(x) == key + "\\command"));

            // The program, quoted, then the options of the right-click menu, then the quoted path as the last argument
            Assert.AreEqual($"\"{{code:ConsoleExePath}}\" uninstall --elevate --pause {option} \"{placeholder}\"", command);
            Assert.IsFalse(Regex.IsMatch(command, "(?<!\")%[1V](?!\")"), "an unquoted placeholder breaks at the first space");
        }

        [TestMethod]
        public void ShellMenuCommand_StartsTheConsoleProgramThatIsInstalled()
        {
            var script = File.ReadAllText(FindScript());

            StringAssert.Contains(script, "function ConsoleExePath(Param: String): String;");
            StringAssert.Contains(script, "{app}\\BCU-console.exe");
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
