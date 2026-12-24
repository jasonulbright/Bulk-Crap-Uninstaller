using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleScanOptionsTests
    {
        private static CliArguments Parse(params string[] args) => ArgumentParser.Parse(args);

        private static string FullPath(string name) => Path.Combine(Path.GetTempPath(), "bcu-fixtures", "console-scan", name);

        // --- sources

        [TestMethod]
        public void Sources_Winget_NextToOthers_AddsPackageDataOnly()
        {
            Assert.IsTrue(SourceSelection.TryParse("registry, winget", out var selection, out _));

            Assert.IsTrue(selection.Winget);
            Assert.IsTrue(selection.Registry);
            Assert.IsFalse(selection.Drives);
        }

        [TestMethod]
        public void Sources_WingetAlone_MeansDefaultSourcesAndWinget()
        {
            Assert.IsTrue(SourceSelection.TryParse("winget", out var selection, out _));

            Assert.IsTrue(selection.Winget);
            Assert.IsTrue(selection.Registry && selection.Drives && selection.Store && selection.Scoop);
            Assert.IsFalse(selection.Updates);
        }

        [TestMethod]
        public void Sources_DefaultAndAll_LeaveWingetOff()
        {
            Assert.IsFalse(SourceSelection.Default().Winget);
            Assert.IsFalse(SourceSelection.All().Winget);
        }

        // --- parsing

        [TestMethod]
        public void Parse_ScanOptions_AreRead()
        {
            var a = Parse("list", "--winget", "--store-components", "--exclude-dir", FullPath("a"), "--exclude-dir=" + FullPath("b"));

            Assert.IsTrue(a.IsValid, a.Error);
            Assert.IsTrue(a.Winget);
            Assert.IsTrue(a.StoreComponents);
            CollectionAssert.AreEqual(new[] { FullPath("a"), FullPath("b") }, a.ExcludeDirs);
        }

        [TestMethod]
        public void Parse_ScanOptions_AreOffByDefault()
        {
            var a = Parse("list");

            Assert.IsFalse(a.Winget);
            Assert.IsFalse(a.StoreComponents);
            Assert.IsEmpty(a.ExcludeDirs);
        }

        [TestMethod]
        public void Parse_ExcludeDir_QuotedFullPath_IsValidAndStoredWithoutQuotes()
        {
            var a = Parse("list", "--exclude-dir", "\"" + FullPath("a b") + "\"");

            Assert.IsTrue(a.IsValid, a.Error);
            CollectionAssert.AreEqual(new[] { FullPath("a b") }, a.ExcludeDirs);
            Assert.IsFalse(Parse("list", "--exclude-dir", "\"\"").IsValid);
        }

        [TestMethod]
        public void Parse_ExcludeDir_NeedsAValue()
        {
            Assert.IsFalse(Parse("list", "--exclude-dir").IsValid);
            Assert.IsFalse(Parse("list", "--exclude-dir", "--winget").IsValid);
        }

        [TestMethod]
        [DataRow(@"Music")]
        [DataRow(@"..\Music")]
        [DataRow(@"D:Music")]
        public void Validate_ExcludeDir_RelativePath_IsRefused(string path)
        {
            var a = Parse("list", "--exclude-dir", path);

            Assert.IsFalse(a.IsValid);
            StringAssert.Contains(a.Error, "full path");
        }

        [TestMethod]
        [DataRow("list")]
        [DataRow("export")]
        public void Validate_ScanOptions_ListAndExport_AreValid(string command)
        {
            var args = new List<string> { command };
            if (command == "export")
                args.Add("out.xml");
            args.AddRange(new[] { "--winget", "--store-components", "--exclude-dir", FullPath("a") });

            var a = ArgumentParser.Parse(args.ToArray());

            Assert.IsTrue(a.IsValid, a.Error);
        }

        [TestMethod]
        public void Validate_ScanOptions_Uninstall_AreValid()
        {
            var a = Parse("uninstall", "--name", "x", "--winget", "--store-components", "--exclude-dir", FullPath("a"));

            Assert.IsTrue(a.IsValid, a.Error);
        }

        [TestMethod]
        public void Validate_ScanOptions_UninstallWithJunkCleanup_RefusesExcludeDirOnly()
        {
            Assert.IsTrue(Parse("uninstall", "--name", "x", "/J", "--winget", "--store-components").IsValid);

            var a = Parse("uninstall", "--name", "x", "/J", "--exclude-dir", FullPath("a"));

            Assert.IsFalse(a.IsValid);
            StringAssert.Contains(a.Error, "--exclude-dir");
        }

        [TestMethod]
        public void Validate_ScanOptions_JunkScan_AreValid()
        {
            var a = Parse("junk", "scan", "--orphans", "--winget", "--store-components", "--exclude-dir", FullPath("a"));

            Assert.IsTrue(a.IsValid, a.Error);
        }

        [TestMethod]
        public void Validate_ScanOptions_JunkRemove_RefusesExcludeDirAndWinget()
        {
            var baseArgs = new[] { "junk", "remove", "--orphans", "--level=Good", "--dry-run" };

            Assert.IsTrue(ArgumentParser.Parse(baseArgs.Concat(new[] { "--store-components" }).ToArray()).IsValid);

            var excluded = ArgumentParser.Parse(baseArgs.Concat(new[] { "--exclude-dir", FullPath("a") }).ToArray());
            Assert.IsFalse(excluded.IsValid);
            StringAssert.Contains(excluded.Error, "--exclude-dir");

            var winget = ArgumentParser.Parse(baseArgs.Concat(new[] { "--winget" }).ToArray());
            Assert.IsFalse(winget.IsValid);
            StringAssert.Contains(winget.Error, "--winget");
        }

        [TestMethod]
        public void Validate_ScanOptions_OtherCommand_IsRefused()
        {
            Assert.IsFalse(Parse("help", "--winget").IsValid);
        }

        // --- what the scan reads

        private sealed class SettingsGuard : IDisposable
        {
            private readonly bool _winget = UninstallToolsGlobalConfig.ScanWinget;
            private readonly bool _components = UninstallToolsGlobalConfig.ScanStoreAppComponents;
            private readonly string[] _excluded = UninstallToolsGlobalConfig.ExcludedScanDirectories;
            private readonly bool _registry = UninstallToolsGlobalConfig.ScanRegistry;
            private readonly bool _scoop = UninstallToolsGlobalConfig.ScanScoop;

            public void Dispose()
            {
                UninstallToolsGlobalConfig.ScanWinget = _winget;
                UninstallToolsGlobalConfig.ScanStoreAppComponents = _components;
                UninstallToolsGlobalConfig.ExcludedScanDirectories = _excluded;
                UninstallToolsGlobalConfig.ScanRegistry = _registry;
                UninstallToolsGlobalConfig.ScanScoop = _scoop;
            }
        }

        [TestMethod]
        public void Apply_NoOptions_UsesTheDefaultsOfTheWindow()
        {
            using (new SettingsGuard())
            {
                UninstallToolsGlobalConfig.ScanWinget = true;
                UninstallToolsGlobalConfig.ScanStoreAppComponents = true;
                UninstallToolsGlobalConfig.ExcludedScanDirectories = new[] { FullPath("left over") };

                ScanConfiguration.Apply(null, Parse("list"));

                Assert.IsFalse(UninstallToolsGlobalConfig.ScanWinget);
                Assert.IsFalse(UninstallToolsGlobalConfig.ScanStoreAppComponents);
                Assert.IsEmpty(UninstallToolsGlobalConfig.ExcludedScanDirectories);
                Assert.IsTrue(UninstallToolsGlobalConfig.ScanRegistry);
                Assert.IsTrue(UninstallToolsGlobalConfig.ScanScoop);
            }
        }

        [TestMethod]
        public void Apply_Options_ReachTheScanSettings()
        {
            using (new SettingsGuard())
            {
                var excluded = FullPath("a");
                ScanConfiguration.Apply(null, Parse("list", "--winget", "--store-components", "--exclude-dir", "\"" + excluded + "\""));

                Assert.IsTrue(UninstallToolsGlobalConfig.ScanWinget);
                Assert.IsTrue(UninstallToolsGlobalConfig.ScanStoreAppComponents);
                CollectionAssert.AreEqual(new[] { excluded }, UninstallToolsGlobalConfig.ExcludedScanDirectories);
                Assert.IsTrue(UninstallToolsGlobalConfig.IsExcludedFromScan(Path.Combine(excluded, "child")));
            }
        }

        [TestMethod]
        public void Apply_WingetSource_TurnsTheWingetScanOn()
        {
            using (new SettingsGuard())
            {
                Assert.IsTrue(SourceSelection.TryParse("registry,winget", out var sources, out _));

                ScanConfiguration.Apply(sources, Parse("list"));

                Assert.IsTrue(UninstallToolsGlobalConfig.ScanWinget);
                Assert.IsTrue(UninstallToolsGlobalConfig.ScanRegistry);
                Assert.IsFalse(UninstallToolsGlobalConfig.ScanScoop);
            }
        }

        // --- a failed winget scan is a failed source

        private sealed class FakeCatalog : IWingetCatalog
        {
            public IReadOnlyList<string> Messages { get; set; } = Array.Empty<string>();
            public Exception Throw { get; set; }

            public IReadOnlyList<WingetPackageInfo> GetInstalledPackages() => Throw != null ? throw Throw : Array.Empty<WingetPackageInfo>();

            public IReadOnlyList<string> LastMessages => Messages;
        }

        [TestMethod]
        public void ApplyWinget_FailedScan_IsAddedAsAFailedSource()
        {
            var failures = new List<FactoryFailure>();

            ApplicationUninstallerFactory.ApplyWinget(Array.Empty<ApplicationUninstallerEntry>(),
                new FakeCatalog { Throw = new InvalidOperationException("winget broke") }, failures);

            Assert.HasCount(1, failures);
            StringAssert.Contains(failures[0].Source, "Winget");
            StringAssert.Contains(failures[0].Error.Message, "winget broke");
            Assert.IsNotNull(JunkExecutor.IncompleteScanProblem(failures));
        }

        [TestMethod]
        public void ApplyWinget_IncompleteScan_IsAddedAsAFailedSource()
        {
            var failures = new List<FactoryFailure>();

            ApplicationUninstallerFactory.ApplyWinget(Array.Empty<ApplicationUninstallerEntry>(),
                new FakeCatalog { Messages = new[] { "the sources could not be read" } }, failures);

            Assert.HasCount(1, failures);
            StringAssert.Contains(failures[0].Error.Message, "the sources could not be read");
        }

        [TestMethod]
        public void ApplyWinget_GoodScan_AddsNoFailure_AndNullFailuresAreAccepted()
        {
            var failures = new List<FactoryFailure>();

            ApplicationUninstallerFactory.ApplyWinget(Array.Empty<ApplicationUninstallerEntry>(), new FakeCatalog(), failures);
            ApplicationUninstallerFactory.ApplyWinget(Array.Empty<ApplicationUninstallerEntry>(),
                new FakeCatalog { Throw = new InvalidOperationException("x") }, null);

            Assert.IsEmpty(failures);
        }
    }
}
