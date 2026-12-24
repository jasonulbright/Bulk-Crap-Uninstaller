using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests.Junk
{
    [TestClass]
    public class SharedLeftoverConfidenceTests
    {
        private const string Root = @"D:\Apps";

        private static ApplicationUninstallerEntry Entry(string name, string installLocation, string publisher = "Fabrikam Foundation")
        {
            return new ApplicationUninstallerEntry { RawDisplayName = name, InstallLocation = installLocation, Publisher = publisher };
        }

        // A leftover candidate that scored "very good" by name, as the drive and registry scanners create it
        private static KeyValuePair<JunkResultBase, string> Leftover(ApplicationUninstallerEntry app, string name)
        {
            var junk = new FileSystemJunk(new DirectoryInfo(Path.Combine(@"D:\Data", name)), app, null);
            junk.Confidence.Add(ConfidenceRecords.ProductNamePerfectMatch);
            junk.Confidence.Add(ConfidenceRecords.CompanyNameMatch);
            junk.Confidence.Add(ConfidenceRecords.AllSubdirsMatched);
            return new KeyValuePair<JunkResultBase, string>(junk, name);
        }

        private static ConfidenceLevel LevelAfterTest(ApplicationUninstallerEntry app, string leftoverName, params ApplicationUninstallerEntry[] others)
        {
            var leftover = Leftover(app, leftoverName);
            Assert.IsTrue(leftover.Key.Confidence.GetConfidence() >= ConfidenceLevel.Good, "The leftover must start at a level that is selected by default.");

            ConfidenceGenerators.TestForSimilarNames(app, others.Concat(new[] { app }), new[] { leftover });

            return leftover.Key.Confidence.GetConfidence();
        }

        [TestMethod]
        public void OtherVersionInAnotherFolder_ProductNamedLeftoverIsNotSelectedByDefault()
        {
            var app = Entry("Fabrikam Modeler 4.4", Root + @"\Fabrikam Modeler 4.4");
            var other = Entry("Fabrikam Modeler 4.2", Root + @"\Fabrikam Modeler 4.2");
            Assert.AreEqual(app.DisplayNameTrimmed, other.DisplayNameTrimmed, "Both versions must have the same product name.");

            Assert.IsTrue(LevelAfterTest(app, app.DisplayNameTrimmed, other) <= ConfidenceLevel.Questionable);
        }

        [TestMethod]
        public void OtherVersionInAnotherFolder_PublisherNamedLeftoverIsNotSelectedByDefault()
        {
            var app = Entry("Fabrikam Modeler 4.4", Root + @"\Fabrikam Modeler 4.4");
            var other = Entry("Fabrikam Modeler 4.2", Root + @"\Fabrikam Modeler 4.2");

            Assert.IsTrue(LevelAfterTest(app, app.PublisherTrimmed, other) <= ConfidenceLevel.Questionable);
        }

        [TestMethod]
        public void OtherVersionInAnotherFolder_UnrelatedLeftoverKeepsItsLevel()
        {
            var app = Entry("Fabrikam Modeler 4.4", Root + @"\Fabrikam Modeler 4.4");
            var other = Entry("Fabrikam Modeler 4.2", Root + @"\Fabrikam Modeler 4.2");

            Assert.IsTrue(LevelAfterTest(app, "Modeler44Cache", other) >= ConfidenceLevel.Good);
        }

        [TestMethod]
        public void NoOtherEntry_LeftoverKeepsItsLevel()
        {
            var app = Entry("Fabrikam Modeler 4.4", Root + @"\Fabrikam Modeler 4.4");

            Assert.IsTrue(LevelAfterTest(app, app.DisplayNameTrimmed) >= ConfidenceLevel.Good);
        }

        [TestMethod]
        public void SecondEntryOfTheSameInstallation_LeftoverKeepsItsLevel()
        {
            var app = Entry("Fabrikam Modeler 4.4", Root + @"\Fabrikam Modeler");
            var sameFolder = Entry("Fabrikam Modeler 4.4", Root + @"\Fabrikam Modeler\");
            var subFolder = Entry("Fabrikam Modeler", Root + @"\Fabrikam Modeler\bin");
            var noFolder = Entry("Fabrikam Modeler 4.4", null);

            Assert.IsTrue(LevelAfterTest(app, app.DisplayNameTrimmed, sameFolder, subFolder, noFolder) >= ConfidenceLevel.Good);
        }

        [TestMethod]
        public void OtherProductInAnotherFolder_LeftoverKeepsItsLevel()
        {
            var app = Entry("Fabrikam Modeler 4.4", Root + @"\Fabrikam Modeler");
            var other = Entry("Contoso Painter", Root + @"\Contoso Painter", "Contoso");

            Assert.IsTrue(LevelAfterTest(app, app.DisplayNameTrimmed, other) >= ConfidenceLevel.Good);
        }

        [TestMethod]
        [DataRow(@"D:\Apps\Modeler 4.4", @"D:\Apps\Modeler 4.2", true)]
        [DataRow(@"D:\Apps\Modeler", @"D:\Apps\Modeler2", true)]
        [DataRow(@"D:\Apps\Modeler", @"d:\apps\modeler\", false)]
        [DataRow(@"D:\Apps\Modeler", @"D:\Apps\Modeler\bin", false)]
        [DataRow(@"D:\Apps\Modeler\bin", @"D:\Apps\Modeler", false)]
        [DataRow(@"D:\Apps\Modeler", null, false)]
        [DataRow(null, @"D:\Apps\Modeler", false)]
        [DataRow(@"D:\Apps\Modeler", @"D:\", false)]
        public void IsOtherInstallOfSameProduct_ComparesInstallFolders(string thisLocation, string otherLocation, bool expected)
        {
            Assert.AreEqual(expected,
                ConfidenceGenerators.IsOtherInstallOfSameProduct(Entry("Fabrikam Modeler", thisLocation), Entry("fabrikam modeler", otherLocation)));
        }

        [TestMethod]
        public void IsOtherInstallOfSameProduct_SameEntryOrOtherName_ReturnsFalse()
        {
            var app = Entry("Fabrikam Modeler", @"D:\Apps\Modeler");

            Assert.IsFalse(ConfidenceGenerators.IsOtherInstallOfSameProduct(app, app));
            Assert.IsFalse(ConfidenceGenerators.IsOtherInstallOfSameProduct(app, null));
            Assert.IsFalse(ConfidenceGenerators.IsOtherInstallOfSameProduct(app, Entry("Fabrikam Modeler Extended", @"D:\Apps\Other")));
        }
    }
}
