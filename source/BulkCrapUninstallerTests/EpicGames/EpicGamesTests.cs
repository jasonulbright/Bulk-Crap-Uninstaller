using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.EpicGames
{
    /// <summary>
    ///     The fixtures in the folder Fixtures are copies of the files that the Epic Games launcher 0.139.0
    ///     wrote when it installed "20 Minutes Till Dawn" (installations.jsonl, the manifest summary and the
    ///     catalog cache, the last one reduced to the one game) and of the file that GOG Galaxy wrote for
    ///     "Prince of Persia: The Sands of Time". Only the name of the user profile in the folder path was changed.
    ///     The registry values in the tests are the values of the real uninstall keys of the same two games.
    ///     The one exception is the item file of the older launcher: no computer that was used for this work
    ///     has that launcher, so that file is built from the field names of its format, and not copied.
    /// </summary>
    [TestClass]
    public class EpicGamesTests
    {
        private const string InstallationId = "5F915D71348FB6D75BC7878E8459B0AA";
        private const string ArtifactId = "4656facc740742a39e265b026e13d075";
        private const string FixtureGameFolder = @"C:\Users\Player\Epic Games\MinutesTillDawnxgosd";

        private string _root;
        private string _gameFolder;
        private string _dataFolder;
        private string _itemFolder;
        private string _uninstallKeyPath;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-epic-" + Guid.NewGuid().ToString("N"));
            _gameFolder = Path.Combine(_root, "Epic Games", "MinutesTillDawnxgosd");
            _dataFolder = Path.Combine(_root, "launcher-data");
            _itemFolder = Path.Combine(_root, "items");
            _uninstallKeyPath = @"SOFTWARE\BcuTests\Epic-" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void Cleanup()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(_uninstallKeyPath, false); } catch (Exception) { /* not created */ }
            if (Directory.Exists(_root))
            {
                foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
                    File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(_root, true);
            }
        }

        private static string Fixture(string name)
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith("." + name, StringComparison.Ordinal));
            using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        private EpicGamesLocations Locations() => new()
        {
            ItemFolder = _itemFolder,
            LauncherDataFolder = _dataFolder,
            UninstallKeyPath = _uninstallKeyPath
        };

        /// <summary>Puts the fixture files in the data folder of a launcher and the game in a folder that exists.</summary>
        private void CreateInstalledGame(bool withCatalog = true, string lineEnd = "\n")
        {
            Directory.CreateDirectory(Path.Combine(_gameFolder, "MinutesTillDawn_Data"));
            Directory.CreateDirectory(Path.Combine(_gameFolder, ".egstore"));
            File.WriteAllText(Path.Combine(_gameFolder, "MinutesTillDawn.exe"), "not a program");
            File.WriteAllText(Path.Combine(_gameFolder, "MinutesTillDawn_Data", "level0"), "data");

            Directory.CreateDirectory(Path.Combine(_dataFolder, "cache", "manifest-summaries"));
            var log = Fixture("installations.jsonl").Replace(FixtureGameFolder.Replace(@"\", @"\\"), _gameFolder.Replace(@"\", @"\\"))
                .Replace("\r\n", "\n").Replace("\n", lineEnd);
            File.WriteAllText(Path.Combine(_dataFolder, "installations.jsonl"), log, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(_dataFolder, "cache", "manifest-summaries", InstallationId + ".json"), Fixture("manifest-summary.json"));

            if (withCatalog)
            {
                Directory.CreateDirectory(Path.Combine(_dataFolder, "cache", "prod"));
                File.WriteAllText(Path.Combine(_dataFolder, "cache", "prod", "catalog-cache.json"), Fixture("catalog-cache.json"));
            }
        }

        /// <summary>The uninstall key of the game, with the values of the real key.</summary>
        private void CreateUninstallKey(string installLocation)
        {
            using var key = Registry.CurrentUser.CreateSubKey(_uninstallKeyPath + @"\EpicGames-" + ArtifactId);
            key.SetValue("DisplayName", "20 Minutes Till Dawn");
            key.SetValue("Publisher", "flanne");
            key.SetValue("InstallLocation", installLocation);
            key.SetValue("UninstallString", RealUninstallString);
            key.SetValue("EstimatedSize", 130323, RegistryValueKind.DWord);
        }

        private const string RealUninstallString =
            "\"C:\\Users\\Player\\AppData\\Local\\Epic Games\\Launcher\\EpicGamesLauncher.exe\" " +
            "\"com.epicgames.launcher://apps/ee9fad7056a94957b3a4d8c457000337:9335e563c3b24fe9bad3a935f3ef5546:" +
            "4656facc740742a39e265b026e13d075?action=uninstall\"";

        private bool UninstallKeyExists()
        {
            using var key = Registry.CurrentUser.OpenSubKey(_uninstallKeyPath + @"\EpicGames-" + ArtifactId);
            return key != null;
        }

        private static string NoProgramRuns(string folder) => null;

        // --- reading the records

        [TestMethod]
        public void Reader_InstallationLog_GivesNamePublisherVersionAndSizeOfTheGame()
        {
            CreateInstalledGame();

            var result = EpicGamesReader.Read(Locations());

            Assert.AreEqual(0, result.Problems.Count);
            var game = result.Games.Single();
            Assert.AreEqual(InstallationId, game.Id);
            Assert.AreEqual(ArtifactId, game.ArtifactId);
            Assert.AreEqual("20 Minutes Till Dawn", game.DisplayName);
            Assert.AreEqual("flanne", game.Publisher);
            Assert.AreEqual("1.0-win", game.Version);
            Assert.AreEqual("MinutesTillDawn.exe", game.LaunchExecutable);
            Assert.AreEqual(133450712L, game.SizeBytes);
            Assert.AreEqual(_gameFolder, game.InstallLocation);
        }

        [TestMethod]
        public void Reader_WithoutCatalogCache_ListsTheGameWithoutATitle()
        {
            CreateInstalledGame(withCatalog: false);

            var game = EpicGamesReader.Read(Locations()).Games.Single();

            Assert.IsNull(game.DisplayName);
            Assert.AreEqual(_gameFolder, game.InstallLocation);
        }

        [TestMethod]
        public void Reader_InstallationThatIsNotComplete_IsNotListed()
        {
            CreateInstalledGame();
            // Only the first line of the installation, which the launcher wrote before the install was finished
            var path = Path.Combine(_dataFolder, "installations.jsonl");
            File.WriteAllLines(path, File.ReadAllLines(path).Take(2));

            Assert.AreEqual(0, EpicGamesReader.Read(Locations()).Games.Count);
        }

        [TestMethod]
        public void Reader_ItemFileOfTheOlderLauncher_GivesTheGameAndSkipsAddOnContent()
        {
            // Built from the field names of the item format, not copied from a file (see the class comment)
            Directory.CreateDirectory(_itemFolder);
            var folder = _gameFolder.Replace('\\', '/');
            File.WriteAllText(Path.Combine(_itemFolder, "AAAA.item"),
                $"{{\"DisplayName\":\"Test Game\",\"AppName\":\"TestGame\",\"MainGameAppName\":\"TestGame\",\"InstallLocation\":\"{folder}\",\"InstallSize\":2048,\"LaunchExecutable\":\"Game.exe\"}}");
            File.WriteAllText(Path.Combine(_itemFolder, "BBBB.item"),
                $"{{\"DisplayName\":\"Test Game Add-on\",\"AppName\":\"TestGameAddOn\",\"MainGameAppName\":\"TestGame\",\"InstallLocation\":\"{folder}\",\"InstallSize\":10}}");

            var game = EpicGamesReader.Read(Locations()).Games.Single();

            Assert.AreEqual("TestGame", game.Id);
            Assert.AreEqual("Test Game", game.DisplayName);
            Assert.AreEqual(2048L, game.SizeBytes);
            Assert.AreEqual(_gameFolder, game.InstallLocation);
        }

        [TestMethod]
        public void Reader_ItemFileThatIsNotJson_IsReportedAndTheOtherGamesAreListed()
        {
            CreateInstalledGame();
            Directory.CreateDirectory(_itemFolder);
            File.WriteAllText(Path.Combine(_itemFolder, "CCCC.item"), "{ not json");

            var result = EpicGamesReader.Read(Locations());

            Assert.AreEqual(1, result.Problems.Count);
            Assert.AreEqual(1, result.Games.Count);
        }

        // --- the entry

        [TestMethod]
        public void Factory_Entry_RunsTheHelperAndHasAQuietUninstaller()
        {
            CreateInstalledGame();
            var game = EpicGamesReader.Read(Locations()).Games.Single();

            var entry = EpicGamesFactory.CreateEntries(new[] { game }, @"C:\Tools\EpicHelper.exe").Single();

            Assert.AreEqual(UninstallerType.EpicGames, entry.UninstallerKind);
            Assert.AreEqual("20 Minutes Till Dawn", entry.DisplayName);
            Assert.AreEqual("flanne", entry.Publisher);
            Assert.AreEqual(_gameFolder, entry.InstallLocation);
            Assert.AreEqual(InstallationId, entry.RatingId);
            Assert.AreEqual($"\"C:\\Tools\\EpicHelper.exe\" remove \"{InstallationId}\"", entry.UninstallString);
            Assert.AreEqual(entry.UninstallString + " /silent", entry.QuietUninstallString);
            Assert.IsTrue(entry.QuietUninstallPossible);
            Assert.AreEqual(130322L, entry.EstimatedSize.GetKbSize());
        }

        [TestMethod]
        public void UninstallKeyOfTheLauncher_IsRecognised_AndAKeyOfAnotherProgramIsNot()
        {
            var launcherKey = new ApplicationUninstallerEntry
            {
                RegistryPath = @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\EpicGames-" + ArtifactId,
                RegistryKeyName = "EpicGames-" + ArtifactId,
                UninstallString = RealUninstallString,
                UninstallerKind = UninstallerType.Unknown,
                IsRegistered = true
            };
            var otherKey = new ApplicationUninstallerEntry
            {
                RegistryPath = @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Contoso",
                RegistryKeyName = "Contoso",
                UninstallString = RealUninstallString,
                UninstallerKind = UninstallerType.Unknown,
                IsRegistered = true
            };

            Assert.IsTrue(EpicGamesUninstallStringAdder.IsEpicLauncherKey(launcherKey));
            Assert.IsFalse(EpicGamesUninstallStringAdder.IsEpicLauncherKey(otherKey));
        }

        [TestMethod]
        public void ConsoleSources_EpicIsNamedAndIsPartOfTheDefault()
        {
            Assert.IsTrue(SourceSelection.TryParse("epic", out var only, out _));
            Assert.IsTrue(only.Epic);
            Assert.IsFalse(only.Registry);
            Assert.IsTrue(SourceSelection.Default().Epic);
            CollectionAssert.Contains(only.Enabled().ToList(), "epic");
        }

        // --- rules that run before anything is deleted

        [TestMethod]
        public void Refusal_FolderOfTheRecord_IsAccepted()
        {
            CreateInstalledGame();

            Assert.IsNull(EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, _gameFolder, NoProgramRuns));
            Assert.IsNull(EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, _gameFolder + @"\", NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_GameThatTheLauncherDoesNotRecord()
        {
            CreateInstalledGame();

            Assert.AreEqual(EpicGamesRemoval.NoRecordReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), "0000000000000000", _gameFolder, NoProgramRuns));
            Assert.AreEqual(EpicGamesRemoval.NoRecordReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), null, _gameFolder, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_MissingLauncherData_MeansNoRecord()
        {
            Assert.AreEqual(EpicGamesRemoval.NoRecordReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, _gameFolder, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_FolderThatIsNotExactlyTheFolderOfTheRecord()
        {
            CreateInstalledGame();

            // The parent folder, a sub folder, and another folder all hold the game or are held by it
            foreach (var other in new[] { Path.GetDirectoryName(_gameFolder), Path.Combine(_gameFolder, "MinutesTillDawn_Data"), _root })
                Assert.AreEqual(EpicGamesRemoval.OtherLocationReason,
                    EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, other, NoProgramRuns), other);
        }

        [TestMethod]
        public void Refusal_RecordThatPointsToTheRootOfADrive()
        {
            CreateInstalledGame();
            var path = Path.Combine(_dataFolder, "installations.jsonl");
            File.WriteAllText(path, File.ReadAllText(path).Replace(_gameFolder.Replace(@"\", @"\\"), @"C:\\"));

            Assert.AreEqual(SimpleDeleteGuard.DriveRootReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_RecordThatPointsToAFolderOfWindows()
        {
            CreateInstalledGame();
            var path = Path.Combine(_dataFolder, "installations.jsonl");
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows).Replace(@"\", @"\\");
            File.WriteAllText(path, File.ReadAllText(path).Replace(_gameFolder.Replace(@"\", @"\\"), windows));

            Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_FolderThatHoldsTheDataOfTheLauncher()
        {
            CreateInstalledGame();
            var path = Path.Combine(_dataFolder, "installations.jsonl");
            File.WriteAllText(path, File.ReadAllText(path).Replace(_gameFolder.Replace(@"\", @"\\"), _root.Replace(@"\", @"\\")));

            Assert.AreEqual(EpicGamesRemoval.LauncherDataReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_FolderThatHoldsTheFolderOfAnotherGame()
        {
            CreateInstalledGame();
            var path = Path.Combine(_dataFolder, "installations.jsonl");
            var libraryFolder = Path.GetDirectoryName(_gameFolder);
            var lines = File.ReadAllLines(path).ToList();
            // A second game in the folder of the game, and the record of the first game points to its library folder
            var inner = lines.Last().Replace(InstallationId, "11111111111111111111111111111111");
            lines = lines.Select(x => x.Replace(_gameFolder.Replace(@"\", @"\\"), libraryFolder.Replace(@"\", @"\\"))).ToList();
            lines.Add(inner);
            File.WriteAllLines(path, lines);

            Assert.AreEqual(EpicGamesRemoval.NestedGameReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_ProgramRunsFromTheFolder()
        {
            CreateInstalledGame();

            var reason = EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, _gameFolder,
                folder => Path.Combine(folder, "MinutesTillDawn.exe"));

            StringAssert.Contains(reason, "MinutesTillDawn.exe");
        }

        [TestMethod]
        public void Refusal_Guard_AppliesToTheEntryThroughTheSharedGuard()
        {
            CreateInstalledGame();
            EpicGamesLocations.Override = Locations();
            try
            {
                var unknown = new ApplicationUninstallerEntry
                {
                    UninstallerKind = UninstallerType.EpicGames,
                    RatingId = "0000000000000000",
                    InstallLocation = _gameFolder
                };
                var otherFolder = new ApplicationUninstallerEntry
                {
                    UninstallerKind = UninstallerType.EpicGames,
                    RatingId = InstallationId,
                    InstallLocation = Path.GetDirectoryName(_gameFolder)
                };
                var good = new ApplicationUninstallerEntry
                {
                    UninstallerKind = UninstallerType.EpicGames,
                    RatingId = InstallationId,
                    InstallLocation = _gameFolder
                };

                Assert.AreEqual(EpicGamesRemoval.NoRecordReason, SimpleDeleteGuard.GetRefusalReason(unknown));
                Assert.AreEqual(EpicGamesRemoval.OtherLocationReason, SimpleDeleteGuard.GetRefusalReason(otherFolder));
                Assert.IsNull(SimpleDeleteGuard.GetRefusalReason(good));
            }
            finally
            {
                EpicGamesLocations.Override = null;
            }
        }

        private void SetRecordFolder(string folder)
        {
            var path = Path.Combine(_dataFolder, "installations.jsonl");
            File.WriteAllText(path, File.ReadAllText(path).Replace(_gameFolder.Replace(@"\", @"\\"), folder.Replace(@"\", @"\\")));
        }

        [TestMethod]
        public void Refusal_LibraryFolderThatHoldsOneGame()
        {
            CreateInstalledGame();
            SetRecordFolder(Path.GetDirectoryName(_gameFolder)); // ...\Epic Games

            Assert.AreEqual(EpicGamesRemoval.LibraryFolderReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_FolderWithOneGameAndOtherFiles_ButNoLauncherFolder()
        {
            CreateInstalledGame();
            var folder = Path.Combine(_root, "MyStuff");
            Directory.CreateDirectory(Path.Combine(folder, "Documents"));
            File.WriteAllText(Path.Combine(folder, "MinutesTillDawn.exe"), "x");
            File.WriteAllText(Path.Combine(folder, "taxes.pdf"), "x");
            SetRecordFolder(folder);

            Assert.AreEqual(EpicGamesRemoval.NotAGameFolderReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_FolderWithoutTheProgramThatStartsTheGame()
        {
            CreateInstalledGame();
            File.Delete(Path.Combine(_gameFolder, "MinutesTillDawn.exe"));

            Assert.AreEqual(EpicGamesRemoval.NotAGameFolderReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_RecordedFolderThatIsAJunction()
        {
            CreateInstalledGame();
            var link = Path.Combine(_root, "LinkToGame");
            var start = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{_gameFolder}\"")
            { CreateNoWindow = true, UseShellExecute = false };
            using (var process = System.Diagnostics.Process.Start(start)!) process.WaitForExit();
            Assert.IsTrue(Directory.Exists(link), "the junction was not created");
            SetRecordFolder(link);

            try
            {
                Assert.AreEqual(SimpleDeleteGuard.LinkReason,
                    EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
                Assert.IsTrue(File.Exists(Path.Combine(_gameFolder, "MinutesTillDawn.exe")));
            }
            finally
            {
                // Removes the link only, not the folder it points to
                Directory.Delete(link, false);
            }
        }

        [TestMethod]
        public void Refusal_RecordWithTheDevicePrefixOrAShortName_IsCheckedAsTheRealFolder()
        {
            CreateInstalledGame();
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            SetRecordFolder(@"\\?\" + windows);
            Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason,
                EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));

            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var drive = Path.GetPathRoot(programFiles);
            if (Directory.Exists(drive + "PROGRA~1"))
            {
                SetRecordFolder(@"\\?\" + windows);
                var path = Path.Combine(_dataFolder, "installations.jsonl");
                File.WriteAllText(path, File.ReadAllText(path).Replace((@"\\?\" + windows).Replace(@"\", @"\\"), (drive + "PROGRA~1").Replace(@"\", @"\\")));
                Assert.AreEqual(SimpleDeleteGuard.SharedFolderReason,
                    EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
            }
        }

        [TestMethod]
        public void Refusal_RecordsThatCanNotBeChanged_DeleteNothing()
        {
            CreateInstalledGame();
            var logPath = Path.Combine(_dataFolder, "installations.jsonl");

            // The launcher keeps the file open for writing
            using (new FileStream(logPath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
            {
                var log = new StringWriter();
                Assert.AreEqual(EpicGamesRemoval.ExitRefused, EpicGamesRemoval.Remove(Locations(), InstallationId, log, NoProgramRuns));
                StringAssert.Contains(log.ToString(), "can not be changed");
            }

            Assert.IsTrue(File.Exists(Path.Combine(_gameFolder, "MinutesTillDawn.exe")));
        }

        [TestMethod]
        public void Refusal_IdThatIsNotAnId_IsNeverFound()
        {
            CreateInstalledGame();

            foreach (var bad in new[] { "..", "a b", "remove /s", "x\"y", "a/b", "" })
                Assert.AreEqual(EpicGamesRemoval.NoRecordReason,
                    EpicGamesRemoval.GetRefusalReason(Locations(), bad, null, NoProgramRuns), bad);
            Assert.IsTrue(EpicGamesReader.IsValidId(InstallationId));
            Assert.IsFalse(EpicGamesReader.IsValidId("a..b"));
        }

        [TestMethod]
        public void Reader_RecordWithAnIdThatIsNotAnId_IsNotListed()
        {
            CreateInstalledGame();
            var path = Path.Combine(_dataFolder, "installations.jsonl");
            File.WriteAllText(path, File.ReadAllText(path).Replace(InstallationId, "..\\evil"));

            Assert.AreEqual(0, EpicGamesReader.Read(Locations()).Games.Count);
        }

        [TestMethod]
        public void Adder_ReplacesTheLauncherCommand_OnlyForAGameThatTheLauncherRecords()
        {
            CreateInstalledGame();
            EpicGamesLocations.Override = Locations();
            try
            {
                ApplicationUninstallerEntry Key(string location) => new()
                {
                    IsRegistered = true,
                    RegistryKeyName = "EpicGames-" + ArtifactId,
                    UninstallString = RealUninstallString,
                    InstallLocation = location,
                    UninstallerKind = UninstallerType.Unknown
                };

                var known = Key(_gameFolder);
                new EpicGamesUninstallStringAdder().AddMissingInformation(known);
                Assert.AreEqual(UninstallerType.EpicGames, known.UninstallerKind);
                Assert.AreEqual(InstallationId, known.RatingId);
                StringAssert.Contains(known.UninstallString, "EpicHelper.exe");
                StringAssert.EndsWith(known.QuietUninstallString, " /silent");

                var elsewhere = Key(Path.Combine(_root, "Elsewhere"));
                new EpicGamesUninstallStringAdder().AddMissingInformation(elsewhere);
                Assert.AreEqual(UninstallerType.Unknown, elsewhere.UninstallerKind);
                Assert.AreEqual(RealUninstallString, elsewhere.UninstallString);
            }
            finally
            {
                EpicGamesLocations.Override = null;
            }
        }

        [TestMethod]
        public void TryDescribe_GivesAMessageForEveryCodeOfTheHelper()
        {
            foreach (var code in new[] { EpicGamesRemoval.ExitRefused, EpicGamesRemoval.ExitFilesLeft, EpicGamesRemoval.ExitRecordLeft, 87 })
            {
                Assert.IsTrue(EpicGamesRemoval.TryDescribe(code, out var message), code.ToString());
                Assert.IsFalse(string.IsNullOrWhiteSpace(message));
            }

            Assert.IsFalse(EpicGamesRemoval.TryDescribe(0, out _));
            Assert.IsFalse(EpicGamesRemoval.TryDescribe(1, out _));
            EpicGamesRemoval.TryDescribe(EpicGamesRemoval.ExitFilesLeft, out var files);
            StringAssert.Contains(files, "uninstall the game again");
            EpicGamesRemoval.TryDescribe(EpicGamesRemoval.ExitRecordLeft, out var record);
            StringAssert.Contains(record, "Uninstall the game again");
        }

        [TestMethod]
        public void Remove_SecondRunAfterAFolderThatIsAlreadyDeleted_RemovesTheRecord()
        {
            CreateInstalledGame();
            Directory.Delete(_gameFolder, true);

            Assert.AreEqual(0, EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), NoProgramRuns));
            Assert.AreEqual(0, EpicGamesReader.Read(Locations()).Games.Count);
        }

        // --- EpicHelper.exe

        [TestMethod]
        public void Helper_Arguments_AreReadAtFixedPositions()
        {
            var ids = new List<string>();
            int Remove(string id) { ids.Add(id); return 0; }
            var log = new StringWriter();

            Assert.AreEqual(0, EpicHelper.Program.Run(new[] { "remove", "abc" }, log, Remove));
            Assert.AreEqual(0, EpicHelper.Program.Run(new[] { "remove", "abc", "/silent" }, log, Remove));
            // These words are ids here, never verbs
            Assert.AreEqual(0, EpicHelper.Program.Run(new[] { "remove", "remove" }, log, Remove));
            CollectionAssert.AreEqual(new[] { "abc", "abc", "remove" }, ids);

            foreach (var bad in new[]
                     {
                         new string[0], new[] { "remove" }, new[] { "remove", "/s" }, new[] { "remove", "a b" },
                         new[] { "remove", "abc", "x" }, new[] { "remove", "a", "/silent", "b" }, new[] { "uninstall", "abc" },
                         new[] { "abc", "remove" }, new[] { "remove", "..", "/silent" }
                     })
                Assert.AreEqual(87, EpicHelper.Program.Run(bad, log, Remove), string.Join(" ", bad));
            Assert.AreEqual(3, ids.Count, "a rejected call must not remove anything");
        }

        [TestMethod]
        public void Helper_ExitCodes_ComeFromTheRemovalAndAnUnexpectedErrorGivesNoCrash()
        {
            var log = new StringWriter();

            Assert.AreEqual(EpicGamesRemoval.ExitRecordLeft, EpicHelper.Program.Run(new[] { "remove", "abc" }, log, _ => EpicGamesRemoval.ExitRecordLeft));
            Assert.AreEqual(EpicGamesRemoval.ExitRefused,
                EpicHelper.Program.Run(new[] { "remove", "abc" }, log, _ => throw new InvalidOperationException("boom")));
            StringAssert.Contains(log.ToString(), "boom");
        }

        [TestMethod]
        public void Helper_SecondRemovalWaitsForTheFirst_AndGivesUpWithoutDeleting()
        {
            var name = @"Local\BcuEpicHelperTest" + Guid.NewGuid().ToString("N");
            var oldName = EpicHelper.Program.MutexNameInUse;
            var oldWait = EpicHelper.Program.MutexWait;
            EpicHelper.Program.MutexNameInUse = name;
            EpicHelper.Program.MutexWait = TimeSpan.FromMilliseconds(200);
            try
            {
                var called = false;
                var holding = new System.Threading.ManualResetEventSlim();
                var release = new System.Threading.ManualResetEventSlim();
                var holder = new System.Threading.Thread(() =>
                {
                    using var mutex = new System.Threading.Mutex(false, name);
                    mutex.WaitOne();
                    holding.Set();
                    release.Wait();
                    mutex.ReleaseMutex();
                });
                holder.Start();
                holding.Wait();

                var exit = EpicHelper.Program.Run(new[] { "remove", "abc" }, new StringWriter(), _ => { called = true; return 0; });

                release.Set();
                holder.Join();
                Assert.AreEqual(EpicGamesRemoval.ExitRefused, exit);
                Assert.IsFalse(called);
            }
            finally
            {
                EpicHelper.Program.MutexNameInUse = oldName;
                EpicHelper.Program.MutexWait = oldWait;
            }
        }

        [TestMethod]
        public void Helper_MutexThatAnotherHelperLeftAbandoned_DoesNotStopTheRemoval()
        {
            var name = @"Local\BcuEpicHelperTest" + Guid.NewGuid().ToString("N");
            var oldName = EpicHelper.Program.MutexNameInUse;
            EpicHelper.Program.MutexNameInUse = name;
            try
            {
                // A thread that ends while it holds the mutex abandons it
                var holder = new System.Threading.Thread(() => new System.Threading.Mutex(false, name).WaitOne());
                holder.Start();
                holder.Join();

                var called = false;
                var exit = EpicHelper.Program.Run(new[] { "remove", "abc" }, new StringWriter(), _ => { called = true; return 0; });

                Assert.AreEqual(0, exit);
                Assert.IsTrue(called);
            }
            finally
            {
                EpicHelper.Program.MutexNameInUse = oldName;
            }
        }

        // --- the rewrite of installations.jsonl

        private static readonly byte[] Bom = { 0xEF, 0xBB, 0xBF };

        private static byte[] Bytes(params object[] parts)
        {
            using var stream = new MemoryStream();
            foreach (var part in parts)
            {
                var bytes = part as byte[] ?? Encoding.UTF8.GetBytes((string)part);
                stream.Write(bytes, 0, bytes.Length);
            }
            return stream.ToArray();
        }

        private string Rewrite(byte[] content, string id = "AAAA")
        {
            var path = Path.Combine(_root, "log.jsonl");
            File.WriteAllBytes(path, content);
            EpicGamesRemoval.RemoveInstallationLines(path, id);
            return Convert.ToHexString(File.ReadAllBytes(path));
        }

        private static string Hex(params object[] parts) => Convert.ToHexString(Bytes(parts));

        private const string Header = "{\"version\":1,\"entries\":0}";
        private const string LineA = "{\"installationId\":\"AAAA\",\"complete\":true}";
        private const string LineB = "{\"installationId\":\"BBBB\",\"complete\":true}";

        [TestMethod]
        public void Rewrite_KeepsTheByteOrderMarkAndMixedLineEnds()
        {
            Assert.AreEqual(Hex(Bom, Header, "\r\n", LineB, "\n"),
                Rewrite(Bytes(Bom, Header, "\r\n", LineA, "\n", LineB, "\n")));
        }

        [TestMethod]
        public void Rewrite_KeepsBlankLinesAndALineThatIsNotUnderstood()
        {
            Assert.AreEqual(Hex(Header, "\r\n", "\r\n", "{ not json", "\n", "\n", LineB, "\r\n"),
                Rewrite(Bytes(Header, "\r\n", "\r\n", LineA, "\r\n", "{ not json", "\n", "\n", LineB, "\r\n")));
        }

        [TestMethod]
        public void Rewrite_FileWithoutAFinalLineEnd_IsNotGivenOne()
        {
            Assert.AreEqual(Hex(Header, "\n", LineB),
                Rewrite(Bytes(Header, "\n", LineA, "\n", LineB)));
            // The removed line is the last one and has no line end
            Assert.AreEqual(Hex(Header, "\n"), Rewrite(Bytes(Header, "\n", LineA)));
        }

        [TestMethod]
        public void Rewrite_InvalidUtf8InAnotherLine_IsKeptUnchanged()
        {
            var invalid = new byte[] { 0x7B, 0xFF, 0xFE, 0x7D };
            Assert.AreEqual(Hex(invalid, "\n", LineB, "\n"), Rewrite(Bytes(invalid, "\n", LineA, "\n", LineB, "\n")));
        }

        [TestMethod]
        public void Rewrite_NoLineOfTheGame_ChangesNothing()
        {
            var content = Bytes(Header, "\r\n", LineB);
            Assert.AreEqual(Convert.ToHexString(content), Rewrite(content));
        }

        [TestMethod]
        public void Rewrite_FileThatAnotherProgramHasOpenForWriting_IsNotChanged()
        {
            var path = Path.Combine(_root, "log.jsonl");
            var content = Bytes(Header, "\n", LineA, "\n");
            File.WriteAllBytes(path, content);

            using (new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
                Assert.ThrowsExactly<IOException>(() => EpicGamesRemoval.RemoveInstallationLines(path, "AAAA"));

            CollectionAssert.AreEqual(content, File.ReadAllBytes(path));
        }

        [TestMethod]
        public void Remove_RecordThatFailsToChangeAfterTheCheck_KeepsTheKeyAndGivesExit3202()
        {
            CreateInstalledGame();
            CreateUninstallKey(_gameFolder);
            var logPath = Path.Combine(_dataFolder, "installations.jsonl");
            var calls = 0;
            // The second check runs after the check of the records and before the delete. The attribute makes
            // the swap of the file fail later, when the folder is already gone.
            string Second(string folder)
            {
                if (++calls == 2)
                    File.SetAttributes(logPath, FileAttributes.ReadOnly);
                return null;
            }

            try
            {
                var exit = EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), Second);

                Assert.AreEqual(EpicGamesRemoval.ExitRecordLeft, exit);
                Assert.AreEqual(2, calls);
                Assert.IsFalse(Directory.Exists(_gameFolder));
                Assert.IsTrue(UninstallKeyExists());
                Assert.IsFalse(File.Exists(logPath + ".bcu-new"));
            }
            finally
            {
                File.SetAttributes(logPath, FileAttributes.Normal);
            }
        }

        [TestMethod]
        public void Remove_HoldsTheRecordFromBeforeTheDeleteSoNoOtherProgramCanWriteToIt()
        {
            CreateInstalledGame();
            var logPath = Path.Combine(_dataFolder, "installations.jsonl");
            var writerBlocked = false;
            string Second(string folder)
            {
                try
                {
                    using var writer = new FileStream(logPath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
                }
                catch (IOException)
                {
                    writerBlocked = true;
                }
                return null;
            }

            Assert.AreEqual(0, EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), Second));
            Assert.IsTrue(writerBlocked, "the file was open for writing by another program before the delete");
        }

        [TestMethod]
        public void Remove_ProgramThatStartsBetweenTheTwoChecks_StopsTheRemovalBeforeTheDelete()
        {
            CreateInstalledGame();
            var calls = 0;
            string Second(string folder) => ++calls == 2 ? Path.Combine(folder, "MinutesTillDawn.exe") : null;

            var log = new StringWriter();
            Assert.AreEqual(EpicGamesRemoval.ExitRefused, EpicGamesRemoval.Remove(Locations(), InstallationId, log, Second));
            Assert.IsTrue(File.Exists(Path.Combine(_gameFolder, "MinutesTillDawn.exe")));
            StringAssert.Contains(log.ToString(), "runs from the folder");
            Assert.AreEqual(1, EpicGamesReader.Read(Locations()).Games.Count);
        }

        [TestMethod]
        public void Remove_UnexpectedErrorBeforeTheFirstDelete_GivesExit3200()
        {
            CreateInstalledGame();
            string Throws(string folder) => throw new InvalidOperationException("boom");

            // The check catches the error of the delegate: nothing is deleted and the code is 3200
            Assert.AreEqual(EpicGamesRemoval.ExitRefused, EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), Throws));
            Assert.IsTrue(Directory.Exists(_gameFolder));
        }

        [TestMethod]
        public void Refusal_LaunchExecutableThatIsEmptyRootedOrLeavesTheFolder()
        {
            CreateInstalledGame();
            var path = Path.Combine(_dataFolder, "installations.jsonl");
            var original = File.ReadAllText(path);
            File.WriteAllText(Path.Combine(_root, "Outside.exe"), "x");
            var outside = Path.Combine(_root, "Outside.exe").Replace(@"\", @"\\");

            foreach (var value in new[] { "", " ", outside, @"..\\..\\Outside.exe", @"..\\..\\..\\Outside.exe", "../../Outside.exe" })
            {
                File.WriteAllText(path, original.Replace("\"launchExecutable\":\"MinutesTillDawn.exe\"", $"\"launchExecutable\":\"{value}\""));
                Assert.AreEqual(EpicGamesRemoval.NotAGameFolderReason,
                    EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns), "[" + value + "]");
            }
        }

        [TestMethod]
        public void FindRunningProgram_ProcessWithAPathThatCanNotBeRead_CountsWhenItsNameIsAProgramOfTheFolder()
        {
            CreateInstalledGame();
            Func<string> unreadable = () => throw new System.ComponentModel.Win32Exception(5);

            Assert.AreEqual("MinutesTillDawn.exe", EpicGamesRemoval.FindRunningProgram(_gameFolder,
                new[] { new EpicGamesRemoval.RunningProgram("MinutesTillDawn", unreadable) }));
            Assert.IsNull(EpicGamesRemoval.FindRunningProgram(_gameFolder,
                new[] { new EpicGamesRemoval.RunningProgram("notepad", unreadable) }));
            Assert.AreEqual(Path.Combine(_gameFolder, "x.exe"), EpicGamesRemoval.FindRunningProgram(_gameFolder,
                new[] { new EpicGamesRemoval.RunningProgram("x", () => Path.Combine(_gameFolder, "x.exe")) }));
        }

        private static void MakeJunction(string link, string target)
        {
            var start = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
            { CreateNoWindow = true, UseShellExecute = false };
            using var process = System.Diagnostics.Process.Start(start)!;
            process.WaitForExit();
            Assert.IsTrue(Directory.Exists(link), "the junction was not created");
        }

        private static void AssertNoLinkInside(string folder)
        {
            foreach (var directory in Directory.EnumerateDirectories(folder, "*", SearchOption.TopDirectoryOnly))
            {
                Assert.IsFalse(File.GetAttributes(directory).HasFlag(FileAttributes.ReparsePoint), "a link is left: " + directory);
                AssertNoLinkInside(directory);
            }
        }

        [TestMethod]
        public void DeleteFolder_RemovesJunctionsAndSymbolicLinksFirst_AndNeverTheirTargets()
        {
            CreateInstalledGame();
            var sibling = Path.Combine(_root, "Epic Games", "OtherGame");
            Directory.CreateDirectory(sibling);
            File.WriteAllText(Path.Combine(sibling, "keep.txt"), "x");
            File.SetAttributes(Path.Combine(sibling, "keep.txt"), FileAttributes.ReadOnly);
            File.SetAttributes(Path.Combine(_gameFolder, "MinutesTillDawn_Data", "level0"), FileAttributes.ReadOnly);
            var parent = Path.GetDirectoryName(_gameFolder)!;
            MakeJunction(Path.Combine(_gameFolder, "toParent"), parent);
            MakeJunction(Path.Combine(_gameFolder, "toSibling"), sibling);
            var symbolic = Path.Combine(_gameFolder, "MinutesTillDawn_Data", "symbolic");
            try
            {
                Directory.CreateSymbolicLink(symbolic, sibling);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                // A symbolic link needs a right that this account may not have. The junctions are still tested.
            }

            var linksLeftAtTheDelete = -1;
            EpicGamesRemoval.DeleteTree = path =>
            {
                // The links are removed before the plain recursive delete runs
                linksLeftAtTheDelete = Directory.EnumerateDirectories(path, "*", SearchOption.AllDirectories)
                    .Count(d => File.GetAttributes(d).HasFlag(FileAttributes.ReparsePoint));
                Directory.Delete(path, true);
            };
            try
            {
                EpicGamesRemoval.DeleteFolder(_gameFolder);
            }
            finally
            {
                EpicGamesRemoval.DeleteTree = path => Directory.Delete(path, true);
            }

            Assert.AreEqual(0, linksLeftAtTheDelete);
            Assert.IsFalse(Directory.Exists(_gameFolder));
            Assert.IsTrue(File.Exists(Path.Combine(sibling, "keep.txt")), "a file behind a link was deleted");
            Assert.IsTrue(File.GetAttributes(Path.Combine(sibling, "keep.txt")).HasFlag(FileAttributes.ReadOnly));
        }

        [TestMethod]
        public void Rewrite_StopInsideTheSwapAfterTheFirstRename_PutsTheOldFileBack()
        {
            var path = Path.Combine(_root, "log.jsonl");
            var content = Bytes(Header, "\n", LineA, "\n", LineB, "\n");
            File.WriteAllBytes(path, content);
            // Error 1176 of ReplaceFile: the old file has the backup name and the new file is still at its temp name
            EpicGamesRemoval.ReplaceFile = (temp, target, backup) =>
            {
                File.Move(target, backup);
                throw new IOException("simulated 1176");
            };
            try
            {
                Assert.ThrowsExactly<IOException>(() => EpicGamesRemoval.RemoveInstallationLines(path, "AAAA"));
            }
            finally
            {
                EpicGamesRemoval.ReplaceFile = (temp, target, backup) => File.Replace(temp, target, backup, true);
            }

            CollectionAssert.AreEqual(content, File.ReadAllBytes(path));
            Assert.IsFalse(File.Exists(path + ".bcu-bak"));
        }

        [TestMethod]
        public void Rewrite_FilesLeftByAnEarlierStop_AreReplaced()
        {
            var path = Path.Combine(_root, "log.jsonl");
            File.WriteAllBytes(path, Bytes(Header, "\n", LineA, "\n", LineB, "\n"));
            File.WriteAllText(path + ".bcu-new", "stale");
            File.WriteAllText(path + ".bcu-bak", "stale");

            EpicGamesRemoval.RemoveInstallationLines(path, "AAAA");

            CollectionAssert.AreEqual(Bytes(Header, "\n", LineB, "\n"), File.ReadAllBytes(path));
            CollectionAssert.AreEqual(new[] { "log.jsonl" }, Directory.GetFiles(_root, "log*").Select(Path.GetFileName).ToArray());
        }

        [TestMethod]
        public void Refusal_FolderOfTheRecordThatDoesNotAllowANewFile_DeletesNothing()
        {
            CreateInstalledGame();
            var info = new DirectoryInfo(_dataFolder);
            var security = info.GetAccessControl();
            var me = System.Security.Principal.WindowsIdentity.GetCurrent().User!;
            var deny = new System.Security.AccessControl.FileSystemAccessRule(me,
                System.Security.AccessControl.FileSystemRights.CreateFiles,
                System.Security.AccessControl.AccessControlType.Deny);
            security.AddAccessRule(deny);
            info.SetAccessControl(security);
            try
            {
                Assert.AreEqual(EpicGamesRemoval.RecordNotWritableReason,
                    EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
                Assert.AreEqual(EpicGamesRemoval.ExitRefused,
                    EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), NoProgramRuns));
                Assert.IsTrue(Directory.Exists(_gameFolder));
            }
            finally
            {
                security.RemoveAccessRule(deny);
                info.SetAccessControl(security);
            }
        }

        [TestMethod]
        public void Remove_LauncherHandleWithoutDeleteShare_MakesTheSwapFailAndKeepsTheRecord()
        {
            CreateInstalledGame();
            CreateUninstallKey(_gameFolder);
            var logPath = Path.Combine(_dataFolder, "installations.jsonl");
            var before = File.ReadAllBytes(logPath);
            FileStream launcher = null;
            var calls = 0;
            string Second(string folder)
            {
                // Opened after the check: it reads the file and allows no delete or rename
                if (++calls == 2)
                    launcher = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                return null;
            }

            try
            {
                Assert.AreEqual(EpicGamesRemoval.ExitRecordLeft, EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), Second));
            }
            finally
            {
                launcher?.Dispose();
            }

            CollectionAssert.AreEqual(before, File.ReadAllBytes(logPath));
            Assert.IsTrue(UninstallKeyExists());
            Assert.IsFalse(File.Exists(logPath + ".bcu-new"));
        }

        [TestMethod]
        public void Refusal_ItemFileThatAnotherProgramHasOpenForWriting()
        {
            Directory.CreateDirectory(Path.Combine(_gameFolder, ".egstore"));
            File.WriteAllText(Path.Combine(_gameFolder, "Game.exe"), "not a program");
            Directory.CreateDirectory(_itemFolder);
            var item = Path.Combine(_itemFolder, "AAAA.item");
            File.WriteAllText(item,
                $"{{\"DisplayName\":\"Test Game\",\"AppName\":\"TestGame\",\"MainGameAppName\":\"TestGame\",\"InstallLocation\":\"{_gameFolder.Replace('\\', '/')}\",\"LaunchExecutable\":\"Game.exe\"}}");

            using (new FileStream(item, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
            {
                Assert.AreEqual(EpicGamesRemoval.RecordNotWritableReason,
                    EpicGamesRemoval.GetRefusalReason(Locations(), "TestGame", null, NoProgramRuns));
                Assert.AreEqual(EpicGamesRemoval.ExitRefused,
                    EpicGamesRemoval.Remove(Locations(), "TestGame", new StringWriter(), NoProgramRuns));
            }

            Assert.IsTrue(Directory.Exists(_gameFolder));
            Assert.IsNull(EpicGamesRemoval.GetRefusalReason(Locations(), "TestGame", null, NoProgramRuns));
        }

        [TestMethod]
        public void Refusal_ParentOfTheUninstallKeyThatCanNotBeChanged()
        {
            CreateInstalledGame();
            CreateUninstallKey(_gameFolder);
            using var parent = Registry.CurrentUser.OpenSubKey(_uninstallKeyPath, RegistryKeyPermissionCheck.ReadWriteSubTree, System.Security.AccessControl.RegistryRights.ChangePermissions | System.Security.AccessControl.RegistryRights.ReadPermissions);
            var security = parent!.GetAccessControl();
            var me = System.Security.Principal.WindowsIdentity.GetCurrent().User!;
            var deny = new System.Security.AccessControl.RegistryAccessRule(me,
                System.Security.AccessControl.RegistryRights.SetValue | System.Security.AccessControl.RegistryRights.CreateSubKey | System.Security.AccessControl.RegistryRights.Delete,
                System.Security.AccessControl.AccessControlType.Deny);
            security.AddAccessRule(deny);
            parent.SetAccessControl(security);
            try
            {
                Assert.AreEqual(EpicGamesRemoval.RecordNotWritableReason,
                    EpicGamesRemoval.GetRefusalReason(Locations(), InstallationId, null, NoProgramRuns));
                Assert.AreEqual(EpicGamesRemoval.ExitRefused,
                    EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), NoProgramRuns));
                Assert.IsTrue(Directory.Exists(_gameFolder));
            }
            finally
            {
                security.RemoveAccessRule(deny);
                parent.SetAccessControl(security);
            }
        }

        [TestMethod]
        public void Rewrite_SwapWorksWhileTheFileIsHeld_AndLeavesNoExtraFile()
        {
            var path = Path.Combine(_root, "log.jsonl");
            File.WriteAllBytes(path, Bytes(Header, "\n", LineA, "\n", LineB, "\n"));

            EpicGamesRemoval.RemoveInstallationLines(path, "AAAA");

            CollectionAssert.AreEqual(Bytes(Header, "\n", LineB, "\n"), File.ReadAllBytes(path));
            CollectionAssert.AreEqual(new[] { "log.jsonl" }, Directory.GetFiles(_root, "log*").Select(Path.GetFileName).ToArray());
        }

        [TestMethod]
        public void Rewrite_StopBetweenTheNewFileAndTheSwap_LeavesTheOldFileComplete()
        {
            var path = Path.Combine(_root, "log.jsonl");
            var content = Bytes(Header, "\n", LineA, "\n", LineB, "\n");
            File.WriteAllBytes(path, content);
            EpicGamesRemoval.BeforeSwap = () =>
            {
                // At this point the new file is complete on disk and the old file is not yet changed
                CollectionAssert.AreEqual(content, File.ReadAllBytes(path));
                CollectionAssert.AreEqual(Bytes(Header, "\n", LineB, "\n"), File.ReadAllBytes(path + ".bcu-new"));
                throw new InvalidOperationException("stop");
            };
            try
            {
                Assert.ThrowsExactly<InvalidOperationException>(() => EpicGamesRemoval.RemoveInstallationLines(path, "AAAA"));
            }
            finally
            {
                EpicGamesRemoval.BeforeSwap = null;
            }

            CollectionAssert.AreEqual(content, File.ReadAllBytes(path));
            Assert.IsFalse(File.Exists(path + ".bcu-new"));
        }

        [TestMethod]
        public void Rewrite_FileThatChangedBeforeTheSwap_IsNotReplaced()
        {
            var path = Path.Combine(_root, "log.jsonl");
            var content = Bytes(Header, "\n", LineA, "\n");
            File.WriteAllBytes(path, content);
            EpicGamesRemoval.BeforeSwap = () => File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddHours(1));
            try
            {
                Assert.ThrowsExactly<IOException>(() => EpicGamesRemoval.RemoveInstallationLines(path, "AAAA"));
            }
            finally
            {
                EpicGamesRemoval.BeforeSwap = null;
            }

            CollectionAssert.AreEqual(content, File.ReadAllBytes(path));
            Assert.IsFalse(File.Exists(path + ".bcu-new"));
        }

        [TestMethod]
        public void Rewrite_RemovedFirstLine_KeepsTheByteOrderMark()
        {
            Assert.AreEqual(Hex(Bom, LineB, "\n"), Rewrite(Bytes(Bom, LineA, "\r\n", LineB, "\n")));
        }

        [TestMethod]
        public void Remove_DeletesTheFolderTheRecordTheSummaryAndTheUninstallKey_AndKeepsOtherGames()
        {
            CreateInstalledGame(lineEnd: "\r\n");
            CreateUninstallKey(_gameFolder);

            // A second game that the launcher records. Nothing of it may change.
            var secondFolder = Path.Combine(_root, "Epic Games", "SecondGame");
            Directory.CreateDirectory(secondFolder);
            File.WriteAllText(Path.Combine(secondFolder, "Second.exe"), "not a program");
            var logPath = Path.Combine(_dataFolder, "installations.jsonl");
            var secondLine = File.ReadAllLines(logPath).Last()
                .Replace(InstallationId, "22222222222222222222222222222222")
                .Replace(_gameFolder.Replace(@"\", @"\\"), secondFolder.Replace(@"\", @"\\"));
            var unknownLine = "{\"something\":\"else\"}";
            File.AppendAllText(logPath, secondLine + "\r\n" + unknownLine + "\r\n");
            var secondSummary = Path.Combine(_dataFolder, "cache", "manifest-summaries", "22222222222222222222222222222222.json");
            File.WriteAllText(secondSummary, "{}");
            var header = File.ReadAllLines(logPath).First();

            var log = new StringWriter();
            var exit = EpicGamesRemoval.Remove(Locations(), InstallationId, log, NoProgramRuns);

            Assert.AreEqual(0, exit, log.ToString());
            Assert.IsFalse(Directory.Exists(_gameFolder), "the folder of the game");
            Assert.IsFalse(File.Exists(Path.Combine(_dataFolder, "cache", "manifest-summaries", InstallationId + ".json")), "the summary");
            Assert.IsFalse(UninstallKeyExists(), "the uninstall key");

            var remaining = File.ReadAllText(logPath);
            Assert.IsFalse(remaining.Contains(InstallationId), "the lines of the game");
            CollectionAssert.AreEqual(new[] { header, secondLine, unknownLine }, File.ReadAllLines(logPath));
            Assert.IsTrue(remaining.EndsWith("\r\n"), "the line ends");

            Assert.IsTrue(File.Exists(Path.Combine(secondFolder, "Second.exe")), "the folder of the other game");
            Assert.IsTrue(File.Exists(secondSummary), "the summary of the other game");
            Assert.AreEqual(1, EpicGamesReader.Read(Locations()).Games.Count);
        }

        [TestMethod]
        public void Remove_UninstallKeyWithAnotherInstallLocation_IsKept()
        {
            CreateInstalledGame();
            CreateUninstallKey(Path.Combine(_root, "Somewhere Else"));

            Assert.AreEqual(0, EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), NoProgramRuns));

            Assert.IsTrue(UninstallKeyExists());
        }

        [TestMethod]
        public void Remove_FileThatCannotBeDeleted_KeepsTheRecordSoTheLauncherStillListsTheGame()
        {
            CreateInstalledGame();
            CreateUninstallKey(_gameFolder);
            var logBefore = File.ReadAllText(Path.Combine(_dataFolder, "installations.jsonl"));

            using (new FileStream(Path.Combine(_gameFolder, "MinutesTillDawn.exe"), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                var exit = EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), NoProgramRuns);

                Assert.AreEqual(EpicGamesRemoval.ExitFilesLeft, exit);
            }

            Assert.AreEqual(logBefore, File.ReadAllText(Path.Combine(_dataFolder, "installations.jsonl")));
            Assert.IsTrue(UninstallKeyExists());
            Assert.AreEqual(1, EpicGamesReader.Read(Locations()).Games.Count);
        }

        [TestMethod]
        public void Remove_Refused_DeletesNothing()
        {
            CreateInstalledGame();
            CreateUninstallKey(_gameFolder);

            var log = new StringWriter();
            var exit = EpicGamesRemoval.Remove(Locations(), InstallationId, log, folder => Path.Combine(folder, "MinutesTillDawn.exe"));

            Assert.AreEqual(EpicGamesRemoval.ExitRefused, exit);
            StringAssert.Contains(log.ToString(), "MinutesTillDawn.exe");
            Assert.IsTrue(File.Exists(Path.Combine(_gameFolder, "MinutesTillDawn.exe")));
            Assert.IsTrue(UninstallKeyExists());
            Assert.AreEqual(1, EpicGamesReader.Read(Locations()).Games.Count);
        }

        [TestMethod]
        public void Remove_FolderThatIsAlreadyGone_RemovesTheRecordOnly()
        {
            CreateInstalledGame();
            Directory.Delete(_gameFolder, true);

            Assert.AreEqual(0, EpicGamesRemoval.Remove(Locations(), InstallationId, new StringWriter(), NoProgramRuns));

            Assert.AreEqual(0, EpicGamesReader.Read(Locations()).Games.Count);
        }

        [TestMethod]
        public void Remove_ItemFileOfTheOlderLauncher_DeletesTheFolderAndEveryItemOfTheFolder()
        {
            // Built from the field names of the item format, not copied from a file (see the class comment)
            Directory.CreateDirectory(Path.Combine(_gameFolder, ".egstore"));
            File.WriteAllText(Path.Combine(_gameFolder, "Game.exe"), "not a program");
            Directory.CreateDirectory(_itemFolder);
            var folder = _gameFolder.Replace('\\', '/');
            File.WriteAllText(Path.Combine(_itemFolder, "AAAA.item"),
                $"{{\"DisplayName\":\"Test Game\",\"AppName\":\"TestGame\",\"MainGameAppName\":\"TestGame\",\"InstallLocation\":\"{folder}\",\"InstallSize\":2048,\"LaunchExecutable\":\"Game.exe\"}}");
            File.WriteAllText(Path.Combine(_itemFolder, "BBBB.item"),
                $"{{\"DisplayName\":\"Test Game Add-on\",\"AppName\":\"TestGameAddOn\",\"MainGameAppName\":\"TestGame\",\"InstallLocation\":\"{folder}\"}}");
            File.WriteAllText(Path.Combine(_itemFolder, "DDDD.item"),
                "{\"DisplayName\":\"Other\",\"AppName\":\"Other\",\"MainGameAppName\":\"Other\",\"InstallLocation\":\"C:/Games/Other\"}");

            Assert.AreEqual(0, EpicGamesRemoval.Remove(Locations(), "TestGame", new StringWriter(), NoProgramRuns));

            Assert.IsFalse(Directory.Exists(_gameFolder));
            CollectionAssert.AreEqual(new[] { "DDDD.item" }, Directory.GetFiles(_itemFolder).Select(Path.GetFileName).ToArray());
        }

        // --- GOG Galaxy

        [TestMethod]
        public void Gog_FolderWithTheInfoFileOfGalaxy_IsAGogGame_AndAnotherFolderIsNot()
        {
            var gameFolder = Path.Combine(_root, "GOG Games", "Prince of Persia - The Sands of Time");
            Directory.CreateDirectory(gameFolder);
            Assert.IsFalse(GogGameSizeAdder.IsGogGameFolder(gameFolder));

            File.WriteAllText(Path.Combine(gameFolder, "goggame-1207658747.info"), Fixture("goggame-1207658747.info"));

            Assert.IsTrue(GogGameSizeAdder.IsGogGameFolder(gameFolder));
            File.WriteAllText(Path.Combine(_root, "goggame-notanumber.info"), "{}");
            Assert.IsFalse(GogGameSizeAdder.IsGogGameFolder(_root));
        }

        [TestMethod]
        public void Gog_SizeOfTheFolder_ReplacesTheSmallSizeThatTheUninstallerRegistered()
        {
            // The real uninstall key registers 2153 KB for a game of 1.3 GB. The folder here holds 3 MB.
            var gameFolder = Path.Combine(_root, "GOG Games", "Prince of Persia - The Sands of Time");
            Directory.CreateDirectory(gameFolder);
            File.WriteAllText(Path.Combine(gameFolder, "goggame-1207658747.info"), Fixture("goggame-1207658747.info"));
            File.WriteAllBytes(Path.Combine(gameFolder, "POPData.BF"), new byte[3 * 1024 * 1024]);
            var entry = new ApplicationUninstallerEntry
            {
                InstallLocation = gameFolder,
                EstimatedSize = Klocman.IO.FileSize.FromKilobytes(2153)
            };

            new GogGameSizeAdder().AddMissingInformation(entry);

            Assert.IsTrue(entry.EstimatedSize.GetKbSize() >= 3 * 1024, entry.EstimatedSize.GetKbSize().ToString());
        }

        [TestMethod]
        public void Gog_SizeOfTheFolder_NeverMakesTheRegisteredSizeSmaller()
        {
            var gameFolder = Path.Combine(_root, "GOG Games", "Small");
            Directory.CreateDirectory(gameFolder);
            File.WriteAllText(Path.Combine(gameFolder, "goggame-1207658747.info"), Fixture("goggame-1207658747.info"));
            var entry = new ApplicationUninstallerEntry
            {
                InstallLocation = gameFolder,
                EstimatedSize = Klocman.IO.FileSize.FromKilobytes(2153)
            };

            new GogGameSizeAdder().AddMissingInformation(entry);

            Assert.AreEqual(2153L, entry.EstimatedSize.GetKbSize());
        }

        [TestMethod]
        public void Gog_ProgramThatIsNotAGogGame_KeepsItsSize()
        {
            Directory.CreateDirectory(Path.Combine(_root, "Other"));
            File.WriteAllBytes(Path.Combine(_root, "Other", "data.bin"), new byte[3 * 1024 * 1024]);
            var entry = new ApplicationUninstallerEntry
            {
                InstallLocation = Path.Combine(_root, "Other"),
                EstimatedSize = Klocman.IO.FileSize.FromKilobytes(10)
            };

            new GogGameSizeAdder().AddMissingInformation(entry);

            Assert.AreEqual(10L, entry.EstimatedSize.GetKbSize());
        }
    }
}
