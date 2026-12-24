using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    [TestClass]
    public class WingetPackageMatcherTests
    {
        // Shape of the helper output: one JSON object per line
        private const string HelperOutput = """
            {"type":"package","package":{"localId":"ARP\\Machine\\X64\\Example.Editor_is1","id":"Example.Editor","name":"Example Editor","version":"1.0","productCodes":["example.editor_is1"],"scope":"machine","installLocation":"C:\\Program Files\\Example Editor\\","installerType":"exe","source":"winget","availableVersion":"1.2","updateAvailable":true}}
            {"type":"package","package":{"localId":"ARP\\Machine\\X64\\Vendor Tool","name":"Vendor Tool","version":"3","productCodes":["vendor tool"],"scope":"machine","installerType":"exe","updateAvailable":false}}
            {"type":"package","package":{"localId":"ARP\\User\\X64\\Example.Portable__Source","id":"Example.Portable","name":"Example Portable","version":"2","productCodes":[],"scope":"user","installLocation":"C:\\Users\\someone\\AppData\\Local\\Microsoft\\WinGet\\Packages\\Example.Portable","installerType":"portable","source":"winget","availableVersion":"2","updateAvailable":false}}
            {"type":"error","code":"0x80004005","message":"The winget sources could not be opened"}
            """;

        private static ApplicationUninstallerEntry Entry(string name, string registryKey = null, string location = null)
        {
            return new ApplicationUninstallerEntry
            {
                RawDisplayName = name,
                RegistryKeyName = registryKey,
                InstallLocation = location
            };
        }

        private static List<WingetPackageInfo> Fixture() => WingetHelperProtocol.Parse(HelperOutput, out _);

        [TestMethod]
        public void Parse_ReadsPackagesAndErrors()
        {
            var packages = WingetHelperProtocol.Parse(HelperOutput, out var errors);

            Assert.HasCount(3, packages);
            Assert.AreEqual("Example.Editor", packages[0].Id);
            Assert.AreEqual("winget", packages[0].Source);
            Assert.AreEqual("1.2", packages[0].AvailableVersion);
            Assert.IsTrue(packages[0].UpdateAvailable);
            CollectionAssert.AreEqual(new[] { "example.editor_is1" }, packages[0].ProductCodes);
            Assert.IsNull(packages[1].Id);
            Assert.AreEqual("user", packages[2].Scope);
            Assert.AreEqual("portable", packages[2].InstallerType);
            Assert.HasCount(1, errors);
            StringAssert.Contains(errors[0], "0x80004005");
        }

        [TestMethod]
        public void Parse_IgnoresNoiseAndBrokenLines()
        {
            var output = "\uFEFFsome banner\r\n{not json}\r\n\r\n{\"type\":\"package\"}\r\n"
                         + "{\"type\":\"package\",\"package\":{\"id\":\"A.B\"}}\r\n{\"type\":\"unknown\"}\r\n";

            var packages = WingetHelperProtocol.Parse(output, out var errors);

            Assert.HasCount(1, packages);
            Assert.AreEqual("A.B", packages[0].Id);
            Assert.IsNotNull(packages[0].ProductCodes);
            Assert.IsEmpty(errors);
        }

        [TestMethod]
        public void Parse_NullOrEmptyOutput_GivesNothing()
        {
            Assert.IsEmpty(WingetHelperProtocol.Parse(null, out var errors));
            Assert.IsEmpty(WingetHelperProtocol.Parse("  ", out _));
            Assert.IsEmpty(errors);
        }

        [TestMethod]
        public void Parse_RoundTripsWhatTheHelperWrites()
        {
            var original = new WingetPackageInfo
            {
                LocalId = @"ARP\Machine\X64\A", Id = "A.B", Name = "Ünïcode \"quoted\"", Version = "1",
                ProductCodes = ["a", "b"], Scope = "machine", InstallLocation = @"C:\A B\", Source = "winget",
                AvailableVersion = "2", UpdateAvailable = true
            };
            using var writer = new StringWriter();
            WingetHelperProtocol.WritePackage(writer, original);
            WingetHelperProtocol.WriteError(writer, "0x1", "failed");

            var packages = WingetHelperProtocol.Parse(writer.ToString(), out var errors);

            Assert.HasCount(1, packages);
            Assert.AreEqual(original.Name, packages[0].Name);
            Assert.AreEqual(original.InstallLocation, packages[0].InstallLocation);
            CollectionAssert.AreEqual(original.ProductCodes, packages[0].ProductCodes);
            Assert.AreEqual("0x1: failed", errors.Single());
        }

        [TestMethod]
        public void ParseSources_ReadsOnlySourceLines()
        {
            var output = HelperOutput + "\r\n{\"type\":\"source\",\"source\":{\"localId\":\"L\",\"id\":\"A.B\",\"source\":\"winget\",\"availableVersion\":\"3\"}}\r\n"
                         + "{\"type\":\"source\",\"source\":{\"id\":\"no local id\"}}";

            var sources = WingetHelperProtocol.ParseSources(output, out var errors);

            Assert.HasCount(1, sources);
            Assert.AreEqual("A.B", sources[0].Id);
            Assert.AreEqual("3", sources[0].AvailableVersion);
            Assert.HasCount(1, errors);
        }

        [TestMethod]
        public void WingetData_IsNotWrittenToTheCache()
        {
            var entry = Entry("x", "key");
            entry.WingetId = "A.B";
            entry.WingetSource = "winget";
            entry.WingetAvailableVersion = "9.9";

            using var writer = new StringWriter();
            new System.Xml.Serialization.XmlSerializer(typeof(ApplicationUninstallerEntry)).Serialize(writer, entry);
            var xml = writer.ToString();

            Assert.DoesNotContain("A.B", xml);
            Assert.DoesNotContain("9.9", xml);
            Assert.DoesNotContain("Winget", xml);
        }

        [TestMethod]
        public void Clear_RemovesValuesLeftOverFromAnEarlierScan()
        {
            var entry = Entry("x", "key");
            entry.WingetId = "Old.Id";
            entry.WingetSource = "winget";
            entry.WingetAvailableVersion = "1";

            WingetPackageMatcher.Clear([entry]);

            Assert.IsNull(entry.WingetId);
            Assert.IsNull(entry.WingetSource);
            Assert.IsNull(entry.WingetAvailableVersion);
        }

        [TestMethod]
        public void Apply_MatchesProductCodeIgnoringCase()
        {
            var entry = Entry("Example Editor", "Example.Editor_is1");

            var count = WingetPackageMatcher.Apply([entry], Fixture());

            Assert.AreEqual(1, count);
            Assert.AreEqual("Example.Editor", entry.WingetId);
            Assert.AreEqual("winget", entry.WingetSource);
            Assert.AreEqual("1.2", entry.WingetAvailableVersion);
        }

        [TestMethod]
        public void Apply_DoesNotMatchByName()
        {
            var entry = Entry("Example Editor", "Some Other Key");

            var count = WingetPackageMatcher.Apply([entry], Fixture());

            Assert.AreEqual(0, count);
            Assert.IsNull(entry.WingetId);
        }

        [TestMethod]
        public void Apply_PackagesWithoutSourceIdAreNotUsed()
        {
            var entry = Entry("Vendor Tool", "Vendor Tool");

            var count = WingetPackageMatcher.Apply([entry], Fixture());

            Assert.AreEqual(0, count);
            Assert.IsNull(entry.WingetId);
        }

        [TestMethod]
        public void Apply_MatchesByInstallLocationWhenThereIsNoProductCode()
        {
            var entry = Entry("Example Portable", null,
                @"C:\Users\someone\AppData\Local\Microsoft\WinGet\Packages\Example.Portable\");

            var count = WingetPackageMatcher.Apply([entry], Fixture());

            Assert.AreEqual(1, count);
            Assert.AreEqual("Example.Portable", entry.WingetId);
        }

        [TestMethod]
        public void Apply_LocationMatchIgnoresCaseAndTrailingSeparator()
        {
            var entry = Entry("x", null, @"c:\program files\example editor");
            var packages = Fixture();
            packages[0].ProductCodes = [];

            Assert.AreEqual(1, WingetPackageMatcher.Apply([entry], packages));
            Assert.AreEqual("Example.Editor", entry.WingetId);
        }

        [TestMethod]
        public void Apply_TwoEntriesInOneLocation_StayUnmatched()
        {
            var first = Entry("One", null, @"C:\Program Files\Example Editor");
            var second = Entry("Two", null, @"C:\Program Files\Example Editor\");
            var packages = Fixture();
            packages[0].ProductCodes = [];

            var count = WingetPackageMatcher.Apply([first, second], packages);

            Assert.AreEqual(0, count);
            Assert.IsNull(first.WingetId);
            Assert.IsNull(second.WingetId);
        }

        [TestMethod]
        public void Apply_TwoPackagesInOneLocation_StayUnmatched()
        {
            var entry = Entry("One", null, @"C:\Program Files\Example Editor");
            var packages = Fixture();
            packages[0].ProductCodes = [];
            packages.Add(new WingetPackageInfo { Id = "Other.Package", InstallLocation = @"C:\Program Files\Example Editor" });

            Assert.AreEqual(0, WingetPackageMatcher.Apply([entry], packages));
        }

        [TestMethod]
        public void Apply_DriveRootLocationIsNeverMatched()
        {
            var entry = Entry("x", null, @"C:\");
            var packages = new List<WingetPackageInfo> { new() { Id = "A.B", InstallLocation = @"C:\" } };

            Assert.AreEqual(0, WingetPackageMatcher.Apply([entry], packages));
        }

        [TestMethod]
        public void Apply_ProductCodeSharedByTwoPackages_IsNotUsed()
        {
            var entry = Entry("x", "shared");
            var packages = new List<WingetPackageInfo>
            {
                new() { Id = "A.One", ProductCodes = ["shared"] },
                new() { Id = "B.Two", ProductCodes = ["SHARED"] }
            };

            Assert.AreEqual(0, WingetPackageMatcher.Apply([entry], packages));
            Assert.IsNull(entry.WingetId);
        }

        [TestMethod]
        public void Apply_ProductCodeMatchWinsOverLocation()
        {
            var byCode = Entry("A", "Example.Editor_is1", @"C:\Elsewhere");
            var byLocation = Entry("B", null, @"C:\Program Files\Example Editor");

            var count = WingetPackageMatcher.Apply([byCode, byLocation], Fixture());

            Assert.AreEqual(1, count);
            Assert.AreEqual("Example.Editor", byCode.WingetId);
            Assert.IsNull(byLocation.WingetId);
        }

        [TestMethod]
        public void Apply_RejectsNullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => WingetPackageMatcher.Apply(null, []));
            Assert.Throws<ArgumentNullException>(() => WingetPackageMatcher.Apply([], null));
        }

        [TestMethod]
        public void ScanWinget_IsOffByDefault()
        {
            Assert.IsFalse(UninstallToolsGlobalConfig.ScanWinget);
        }
    }
}
