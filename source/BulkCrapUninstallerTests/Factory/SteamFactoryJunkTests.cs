using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests.Factory
{
    /// <summary>
    ///     The Steam library is a fixture folder under the temporary folder. Nothing is removed by the scan.
    /// </summary>
    [TestClass]
    public class SteamFactoryJunkTests
    {
        private string _library;
        private string _installLocation;

        [TestInitialize]
        public void Setup()
        {
            _library = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "steam-junk", Guid.NewGuid().ToString("N"));
            _installLocation = Path.Combine(_library, "common", "Game");
            Directory.CreateDirectory(_installLocation);
            Directory.CreateDirectory(Path.Combine(_library, "downloading", "123"));
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_library, true);
        }

        private ApplicationUninstallerEntry Entry(string ratingId) => new()
        {
            RawDisplayName = "BcuSteamFixture",
            UninstallerKind = UninstallerType.Steam,
            InstallLocation = _installLocation,
            RatingId = ratingId
        };

        [TestMethod]
        public void AppRatingId_FindsTheTemporaryFolderOfTheApp()
        {
            var result = new SteamFactory().FindJunk(Entry("Steam App 123")).ToList();

            Assert.HasCount(1, result);
            Assert.AreEqual(Path.Combine(_library, "downloading", "123"),
                ((FileSystemJunk)result[0]).Path.FullName, true);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("Steam")]
        public void OtherRatingId_FindsNothing(string ratingId)
        {
            var result = new SteamFactory().FindJunk(Entry(ratingId)).ToList();

            Assert.IsEmpty(result);
        }
    }
}
