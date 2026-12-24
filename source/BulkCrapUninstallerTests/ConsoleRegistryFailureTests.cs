using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     Runs the console entry point with a scan that is replaced by a fake. No real scan runs, every
    ///     uninstall is a dry run, and a process start fails the test.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ConsoleRegistryFailureTests
    {
        private const string AppName = "BcuRegistryFailureFixture";
        private const string FailureText = "The registry key HKEY_FAKE\\Uninstall could not be read (no access).";
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        private Func<ListGenerationProgress.ListGenerationCallback, ICollection<FactoryFailure>, IList<ApplicationUninstallerEntry>> _scanner;
        private Func<ProcessStartInfo, Process> _starter;
        private Dictionary<PropertyInfo, object> _settings;
        private TextWriter _out, _error;
        private CultureInfo _culture, _uiCulture;
        private string _root;
        private int _starts;
        private bool _registryFails;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "console-registry-failure", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            var uninstaller = Path.Combine(_root, "setup.exe");
            File.WriteAllBytes(uninstaller, []);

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

            _registryFails = true;
            _scanner = Program.Scanner;
            Program.Scanner = (_, failures) =>
            {
                if (_registryFails)
                    failures.Add(new FactoryFailure(nameof(RegistryFactory), new IOException(FailureText)));
                return new List<ApplicationUninstallerEntry>
                {
                    new()
                    {
                        RawDisplayName = AppName,
                        UninstallerKind = UninstallerType.InnoSetup,
                        UninstallString = $"\"{uninstaller}\" /SILENT",
                        IsValid = true
                    }
                };
            };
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
            Directory.Delete(_root, true);
        }

        private int Run(out string output, out string error, params string[] args)
        {
            foreach (var field in new[] { "_resultWritten", "_cancelRequested" })
                typeof(Program).GetField(field, PrivateStatic).SetValue(null, false);
            typeof(Program).GetField("_sources", PrivateStatic).SetValue(null, null);

            var outWriter = new StringWriter();
            var errorWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errorWriter);

            var code = (int)typeof(Program).GetMethod("Main", PrivateStatic).Invoke(null, new object[] { args });

            output = outWriter.ToString();
            error = errorWriter.ToString();
            Assert.AreEqual(0, _starts, "A process was started.");
            return code;
        }

        private static int Count(string text, string part) => text.Split(part).Length - 1;

        [TestMethod]
        public void List_ExitsWith6_StillListsTheApplications_AndPrintsTheFailureOnce()
        {
            var code = Run(out var output, out var error, "list");

            Assert.AreEqual(ExitCodes.IncompleteScan, code);
            StringAssert.Contains(output, AppName);
            Assert.AreEqual(1, Count(error, FailureText), error);
            StringAssert.Contains(error, "Error: ");
        }

        [TestMethod]
        public void List_Json_HasExitCode6AndTheFailure()
        {
            var code = Run(out var output, out var error, "list", "/F=json");

            Assert.AreEqual(ExitCodes.IncompleteScan, code);
            StringAssert.Contains(output, "\"ExitCode\": 6");
            StringAssert.Contains(output, AppName);
            StringAssert.Contains(output, "HKEY_FAKE");
            Assert.AreEqual(1, Count(error, "HKEY_FAKE"), error);
        }

        [TestMethod]
        public void List_WithAReadableRegistry_ExitsWith0()
        {
            _registryFails = false;

            var code = Run(out var output, out var error, "list");

            Assert.AreEqual(ExitCodes.Success, code);
            StringAssert.Contains(output, AppName);
            Assert.AreEqual(0, Count(error, "Error: "), error);
        }

        [TestMethod]
        public void Export_ExitsWith6_AndStillWritesTheFile()
        {
            var file = Path.Combine(_root, "export.xml");

            var code = Run(out _, out var error, "export", file);

            Assert.AreEqual(ExitCodes.IncompleteScan, code);
            StringAssert.Contains(File.ReadAllText(file), AppName);
            Assert.AreEqual(1, Count(error, FailureText), error);
        }

        [TestMethod]
        public void UninstallDryRun_ExitsWith6_AfterTheRun()
        {
            var code = Run(out var output, out var error, "uninstall", "--name", AppName, "/N", "/U");

            Assert.AreEqual(ExitCodes.IncompleteScan, code, output + error);
            StringAssert.Contains(output, AppName);
            Assert.AreEqual(1, Count(error, FailureText), error);
        }

        [TestMethod]
        public void Uninstall_WithNoMatch_ExitsWith6_NotWith1168()
        {
            var code = Run(out _, out var error, "uninstall", "--name", "BcuNoSuchApplication", "/N", "/U");

            Assert.AreEqual(ExitCodes.IncompleteScan, code);
            Assert.AreEqual(1, Count(error, FailureText), error);
        }

        [TestMethod]
        public void UninstallDryRun_WithJ_SkipsTheLeftoverCleanup_AndExitsWith6()
        {
            var code = Run(out var output, out var error, "uninstall", "--name", AppName, "/N", "/U", "/J=Good");

            Assert.AreEqual(ExitCodes.IncompleteScan, code, output + error);
            StringAssert.Contains(error, "No leftovers were removed");
            StringAssert.Contains(error, "HKEY_FAKE");
        }

        [TestMethod]
        public void JunkRemoveOrphansDryRun_IsRefusedWith6_BeforeItLooksForLeftovers()
        {
            var code = Run(out var output, out var error, "junk", "remove", "--orphans", "--level=Good", "--dry-run");

            Assert.AreEqual(ExitCodes.IncompleteScan, code, output + error);
            StringAssert.Contains(error, "No leftovers were removed");
            StringAssert.Contains(error, "HKEY_FAKE");
            Assert.AreEqual(0, Count(error, "Looking for folders"), error);
        }
    }
}
