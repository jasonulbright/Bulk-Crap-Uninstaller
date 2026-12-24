using System.IO;
using System.Collections.Generic;
﻿using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;

namespace BulkCrapUninstallerTests.Junk
{
    [TestClass]
    public class InstallLocationTrustTests
    {
        private static readonly InstallLocationTrustEnvironment Env = new()
        {
            ProgramRoots = [@"C:\Program Files", @"C:\Program Files (x86)", @"D:\Apps", @"C:\Users\Test\AppData\Local\Programs"],
            ForbiddenFolders = [@"C:\ProgramData", @"C:\Users", @"C:\Users\Test", @"C:\Users\Test\AppData\Roaming", @"C:\Users\Test\Desktop"],
            ForbiddenTrees = [@"C:\Windows"],
            ForbiddenNames = ["Common Files", "Microsoft"]
        };

        private static InstallLocationTrust Classify(ApplicationUninstallerEntry entry, params ApplicationUninstallerEntry[] others)
        {
            var list = new List<(ApplicationUninstallerEntry, string)>();
            foreach (var other in others) list.Add((other, other.InstallLocation ?? string.Empty));
            return InstallLocationTrustClassifier.Classify(entry, list, Env);
        }

        private static ApplicationUninstallerEntry Entry(string location, string name = "Example Application", params string[] executables)
        {
            return new ApplicationUninstallerEntry { InstallLocation = location, DisplayName = name, SortedExecutables = executables };
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow(@"Example")]
        [DataRow(@"C:Example")]
        [DataRow(@"C:\")]
        [DataRow(@"C:")]
        [DataRow(@"\\server")]
        [DataRow(@"\\server\share")]
        [DataRow(@"\\server\share\")]
        [DataRow(@"C:\Program Files")]
        [DataRow(@"C:\Program Files\")]
        [DataRow(@"c:\program files (x86)")]
        [DataRow(@"D:\Apps")]
        [DataRow(@"C:\Users\Test\AppData\Local\Programs")]
        [DataRow(@"C:\ProgramData")]
        [DataRow(@"C:\Windows")]
        [DataRow(@"C:\Windows\System32")]
        [DataRow(@"C:\Windows\System32\Example")]
        [DataRow(@"C:\Users")]
        [DataRow(@"C:\Users\Test")]
        [DataRow(@"C:\Users\Test\Desktop")]
        [DataRow(@"C:\Program Files\Common Files")]
        [DataRow(@"C:\Program Files\Common Files\")]
        public void Classify_WideOrInvalidLocation_IsNone(string location)
        {
            Assert.AreEqual(InstallLocationTrust.None, Classify(Entry(location)));
        }

        [TestMethod]
        public void Classify_ParentOfTwoOtherEntries_IsNone()
        {
            var container = Entry(@"C:\Program Files\Vendor", "Vendor Suite", @"C:\Program Files\Vendor\Suite.exe");
            var a = Entry(@"C:\Program Files\Vendor\A", "A");
            var b = Entry(@"C:\Program Files\Vendor\B\", "B");

            Assert.AreEqual(InstallLocationTrust.None, Classify(container, a, b));
        }

        [TestMethod]
        public void Classify_ParentOfOneOtherEntry_IsWeak()
        {
            var parent = Entry(@"C:\Program Files\Vendor", "Vendor Suite", @"C:\Program Files\Vendor\Suite.exe");
            var a = Entry(@"C:\Program Files\Vendor\A", "A");

            Assert.AreEqual(InstallLocationTrust.Weak, Classify(parent, a));
        }

        [TestMethod]
        public void Classify_TwoOtherEntriesAtTheSameLocation_AreNotTwoChildren()
        {
            var parent = Entry(@"C:\Program Files\Vendor", "Vendor Suite", @"C:\Program Files\Vendor\Suite.exe");
            var a = Entry(@"C:\Program Files\Vendor\A", "A");
            var a2 = Entry(@"C:\Program Files\Vendor\A", "A 64");

            Assert.AreNotEqual(InstallLocationTrust.None, Classify(parent, a, a2));
        }

        [TestMethod]
        public void Classify_SiblingFolders_AreNotContainers()
        {
            var entry = Entry(@"C:\Program Files\Vendor\App", "App Name");
            entry.UninstallString = @"""C:\Program Files\Vendor\App\unins000.exe""";
            var other1 = Entry(@"C:\Program Files\Vendor\App2", "App2");
            var other2 = Entry(@"C:\Program Files\Vendor\App3", "App3");

            Assert.AreEqual(InstallLocationTrust.Strong, Classify(entry, other1, other2));
        }

        [TestMethod]
        public void Classify_ProgramFilesFolderWithListedExecutable_IsWeak()
        {
            // Executables are listed by scanning the install location, so they prove nothing about who owns it
            var entry = Entry(@"C:\Program Files\Some Folder", "Totally Different Name", @"C:\Program Files\Some Folder\bin\run.exe");
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(entry));

            var contoso = Entry(@"C:\Program Files\Contoso", "Unrelated Name", @"C:\Program Files\Contoso\sub\a.exe");
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(contoso));
        }

        [TestMethod]
        public void Classify_ProgramFilesFolderWithUninstallerInSubfolder_IsWeak()
        {
            var entry = Entry(@"C:\Program Files\Some Folder", "Totally Different Name");
            entry.UninstallString = @"""C:\Program Files\Some Folder\bin\unins000.exe""";

            Assert.AreEqual(InstallLocationTrust.Weak, Classify(entry));
        }

        [TestMethod]
        [DataRow(@"D:\Stuff")]
        [DataRow(@"D:\Stuff\")]
        [DataRow(@"C:\Program Files")]
        [DataRow(@"C:\Users\Test\Desktop")]
        [DataRow(@"C:\Windows\Example")]
        [DataRow(@"D:\Microsoft\Whatever")]
        [DataRow(@"C:\Program Files\Common Files\Foo")]
        [DataRow(@"C:\")]
        [DataRow(@"\\server\share")]
        public void LocationHasOwnershipEvidence_NotForShallowOrSharedLocations(string location)
        {
            var entry = Entry(location, "Stuff");
            entry.UninstallString = "\"" + System.IO.Path.Combine(location, "unins000.exe") + "\"";

            Assert.IsFalse(InstallLocationTrustClassifier.LocationHasOwnershipEvidence(entry, Env), location);
        }

        [TestMethod]
        public void LocationHasOwnershipEvidence_DeepLocationWithUninstallerOrNameHasIt()
        {
            var withUninstaller = Entry(@"D:\Games\Whatever", "Something Else");
            withUninstaller.UninstallString = @"""D:\Games\Whatever\bin\unins000.exe""";
            Assert.IsTrue(InstallLocationTrustClassifier.LocationHasOwnershipEvidence(withUninstaller, Env));

            Assert.IsTrue(InstallLocationTrustClassifier.LocationHasOwnershipEvidence(Entry(@"D:\Games\Whatever", "Whatever"), Env));
            Assert.IsFalse(InstallLocationTrustClassifier.LocationHasOwnershipEvidence(Entry(@"D:\Games\Whatever", "Other"), Env));
        }

        [TestMethod]
        public void Classify_ProgramFilesFolderWithUninstallerInside_IsStrong()
        {
            var entry = Entry(@"C:\Program Files\Some Folder", "Totally Different Name");
            entry.UninstallString = @"""C:\Program Files\Some Folder\unins000.exe""";

            Assert.AreEqual(InstallLocationTrust.Strong, Classify(entry));
        }

        [TestMethod]
        public void Classify_ProgramFilesFolderNamedLikeApplication_IsStrong()
        {
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\Example Application")));
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files (x86)\Example_Application 2.1", "Example Application 2.1")));
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Users\Test\AppData\Local\Programs\Example Application")));
        }

        [TestMethod]
        public void Classify_ExecutableOutsideTheLocation_DoesNotMakeItStrong()
        {
            var entry = Entry(@"C:\Program Files\Some Folder", "Totally Different Name", @"C:\Program Files\Some Folder2\run.exe");

            Assert.AreEqual(InstallLocationTrust.Weak, Classify(entry));
        }

        [TestMethod]
        public void Classify_FolderNamedLikePublisher_IsWeak()
        {
            var entry = Entry(@"C:\Program Files\Vendor Tools", "Vendor Tools");
            entry.Publisher = "Vendor Tools";
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(entry));

            entry = Entry(@"C:\Program Files\Vendor", "Vendor Editor");
            entry.Publisher = "Vendor";
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(entry));
        }

        [TestMethod]
        public void Classify_FolderOutsideProgramFilesWithoutEvidence_IsWeak()
        {
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(Entry(@"E:\Games\Whatever", "Something Else")));
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(Entry(@"E:\Games\Whatever", "Something Else", @"E:\Games\Whatever\bin\w.exe")));
        }

        [TestMethod]
        public void Classify_FolderOutsideProgramFiles_ListedExecutableIsNotEvidence()
        {
            // Executables are listed by scanning the install location, so any folder with an executable would qualify
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(Entry(@"E:\Games\Whatever", "Something Else", @"E:\Games\Whatever\w.exe")));
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(Entry(@"D:\Tools\x", "Some Tool", @"D:\Tools\x\x.exe")));
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(Entry(@"C:\Users\x\AppData\Local\Foo", "Some Tool", @"C:\Users\x\AppData\Local\Foo\foo.exe")));
        }

        [TestMethod]
        public void Classify_FolderOutsideProgramFiles_UninstallerOrNameIsEvidence()
        {
            var withUninstaller = Entry(@"E:\Games\Whatever", "Something Else");
            withUninstaller.UninstallString = @"""E:\Games\Whatever\unins000.exe""";
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(withUninstaller));

            var uninstallerInSubfolder = Entry(@"E:\Games\Whatever", "Something Else");
            uninstallerInSubfolder.UninstallString = @"""E:\Games\Whatever\bin\unins000.exe""";
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(uninstallerInSubfolder));

            Assert.AreEqual(InstallLocationTrust.Strong, Classify(Entry(@"E:\Games\Whatever", "Whatever")));
        }

        [TestMethod]
        public void Classify_SharedFolderNameBelowProgramFiles_IsNotStrong()
        {
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(Entry(@"C:\Program Files\Common Files\Foo", "Foo Product", @"C:\Program Files\Common Files\Foo\foo.exe")));
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(Entry(@"C:\Program Files\Microsoft\Foo", "Foo Product", @"C:\Program Files\Microsoft\Foo\foo.exe")));
        }

