using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     --folder and --exe select an application by the path that the right-click menu of Explorer passes.
    ///     A path that matches nothing or more than one application never selects anything.
    ///     The entries are built in code and every uninstall is a dry run. Nothing here scans the machine or starts a process.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ConsoleShellSelectorTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

        private static string Folder(string name) => Path.Combine(ProgramFiles, name);

        private static ApplicationUninstallerEntry App(string name, string folder, bool withUninstaller = true)
        {
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = name,
                RegistryKeyName = name.Replace(' ', '_'),
                InstallLocation = folder,
                UninstallerKind = UninstallerType.InnoSetup,
                IsValid = true
            };
            if (withUninstaller)
                entry.UninstallString = $"\"{Path.Combine(folder, "unins000.exe")}\" /SILENT";
            return entry;
        }

        private static List<ApplicationUninstallerEntry> Alpha() => new()
        {
            App("Zq Selector Alpha", Folder("Zq Selector Alpha")),
            App("Zq Selector Beta", Folder("Zq Selector Beta"))
        };

        private static AppFilter Filter(params string[] args)
        {
            var parsed = ArgumentParser.Parse(new[] { "uninstall" }.Concat(args).ToArray());
            Assert.IsTrue(parsed.IsValid, parsed.Error);
            Assert.IsTrue(AppFilter.TryCreate(parsed, out var filter, out var error), error);
            return filter;
        }

        private static string[] Names(AppFilter filter, IEnumerable<ApplicationUninstallerEntry> entries) =>
            filter.Apply(entries).Select(x => x.DisplayName).OrderBy(x => x).ToArray();

        // --- --folder

        [TestMethod]
        public void Folder_IsTheInstallFolder_SelectsThatApplicationOnly()
        {
            var names = Names(Filter("--folder", Folder("Zq Selector Alpha")), Alpha());

            CollectionAssert.AreEqual(new[] { "Zq Selector Alpha" }, names);
        }

        [TestMethod]
        public void Folder_OtherCaseAndTrailingBackslash_StillSelects()
        {
            var text = Folder("ZQ SELECTOR ALPHA").ToLowerInvariant() + "\\";

            CollectionAssert.AreEqual(new[] { "Zq Selector Alpha" }, Names(Filter("--folder=" + text), Alpha()));
        }

        [TestMethod]
        public void Folder_ExtendedLengthPrefix_StillSelects()
        {
            CollectionAssert.AreEqual(new[] { "Zq Selector Alpha" },
                Names(Filter("--folder", @"\\?\" + Folder("Zq Selector Alpha")), Alpha()));
        }

        [TestMethod]
        public void Folder_AFolderBelowTheInstallFolder_SelectsNothing()
        {
            // A subfolder is not the application: a guess from the path would hit the wrong program
            Assert.AreEqual(0, Names(Filter("--folder", Path.Combine(Folder("Zq Selector Alpha"), "bin")), Alpha()).Length);
        }

        [TestMethod]
        public void Folder_TheFolderThatHoldsTheInstallFolder_SelectsNothing()
        {
            Assert.AreEqual(0, Names(Filter("--folder", ProgramFiles), Alpha()).Length);
        }

        [TestMethod]
        public void Folder_ProgramFilesAsInstallLocationOfAnEntry_SelectsNothing()
        {
            // An entry whose location is Program Files itself holds the files of many programs
            var entries = new List<ApplicationUninstallerEntry> { App("Zq Selector Wide", ProgramFiles) };

            Assert.AreEqual(0, Names(Filter("--folder", ProgramFiles), entries).Length);
        }

        [TestMethod]
        public void Folder_NoApplicationHasIt_SelectsNothingAndTheSelectionIsNoMatch()
        {
            var matched = Filter("--folder", Folder("Zq Not Installed")).Apply(Alpha()).ToList();

            Assert.AreEqual(ExitCodes.NoMatch, ExitCodes.ForSelection(matched.Count, true));
        }

        [TestMethod]
        public void Folder_SeveralApplicationsInOneFolder_AreAllMatchedSoTheSelectionIsAmbiguous()
        {
            var entries = new List<ApplicationUninstallerEntry>
            {
                App("Zq Suite Writer", Folder("Zq Suite")), App("Zq Suite Viewer", Folder("Zq Suite"))
            };

            var matched = Filter("--folder", Folder("Zq Suite")).Apply(entries).ToList();

            Assert.AreEqual(2, matched.Count);
            Assert.AreEqual(ExitCodes.AmbiguousMatch, ExitCodes.ForSelection(matched.Count, true));
        }

        [TestMethod]
        public void Folder_WithName_BothMustMatch()
        {
            Assert.AreEqual(0, Names(Filter("--folder", Folder("Zq Selector Alpha"), "--name", "Beta"), Alpha()).Length);
            Assert.AreEqual(1, Names(Filter("--folder", Folder("Zq Selector Alpha"), "--name", "Alpha"), Alpha()).Length);
        }

        // --- --exe

        [TestMethod]
        public void Exe_InsideTheInstallFolder_SelectsThatApplication()
        {
            var exe = Path.Combine(Folder("Zq Selector Alpha"), "bin", "alpha.exe");

            CollectionAssert.AreEqual(new[] { "Zq Selector Alpha" }, Names(Filter("--exe", exe), Alpha()));
        }

        [TestMethod]
        public void Exe_OutsideEveryInstallFolder_SelectsNothing()
        {
            var exe = Path.Combine(Environment.SystemDirectory, "notepad.exe");

            Assert.AreEqual(0, Names(Filter("--exe", exe), Alpha()).Length);
        }

        [TestMethod]
        public void Exe_BesideTheInstallFolderWithTheSamePrefix_SelectsNothing()
        {
            // "Zq Selector Alpha2" starts with the text of "Zq Selector Alpha" but is not inside it
            var exe = Path.Combine(Folder("Zq Selector Alpha2"), "alpha.exe");

            Assert.AreEqual(0, Names(Filter("--exe", exe), Alpha()).Length);
        }

        [TestMethod]
        public void Exe_DirectlyInProgramFiles_SelectsNothing()
        {
            // An entry that points at Program Files would otherwise own every program file there
            var entries = new List<ApplicationUninstallerEntry> { App("Zq Selector Wide", ProgramFiles) };

            Assert.AreEqual(0, Names(Filter("--exe", Path.Combine(ProgramFiles, "stray.exe")), entries).Length);
        }

        [TestMethod]
        public void Exe_InAFolderWithNoProofThatItBelongsToTheApplication_SelectsNothing()
        {
            // No uninstaller in the folder and a folder name that is not the name of the product: the folder is only a weak guess
            var entries = new List<ApplicationUninstallerEntry> { App("Zq Selector Gamma", Folder("Zq Folder Of Another Name"), false) };
            var exe = Path.Combine(Folder("Zq Folder Of Another Name"), "gamma.exe");

            Assert.AreEqual(0, Names(Filter("--exe", exe), entries).Length);
        }

        [TestMethod]
        public void Exe_InsideTwoInstallFolders_MatchesBothSoTheSelectionIsAmbiguous()
        {
            var entries = new List<ApplicationUninstallerEntry>
            {
                App("Zq Nested Outer", Folder("Zq Nested")), App("Zq Nested Inner", Path.Combine(Folder("Zq Nested"), "Inner"))
            };
            var exe = Path.Combine(Folder("Zq Nested"), "Inner", "inner.exe");

            var matched = Filter("--exe", exe).Apply(entries).ToList();

            Assert.AreEqual(2, matched.Count, "A path that fits two applications is never resolved by a guess");
            Assert.AreEqual(ExitCodes.AmbiguousMatch, ExitCodes.ForSelection(matched.Count, true));
        }

        [TestMethod]
        public void Exe_IsTheInstallFolderItself_SelectsNothing()
        {
            Assert.AreEqual(0, Names(Filter("--exe", Folder("Zq Selector Alpha")), Alpha()).Length);
        }

        // --- the command line

        [TestMethod]
        public void Parse_FolderAndExe_AreSelectionOptions()
        {
            var parsed = ArgumentParser.Parse(new[] { "uninstall", "--folder", @"C:\Program Files\Contoso", "--elevate", "--pause" });

            Assert.IsTrue(parsed.IsValid, parsed.Error);
            Assert.IsTrue(parsed.HasSelectors);
            Assert.IsTrue(parsed.Elevate);
            Assert.IsTrue(parsed.Pause);
            Assert.AreEqual(@"C:\Program Files\Contoso", parsed.Folder);
        }

        [TestMethod]
        public void Parse_ListAcceptsFolderAndExe()
        {
            Assert.IsTrue(ArgumentParser.Parse(new[] { "list", "--folder", @"C:\Program Files\Contoso" }).IsValid);
            Assert.IsTrue(ArgumentParser.Parse(new[] { "list", "--exe", @"C:\Program Files\Contoso\a.exe" }).IsValid);
        }

        [TestMethod]
        [DataRow("--folder")]
        [DataRow("--exe")]
        public void Parse_AllWithAPath_IsRefused(string option)
        {
            var parsed = ArgumentParser.Parse(new[] { "uninstall", option, @"C:\Program Files\Contoso\a.exe", "--all" });

            Assert.IsFalse(parsed.IsValid);
            StringAssert.Contains(parsed.Error, "--all");
        }

        [TestMethod]
        [DataRow("--folder")]
        [DataRow("--exe")]
        public void Parse_JunkRemoveRefusesAPath(string option)
        {
            var parsed = ArgumentParser.Parse(new[] { "junk", "remove", "--orphans", "--level=Good", "--yes", option, @"C:\Program Files\Contoso" });

            Assert.IsFalse(parsed.IsValid);
            StringAssert.Contains(parsed.Error, option);
        }

        [TestMethod]
        public void Parse_ElevateWithAFormat_IsRefused()
        {
            var parsed = ArgumentParser.Parse(new[] { "uninstall", "--name", "x", "--elevate", "/F=json" });

            Assert.IsFalse(parsed.IsValid);
            StringAssert.Contains(parsed.Error, "--elevate");
        }

        [TestMethod]
        public void Parse_ElevateForList_IsRefused()
        {
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list", "--elevate" }).IsValid);
        }

        [TestMethod]
        public void Parse_AMissingValue_IsRefused()
        {
            Assert.IsFalse(ArgumentParser.Parse(new[] { "uninstall", "--folder", "--elevate" }).IsValid);
        }

        [TestMethod]
        [DataRow("relative\\folder", "full path")]
        [DataRow("C:\\", "root of a drive")]
        [DataRow("C:\\Program Files\\Co*", "one path")]
        [DataRow("C:\\Program Files\\Contoso\" --elevate --pause", "quote")]
        public void Filter_AnUnusableFolder_IsRefusedWithAReason(string folder, string reason)
        {
            var parsed = ArgumentParser.Parse(new[] { "uninstall", "--folder=" + folder });

            Assert.IsFalse(AppFilter.TryCreate(parsed, out _, out var error));
            StringAssert.Contains(error, reason);
        }

        [TestMethod]
        public void Filter_AnExeThatEndsWithABackslash_IsRefused()
        {
            var parsed = ArgumentParser.Parse(new[] { "uninstall", "--exe", @"C:\Program Files\Contoso\" });

            Assert.IsFalse(AppFilter.TryCreate(parsed, out _, out var error));
            StringAssert.Contains(error, "program file");
        }

        [TestMethod]
        public void Decide_AnUninstallWithAPath_NeedsElevationLikeEveryUninstall()
        {
            var args = new[] { "uninstall", "--folder", Folder("Zq Selector Alpha"), "--elevate", "--pause" };

            Assert.AreEqual(StartupAction.NotElevated, CommandLine.Decide(args, false));
            Assert.AreEqual(StartupAction.Run, CommandLine.Decide(args, true));
        }

        // --- --elevate: the arguments of the elevated copy

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CommandLineToArgvW(string commandLine, out int count);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        private static string[] SplitLikeWindows(string commandLine)
        {
            var pointer = CommandLineToArgvW("program.exe " + commandLine, out var count);
            try
            {
                return Enumerable.Range(1, count - 1).Select(i => Marshal.PtrToStringUni(Marshal.ReadIntPtr(pointer, i * IntPtr.Size))).ToArray();
            }
            finally
            {
                LocalFree(pointer);
            }
        }

        [TestMethod]
        [DataRow(@"C:\Program Files\Zq Alpha")]
        [DataRow(@"C:\Program Files\Zq Alpha\")]
        [DataRow(@"C:\Tools\a""b")]
        [DataRow(@"C:\Tools\ends with spaces  ")]
        [DataRow("")]
        [DataRow(@"D:\Spiele\Größe café 日本語")]
        [DataRow(@"\\?\C:\Program Files\x\\")]
        public void QuoteArgument_Windows_SplitsItBackToTheSameText(string argument)
        {
            var back = SplitLikeWindows(Elevation.BuildCommandLine(new[] { "uninstall", argument, "--pause" }));

            CollectionAssert.AreEqual(new[] { "uninstall", argument, "--pause" }, back);
        }

        [TestMethod]
        public void ForElevatedCopy_DropsElevate_AndAddsPauseOnce()
        {
            var args = Elevation.ForElevatedCopy(new[] { "uninstall", "--folder", "x", "--ELEVATE" });
            CollectionAssert.AreEqual(new[] { "uninstall", "--folder", "x", "--pause" }, args);

            var already = Elevation.ForElevatedCopy(new[] { "uninstall", "--pause", "--elevate" });
            CollectionAssert.AreEqual(new[] { "uninstall", "--pause" }, already);
        }

        // --- the console entry point with a fake scan

        private Func<ListGenerationProgress.ListGenerationCallback, ICollection<FactoryFailure>, IList<ApplicationUninstallerEntry>> _scanner;
        private Func<ProcessStartInfo, Process> _starter;
        private Dictionary<PropertyInfo, object> _settings;
        private TextWriter _out, _error;
        private CultureInfo _culture, _uiCulture;
        private int _starts;
        private List<ApplicationUninstallerEntry> _entries;

        [TestInitialize]
        public void Setup()
        {
            _settings = typeof(UninstallToolsGlobalConfig).GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(x => x.CanRead && x.SetMethod is { IsPublic: true })
                .ToDictionary(x => x, x => x.GetValue(null));
            _out = Console.Out;
            _error = Console.Error;
            _culture = Thread.CurrentThread.CurrentCulture;
            _uiCulture = Thread.CurrentThread.CurrentUICulture;

            _starts = 0;
            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = _ =>
            {
                Interlocked.Increment(ref _starts);
                throw new InvalidOperationException("A test must not start a process.");
            };

            _entries = Alpha();
            _scanner = Program.Scanner;
            Program.Scanner = (_, _) => _entries;
        }

        [TestCleanup]
        public void Cleanup()
        {
            Program.Scanner = _scanner;
            UninstallManager.ProcessStarter = _starter;
            Console.SetOut(_out);
            Console.SetError(_error);
            Thread.CurrentThread.CurrentCulture = _culture;
            Thread.CurrentThread.CurrentUICulture = _uiCulture;
            foreach (var setting in _settings)
                setting.Key.SetValue(null, setting.Value);
        }

        private int Run(out JsonElement json, out string error, params string[] args)
        {
            foreach (var field in new[] { "_resultWritten", "_cancelRequested" })
                typeof(Program).GetField(field, PrivateStatic)?.SetValue(null, false);
            typeof(Program).GetField("_sources", PrivateStatic).SetValue(null, null);

            var outWriter = new StringWriter();
            var errorWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errorWriter);

            var code = (int)typeof(Program).GetMethod("Main", PrivateStatic).Invoke(null, new object[] { args });

            error = errorWriter.ToString();
            json = JsonDocument.Parse(outWriter.ToString()).RootElement.Clone();
            Assert.AreEqual(0, _starts, "A process was started.");
            return code;
        }

        private static string[] MatchedNames(JsonElement json) =>
            json.GetProperty("Matched").EnumerateArray().Select(x => x.GetProperty("DisplayName").GetString()).OrderBy(x => x).ToArray();

        [TestMethod]
        public void UninstallFolder_OfOneApplication_DryRunMatchesItOnly()
        {
            var code = Run(out var json, out var error, "uninstall", "--folder", Folder("Zq Selector Alpha"), "/N", "/F=json");

            Assert.AreEqual(ExitCodes.Success, code, error);
            CollectionAssert.AreEqual(new[] { "Zq Selector Alpha" }, MatchedNames(json));
        }

        [TestMethod]
        public void UninstallExe_InsideOneApplication_DryRunMatchesItOnly()
        {
            var exe = Path.Combine(Folder("Zq Selector Beta"), "beta.exe");

            var code = Run(out var json, out var error, "uninstall", "--exe", exe, "/N", "/F=json");

            Assert.AreEqual(ExitCodes.Success, code, error);
            CollectionAssert.AreEqual(new[] { "Zq Selector Beta" }, MatchedNames(json));
        }

        [TestMethod]
        public void UninstallFolder_OfNoApplication_ExitsWith1168AndChangesNothing()
        {
            var code = Run(out var json, out _, "uninstall", "--folder", Folder("Zq Not Installed"), "/N", "/F=json");

            Assert.AreEqual(ExitCodes.NoMatch, code);
            Assert.AreEqual(ExitCodes.NoMatch, json.GetProperty("ExitCode").GetInt32());
        }

        [TestMethod]
        public void UninstallExe_InsideTwoApplications_ExitsWith4AndListsBoth()
        {
            _entries = new List<ApplicationUninstallerEntry>
            {
                App("Zq Nested Outer", Folder("Zq Nested")), App("Zq Nested Inner", Path.Combine(Folder("Zq Nested"), "Inner"))
            };

            var code = Run(out var json, out var error, "uninstall", "--exe", Path.Combine(Folder("Zq Nested"), "Inner", "inner.exe"), "/N", "/F=json");

            Assert.AreEqual(ExitCodes.AmbiguousMatch, code);
            CollectionAssert.AreEqual(new[] { "Zq Nested Inner", "Zq Nested Outer" }, MatchedNames(json));
            StringAssert.Contains(json.GetProperty("Error").GetString(), "nothing was uninstalled");
        }

        [TestMethod]
        public void UninstallFolder_ShareByTwoApplications_ExitsWith4()
        {
            _entries = new List<ApplicationUninstallerEntry>
            {
                App("Zq Suite Writer", Folder("Zq Suite")), App("Zq Suite Viewer", Folder("Zq Suite"))
            };

            var code = Run(out _, out _, "uninstall", "--folder", Folder("Zq Suite"), "/N", "/F=json");

            Assert.AreEqual(ExitCodes.AmbiguousMatch, code);
        }

        [TestMethod]
        public void UninstallFolder_WithAll_ExitsWith87_NeverSelectsSeveral()
        {
            _entries = new List<ApplicationUninstallerEntry>
            {
                App("Zq Suite Writer", Folder("Zq Suite")), App("Zq Suite Viewer", Folder("Zq Suite"))
            };

            var code = Run(out var json, out _, "uninstall", "--folder", Folder("Zq Suite"), "--all", "/N", "/F=json");

            Assert.AreEqual(ExitCodes.InvalidSyntax, code);
            Assert.AreEqual(0, json.TryGetProperty("Matched", out var matched) ? matched.GetArrayLength() : 0);
        }

        [TestMethod]
        public void UninstallFolder_WhenExplorerPassesAFolderThatEndsWithABackslash_Exits87()
        {
            // "C:\Program Files\Zq Selector Alpha\" in quotes reaches the program as the text below, with the other arguments glued on
            var glued = Folder("Zq Selector Alpha") + "\" /N /F=json";

            var code = Run(out var json, out _, "uninstall", "--folder", glued, "/F=json");

            Assert.AreEqual(ExitCodes.InvalidSyntax, code);
            StringAssert.Contains(json.GetProperty("Error").GetString(), "quote");
        }

        [TestMethod]
        public void ListFolder_ShowsOnlyThatApplication()
        {
            var code = Run(out var json, out var error, "list", "--folder", Folder("Zq Selector Beta"), "/F=json");

            Assert.AreEqual(ExitCodes.Success, code, error);
            Assert.AreEqual(1, json.GetProperty("Count").GetInt32());
        }
    }
}
