using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// Nothing is deleted: the rules are tested with fixed values and the guard is run on paths that do not exist.
    /// </summary>
    [TestClass]
    public class RecycleBinGuardTests
    {
        [TestMethod]
        [DataRow(100L, 1000L, false, true)]
        [DataRow(1000L, 1000L, false, true)]
        [DataRow(1001L, 1000L, false, false)]
        [DataRow(100L, 1000L, true, false)]
        [DataRow(100L, 0L, false, false)]
        public void CanRecycle_FollowsSizeAndBinState(long size, long capacity, bool disabled, bool expected)
        {
            Assert.AreEqual(expected, RecycleBinGuard.CanRecycle(size, capacity, disabled));
        }

        [TestMethod]
        [DataRow(258, false)]
        [DataRow(259, true)]
        [DataRow(400, true)]
        public void PathTooLongForShell_StartsAtTheShellLimit(int length, bool expected)
        {
            Assert.AreEqual(expected, RecycleBinGuard.PathTooLongForShell(length));
        }

        [TestMethod]
        public void RecycleBinOffByPolicy_NeedsANonZeroValueOfTypeInt()
        {
            Assert.IsFalse(RecycleBinGuard.RecycleBinOffByPolicy(null, null));
            Assert.IsFalse(RecycleBinGuard.RecycleBinOffByPolicy(0, 0));
            Assert.IsFalse(RecycleBinGuard.RecycleBinOffByPolicy("1", null));
            Assert.IsTrue(RecycleBinGuard.RecycleBinOffByPolicy(1, null));
            Assert.IsTrue(RecycleBinGuard.RecycleBinOffByPolicy(0, 1));
        }

        [TestMethod]
        public void GetRefusalReason_ReportsEachCause_AndNothingForARecyclableItem()
        {
            Assert.IsNull(RecycleBinGuard.GetRefusalReason(@"C:\x", 10, 20, false, 1000, false));
            StringAssert.Contains(RecycleBinGuard.GetRefusalReason(@"C:\x", 10, 300, false, 1000, false), "path");
            StringAssert.Contains(RecycleBinGuard.GetRefusalReason(@"C:\x", 10, 20, true, 1000, false), "policy");
            StringAssert.Contains(RecycleBinGuard.GetRefusalReason(@"C:\x", 5000, 20, false, 1000, false), "too large");
            StringAssert.Contains(RecycleBinGuard.GetRefusalReason(@"C:\x", 10, 20, false, 1000, true), "no bin");
        }

        [TestMethod]
        public void FormatRemovalFailures_ListsEachItemOnceAndLimitsTheList()
        {
            var failures = Enumerable.Range(0, 12).Select(i => $@"D:\Big\item{i:D2} - too large").ToList();

            var (heading, details) = BulkCrapUninstaller.Functions.AppUninstaller.FormatRemovalFailures(failures);

            Assert.AreEqual("12 leftover item(s) were not removed", heading);
            var lines = details.Split(Environment.NewLine);
            Assert.AreEqual(11, lines.Length);
            StringAssert.Contains(lines[0], @"D:\Big\item00 - too large");
            StringAssert.Contains(lines[10], "2 more");
        }

        [TestMethod]
        public void FormatRemovalFailures_IsTranslatedInEveryLanguage()
        {
            var failures = Enumerable.Range(0, 12).Select(i => $@"D:\Big\item{i:D2} - too large").ToList();
            var original = System.Globalization.CultureInfo.CurrentUICulture;
            try
            {
                foreach (var name in new[] { "ar", "cs", "de", "el", "es", "fr", "hu", "it", "ja", "ko", "nl", "pl", "pt-BR", "pt", "ru", "sl", "sv", "tr", "uk", "vi", "zh-Hans", "zh-Hant" })
                {
                    System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(name);

                    var (heading, details) = BulkCrapUninstaller.Functions.AppUninstaller.FormatRemovalFailures(failures);

                    Assert.AreNotEqual("12 leftover item(s) were not removed", heading, name);
                    StringAssert.Contains(heading, "12", name);
                    var last = details.Split(Environment.NewLine).Last();
                    Assert.AreNotEqual("... (2 more, check the log)", last, name);
                    StringAssert.Contains(last, "2", name);
                }
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentUICulture = original;
            }
        }

        [TestMethod]
        public void EnsureCanRecycle_JunctionToADeepTree_IsNotFollowed()
        {
            var root = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            var deepRoot = Path.Combine(root, "deep");
            var folder = Path.Combine(root, "item");
            Directory.CreateDirectory(deepRoot);
            Directory.CreateDirectory(folder);
            try
            {
                var deep = deepRoot;
                while (deep.Length < RecycleBinGuard.ShellPathLimit + 10)
                    deep = Path.Combine(deep, new string('a', 50));
                Directory.CreateDirectory(@"\\?\" + deep);

                var link = Path.Combine(folder, "link");
                var started = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{deepRoot}\"")
                { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true });
                started.WaitForExit();
                if (!Directory.Exists(link))
                    Assert.Inconclusive("A junction could not be created.");

                // The folder holds only the junction: the long path is behind it and the item is not refused for it
                var reason = RecycleBinGuard.GetRefusalReason(folder, 0, RecycleBinGuard.LongestPathOf(folder), false, 1000, false);
                Assert.IsNull(reason);
            }
            finally
            {
                // Remove the link itself first, so that nothing behind it is touched
                var link = Path.Combine(folder, "link");
                if (Directory.Exists(link) && new DirectoryInfo(link).Attributes.HasFlag(FileAttributes.ReparsePoint))
                    Directory.Delete(link, false);
                if (Directory.Exists(@"\\?\" + root)) Directory.Delete(@"\\?\" + root, true);
            }
        }

        [TestMethod]
        public void EnsureCanRecycle_PathThatDoesNotExist_IsNotRefused()
        {
            RecycleBinGuard.EnsureCanRecycle(Path.Combine(Path.GetTempPath(), "BcuTests-missing-" + Guid.NewGuid().ToString("N")));
            RecycleBinGuard.EnsureCanRecycle(string.Empty);
            RecycleBinGuard.EnsureCanRecycle("relative");
        }

        [TestMethod]
        public void EnsureCanRecycle_FolderWithLongPath_IsRefusedAndKept()
        {
            var root = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var deep = root;
                // The long path is made with the extended syntax, the guard refuses before anything is deleted
                while (deep.Length < RecycleBinGuard.ShellPathLimit + 10)
                    deep = Path.Combine(deep, new string('a', 50));
                Directory.CreateDirectory(@"\\?\" + deep);

                var junk = new FileSystemJunk(new DirectoryInfo(root), null, null);
                Assert.ThrowsExactly<IOException>(() => junk.Delete());
                Assert.IsTrue(Directory.Exists(@"\\?\" + deep));
            }
            finally
            {
                if (Directory.Exists(@"\\?\" + root)) Directory.Delete(@"\\?\" + root, true);
            }
        }
    }
}
