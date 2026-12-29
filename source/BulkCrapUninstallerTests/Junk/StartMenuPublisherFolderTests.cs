using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    ///     The Start Menu folder of the publisher stays behind when the shortcut of the application is removed.
    ///     It is offered only when the folder holds nothing but the found shortcuts of the application, and
    ///     it is only as sure as the least sure of them. The folders are made below a temporary folder that stands in for the Start Menu.
    /// </summary>
    [TestClass]
    public class StartMenuPublisherFolderTests
    {
        private string _menu;

        [TestInitialize]
        public void CreateMenu()
        {
            _menu = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "startmenu", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_menu);
        }

        [TestCleanup]
        public void DeleteMenu()
        {
            foreach (var link in Directory.EnumerateDirectories(_menu, "*", SearchOption.AllDirectories)
                         .Where(x => new DirectoryInfo(x).Attributes.HasFlag(FileAttributes.ReparsePoint)).ToList())
                Directory.Delete(link);
            Directory.Delete(_menu, true);
        }

        private static ApplicationUninstallerEntry App(string publisher = "Example Software, Inc.") => new()
        {
            DisplayName = "Example Chat",
            Publisher = publisher,
            InstallLocation = @"C:\Gone\Example Chat"
        };

        private static FileSystemJunk Shortcut(ApplicationUninstallerEntry target, string path, int score = 10)
        {
            var junk = new FileSystemJunk(new FileInfo(path), target, null);
            junk.Confidence.Add(new ConfidenceRecord(score));
            return junk;
        }

        private List<FileSystemJunk> Offered(ApplicationUninstallerEntry target, params FileSystemJunk[] shortcuts) =>
            new StartMenuPublisherFolder().Find(target, shortcuts, [_menu]).Cast<FileSystemJunk>().ToList();

        private string Folder(string name, params string[] files)
        {
            var folder = Path.Combine(_menu, name);
            Directory.CreateDirectory(folder);
            foreach (var file in files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, file)));
                File.WriteAllText(Path.Combine(folder, file), "x");
            }
            return folder;
        }

        [TestMethod]
        public void FolderOfThePublisher_WithOnlyTheShortcutOfTheApplication_IsOffered()
        {
            var target = App();
            var folder = Folder("Example Software, Inc", "Example Chat.lnk");

            var found = Offered(target, Shortcut(target, Path.Combine(folder, "Example Chat.lnk")));

            Assert.AreEqual(folder, found.Single().Path.FullName);
        }

        [TestMethod]
        public void EmptyFolderOfThePublisher_IsOfferedAtGood()
        {
            var folder = Folder("Example Software, Inc");

            var found = Offered(App()).Single();

            Assert.AreEqual(folder, found.Path.FullName);
            Assert.AreEqual(ConfidenceLevel.Good, found.Confidence.GetConfidence());
        }

        [TestMethod]
        public void Folder_HasTheConfidenceOfTheLeastSureShortcut()
        {
            var target = App();
            var folder = Folder("Example Software, Inc", "Example Chat.lnk", "Example Chat Docs.lnk");

            var found = Offered(target,
                Shortcut(target, Path.Combine(folder, "Example Chat.lnk"), 10),
                Shortcut(target, Path.Combine(folder, "Example Chat Docs.lnk"), 1)).Single();

            // The shortcut that is below the chosen level keeps the folder below that level too
            Assert.AreEqual(ConfidenceLevel.Questionable, found.Confidence.GetConfidence());
        }

        [TestMethod]
        public void FolderOfThePublisher_WithAShortcutOfAnotherProgram_IsNotOffered()
        {
            var target = App();
            var folder = Folder("Example Software, Inc", "Example Chat.lnk", "Example Draw.lnk");

            Assert.IsEmpty(Offered(target, Shortcut(target, Path.Combine(folder, "Example Chat.lnk"))));
        }

        [TestMethod]
        [DataRow("desktop.ini")]
        [DataRow("sub\\Other.lnk")]
        public void FolderOfThePublisher_WithAnotherFile_IsNotOffered(string other)
        {
            var target = App();
            var folder = Folder("Example Software, Inc", "Example Chat.lnk", other);
            File.SetAttributes(Path.Combine(folder, other), FileAttributes.Hidden | FileAttributes.System);

            Assert.IsEmpty(Offered(target, Shortcut(target, Path.Combine(folder, "Example Chat.lnk"))));
        }

        [TestMethod]
        public void FolderOfThePublisher_WithOnlyAnEmptySubfolder_IsOffered()
        {
            var folder = Folder("Example Software, Inc");
            Directory.CreateDirectory(Path.Combine(folder, "Empty"));

            Assert.AreEqual(1, Offered(App()).Count);
        }

        [TestMethod]
        public void FolderThatIsAJunction_IsNotOffered()
        {
            var target = Folder("Elsewhere", "keep.txt");
            var link = Path.Combine(_menu, "Example Software, Inc");
            var info = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"") { UseShellExecute = false, CreateNoWindow = true };
            using (var process = Process.Start(info))
                process.WaitForExit();
            Assert.IsTrue(new DirectoryInfo(link).Attributes.HasFlag(FileAttributes.ReparsePoint));

            Assert.IsEmpty(Offered(App()));
            Assert.IsTrue(File.Exists(Path.Combine(target, "keep.txt")));
        }

        [TestMethod]
        [DataRow("Accessories")]
        [DataRow("Startup")]
        [DataRow("Windows PowerShell")]
        [DataRow("Administrative Tools")]
        [DataRow("Maintenance")]
        [DataRow("Windows Terminal")]
        [DataRow("Windows Security")]
        public void FolderOfWindows_IsNeverOffered(string name)
        {
            Folder(name);

            Assert.IsEmpty(Offered(App(name)));
        }

        [TestMethod]
        public void TheStartupFolderOfTheSystem_IsNeverOffered()
        {
            var startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            var parent = Path.GetDirectoryName(startup);
            // The name of the folder is taken as the publisher, so only the path can tell that it is the Startup folder
            var target = App(Path.GetFileName(startup));

            var found = new StartMenuPublisherFolder().Find(target, [], [parent]).ToList();

            Assert.IsEmpty(found);
        }

        [TestMethod]
        public void FolderWithAJunctionBelow_IsNotOffered_AndItsTargetIsNotListed()
        {
            var outside = Folder("Elsewhere", "keep.txt");
            var folder = Folder("Example Software, Inc");
            var link = Path.Combine(folder, "Linked");
            var info = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{outside}\"") { UseShellExecute = false, CreateNoWindow = true };
            using (var process = Process.Start(info))
                process.WaitForExit();

            Assert.IsEmpty(Offered(App()));
            Assert.IsTrue(File.Exists(Path.Combine(outside, "keep.txt")));
        }

        [TestMethod]
        [DataRow("Müller Software GmbH", "müller software gmbh")]
        [DataRow("EXAMPLE SOFTWARE, INC", "Example Software Inc")]
        [DataRow("Ёлка Софт", "ёлка софт")]
        public void NameOfThePublisher_IgnoresCasePunctuationAndUnicode(string publisher, string folderName)
        {
            var folder = Folder(folderName);

            Assert.AreEqual(folder, Offered(App(publisher)).Single().Path.FullName);
        }

        [TestMethod]
        public void FolderWithAnotherName_IsNotOffered()
        {
            var target = App();
            var folder = Folder("Contoso", "Example Chat.lnk");

            Assert.IsEmpty(Offered(target, Shortcut(target, Path.Combine(folder, "Example Chat.lnk"))));
        }

        [TestMethod]
        public void FolderOfThePublisher_NotDirectlyInTheStartMenu_IsNotOffered()
        {
            Directory.CreateDirectory(Path.Combine(_menu, "Data", "Example Software, Inc"));

            Assert.IsEmpty(Offered(App()));
        }

        [TestMethod]
        public void FindBlockingFile_ChecksTheFolderWhenItIsDeleted()
        {
            var folder = Folder("Example Software, Inc", "Example Chat.lnk");
            var shortcut = Path.Combine(folder, "Example Chat.lnk");

            Assert.IsNull(StartMenuPublisherFolder.FindBlockingFile(folder, [shortcut]));
            // The shortcut is not removed with the folder
            Assert.AreEqual(shortcut, StartMenuPublisherFolder.FindBlockingFile(folder, []));
            // A file that appeared after the scan blocks the folder
            File.WriteAllText(Path.Combine(folder, "New.lnk"), "x");
            Assert.AreEqual(Path.Combine(folder, "New.lnk"), StartMenuPublisherFolder.FindBlockingFile(folder, [shortcut]));
        }

        [TestMethod]
        public void Run_FolderWhoseShortcutIsNotRemovedInTheRun_IsKept()
        {
            var target = App();
            var folder = Folder("Example Software, Inc", "Example Chat.lnk");
            var shortcut = Shortcut(target, Path.Combine(folder, "Example Chat.lnk"));
            var menuFolder = Offered(target, shortcut).Single();

            // The shortcut is below the chosen level, protected or gone from the list: it is not removed, so the folder stays
            var report = JunkExecutor.Run([menuFolder],
                new JunkRunOptions { MinimumLevel = ConfidenceLevel.Unknown, DryRun = true }, () => false, out _);

            Assert.AreEqual(JunkStatus.Protected, report.Single().Status);
            StringAssert.Contains(report.Single().Error, "Example Chat.lnk");
        }

        [TestMethod]
        public void Run_FolderWhoseShortcutIsDeleted_GoesAfterTheShortcut()
        {
            var target = App();
            var folder = Folder("Example Software, Inc", "Example Chat.lnk");
            var shortcut = Shortcut(target, Path.Combine(folder, "Example Chat.lnk"));
            var menuFolder = Offered(target, shortcut).Single();

            // The folder is listed first, and the dry run still puts it after its shortcut
            var report = JunkExecutor.Run([menuFolder, shortcut],
                new JunkRunOptions { MinimumLevel = ConfidenceLevel.Unknown, DryRun = true }, () => false, out _);

            Assert.AreEqual(JunkStatus.WouldDelete, report.Single(x => x.Item == folder).Status);
            Assert.AreEqual(shortcut.Path.FullName, report[0].Item);
        }
    }
}
