using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     Calls the delete of the helper program through reflection on a disposable folder, so the test does not
    ///     depend on the signature of the method. No window is shown and no process is started.
    /// </summary>
    [TestClass]
    public class UniversalUninstallerRegressionTests
    {
        private string _root;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "u540", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        [TestMethod]
        public void DeleteItems_FileHeldOpen_DeletesTheOtherFilesAndDoesNotThrow()
        {
            var target = Path.Combine(_root, "Fixture Service");
            Directory.CreateDirectory(Path.Combine(target, "sub"));
            var held = Path.Combine(target, "a-held.dll");
            File.WriteAllText(held, "held");
            File.WriteAllText(Path.Combine(target, "b.exe"), "b");
            File.WriteAllText(Path.Combine(target, "sub", "c.txt"), "c");

            var deleteItems = typeof(UniversalUninstaller.TreeEntry).Assembly
                .GetType("UniversalUninstaller.Program", true)!
                .GetMethod("DeleteItems", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!;

            using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                try
                {
                    deleteItems.Invoke(null, new object[] { new FileSystemInfo[] { new DirectoryInfo(target) } });
                }
                catch (TargetInvocationException ex)
                {
                    Assert.Fail("The delete stopped at the first file that failed: " + ex.InnerException?.Message);
                }
            }

            Assert.IsTrue(File.Exists(held), "The file that is held open cannot be deleted.");
            Assert.IsFalse(File.Exists(Path.Combine(target, "b.exe")), "A file after the failed file was not deleted.");
            Assert.IsFalse(Directory.Exists(Path.Combine(target, "sub")), "A folder after the failed file was not deleted.");
            Assert.AreEqual(1, Directory.EnumerateFileSystemEntries(target).Count());
        }
    }
}
