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
            var entry = new ApplicationUninstallerEntry
            {
                UninstallerKind = UninstallerType.EpicGames,
                RatingId = "0000000000000000",
                InstallLocation = _gameFolder
            };

            Assert.IsNotNull(SimpleDeleteGuard.GetRefusalReason(entry));
        }

        // --- the removal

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
            Directory.CreateDirectory(_gameFolder);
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
