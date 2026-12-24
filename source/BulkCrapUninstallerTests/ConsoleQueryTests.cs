using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using BCU_console;
using Klocman.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleQueryTests
    {
        private const string Msi = "{11111111-2222-3333-4444-555555555555}";

        // Built in code, nothing here scans the machine
        private static List<ApplicationUninstallerEntry> Entries() => new()
        {
            new ApplicationUninstallerEntry
            {
                DisplayName = "Contoso Editor", DisplayVersion = "1.9", Publisher = "Contoso Ltd",
                RegistryKeyName = Msi, RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + Msi,
                UninstallerKind = UninstallerType.Msiexec, InstallDate = new DateTime(2025, 3, 10),
                EstimatedSize = FileSize.FromKilobytes(500)
            },
            new ApplicationUninstallerEntry
            {
                DisplayName = "Contoso Editor Plus", DisplayVersion = "1.10", Publisher = "Contoso Ltd",
                RegistryKeyName = "ContosoEditorPlus", UninstallerKind = UninstallerType.InnoSetup,
                InstallDate = new DateTime(2025, 6, 1), EstimatedSize = FileSize.FromKilobytes(9000)
            },
            new ApplicationUninstallerEntry
            {
                DisplayName = "Fabrikam Viewer", DisplayVersion = "2.0", Publisher = "Fabrikam",
                RegistryKeyName = "FabrikamViewer", UninstallerKind = UninstallerType.Nsis
                // no install date
            },
            new ApplicationUninstallerEntry
            {
                DisplayName = "Steam Game", DisplayVersion = "0.1", Publisher = null,
                RegistryKeyName = "Steam App 42", UninstallerKind = UninstallerType.Steam,
                BundleProviderKey = new Guid("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
                InstallDate = new DateTime(2024, 12, 31)
            }
        };

        private static AppFilter Filter(params string[] args)
        {
            var parsed = ArgumentParser.Parse(new[] { "list" }.Concat(args).ToArray());
            Assert.IsTrue(parsed.IsValid, parsed.Error);
            Assert.IsTrue(AppFilter.TryCreate(parsed, out var filter, out var error), error);
            return filter;
        }

        private static string[] Names(AppFilter filter) =>
            filter.Apply(Entries()).Select(x => x.DisplayName).ToArray();

        // --- filters

        [TestMethod]
        public void EmptyFilter_MatchesEverything()
        {
            var filter = Filter();

            Assert.IsTrue(filter.IsEmpty);
            Assert.AreEqual(4, Names(filter).Length);
        }

        [TestMethod]
        public void Name_ContainsIgnoringCase()
        {
            CollectionAssert.AreEqual(new[] { "Contoso Editor", "Contoso Editor Plus" }, Names(Filter("--name", "contoso EDITOR")));
        }

        [TestMethod]
        public void Name_Exact_RequiresEquality()
        {
            CollectionAssert.AreEqual(new[] { "Contoso Editor" }, Names(Filter("--name=contoso editor", "--exact")));
        }

        [TestMethod]
        public void Publisher_Matches_AndEntriesWithoutPublisherNeverMatch()
        {
            CollectionAssert.AreEqual(new[] { "Fabrikam Viewer" }, Names(Filter("--publisher", "fabrikam")));
        }

        [TestMethod]
        public void Regex_MatchesDisplayName()
        {
            CollectionAssert.AreEqual(new[] { "Contoso Editor Plus" }, Names(Filter("--regex", "plus$")));
        }

        [TestMethod]
        public void Regex_Invalid_IsAnError()
        {
            var parsed = ArgumentParser.Parse(new[] { "list", "--regex", "(" });

            Assert.IsFalse(AppFilter.TryCreate(parsed, out _, out var error));
            StringAssert.Contains(error, "regular expression");
        }

        [TestMethod]
        [DataRow("{11111111-2222-3333-4444-555555555555}")]
        [DataRow("11111111-2222-3333-4444-555555555555")]
        [DataRow("11111111222233334444555555555555")]
        public void Guid_MatchesRegistryKeyInAnyNotation(string guid)
        {
            CollectionAssert.AreEqual(new[] { "Contoso Editor" }, Names(Filter("--guid", guid)));
        }

        [TestMethod]
        public void Guid_MatchesBundleProviderKey()
        {
            CollectionAssert.AreEqual(new[] { "Steam Game" }, Names(Filter("--guid=AAAAAAAA-BBBB-CCCC-DDDD-EEEEEEEEEEEE")));
        }

        [TestMethod]
        public void Guid_NotAGuid_IsAnError()
        {
            var parsed = ArgumentParser.Parse(new[] { "list", "--guid", "nope" });

            Assert.IsFalse(AppFilter.TryCreate(parsed, out _, out var error));
            StringAssert.Contains(error, "not a GUID");
        }

        [TestMethod]
        public void Key_MatchesKeyNameOrFullPath()
        {
            CollectionAssert.AreEqual(new[] { "Fabrikam Viewer" }, Names(Filter("--key", "fabrikamviewer")));
            CollectionAssert.AreEqual(new[] { "Contoso Editor" },
                Names(Filter("--key", @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + Msi)));
        }

        [TestMethod]
        public void Source_MatchesUninstallerKind()
        {
            CollectionAssert.AreEqual(new[] { "Steam Game" }, Names(Filter("--source", "steam")));
        }

        [TestMethod]
        [DataRow("7")]
        [DataRow("Nonsense")]
        public void Source_NumberOrUnknown_IsAnError(string source)
        {
            var parsed = ArgumentParser.Parse(new[] { "list", "--source", source });

            Assert.IsFalse(AppFilter.TryCreate(parsed, out _, out _));
        }

        [TestMethod]
        public void InstalledAfterAndBefore_AreInclusive_AndSkipEntriesWithoutDate()
        {
            CollectionAssert.AreEqual(new[] { "Contoso Editor", "Contoso Editor Plus" },
                Names(Filter("--installed-after", "2025-03-10")));
            CollectionAssert.AreEqual(new[] { "Steam Game" }, Names(Filter("--installed-before", "2024-12-31")));
            CollectionAssert.AreEqual(new[] { "Contoso Editor" },
                Names(Filter("--installed-after", "2025-01-01", "--installed-before", "2025-03-10")));
        }

        [TestMethod]
        public void InvalidDate_IsAnError()
        {
            var parsed = ArgumentParser.Parse(new[] { "list", "--installed-after", "10/03/2025" });

            Assert.IsFalse(AppFilter.TryCreate(parsed, out _, out var error));
            StringAssert.Contains(error, "yyyy-MM-dd");
        }

        [TestMethod]
        public void Criteria_AreCombinedWithAnd()
        {
            CollectionAssert.AreEqual(new[] { "Contoso Editor Plus" },
                Names(Filter("--name", "contoso", "--source", "InnoSetup")));
            Assert.AreEqual(0, Names(Filter("--name", "contoso", "--publisher", "fabrikam")).Length);
        }

        [TestMethod]
        public void Description_NamesTheCriteria()
        {
            var text = Filter("--name", "contoso", "--exact").Description;

            StringAssert.Contains(text, "contoso");
        }

        // --- selection outcome

        [TestMethod]
        public void ForSelection_ZeroIsNoMatch_ManyIsAmbiguousUnlessAllowed()
        {
            Assert.AreEqual(ExitCodes.NoMatch, ExitCodes.ForSelection(0, true));
            Assert.AreEqual(ExitCodes.NoMatch, ExitCodes.ForSelection(0, false));
            Assert.AreEqual(ExitCodes.AmbiguousMatch, ExitCodes.ForSelection(2, true));
            Assert.IsNull(ExitCodes.ForSelection(2, false));
            Assert.IsNull(ExitCodes.ForSelection(1, true));
        }

        [TestMethod]
        public void NameSelection_OfTwoApplications_IsAmbiguous_ExactNameIsNot()
        {
            var broad = Filter("--name", "Contoso Editor").Apply(Entries()).Count();
            var exact = Filter("--name", "Contoso Editor", "--exact").Apply(Entries()).Count();

            Assert.AreEqual(ExitCodes.AmbiguousMatch, ExitCodes.ForSelection(broad, true));
            Assert.IsNull(ExitCodes.ForSelection(exact, true));
        }

        // --- sorting

        private static string[] Sorted(string spec)
        {
            Assert.IsTrue(SortSpec.TryApply(Entries(), spec, out var sorted, out var error), error);
            return sorted.Select(x => x.DisplayName).ToArray();
        }

        [TestMethod]
        public void Sort_ByNameDescending()
        {
            CollectionAssert.AreEqual(new[] { "Steam Game", "Fabrikam Viewer", "Contoso Editor Plus", "Contoso Editor" },
                Sorted("name:desc"));
        }

        [TestMethod]
        public void Sort_ByVersion_ComparesNumbers()
        {
            // As text "1.10" sorts before "1.9"
            CollectionAssert.AreEqual(new[] { "Steam Game", "Contoso Editor", "Contoso Editor Plus", "Fabrikam Viewer" },
                Sorted("version"));
        }

        [TestMethod]
        public void Sort_ByInstallDateThenName()
        {
            CollectionAssert.AreEqual(new[] { "Fabrikam Viewer", "Steam Game", "Contoso Editor", "Contoso Editor Plus" },
                Sorted("installdate,name"));
        }

        [TestMethod]
        public void Sort_BySizeDescending()
        {
            Assert.AreEqual("Contoso Editor Plus", Sorted("size:desc")[0]);
        }

        [TestMethod]
        public void Sort_Empty_KeepsOrder()
        {
            CollectionAssert.AreEqual(Entries().Select(x => x.DisplayName).ToArray(), Sorted(null));
        }

        [TestMethod]
        [DataRow("colour")]
        [DataRow("name:sideways")]
        public void Sort_Invalid_IsAnError(string spec)
        {
            Assert.IsFalse(SortSpec.TryApply(Entries(), spec, out _, out var error));
            Assert.IsNotNull(error);
        }

        // --- fields

        [TestMethod]
        public void Fields_ResolveAliasesAndExactNames_KeepingOrderWithoutDuplicates()
        {
            Assert.IsTrue(FieldSelection.TryResolve("version,NAME,publisher,name", out var fields, out _));

            CollectionAssert.AreEqual(new[] { "DisplayVersion", "DisplayName", "Publisher" }, fields);
        }

        [TestMethod]
        public void Fields_Unknown_IsAnErrorThatListsValidNames()
        {
            Assert.IsFalse(FieldSelection.TryResolve("name,colour", out _, out var error));

            StringAssert.Contains(error, "colour");
            StringAssert.Contains(error, "DisplayName");
        }

        [TestMethod]
        public void Projection_HoldsOnlyChosenFieldsInOrder()
        {
            var fields = new List<string> { "DisplayVersion", "DisplayName" };

            var rows = FieldSelection.Project(Entries().Take(1), fields);

            CollectionAssert.AreEqual(fields, rows[0].Keys.ToList());
            Assert.AreEqual("1.9", rows[0]["DisplayVersion"].GetString());
        }

        [TestMethod]
        public void FieldText_IsTabSeparatedWithHeader_AndKeepsNulls()
        {
            var fields = new List<string> { "DisplayName", "Publisher" };

            var lines = FieldSelection.ToText(FieldSelection.Project(Entries().Skip(3), fields), fields).ToList();

            CollectionAssert.AreEqual(new[] { "DisplayName\tPublisher", "Steam Game\t" }, lines);
        }

        [TestMethod]
        public void FieldText_TabsAndNewlinesInValuesAreReplaced()
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = "A\tB\r\nC" };
            var fields = new List<string> { "DisplayName" };

            var lines = FieldSelection.ToText(FieldSelection.Project(new[] { entry }, fields), fields).ToList();

            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual("A B  C", lines[1]);
        }

        [TestMethod]
        public void ProjectedJson_SerializesAsObjectsWithTheFields()
        {
            var fields = new List<string> { "DisplayName", "EstimatedSizeKb" };
            var json = JsonOutput.Serialize(JsonOutput.Fill(new ListEnvelope
            {
                Count = 1,
                Applications = FieldSelection.Project(Entries().Take(1), fields).Cast<object>().ToList()
            }, "list", 0, true));

            var app = JsonDocument.Parse(json).RootElement.GetProperty("Applications")[0];

            Assert.AreEqual("Contoso Editor", app.GetProperty("DisplayName").GetString());
            Assert.AreEqual(500, app.GetProperty("EstimatedSizeKb").GetInt64());
            Assert.AreEqual(2, app.EnumerateObject().Count());
        }

        // --- scan sources

        [TestMethod]
        public void Sources_List_EnablesOnlyThose()
        {
            Assert.IsTrue(SourceSelection.TryParse("Registry, steam", out var selection, out _));

            CollectionAssert.AreEqual(new[] { "registry", "steam" }, selection.Enabled().ToArray());
        }

        [TestMethod]
        public void Sources_Default_ExcludesUpdates_AllIncludesThem()
        {
            Assert.IsTrue(SourceSelection.TryParse("default", out var normal, out _));
            Assert.IsTrue(SourceSelection.TryParse("ALL", out var all, out _));

            Assert.IsFalse(normal.Updates);
            Assert.IsTrue(all.Updates);
            // winget only adds package data, so neither set includes it
            Assert.IsFalse(all.Winget);
            Assert.IsFalse(normal.Winget);
            Assert.AreEqual(SourceSelection.Names.Length - 1, all.Enabled().Count);
            Assert.AreEqual(SourceSelection.Names.Length - 2, normal.Enabled().Count);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("registry,bogus")]
        [DataRow("all,steam")]
        public void Sources_Invalid_IsAnError(string text)
        {
            Assert.IsFalse(SourceSelection.TryParse(text, out _, out var error));
            Assert.IsNotNull(error);
        }

        // --- argument forms

        [TestMethod]
        public void Parse_ValueOptions_AcceptEqualsAndNextArgument()
        {
            var a = ArgumentParser.Parse(new[] { "uninstall", "--name", "Contoso Editor", "--publisher=Contoso", "--exact", "--all" });

            Assert.IsTrue(a.IsValid, a.Error);
            Assert.AreEqual("Contoso Editor", a.Name);
            Assert.AreEqual("Contoso", a.Publisher);
            Assert.IsTrue(a.Exact);
            Assert.IsTrue(a.All);
            Assert.AreEqual(0, a.Positionals.Count);
        }

        [TestMethod]
        public void Parse_ValueOptionWithoutValue_IsInvalid()
        {
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list", "--name" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list", "--name", "--exact" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "list", "--name=" }).IsValid);
        }

        [TestMethod]
        public void Parse_ListFile_StaysPositional()
        {
            var a = ArgumentParser.Parse(new[] { "uninstall", "cleanup.bcul", "/N" });

            Assert.IsFalse(a.HasSelectors);
            CollectionAssert.AreEqual(new[] { "cleanup.bcul" }, a.Positionals);
        }

        [TestMethod]
        [DataRow(new[] { "export", "a.xml", "--name", "x" })]
        [DataRow(new[] { "export", "a.xml", "--sort", "name" })]
        [DataRow(new[] { "uninstall", "a.bcul", "--fields", "name" })]
        [DataRow(new[] { "list", "--all", "--name", "x" })]
        [DataRow(new[] { "uninstall", "--exact" })]
        public void Parse_OptionsThatDoNotFitTheCommand_AreInvalid(string[] args)
        {
            Assert.IsFalse(ArgumentParser.Parse(args).IsValid);
        }

        [TestMethod]
        public void Parse_ListWithStrayArgument_IsInvalid_AndMentionsQuotes()
        {
            // An unquoted value with spaces arrives as several arguments
            var a = ArgumentParser.Parse(new[] { "list", "--name", "Contoso", "Editor" });

            Assert.IsFalse(a.IsValid);
            StringAssert.Contains(a.Error, "quotes");
        }

        [TestMethod]
        public void Parse_UninstallSelectorsWithStrayArgument_IsInvalid()
        {
            Assert.IsFalse(ArgumentParser.Parse(new[] { "uninstall", "--name", "Contoso", "Editor" }).IsValid);
            Assert.IsFalse(ArgumentParser.Parse(new[] { "uninstall", "list.bcul", "--name", "Contoso" }).IsValid);
        }

        [TestMethod]
        public void Parse_SourcesOnListExportAndUninstall_IsValid()
        {
            Assert.IsTrue(ArgumentParser.Parse(new[] { "list", "--sources", "registry" }).IsValid);
            Assert.IsTrue(ArgumentParser.Parse(new[] { "export", "a.xml", "--sources=registry" }).IsValid);
            Assert.IsTrue(ArgumentParser.Parse(new[] { "uninstall", "a.bcul", "--sources=registry" }).IsValid);
        }
    }
}
