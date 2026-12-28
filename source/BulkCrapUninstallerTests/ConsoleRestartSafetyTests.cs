using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using BCU_console;
using BulkCrapUninstallerTests.Junk;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Containers;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     The safety of "--restart-delete" and of the right-click flow: the program location needs strong trust, the list of
    ///     the restart can be cancelled, and the window of a failed start of the elevated copy keeps the message.
    ///     Nothing here writes the restart list of Windows, starts a process or opens the administrator prompt.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ConsoleRestartSafetyTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

        private static ApplicationUninstallerEntry App(string name, string location, bool withUninstaller = true) => new()
        {
            RawDisplayName = name,
            DisplayName = name,
            RegistryKeyName = name.Replace(' ', '_'),
            InstallLocation = location,
            UninstallerKind = UninstallerType.InnoSetup,
            UninstallString = withUninstaller ? $"\"{Path.Combine(location, "unins000.exe")}\" /SILENT" : null,
            IsValid = true
        };

        private static FileSystemJunk Junk(ApplicationUninstallerEntry app) =>
            new(new DirectoryInfo(Path.Combine(app.InstallLocation, "data")), app, null);

        // --- item 3: the program location of a leftover

        [TestMethod]
        public void Scope_StrongTrust_IsTheInstallFolder()
        {
            var app = App("Example Application", Path.Combine(ProgramFiles, "Example Application"));

            Assert.AreEqual(InstallLocationTrust.Strong, app.GetInstallLocationTrust());
            Assert.AreEqual(app.InstallLocation, RestartScopes.ForApplication(Junk(app)));
        }

        [TestMethod]
        public void Scope_WeakTrust_IsNotAScope()
        {
            var app = App("Example Application", @"E:\Games\Whatever", false);

            Assert.AreEqual(InstallLocationTrust.Weak, app.GetInstallLocationTrust());
            Assert.IsNull(RestartScopes.ForApplication(Junk(app)), "a weak guess of the folder must not decide a delete at the next boot");
        }

        [TestMethod]
        public void Scope_NoTrust_IsNotAScope()
        {
            var app = App("Example Application", ProgramFiles);

            Assert.AreEqual(InstallLocationTrust.None, app.GetInstallLocationTrust());
            Assert.IsNull(RestartScopes.ForApplication(Junk(app)));
        }

        [TestMethod]
        public void Scope_NoApplication_IsNotAScope()
        {
            Assert.IsNull(RestartScopes.ForApplication(null));
            Assert.IsNull(RestartScopes.ForApplication(new FileSystemJunk(new DirectoryInfo(ProgramFiles), null, null)));
        }

        [TestMethod]
        public void Scope_OfAnOrphan_IsTheFolderItself()
        {
            var folder = Path.Combine(ProgramFiles, "Zq Orphan");

            Assert.AreEqual(folder, RestartScopes.ForOrphan(new FileSystemJunk(new DirectoryInfo(folder), null, null)));
            Assert.IsNull(RestartScopes.ForOrphan(null));
        }

        // --- item 1: cancel what is queued

        [TestMethod]
        public void Parse_JunkPendingRemove_WithAPathOrWithAll()
        {
            var path = ArgumentParser.Parse(new[] { "junk", "pending", "--remove", Path.Combine(ProgramFiles, "Zq") });
            var all = ArgumentParser.Parse(new[] { "junk", "pending", "--remove", "--all" });
            var elevated = ArgumentParser.Parse(new[] { "junk", "pending", "--remove", "--all", "--elevate", "--pause" });

            Assert.IsTrue(path.IsValid, path.Error);
            Assert.IsTrue(path.Remove);
            Assert.IsTrue(all.IsValid, all.Error);
            Assert.IsTrue(all.All);
            Assert.IsTrue(elevated.IsValid, elevated.Error);
        }

        [TestMethod]
        public void Parse_JunkPendingRemove_NeedsExactlyOneOfPathAndAll()
        {
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "pending", "--remove" }).IsValid, "nothing named");
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "pending", "--remove", "--all", Path.Combine(ProgramFiles, "Zq") }).IsValid, "both");
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "pending", "--all" }).IsValid, "all without remove");
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "pending", Path.Combine(ProgramFiles, "Zq") }).IsValid, "a path without remove");
        }

        [TestMethod]
        public void Parse_JunkPendingRemove_RefusesUnsafePaths()
        {
            foreach (var path in new[] { "Zq", @"..\Zq", @"C:\", @"C:\Program Files\*", "\"C:\\Zq\" --all" })
                Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "pending", "--remove", path }).IsValid, path);
        }

        [TestMethod]
        public void Parse_Remove_IsValidForJunkPendingOnly()
        {
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list", "--remove" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "uninstall", "--name", "x", "--remove" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "scan", "--orphans", "--remove" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "junk", "pending", "--remove", "--all", "--restart-delete" }).IsValid);
        }

        [TestMethod]
        public void Parse_HelpAndDocument_NameTheNewOptionsAndTheWarning()
        {
            var help = (string)typeof(Program).GetField("HelpText", PrivateStatic)?.GetValue(null) ??
                       (string)typeof(Program).GetProperty("HelpText", PrivateStatic)?.GetValue(null);
            Assert.IsNotNull(help, "HelpText");

            foreach (var text in new[] { "junk pending --remove", "--all", "Recycle Bin", "installed again", "Program Files (x86)", "exit code 87" })
                StringAssert.Contains(help, text);
            Assert.IsFalse(help.Contains("ProgramData or the application data folders"), "the roots of the restart delete are Program Files only");
        }

        // --- item 4: the flow of the right-click menu, without a prompt

        private TextWriter _out, _error;
        private CultureInfo _culture, _uiCulture;
        private Func<ListGenerationProgress.ListGenerationCallback, ICollection<UninstallTools.Factory.FactoryFailure>, IList<ApplicationUninstallerEntry>> _scanner;
        private Func<bool> _probe;
        private Program.ElevatedLaunch _launcher;
        private Func<ApplicationUninstallerEntry, bool> _unused;
        private Action<string> _starter;
        private int _starts;
        private int _launches;
        private string[] _launchedWith;
        private string _logFile;
        private string _savedLog;
        private IPendingValueStore _store;
        private IList<ApplicationUninstallerEntry> _entries;
        private Dictionary<PropertyInfo, object> _settings;

        [TestInitialize]
        public void Setup()
        {
            _settings = typeof(UninstallToolsGlobalConfig).GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(x => x.CanRead && x.SetMethod is { IsPublic: true }).ToDictionary(x => x, x => x.GetValue(null));
            _out = Console.Out;
            _error = Console.Error;
            _culture = Thread.CurrentThread.CurrentCulture;
            _uiCulture = Thread.CurrentThread.CurrentUICulture;
            _scanner = Program.Scanner;
            _probe = Program.ElevationProbe;
            _launcher = Program.ElevatedLauncher;
            _entries = new List<ApplicationUninstallerEntry> { App("Zq Flow Alpha", Path.Combine(ProgramFiles, "Zq Flow Alpha")) };
            Program.Scanner = (_, _) => _entries;
            Program.ElevationProbe = () => false;
            _launches = 0;
            Program.ElevatedLauncher = (string[] args, out bool started) =>
            {
                _launches++;
                _launchedWith = args;
                started = _startedResult;
                return _launchResult;
            };
            _startedResult = true;
            _launchResult = 7;

            _starts = 0;
            var processStarter = UninstallManager.ProcessStarter;
            _starterOriginal = processStarter;
            UninstallManager.ProcessStarter = _ =>
            {
                Interlocked.Increment(ref _starts);
                throw new InvalidOperationException("A test must not start a process.");
            };

            _store = PendingFileOperations.Store;
            PendingFileOperations.Store = new PendingFileOperationsTests.MemoryStore();
            _savedLog = BcuRestartLog.FilePath;
            _logFile = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "restart-safety", Guid.NewGuid().ToString("N"), "restart-queue.txt");
            BcuRestartLog.FilePath = _logFile;
            PendingFileOperationsTests.TrustLog(out _savedOwner, out _savedAdminOnly);
            Directory.CreateDirectory(Path.GetDirectoryName(_logFile));
        }

        private System.Func<string, System.Security.Principal.SecurityIdentifier> _savedOwner;
        private System.Func<string, bool> _savedAdminOnly;

        private bool _startedResult;
        private int _launchResult;
        private object _starterOriginal;

        [TestCleanup]
        public void Cleanup()
        {
            Program.Scanner = _scanner;
            Program.ElevationProbe = _probe;
            Program.ElevatedLauncher = _launcher;
            typeof(UninstallManager).GetProperty(nameof(UninstallManager.ProcessStarter))?.SetValue(null, _starterOriginal);
            PendingFileOperations.Store = _store;
            BcuRestartLog.FilePath = _savedLog;
            BcuRestartLog.OwnerOf = _savedOwner;
            BcuRestartLog.IsAdminOnlyFolder = _savedAdminOnly;
            var dir = Path.GetDirectoryName(_logFile);
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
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
                typeof(Program).GetField(field, PrivateStatic)?.SetValue(null, false);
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

        private static bool HandedOver() => (bool)typeof(Program).GetField("_handedToElevatedCopy", PrivateStatic).GetValue(null);

        [TestMethod]
        public void Elevate_NoMatch_NeverAsksForAdministratorRights()
        {
            var code = Run(out _, out var error, "uninstall", "--elevate", "--pause", "--folder", Path.Combine(ProgramFiles, "Zq Not Installed"));

            Assert.AreEqual(ExitCodes.NoMatch, code);
            Assert.AreEqual(0, _launches, "no prompt for a path that matches nothing");
            StringAssert.Contains(error, "No applications matched");
            Assert.IsFalse(HandedOver(), "this window shows the message and waits");
        }

        [TestMethod]
        public void Elevate_AmbiguousMatch_NeverAsksForAdministratorRights()
        {
            _entries = new List<ApplicationUninstallerEntry>
            {
                App("Zq Suite Writer", Path.Combine(ProgramFiles, "Zq Suite")), App("Zq Suite Viewer", Path.Combine(ProgramFiles, "Zq Suite"))
            };

            var code = Run(out _, out _, "uninstall", "--elevate", "--folder", Path.Combine(ProgramFiles, "Zq Suite"));

            Assert.AreEqual(ExitCodes.AmbiguousMatch, code);
            Assert.AreEqual(0, _launches);
        }

        [TestMethod]
        public void Elevate_OneMatch_StartsTheElevatedCopy_AndReturnsItsExitCode()
        {
            var folder = Path.Combine(ProgramFiles, "Zq Flow Alpha");

            var code = Run(out _, out var error, "uninstall", "--elevate", "--pause", "--folder", folder);

            Assert.AreEqual(7, code, "the exit code of the copy");
            Assert.AreEqual(1, _launches);
            CollectionAssert.AreEqual(new[] { "uninstall", "--elevate", "--pause", "--folder", folder }, _launchedWith);
            Assert.IsTrue(HandedOver(), "the copy has its own window and waits for the key itself");
            Assert.IsFalse(error.Contains("DRY RUN"), "the first look is silent");
        }

        [TestMethod]
        public void Elevate_TheCopyDidNotStart_ThisWindowKeepsTheMessageAndWaits()
        {
            _startedResult = false;
            _launchResult = ExitCodes.Cancelled;

            var code = Run(out _, out _, "uninstall", "--elevate", "--pause", "--folder", Path.Combine(ProgramFiles, "Zq Flow Alpha"));

            Assert.AreEqual(ExitCodes.Cancelled, code);
            Assert.IsFalse(HandedOver(), "a declined prompt must not skip the pause of this window");
        }

        [TestMethod]
        public void NoElevate_NotElevated_ExitsWith740_AndNeverStartsACopy()
        {
            var code = Run(out _, out _, "uninstall", "--folder", Path.Combine(ProgramFiles, "Zq Flow Alpha"));

            Assert.AreEqual(ExitCodes.NotElevated, code);
            Assert.AreEqual(0, _launches);
        }

        [TestMethod]
        public void PendingRemove_NotElevated_ExitsWith740_OrAsksWithElevate()
        {
            Assert.AreEqual(ExitCodes.NotElevated, Run(out _, out _, "junk", "pending", "--remove", "--all"));
            Assert.AreEqual(0, _launches);

            Assert.AreEqual(7, Run(out _, out _, "junk", "pending", "--remove", "--all", "--elevate"));
            Assert.AreEqual(1, _launches);
        }

        // --- the cancel, end to end on the store in memory

        private PendingFileOperationsTests.MemoryStore Store => (PendingFileOperationsTests.MemoryStore)PendingFileOperations.Store;

        [TestMethod]
        public void PendingRemoveAll_RemovesOnlyTheDeletesThatBcuQueued()
        {
            Program.ElevationProbe = () => true;
            Store.Value = new[]
            {
                @"*1\??\C:\Program Files\Google\Chrome", "",
                @"\??\C:\Program Files\Zq\a.dll", "",
                @"\??\C:\Windows\Temp\setup.tmp", @"!\??\C:\Windows\Temp\setup.exe"
            };
            BcuRestartLog.Add(@"C:\Program Files\Zq\a.dll");

            var code = Run(out var output, out _, "junk", "pending", "--remove", "--all", "--format=json");

            Assert.AreEqual(ExitCodes.Success, code);
            using var json = JsonDocument.Parse(output);
            Assert.AreEqual(1, json.RootElement.GetProperty("Removed").GetInt32());
            CollectionAssert.AreEqual(new[]
            {
                @"*1\??\C:\Program Files\Google\Chrome", "", @"\??\C:\Windows\Temp\setup.tmp", @"!\??\C:\Windows\Temp\setup.exe"
            }, Store.Value);
        }

        [TestMethod]
        public void PendingRemovePath_RemovesTheDeletesBelowThePath_AndNoMatchExits1168()
        {
            Program.ElevationProbe = () => true;
            var folder = Path.Combine(ProgramFiles, "Zq Cancel");
            Store.Value = new[]
            {
                @"\??\" + Path.Combine(folder, "a.dll"), "", @"\??\" + folder, "", @"\??\" + Path.Combine(ProgramFiles, "Zq Cancel2", "b.dll"), ""
            };

            Assert.AreEqual(ExitCodes.NoMatch, Run(out _, out _, "junk", "pending", "--remove", Path.Combine(ProgramFiles, "Zq Nothing")));
            Assert.AreEqual(6, Store.Value.Length, "nothing changed");

            var code = Run(out _, out _, "junk", "pending", "--remove", folder);

            Assert.AreEqual(ExitCodes.Success, code);
            CollectionAssert.AreEqual(new[] { @"\??\" + Path.Combine(ProgramFiles, "Zq Cancel2", "b.dll"), "" }, Store.Value, "a sibling with the same start of name stays");
        }

        [TestMethod]
        public void PlantedLog_OfAnotherOwner_CancelsNothing_LabelsNothing_AndWarns()
        {
            Program.ElevationProbe = () => true;
            Store.Value = new[] { @"\??\C:\Program Files\Google\Chrome\x.dll", "", @"\??\C:\Program Files\Zq\a.dll", "" };
            BcuRestartLog.Add(@"C:\Program Files\Zq\a.dll");
            File.AppendAllText(_logFile, PendingFileOperations.Key(@"C:\Program Files\Google\Chrome\x.dll") + "\r\n");
            BcuRestartLog.OwnerOf = path => path == _logFile
                ? new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.BuiltinUsersSid, null)
                : new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.LocalSystemSid, null);

            var code = Run(out _, out var error, "junk", "pending", "--remove", "--all");

            Assert.AreEqual(ExitCodes.Success, code, "nothing is ours: nothing to remove");
            Assert.AreEqual(4, Store.Value.Length, "the entries of other programs stay");
            StringAssert.Contains(error, "ignored");
        }

        [TestMethod]
        public void StartNotice_WithAHugeLog_DoesNotCrashTheCommand()
        {
            Program.ElevationProbe = () => true;
            using (var stream = File.Create(_logFile))
                stream.SetLength(BcuRestartLog.MaxBytes + 10);

            var code = Run(out _, out var error, "junk", "pending");

            Assert.AreEqual(ExitCodes.Success, code);
            StringAssert.Contains(error, "ignored");
        }

        [TestMethod]
        public void StartNotice_WhenTheOwnerCheckThrows_DoesNotCrashTheCommand()
        {
            BcuRestartLog.OwnerOf = _ => throw new System.InvalidOperationException("no rights");
            File.WriteAllText(_logFile, "x");

            Assert.AreEqual(ExitCodes.Success, Run(out _, out _, "list", "--format=json"));
        }

        [TestMethod]
        public void Elevate_WhenTheFirstLookFailsWithAnyError_HandsOverToTheElevatedCopy()
        {
            Program.Scanner = (_, _) => throw new System.InvalidOperationException("a source failed");

            var code = Run(out _, out _, "uninstall", "--elevate", "--pause", "--folder", Path.Combine(ProgramFiles, "Zq Flow Alpha"));

            Assert.AreEqual(7, code, "the exit code of the copy");
            Assert.AreEqual(1, _launches);
        }

        [TestMethod]
        public void PendingList_ShowsWhatBcuQueued_AndStartOfARunNamesIt()
        {
            Program.ElevationProbe = () => true;
            Store.Value = new[] { @"\??\C:\Program Files\Zq\a.dll", "", @"*1\??\C:\Other\x.tmp", "" };
            BcuRestartLog.Add(@"C:\Program Files\Zq\a.dll");

            var code = Run(out var output, out var error, "junk", "pending");

            Assert.AreEqual(ExitCodes.Success, code);
            StringAssert.Contains(output, @"C:\Program Files\Zq\a.dll (not found now) (queued by BCU)");
            Assert.IsFalse(output.Contains(@"x.tmp (not found now) (queued by BCU)"));
            StringAssert.Contains(error, "1 delete(s) that BCU queued wait for the next restart");
            StringAssert.Contains(error, "junk pending --remove --all");
        }

        [TestMethod]
        public void StartOfARun_NothingQueuedByBcu_PrintsNoNote()
        {
            Program.ElevationProbe = () => true;
            Store.Value = new[] { @"\??\C:\Other\x.tmp", "" };

            Run(out _, out var error, "list", "--format=json");

            Assert.IsFalse(error.Contains("queued wait"), error);
            Assert.IsFalse(error.Contains("BCU queued"), error);
        }
    }
}