        [TestMethod]
        public void Classify_FolderOutsideProgramFiles_NeedsDepthAndNoSharedNames()
        {
            // Only one segment below the drive root
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(Entry(@"E:\Games", "Games")));
            // Shared folder name anywhere in the path
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(Entry(@"E:\Microsoft\Whatever", "Whatever")));
        }

        [TestMethod]
        public void Classify_ContainerOutsideProgramFiles_IsNoneEvenWithExecutable()
        {
            var container = Entry(@"E:\Games\Suite", "Suite", @"E:\Games\Suite\s.exe");
            Assert.AreEqual(InstallLocationTrust.None, Classify(container, Entry(@"E:\Games\Suite\A"), Entry(@"E:\Games\Suite\B")));
        }

        [TestMethod]
        public void Classify_EntriesSharingOneLocation_AreWeakEvenWithEvidence()
        {
            var a = Entry(@"C:\Program Files\Suite", "Suite", @"C:\Program Files\Suite\word.exe");
            var b = Entry(@"C:\Program Files\Suite\", "Suite Excel", @"C:\Program Files\Suite\excel.exe");

            Assert.AreEqual(InstallLocationTrust.Weak, Classify(a, b));
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(a));
        }

        [TestMethod]
        public void GetInstallLocationTrust_FollowsChangesOfCustomProgramFiles()
        {
            var original = UninstallToolsGlobalConfig.CustomProgramFiles;
            try
            {
                var entry = Entry(@"F:\MyApps", "Unrelated Thing");
                UninstallToolsGlobalConfig.CustomProgramFiles = null;
                Assert.AreEqual(InstallLocationTrust.Weak, entry.GetInstallLocationTrust());

                UninstallToolsGlobalConfig.CustomProgramFiles = [@"F:\MyApps"];
                Assert.AreEqual(InstallLocationTrust.None, entry.GetInstallLocationTrust());

                // Prepared results are recomputed when the folders change
                var all = new List<ApplicationUninstallerEntry> { entry };
                InstallLocationTrustClassifier.Prepare(all, all);
                UninstallToolsGlobalConfig.CustomProgramFiles = null;
                Assert.AreEqual(InstallLocationTrust.Weak, entry.GetInstallLocationTrust());
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = original;
            }
        }

        [TestMethod]
        public void Environment_IsReusedUntilCustomProgramFilesChange()
        {
            var original = UninstallToolsGlobalConfig.CustomProgramFiles;
            try
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = [@"F:\MyApps"];
                var first = InstallLocationTrustEnvironment.Current;
                Assert.AreSame(first, InstallLocationTrustEnvironment.Current);

                UninstallToolsGlobalConfig.CustomProgramFiles = [@"F:\Other"];
                Assert.AreNotSame(first, InstallLocationTrustEnvironment.Current);
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = original;
            }
        }

        [TestMethod]
        public void StockProgramFiles_IncludeArmFolder()
        {
            Assert.IsTrue(UninstallToolsGlobalConfig.GetAllProgramFiles().Any(x => x.EndsWith("Program Files (Arm)", System.StringComparison.OrdinalIgnoreCase))
                          || System.Environment.GetEnvironmentVariable("ProgramFiles(Arm)") != null);
        }

        [TestMethod]
        public void Classify_FolderNamePrefixOfDifferentApplication_IsNotStrong()
        {
            Assert.AreNotEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\App", "Another Program")));
            Assert.AreNotEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\Ex", "Example Application")));
        }

        [TestMethod]
        public void GetInstallLocationTrust_JunctionToDeletedTarget_IsWeak()
        {
            var root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "fix3", System.Guid.NewGuid().ToString("N"));
            var original = UninstallToolsGlobalConfig.CustomProgramFiles;
            var target = Path.Combine(root, "target");
            var junction = Path.Combine(root, "Programs", "Example Application");
            try
            {
                Directory.CreateDirectory(target);
                Directory.CreateDirectory(Path.GetDirectoryName(junction)!);
                UninstallToolsGlobalConfig.CustomProgramFiles = [Path.Combine(root, "Programs")];
                Assert.IsTrue(MakeLink($"mklink /J \"{junction}\" \"{target}\""), "junction was not created");
                Directory.Delete(target);

                var entry = new ApplicationUninstallerEntry { DisplayName = "Example Application", InstallLocation = junction };
                Assert.AreEqual(InstallLocationTrust.Weak, entry.GetInstallLocationTrust());
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = original;
                try { Directory.Delete(junction); } catch (IOException) { }
                try { Directory.Delete(root, true); } catch (IOException) { }
            }
        }

        [TestMethod]
        public void GetInstallLocationTrust_SymbolicLinkToFileAsLocation_IsWeak()
        {
            var root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "fix3", System.Guid.NewGuid().ToString("N"));
            var original = UninstallToolsGlobalConfig.CustomProgramFiles;
            var file = Path.Combine(root, "target.txt");
            var link = Path.Combine(root, "Programs", "Example Application");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(link)!);
                File.WriteAllText(file, "x");
                UninstallToolsGlobalConfig.CustomProgramFiles = [Path.Combine(root, "Programs")];
                if (!MakeLink($"mklink \"{link}\" \"{file}\""))
                    Assert.Inconclusive("A symbolic link needs the privilege to create one.");

                var entry = new ApplicationUninstallerEntry { DisplayName = "Example Application", InstallLocation = link };
                Assert.AreEqual(InstallLocationTrust.Weak, entry.GetInstallLocationTrust());
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = original;
                try { File.Delete(link); } catch (IOException) { }
                try { Directory.Delete(root, true); } catch (IOException) { }
            }
        }

        private static bool MakeLink(string command)
        {
            var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c " + command)
                { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            using var process = System.Diagnostics.Process.Start(psi)!;
            process.WaitForExit();
            return process.ExitCode == 0;
        }

        [TestMethod]
        public void GetInstallLocationTrust_JunctionAsLocation_IsWeak()
        {
            var root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "fix3", System.Guid.NewGuid().ToString("N"));
            var original = UninstallToolsGlobalConfig.CustomProgramFiles;
            var target = Path.Combine(root, "target");
            var junction = Path.Combine(root, "Programs", "Example Application");
            try
            {
                Directory.CreateDirectory(target);
                Directory.CreateDirectory(Path.GetDirectoryName(junction)!);
                UninstallToolsGlobalConfig.CustomProgramFiles = [Path.Combine(root, "Programs")];

                var plain = Path.Combine(root, "Programs", "Plain Application");
                Directory.CreateDirectory(plain);
                Assert.AreEqual(InstallLocationTrust.Strong,
                    new ApplicationUninstallerEntry { DisplayName = "Plain Application", InstallLocation = plain }.GetInstallLocationTrust());

                var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{junction}\" \"{target}\"")
                    { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true };
                using (var process = System.Diagnostics.Process.Start(psi)!) { process.WaitForExit(); }
                Assert.IsTrue(Directory.Exists(junction), "junction was not created");

                var entry = new ApplicationUninstallerEntry { DisplayName = "Example Application", InstallLocation = junction };
                Assert.AreEqual(InstallLocationTrust.Weak, entry.GetInstallLocationTrust());
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = original;
                try { if (Directory.Exists(junction)) Directory.Delete(junction); } catch (IOException) { }
                try { Directory.Delete(root, true); } catch (IOException) { }
            }
        }

        [TestMethod]
        public void Classify_OtherApplicationInstalledInside_IsWeak()
        {
            var alpha = Entry(@"C:\Program Files\Alpha Suite", "Alpha Suite");
            var beta = Entry(@"C:\Program Files\Alpha Suite\plugins\Beta Tool", "Beta Tool");

            Assert.AreEqual(InstallLocationTrust.Strong, Classify(alpha));
            Assert.AreEqual(InstallLocationTrust.Weak, Classify(alpha, beta));
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(beta, alpha));
        }

        [TestMethod]
        public void Classify_OtherApplicationUninstallerInside_IsWeak()
        {
            var a = Entry(@"C:\Program Files\Tool A", "Tool A");
            var b = Entry(null, "Tool B");
            b.UninstallerFullFilename = @"C:\Program Files\Tool A\b\uninstall.exe";

            Assert.AreEqual(InstallLocationTrust.Weak, Classify(a, b));
        }

        [TestMethod]
        public void Classify_GenericOrVendorFolderName_IsNotStrong()
        {
            Assert.AreNotEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\Tools", "Tools for Widgets")));
            Assert.AreNotEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\Games", "Games Collection")));
            Assert.AreNotEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\Mozilla", "Mozilla Firefox")));

            var adobe = Entry(@"C:\Program Files\Adobe", "Adobe Reader");
            adobe.Publisher = "Adobe Systems Incorporated";
            Assert.AreNotEqual(InstallLocationTrust.Strong, Classify(adobe));
        }

        [TestMethod]
        public void Classify_FolderNameWithVersionOrEditionSuffix_IsStrong()
        {
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\Notepad++", "Notepad++ 8.5 (64-bit)")));
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\Widget Studio", "Widget Studio Pro")));
        }

        [TestMethod]
        [DataRow("Desktop")]
        [DataRow("Enterprise")]
        [DataRow("Community")]
        [DataRow("Standard")]
        [DataRow("Lite")]
        [DataRow("Portable")]
        [DataRow("Beta")]
        public void Classify_FolderNameWithEditionWord_IsStrong(string edition)
        {
            Assert.AreEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\Widget Studio", "Widget Studio " + edition)));
        }

        [TestMethod]
        [DataRow("Firefox")]
        [DataRow("Reader")]
        [DataRow("Client")]
        public void Classify_FolderNameWithProductWord_IsNotStrong(string product)
        {
            Assert.AreNotEqual(InstallLocationTrust.Strong, Classify(Entry(@"C:\Program Files\Widget Studio", "Widget Studio " + product)));
        }

        [TestMethod]
        public void GetInstallLocationTrust_BlankLocation_IsNoneAndFollowsLocationChanges()
        {
            var entry = new ApplicationUninstallerEntry();
            Assert.AreEqual(InstallLocationTrust.None, entry.GetInstallLocationTrust());

            entry.InstallLocation = @"C:\";
            Assert.AreEqual(InstallLocationTrust.None, entry.GetInstallLocationTrust());

            entry.InstallLocation = @"E:\Games\Whatever";
            Assert.AreEqual(InstallLocationTrust.Weak, entry.GetInstallLocationTrust());
        }

        [TestMethod]
        public void Prepare_ComputesContainerRuleFromAllEntries()
        {
            var container = Entry(@"E:\Suite", "Suite Product", @"E:\Suite\x.exe");
            var a = Entry(@"E:\Suite\A", "A");
            var b = Entry(@"E:\Suite\B", "B");
            var all = new List<ApplicationUninstallerEntry> { container, a, b };

            InstallLocationTrustClassifier.Prepare(all, all);

            Assert.AreEqual(InstallLocationTrust.None, container.GetInstallLocationTrust());
            Assert.AreEqual(InstallLocationTrust.Weak, a.GetInstallLocationTrust());
        }
    }
}
