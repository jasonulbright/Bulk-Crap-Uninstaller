using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    ///     The Start Menu folder of the publisher stays behind when the shortcut of the application is removed.
    ///     It is offered only when the folder holds nothing but the found shortcuts of the application.
    ///     The folders are made below a temporary folder that stands in for the Start Menu.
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
        public void DeleteMenu() => Directory.Delete(_menu, true);

        private static ApplicationUninstallerEntry App() => new()
        {
            DisplayName = "Example Chat",
            Publisher = "Example Software, Inc.",
            InstallLocation = @"C:\Gone\Example Chat"
        };

        /// <summary>The folders offered when the shortcuts of the application that are listed were found.</summary>
        private string[] Offered(string menu = null, params string[] foundShortcuts)
        {
            var target = App();
            var found = foundShortcuts
                .Select(x => (IJunkResult)new FileSystemJunk(new FileInfo(Path.Combine(_menu, x)), target, null)).ToList();
            return new StartMenuPublisherFolder().Find(target, found, [menu ?? _menu]).Cast<FileSystemJunk>()
                .Select(x => x.Path.FullName).ToArray();
        }

        private string Folder(string name, params string[] files)
        {
            var folder = Path.Combine(_menu, name);
            Directory.CreateDirectory(folder);
            foreach (var file in files)
                File.WriteAllText(Path.Combine(folder, file), "x");
            return folder;
        }

        [TestMethod]
        public void FolderOfThePublisher_WithOnlyTheShortcutOfTheApplication_IsOffered()
        {
            var folder = Folder("Example Software, Inc", "Example Chat.lnk");

            CollectionAssert.Contains(Offered(null, @"Example Software, Inc\Example Chat.lnk"), folder);
        }

        [TestMethod]
        public void EmptyFolderOfThePublisher_IsOffered()
        {
            var folder = Folder("Example Software, Inc");

            CollectionAssert.Contains(Offered(), folder);
        }

        [TestMethod]
        public void FolderOfThePublisher_WithAShortcutOfAnotherProgram_IsNotOffered()
        {
            var folder = Folder("Example Software, Inc", "Example Chat.lnk", "Example Draw.lnk");

            CollectionAssert.DoesNotContain(Offered(null, @"Example Software, Inc\Example Chat.lnk"), folder);
        }

        [TestMethod]
        public void FolderWithAnotherName_IsNotOffered()
        {
            var folder = Folder("Contoso", "Example Chat.lnk");

            CollectionAssert.DoesNotContain(Offered(null, @"Contoso\Example Chat.lnk"), folder);
        }

        [TestMethod]
        public void FolderOfThePublisher_OutsideTheStartMenu_IsNotOffered()
        {
            var other = Path.Combine(_menu, "Data");
            Directory.CreateDirectory(other);
            var folder = Path.Combine(other, "Example Software, Inc");
            Directory.CreateDirectory(folder);

            // The folder is below the Start Menu, not directly in it
            CollectionAssert.DoesNotContain(Offered(), folder);
        }
    }
}
