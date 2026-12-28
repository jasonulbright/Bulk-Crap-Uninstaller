using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The rules that decide which AppID keys are leftovers of a removed application. The registry is never opened: the keys are made by
    /// hand. The values of the Windows fixtures were read from a Windows 11 machine (HKLM\SOFTWARE\Classes\AppID and CLSID).
    /// </summary>
    [TestClass]
    public class ComAppIdRulesTests
    {
        private const string Hklm64 = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes";
        private const string Hklm32 = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\WOW6432Node";
        private const string Hkcu64 = @"HKEY_CURRENT_USER\SOFTWARE\Classes";
        private const string Hkcu32 = @"HKEY_CURRENT_USER\SOFTWARE\Classes\WOW6432Node";

        private const string Ours = "{AAAAAAAA-0000-4000-8000-000000000001}";
        private const string OursClassA = "{AAAAAAAA-0000-4000-8000-0000000000A1}";
        private const string OursClassB = "{AAAAAAAA-0000-4000-8000-0000000000A2}";
        private const string OtherClass = "{BBBBBBBB-0000-4000-8000-0000000000B1}";

        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        private static readonly string Location = Path.Combine(ProgramFiles, "Example Application");
        private static readonly string OtherLocation = Path.Combine(ProgramFiles, "Second Program");
        private static readonly string Windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

        private static string Inside(string file) => Path.Combine(Location, file);

        private static ComAppIdEntry AppId(string name, string classesKey = Hklm64, string surrogate = null, string service = null,
            string parameters = null, string linked = null) =>
            new()
            {
                ClassesKeyPath = classesKey,
                Name = name,
                DllSurrogate = surrogate,
                LocalService = service,
                ServiceParameters = parameters,
                LinkedAppId = linked
            };

        private static ComClassReference Class(string guid, string appId, string classesKey = Hklm64, params string[] servers)
        {
            var reference = new ComClassReference { ClassesKeyPath = classesKey, Guid = guid, AppId = appId };
            reference.ServerValues.AddRange(servers);
            reference.ProgramValues.AddRange(servers.Where(x => x.Contains(".exe", StringComparison.OrdinalIgnoreCase)));
            return reference;
        }

        private static ComAppIdVerdict Evaluate(ComAppIdEntry entry, IEnumerable<ComClassReference> classes, IEnumerable<ComAppIdEntry> others = null,
            Func<string, string> service = null, Func<string, bool> signed = null, string location = null)
        {
            var all = new List<ComAppIdEntry> { entry };
            if (others != null) all.AddRange(others);
            return ComAppIdRules.Evaluate(entry, location ?? Location, new ComAppIdIndex(classes, all), service ?? (_ => null), signed ?? (_ => false));
        }

        // ---- the AppID of the application alone

        [TestMethod]
        public void Guid_OnlyClassesInsideTheInstallLocationNameIt_IsLeftover()
        {
            var verdict = Evaluate(AppId(Ours), [
                Class(OursClassA, Ours, Hklm64, "\"" + Inside("server.exe") + "\" /Embedding"),
                Class(OursClassB, Ours, Hklm64, Inside("helper.dll"))]);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
            Assert.IsFalse(verdict.ByFileNameOnly);
        }

        [TestMethod]
        public void Guid_NoClassNamesIt_NothingPointsIntoTheLocation_IsKept()
        {
            var verdict = Evaluate(AppId(Ours), []);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_ClassOfASecondInstalledProgramNamesItToo_IsKept()
        {
            // The class of the other program has its server in another folder, and the file is there
            var verdict = Evaluate(AppId(Ours), [
                Class(OursClassA, Ours, Hklm64, Inside("server.exe")),
                Class(OtherClass, Ours, Hklm64, Path.Combine(OtherLocation, "other.exe"))]);

            Assert.IsFalse(verdict.IsLeftover);
            StringAssert.Contains(verdict.Reason, OtherClass);
        }

        [TestMethod]
        public void Guid_ClassOutsideTheLocationWhoseFileIsMissing_IsKept()
        {
            // A class of an unknown owner is not proven to be a leftover, even when its file is gone
            var verdict = Evaluate(AppId(Ours), [
                Class(OursClassA, Ours, Hklm64, Inside("server.exe")),
                Class(OtherClass, Ours, Hklm64, @"Q:\Gone\Somewhere\missing.exe")]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_ClassWithServerInAFolderWhoseNameStartsLikeTheLocation_IsKept()
        {
            var verdict = Evaluate(AppId(Ours), [Class(OursClassA, Ours, Hklm64, Location + " Extras\\server.exe")]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [DataTestMethod]
        [DataRow("mscoree.dll")]
        [DataRow("ole32.dll")]
        [DataRow("server.exe")]
        [DataRow("")]
        [DataRow("\"C:\\Unterminated\\server.exe")]
        public void Guid_ClassWithServerThatIsNotAFullPath_IsKept(string server)
        {
            var verdict = Evaluate(AppId(Ours), [Class(OursClassA, Ours, Hklm64, server)]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_ClassWithoutAServer_IsKept()
        {
            var verdict = Evaluate(AppId(Ours), [Class(OursClassA, Ours, Hklm64)]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_ReferenceIsMatchedWithoutRegardToCase()
        {
            var verdict = Evaluate(AppId(Ours.ToLowerInvariant()), [Class(OursClassA, Ours, Hklm64, Inside("server.exe"))]);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
        }

        // ---- the 32 bit view and the user hive

        [TestMethod]
        public void Guid_OnlyInTheWow6432Node_ClassesOfThatViewInsideTheLocation_IsLeftover()
        {
            var verdict = Evaluate(AppId(Ours, Hklm32), [Class(OursClassA, Ours, Hklm32, Inside("server32.exe"))]);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
        }

        [TestMethod]
        public void Guid_ClassOfTheOtherViewOutsideTheLocationNamesIt_IsKept()
        {
            // The same GUID in the 32-bit view of another installation uses the 64-bit key too, as far as anyone can tell
            var verdict = Evaluate(AppId(Ours, Hklm64), [
                Class(OursClassA, Ours, Hklm64, Inside("server.exe")),
                Class(OtherClass, Ours, Hklm32, Path.Combine(OtherLocation, "other32.exe"))]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_InTheUserHive_ClassOfTheMachineHiveOutsideTheLocationNamesIt_IsKept()
        {
            var verdict = Evaluate(AppId(Ours, Hkcu64), [
                Class(OursClassA, Ours, Hkcu64, Inside("server.exe")),
                Class(OtherClass, Ours, Hklm64, Path.Combine(OtherLocation, "other.exe"))]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [DataTestMethod]
        [DataRow(Hklm64)]
        [DataRow(Hklm32)]
        [DataRow(Hkcu64)]
        [DataRow(Hkcu32)]
        public void Guid_InAnyOfTheFourClassesKeys_IsLeftoverWhenOnlyOurClassesNameIt(string classesKey)
        {
            var verdict = Evaluate(AppId(Ours, classesKey), [Class(OursClassA, Ours, classesKey, Inside("server.exe"))]);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
            Assert.AreEqual(classesKey + @"\AppID\" + Ours, AppId(Ours, classesKey).FullKeyPath);
        }

        // ---- the values of the key

        [TestMethod]
        public void Guid_SurrogateInsideTheLocation_NoClass_IsLeftover()
        {
            var verdict = Evaluate(AppId(Ours, surrogate: Inside("surrogate.exe")), []);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
        }

        [TestMethod]
        public void Guid_SurrogateOfAnotherProgram_IsKeptEvenWhenOurClassesNameIt()
        {
            var verdict = Evaluate(AppId(Ours, surrogate: Path.Combine(OtherLocation, "surrogate.exe")),
                [Class(OursClassA, Ours, Hklm64, Inside("server.dll"))]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_EmptySurrogate_OurClassesNameIt_IsLeftover()
        {
            // The empty value asks for the default surrogate dllhost.exe, which is what the DLL servers of an application use
            var verdict = Evaluate(AppId(Ours, surrogate: string.Empty), [Class(OursClassA, Ours, Hklm64, Inside("server.dll"))]);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
        }

        [TestMethod]
        public void Guid_EmptySurrogateAndNoClass_IsKept()
        {
            var verdict = Evaluate(AppId(Ours, surrogate: string.Empty), []);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_SurrogateInTheSystemFolder_OurClassesNameIt_IsLeftover()
        {
            var verdict = Evaluate(AppId(Ours, surrogate: Path.Combine(Windows, "System32", "dllhost.exe")),
                [Class(OursClassA, Ours, Hklm64, Inside("server.dll"))]);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
        }

        [TestMethod]
        public void Guid_ServiceThatRunsAFileInsideTheLocation_NoClass_IsLeftover()
        {
            var verdict = Evaluate(AppId(Ours, service: "ExampleService"), [],
                service: name => name == "ExampleService" ? "\"" + Inside("service.exe") + "\" -run" : null);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
        }

        [TestMethod]
        public void Guid_ServiceThatRunsAFileOutsideTheLocation_IsKept()
        {
            // Fixture from Windows: {000C101C-0000-0000-C000-000000000046} has LocalService MSIServer
            var verdict = Evaluate(AppId("{000C101C-0000-0000-C000-000000000046}", service: "MSIServer"), [],
                service: _ => Path.Combine(Windows, "system32", "msiexec.exe") + " /V");

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_ServiceThatIsGone_NothingElsePointsIntoTheLocation_IsKept()
        {
            var verdict = Evaluate(AppId(Ours, service: "GoneService"), []);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_ServiceNameThatIsAPath_IsNeverLookedUp()
        {
            var asked = new List<string>();
            var verdict = Evaluate(AppId(Ours, service: @"..\..\Other"), [], service: name => { asked.Add(name); return Inside("x.exe"); });

            Assert.IsFalse(verdict.IsLeftover);
            Assert.AreEqual(0, asked.Count);
        }

        [TestMethod]
        public void Guid_ServiceParametersWithAPathInsideTheLocation_NoClass_IsLeftover()
        {
            var verdict = Evaluate(AppId(Ours, parameters: "-config \"" + Inside("service.cfg") + "\""), []);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
        }

        [TestMethod]
        public void Guid_ServiceParametersWithAPathOfAnotherFolder_NoClass_IsKept()
        {
            var verdict = Evaluate(AppId(Ours, parameters: Location + @" Extras\service.cfg"), []);

            Assert.IsFalse(verdict.IsLeftover);
        }

        // ---- the key that is named after a program

        [TestMethod]
        public void Executable_StartedByAServerInsideTheLocation_IsLeftover()
        {
            var entry = AppId("example.exe", linked: Ours);
            var verdict = Evaluate(entry, [Class(OursClassA, Ours, Hklm64, "\"" + Inside("example.exe") + "\" /Embedding")],
                [AppId(Ours)]);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
            Assert.IsFalse(verdict.ByFileNameOnly);
        }

        [TestMethod]
        public void Executable_SameFileNameIsStartedByAServerOfAnotherProgram_IsKept()
        {
            var verdict = Evaluate(AppId("tool.exe"), [
                Class(OursClassA, null, Hklm64, Inside("tool.exe")),
                Class(OtherClass, null, Hklm64, Path.Combine(OtherLocation, "tool.exe"))]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Executable_SameFileNameIsStartedByAWindowsServer_IsKept()
        {
            // Fixture from Windows: {8cec58ae-07a1-11d9-b15e-000d56bfe6ee} starts C:\Windows\helppane.exe
            var verdict = Evaluate(AppId("helppane.exe"), [
                Class("{8cec58ae-07a1-11d9-b15e-000d56bfe6ee}", "{8cec58ae-07a1-11d9-b15e-000d56bfe6ee}", Hklm64, Path.Combine(Windows, "helppane.exe")),
                Class(OursClassA, null, Hklm64, Inside("helppane.exe"))]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Executable_NoServerStartsIt_IsKept()
        {
            var verdict = Evaluate(AppId("example.exe"), []);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Executable_ServerInsideTheLocationButNoLinkedAppId_IsLeftoverByFileNameOnly()
        {
            var verdict = Evaluate(AppId("example.exe"), [Class(OursClassA, null, Hklm64, Inside("example.exe"))]);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
            Assert.IsTrue(verdict.ByFileNameOnly);
        }

        [TestMethod]
        public void Executable_LinkedAppIdIsSharedWithAnotherProgram_TheKeyOfTheProgramGoesAndTheSharedAppIdStays()
        {
            var shared = AppId(Ours);
            var classes = new[]
            {
                Class(OursClassA, Ours, Hklm64, Inside("example.exe")),
                Class(OtherClass, Ours, Hklm64, Path.Combine(OtherLocation, "other.exe"))
            };

            var executable = Evaluate(AppId("example.exe", linked: Ours), classes, [shared]);
            var guid = Evaluate(shared, classes, [AppId("example.exe", linked: Ours)]);

            Assert.IsTrue(executable.IsLeftover, executable.Reason);
            Assert.IsTrue(executable.ByFileNameOnly);
            Assert.IsFalse(guid.IsLeftover);
        }

        [TestMethod]
        public void Guid_AKeyOfAProgramOfAnotherApplicationPointsAtIt_IsKept()
        {
            var verdict = Evaluate(AppId(Ours), [Class(OursClassA, Ours, Hklm64, Inside("server.exe"))],
                [AppId("other.exe", linked: Ours)]);

            Assert.IsFalse(verdict.IsLeftover);
            StringAssert.Contains(verdict.Reason, "other.exe");
        }

        [TestMethod]
        public void Executable_ServerIsSignedByMicrosoft_IsKept()
        {
            var verdict = Evaluate(AppId("example.exe"), [Class(OursClassA, null, Hklm64, Inside("example.exe"))],
                signed: _ => true);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Executable_ManyServersShareTheFileName_IsKept()
        {
            var classes = Enumerable.Range(0, ComAppIdIndex.MaxPathsPerFileName + 5)
                .Select(i => Class("{CCCCCCCC-0000-4000-8000-" + i.ToString("D12") + "}", null, Hklm64, Inside("sub" + i + @"\example.exe")))
                .ToList();

            var verdict = Evaluate(AppId("example.exe"), classes);

            Assert.IsFalse(verdict.IsLeftover);
        }

        // ---- Windows and Microsoft

        [TestMethod]
        public void Guid_SharedAppIdOfWindows_IsKept()
        {
            // Fixture from Windows: {57360832-5F9B-4190-8467-000D2D510212} is named by four classes whose server is
            // C:\Windows\System32\SystemSettingsAdminFlows.exe. A class of the application names it by mistake.
            var windowsAppId = "{57360832-5F9B-4190-8467-000D2D510212}";
            var system = Path.Combine(Windows, "System32", "SystemSettingsAdminFlows.exe");
            var verdict = Evaluate(AppId(windowsAppId), [
                Class("{57360832-5F9B-4190-8467-000D2D510212}", windowsAppId, Hklm64, system),
                Class("{A7246883-0625-4321-94D2-A9B121E7E63A}", windowsAppId, Hklm64, system),
                Class(OursClassA, windowsAppId, Hklm64, Inside("server.exe"))]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_ClassStartedThroughRundll32_IsKept()
        {
            // Fixture from Windows: {F2506CD7-82C2-43D9-A1D3-F85F5EFE7D09}
            var id = "{F2506CD7-82C2-43D9-A1D3-F85F5EFE7D09}";
            var verdict = Evaluate(AppId(id), [Class(id, id, Hklm64,
                Path.Combine(Windows, "System32", "rundll32.exe") + " shell32.dll,SHCreateLocalServerRunDll " + id)]);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_ServerInsideTheLocationIsSignedByMicrosoft_IsKept()
        {
            var verdict = Evaluate(AppId(Ours), [Class(OursClassA, Ours, Hklm64, Inside("server.dll"))], signed: _ => true);

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Guid_SystemGuidShapeOfWindows_WithoutOurServers_IsKept()
        {
            // Fixture from Windows: {00021401-0000-0000-C000-000000000046} has only an empty DllSurrogate
            var verdict = Evaluate(AppId("{00021401-0000-0000-C000-000000000046}", surrogate: string.Empty), []);

            Assert.IsFalse(verdict.IsLeftover);
        }

        // ---- names

        [DataTestMethod]
        [DataRow("{11111111-2222-3333-4444-555555555555}", true)]
        [DataRow("{aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee}", true)]
        [DataRow("11111111-2222-3333-4444-555555555555", false)]
        [DataRow("{11111111-2222-3333-4444-55555555555}", false)]
        [DataRow("{11111111-2222-3333-4444-555555555555} ", false)]
        [DataRow("{11111111-2222-3333-4444-55555555555G}", false)]
        [DataRow("{11111111-2222-3333-4444-555555555555}\\x", false)]
        [DataRow("", false)]
        [DataRow(null, false)]
        public void IsGuidName_AcceptsOnlyAGuidInBraces(string name, bool expected)
        {
            Assert.AreEqual(expected, ComAppIdRules.IsGuidName(name));
        }

        [DataTestMethod]
        [DataRow("example.exe", true)]
        [DataRow("EXAMPLE.EXE", true)]
        [DataRow("my app (x86) & co.exe", true)]
        [DataRow("приложение.exe", true)]
        [DataRow("名前.exe", true)]
        [DataRow("it's [a] #1+test,{x}.exe", true)]
        [DataRow(".exe", false)]
        [DataRow("example", false)]
        [DataRow("example.dll", false)]
        [DataRow("example.exe ", false)]
        [DataRow(" example.exe", false)]
        [DataRow("a/b.exe", false)]
        [DataRow("a\\b.exe", false)]
        [DataRow("a:b.exe", false)]
        [DataRow("a*b.exe", false)]
        [DataRow("a?b.exe", false)]
        [DataRow("a\"b.exe", false)]
        [DataRow("a<b>.exe", false)]
        [DataRow("a|b.exe", false)]
        [DataRow("a\tb.exe", false)]
        [DataRow("a\0b.exe", false)]
        [DataRow(null, false)]
        public void IsExecutableName_AcceptsOnlyAPlainFileName(string name, bool expected)
        {
            Assert.AreEqual(expected, ComAppIdRules.IsExecutableName(name));
        }

        [TestMethod]
        public void IsExecutableName_NameLongerThanAFileName_IsRefused()
        {
            Assert.IsFalse(ComAppIdRules.IsExecutableName(new string('a', 260) + ".exe"));
        }

        [TestMethod]
        public void Evaluate_NameThatIsNeitherGuidNorProgram_IsKept()
        {
            Assert.IsFalse(Evaluate(AppId("Example Application"), []).IsLeftover);
            Assert.IsFalse(Evaluate(AppId("example.exe\\"), []).IsLeftover);
        }

        [TestMethod]
        public void Evaluate_OddCharactersInAProgramName_StillWorks()
        {
            var name = "my app (x86) & co - приложение.exe";
            var verdict = Evaluate(AppId(name), [Class(OursClassA, null, Hklm64, "\"" + Inside(name) + "\" /Embedding")]);

            Assert.IsTrue(verdict.IsLeftover, verdict.Reason);
        }

        [TestMethod]
        public void Evaluate_LocationThatIsADriveRoot_IsKept()
        {
            var verdict = Evaluate(AppId(Ours), [Class(OursClassA, Ours, Hklm64, @"C:\server.exe")], location: @"C:\");

            Assert.IsFalse(verdict.IsLeftover);
        }

        [TestMethod]
        public void Evaluate_NullEntry_IsKept()
        {
            Assert.IsFalse(ComAppIdRules.Evaluate(null, Location, new ComAppIdIndex([], []), _ => null, _ => false).IsLeftover);
        }

        // ---- server values

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("mscoree.dll")]
        [DataRow("\"unterminated.exe")]
        [DataRow("\\relative\\server.exe")]
        public void ParseServerValue_NoFullPath_ReturnsNull(string value)
        {
            Assert.IsNull(ComAppIdRules.ParseServerValue(value));
        }

        [TestMethod]
        public void ParseServerValue_QuotedPathWithArguments_ReturnsThePath()
        {
            Assert.AreEqual(Inside("server.exe"), ComAppIdRules.ParseServerValue("\"" + Inside("server.exe") + "\" /Embedding"));
        }

        [TestMethod]
        public void ParseServerValue_UnquotedPathWithArguments_ReturnsThePath()
        {
            // Fixture from Windows: the server of {F2506CD7-82C2-43D9-A1D3-F85F5EFE7D09}
            var value = @"C:\WINDOWS\System32\rundll32.exe shell32.dll,SHCreateLocalServerRunDll {F2506CD7-82C2-43D9-A1D3-F85F5EFE7D09}";

            Assert.AreEqual(@"C:\WINDOWS\System32\rundll32.exe", ComAppIdRules.ParseServerValue(value));
        }

        [TestMethod]
        public void ParseServerValue_ExpandsEnvironmentVariables()
        {
            Assert.AreEqual(Path.Combine(ProgramFiles, "x", "s.exe"), ComAppIdRules.ParseServerValue("%ProgramFiles%\\x\\s.exe"));
        }

        [TestMethod]
        public void ParseServerValue_PathInTheWindowsFolder_IsReturned()
        {
            var path = Path.Combine(Windows, "System32", "dllhost.exe");

            Assert.AreEqual(path, ComAppIdRules.ParseServerValue(path));
        }

        // ---- the scanner

        private static ApplicationUninstallerEntry Target(string location = null, string publisher = "Example Company") => new()
        {
            DisplayName = "Example Application",
            Publisher = publisher,
            InstallLocation = location ?? Location
        };

        [TestMethod]
        public void GetLocationToSearch_StronglyTiedApplication_ReturnsTheLocation()
        {
            Assert.AreEqual(Location, ComAppIdScanner.GetLocationToSearch(Target(), [], _ => false));
        }

        [TestMethod]
        public void GetLocationToSearch_SystemFolder_ReturnsNull()
        {
            Assert.IsNull(ComAppIdScanner.GetLocationToSearch(Target(), [], _ => true));
        }

        [DataTestMethod]
        [DataRow("Microsoft Corporation")]
        [DataRow("microsoft")]
        [DataRow(" Microsoft Corp")]
        public void GetLocationToSearch_PublisherIsMicrosoft_ReturnsNull(string publisher)
        {
            Assert.IsNull(ComAppIdScanner.GetLocationToSearch(Target(publisher: publisher), [], _ => false));
        }

        [TestMethod]
        public void GetLocationToSearch_AnotherApplicationLivesInsideTheLocation_ReturnsNull()
        {
            Assert.IsNull(ComAppIdScanner.GetLocationToSearch(Target(), [Path.Combine(Location, "Plugin")], _ => false));
        }

        [TestMethod]
        public void GetLocationToSearch_TheLocationIsInsideAnotherApplication_ReturnsNull()
        {
            Assert.IsNull(ComAppIdScanner.GetLocationToSearch(Target(Path.Combine(OtherLocation, "Sub")), [OtherLocation], _ => false));
        }

        [TestMethod]
        public void GetLocationToSearch_AnotherApplicationInASiblingFolder_ReturnsTheLocation()
        {
            Assert.AreEqual(Location, ComAppIdScanner.GetLocationToSearch(Target(), [OtherLocation, null, ""], _ => false));
        }

        [TestMethod]
        public void GetLocationToSearch_LocationNotTiedToTheApplication_ReturnsNull()
        {
            var target = new ApplicationUninstallerEntry { DisplayName = "Example Application", InstallLocation = ProgramFiles };

            Assert.IsNull(ComAppIdScanner.GetLocationToSearch(target, [], _ => false));
        }

        // ---- confidence

        [TestMethod]
        public void CreateJunk_ProvenLeftover_IsGood_AndFileNameOnlyIsQuestionable()
        {
            var scanner = new ComAppIdScanner();
            var proven = AppId(Ours);
            var byName = AppId("example.exe");
            var kept = AppId("{AAAAAAAA-0000-4000-8000-000000000002}");
            var classes = new[]
            {
                Class(OursClassA, Ours, Hklm64, Inside("server.dll")),
                Class(OursClassB, null, Hklm64, Inside("example.exe"))
            };
            var index = new ComAppIdIndex(classes, [proven, byName, kept]);

            var junk = scanner.CreateJunk(Target(), Location, [proven, byName, kept], index, _ => null, _ => false).Cast<ComAppIdJunk>().ToList();

            Assert.AreEqual(2, junk.Count);
            Assert.AreEqual(ConfidenceLevel.Good, junk.Single(x => x.RegKeyName == Ours).Confidence.GetConfidence());
            Assert.AreEqual(ConfidenceLevel.Questionable, junk.Single(x => x.RegKeyName == "example.exe").Confidence.GetConfidence());
            Assert.AreEqual(Location, junk[0].InstallLocation);
        }

        // ---- many keys

        [TestMethod]
        public void Evaluate_ThousandsOfAppIds_FinishesAndKeepsEveryShared()
        {
            const int count = 5000;
            var appIds = new List<ComAppIdEntry>();
            var classes = new List<ComClassReference>();
            for (var i = 0; i < count; i++)
            {
                var id = "{DDDDDDDD-0000-4000-8000-" + i.ToString("D12") + "}";
                appIds.Add(AppId(id));
                // Every third key is shared with a program outside the location
                classes.Add(Class("{EEEEEEEE-0000-4000-8000-" + i.ToString("D12") + "}", id, Hklm64, Inside("s" + i + ".exe")));
                if (i % 3 == 0)
                    classes.Add(Class("{FFFFFFFF-0000-4000-8000-" + i.ToString("D12") + "}", id, Hklm64, Path.Combine(OtherLocation, "o" + i + ".exe")));
            }

            var watch = Stopwatch.StartNew();
            var index = new ComAppIdIndex(classes, appIds);
            var leftovers = appIds.Count(x => ComAppIdRules.Evaluate(x, Location, index, _ => null, _ => false).IsLeftover);
            watch.Stop();

            Assert.AreEqual(count - (count + 2) / 3, leftovers);
            Assert.IsTrue(watch.Elapsed < TimeSpan.FromSeconds(30), "The evaluation took " + watch.Elapsed);
        }
    }
}
