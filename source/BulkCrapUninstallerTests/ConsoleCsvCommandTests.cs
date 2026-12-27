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
    /// <summary>Runs the console entry point with a fake scan, for "list --format=csv" and the commands that refuse it.</summary>
    [TestClass]
    [DoNotParallelize]
    public class ConsoleCsvCommandTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        private Func<ListGenerationProgress.ListGenerationCallback, ICollection<FactoryFailure>, IList<ApplicationUninstallerEntry>> _scanner;
        private Func<ProcessStartInfo, Process> _starter;
        private Dictionary<PropertyInfo, object> _settings;
        private TextWriter _out, _error;
        private CultureInfo _culture, _uiCulture;
        private int _starts;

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

            _scanner = Program.Scanner;
            Program.Scanner = (_, _) => new List<ApplicationUninstallerEntry>
            {
                new() { RawDisplayName = "Contoso Editor", DisplayVersion = "1.9", Publisher = "Contoso, Ltd", UninstallerKind = UninstallerType.InnoSetup, IsValid = true },
                new() { RawDisplayName = "=Evil", UninstallerKind = UninstallerType.Nsis, IsValid = true }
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

        [TestMethod]
        public void List_Csv_WritesTheHeaderAndTheRows_AndNothingElseToStandardOutput()
        {
            var code = Run(out var output, out _, "list", "--format=csv", "--sort", "name");

            Assert.AreEqual(ExitCodes.Success, code);
            var lines = output.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.AreEqual("DisplayName,DisplayVersion,Publisher,InstallDate,EstimatedSizeKb,UninstallerKind", lines[0]);
            CollectionAssert.Contains(lines, "'=Evil,,,,0,Nsis");
            CollectionAssert.Contains(lines, "Contoso Editor,1.9,\"Contoso, Ltd\",,0,InnoSetup");
            Assert.AreEqual(3, lines.Length);
        }

        [TestMethod]
        public void List_CsvWithFields_UsesTheFields()
        {
            var code = Run(out var output, out _, "list", "--format=csv", "--fields", "name,Publisher", "--name", "Contoso");

            Assert.AreEqual(ExitCodes.Success, code);
            Assert.AreEqual("DisplayName,Publisher\r\nContoso Editor,\"Contoso, Ltd\"\r\n", output);
        }

        [TestMethod]
        public void List_CsvWithNoMatch_WritesOnlyTheHeader()
        {
            var code = Run(out var output, out _, "list", "--format=csv", "--name", "No such application");

            Assert.AreEqual(ExitCodes.Success, code);
            StringAssert.StartsWith(output, "DisplayName,");
            Assert.AreEqual(1, output.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries).Length);
        }

        [TestMethod]
        [DataRow("export", "out.csv", "--format=csv")]
        [DataRow("junk", "scan", "--orphans", "--format=csv")]
        [DataRow("uninstall", "--name", "No such application", "--format=csv")]
        public void OtherCommands_RefuseCsv_WithExitCode87_AndNoOutput(params string[] args)
        {
            var code = Run(out var output, out var error, args);

            Assert.AreEqual(ExitCodes.InvalidSyntax, code);
            Assert.AreEqual(string.Empty, output);
            StringAssert.Contains(error, "valid for list only");
        }

        [TestMethod]
        public void MachineReadableOutput_IsUtf8WithoutByteOrderMark()
        {
            var encoding = ConsoleEncoding.Choose(false, false, true);

            Assert.AreEqual(65001, encoding.CodePage);
            Assert.AreEqual(0, encoding.GetPreamble().Length);
        }
    }
}
