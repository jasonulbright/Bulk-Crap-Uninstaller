using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class RemovalRunnerTests
    {
        private const string UserOne = "S-1-5-21-1000-1000-1000-1001";
        private const string Notes = "Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe";
        private const string Runtime = "Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe";
        private const string Store = "Microsoft.WindowsStore_22601.1401.5.0_x64__8wekyb3d8bbwe";
        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(1);

        private static FakeCatalog Catalog() => new(PackageFixture.Load());

        private static FakeCatalog CatalogWithoutOldNotes()
        {
            var fixture = PackageFixture.Load();
            fixture.Packages = fixture.Packages.Where(p => p.FullName != "Contoso.Notes_2.0.0.0_x64__8wekyb3d8bbwe").ToList();
            return new FakeCatalog(fixture);
        }

        [TestMethod]
        public void Run_RemovesAnAllowedPackageWithTheRequestedScope()
        {
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(Catalog(), remover, Notes, RemovalScope.AllUsers, UserOne, Timeout);

            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(1, remover.Removals.Count);
            Assert.AreEqual((Notes, RemovalScope.AllUsers, Timeout), remover.Removals[0]);
        }

        [TestMethod]
        public void Run_MapsTheCurrentUserScopeToTheRemover()
        {
            var remover = new FakeRemover();

            RemovalRunner.Run(Catalog(), remover, Notes, RemovalScope.CurrentUser, UserOne, Timeout);

            Assert.AreEqual(RemovalScope.CurrentUser, remover.Removals.Single().Scope);
        }

        [TestMethod]
        public void Run_NeverCallsTheRemoverForTheStore()
        {
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(Catalog(), remover, Store, RemovalScope.AllUsers, UserOne, Timeout);

            Assert.AreEqual(RemovalResult.Blocked, outcome.Result);
            Assert.AreEqual(RemovalCodes.Protected, outcome.HResult);
            Assert.AreEqual(0, remover.Removals.Count);
        }

        [TestMethod]
        public void Run_NeverCallsTheRemoverForAPackageWithDependents()
        {
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(Catalog(), remover, Runtime, RemovalScope.AllUsers, UserOne, Timeout);

            Assert.AreEqual(RemovalResult.Blocked, outcome.Result);
            Assert.AreEqual(RemovalCodes.HasDependents, outcome.HResult);
            Assert.AreEqual(0, remover.Removals.Count);
        }

        [TestMethod]
        public void Run_ListsFrameworksSoThatDependentsAreFound()
        {
            var catalog = Catalog();

            RemovalRunner.Run(catalog, new FakeRemover(), Runtime, RemovalScope.AllUsers, UserOne, Timeout);

            Assert.IsTrue(catalog.Calls.All(c => c.IncludeComponents));
        }

        [TestMethod]
        public void Run_ReportsUnknownPackage()
        {
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(Catalog(), remover, "Missing_1.0.0.0_x64__abc", RemovalScope.CurrentUser, UserOne, Timeout);

            Assert.AreEqual(RemovalCodes.NotFound, outcome.HResult);
            Assert.AreEqual(0, remover.Removals.Count);
        }

        [TestMethod]
        public void Run_PassesOnTheOutcomeOfTheRemover()
        {
            foreach (var scripted in new[]
                     {
                         new RemovalOutcome(RemovalResult.Blocked, RemovalCodes.Protected, "protected"),
                         new RemovalOutcome(RemovalResult.InUse, RemovalCodes.InUse, "running"),
                         new RemovalOutcome(RemovalResult.TimedOut, RemovalCodes.TimedOut, "hang"),
                         new RemovalOutcome(RemovalResult.Failed, unchecked((int)0x80070005), "denied")
                     })
            {
                var remover = new FakeRemover { RemoveOutcome = scripted };

                var outcome = RemovalRunner.Run(Catalog(), remover, Notes, RemovalScope.CurrentUser, UserOne, Timeout);

                Assert.AreEqual(scripted, outcome);
            }
        }

        [TestMethod]
        public void Run_TurnsAThrowingRemoverIntoAFailedOutcome()
        {
            var remover = new FakeRemover { ThrowOnRemove = new InvalidOperationException("boom") };

            var outcome = RemovalRunner.Run(Catalog(), remover, Notes, RemovalScope.CurrentUser, UserOne, Timeout);

            Assert.AreEqual(RemovalResult.Failed, outcome.Result);
            Assert.AreEqual("boom", outcome.ErrorText);
        }

        [TestMethod]
        public void Run_MapsAProtectedHResultFromAThrownException()
        {
            var remover = new FakeRemover
            {
                ThrowOnRemove = new System.Runtime.InteropServices.COMException("blocked", RemovalCodes.Protected)
            };

            var outcome = RemovalRunner.Run(Catalog(), remover, Notes, RemovalScope.CurrentUser, UserOne, Timeout);

            Assert.AreEqual(RemovalResult.Blocked, outcome.Result);
            Assert.AreEqual(RemovalCodes.Protected, outcome.HResult);
        }

        [TestMethod]
        public void Run_StillFindsDependentsWhenOtherUsersCannotBeListed()
        {
            var catalog = Catalog();
            catalog.ThrowForAllUsers = new UnauthorizedAccessException();
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(catalog, remover, Runtime, RemovalScope.CurrentUser, UserOne, Timeout);

            Assert.AreEqual(RemovalCodes.HasDependents, outcome.HResult);
            Assert.AreEqual(0, remover.Removals.Count);
            CollectionAssert.AreEqual(new[] { QueryScope.AllUsers, QueryScope.CurrentUser }, catalog.Calls.Select(c => c.Scope).ToList());
        }

        private const string NotesFamily = "Contoso.Notes_8wekyb3d8bbwe";

        [TestMethod]
        public void Run_DeprovisionsTheFamilyAfterRemovalForAllUsers()
        {
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(CatalogWithoutOldNotes(), remover, Notes, RemovalScope.AllUsers, UserOne, Timeout, deprovision: true);

            Assert.IsTrue(outcome.IsSuccess);
            CollectionAssert.AreEqual(new[] { NotesFamily }, remover.Deprovisions);
        }

        private const string OldNotes = "Contoso.Notes_2.0.0.0_x64__8wekyb3d8bbwe";

        [TestMethod]
        public void Run_DoesNotDeprovisionWhileAnotherVersionOfTheFamilyRemains()
        {
            var remover = new FakeRemover();

            // The newer version 2.1 and the staged 2.0 share a family; removing the old row keeps the new one
            var outcome = RemovalRunner.Run(Catalog(), remover, OldNotes, RemovalScope.AllUsers, UserOne, Timeout, deprovision: true);

            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(1, remover.Removals.Count);
            Assert.AreEqual(0, remover.Deprovisions.Count);
        }

        [TestMethod]
        public void Run_DeprovisionsWhenTheLastPackageOfTheFamilyIsRemoved()
        {
            var fixture = PackageFixture.Load();
            fixture.Packages = fixture.Packages.Where(p => p.FullName != OldNotes)
                .Select(p => p.FullName == Notes ? p with { IsProvisioned = true } : p).ToList();
            var remover = new FakeRemover();

            RemovalRunner.Run(new FakeCatalog(fixture), remover, Notes, RemovalScope.AllUsers, UserOne, Timeout, deprovision: true);

            CollectionAssert.AreEqual(new[] { NotesFamily }, remover.Deprovisions);
        }

        [TestMethod]
        public void Run_DeprovisionsWhenOnlyResourcePackagesOfTheFamilyRemain()
        {
            var fixture = PackageFixture.Load();
            var main = fixture.Get(Notes);
            fixture.Packages = fixture.Packages.Where(p => p.FullName != OldNotes).Concat(
            [
                main with { FullName = "Contoso.Notes_2.1.0.0_neutral_split.language-de_8wekyb3d8bbwe", Kind = PackageKind.Resource, DependsOn = [] }
            ]).ToList();
            var remover = new FakeRemover();

            RemovalRunner.Run(new FakeCatalog(fixture), remover, Notes, RemovalScope.AllUsers, UserOne, Timeout, deprovision: true);

            CollectionAssert.AreEqual(new[] { NotesFamily }, remover.Deprovisions);
        }

        [TestMethod]
        public void Run_DoesNotDeprovisionWhenAnotherMainVersionOfTheFamilyIsInstalled()
        {
            var fixture = PackageFixture.Load();
            var main = fixture.Get(Notes);
            fixture.Packages = fixture.Packages.Where(p => p.FullName != OldNotes).Concat(
            [
                main with { FullName = "Contoso.Notes_2.2.0.0_x64__8wekyb3d8bbwe", Version = "2.2.0.0", DependsOn = [] }
            ]).ToList();
            var remover = new FakeRemover();

            RemovalRunner.Run(new FakeCatalog(fixture), remover, Notes, RemovalScope.AllUsers, UserOne, Timeout, deprovision: true);

            Assert.AreEqual(1, remover.Removals.Count);
            Assert.AreEqual(0, remover.Deprovisions.Count);
        }

        [TestMethod]
        public void Run_DoesNotDeprovisionUnlessAskedTo()
        {
            var remover = new FakeRemover();

            RemovalRunner.Run(Catalog(), remover, Notes, RemovalScope.AllUsers, UserOne, Timeout);

            Assert.AreEqual(0, remover.Deprovisions.Count);
        }

        [TestMethod]
        public void Run_DoesNotDeprovisionForTheCurrentUserScope()
        {
            var remover = new FakeRemover();

            RemovalRunner.Run(Catalog(), remover, Notes, RemovalScope.CurrentUser, UserOne, Timeout, deprovision: true);

            Assert.AreEqual(0, remover.Deprovisions.Count);
        }

        [TestMethod]
        public void Run_DoesNotDeprovisionAfterAFailedRemoval()
        {
            var remover = new FakeRemover { RemoveOutcome = new RemovalOutcome(RemovalResult.Failed, 5, "denied") };

            var outcome = RemovalRunner.Run(Catalog(), remover, Notes, RemovalScope.AllUsers, UserOne, Timeout, deprovision: true);

            Assert.IsFalse(outcome.IsSuccess);
            Assert.AreEqual(0, remover.Deprovisions.Count);
        }

        [TestMethod]
        public void Run_DoesNotDeprovisionAPackageThatWindowsDoesNotProvision()
        {
            var fixture = PackageFixture.Load();
            fixture.Packages = fixture.Packages.Select(p => p.FullName == Notes ? p with { IsProvisioned = false } : p).ToList();
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(new FakeCatalog(fixture), remover, Notes, RemovalScope.AllUsers, UserOne, Timeout, deprovision: true);

            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(0, remover.Deprovisions.Count);
        }

        [TestMethod]
        public void Run_DoesNotDeprovisionARefusedPackage()
        {
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(Catalog(), remover, Store, RemovalScope.AllUsers, UserOne, Timeout, deprovision: true);

            Assert.AreEqual(RemovalResult.Blocked, outcome.Result);
            Assert.AreEqual(0, remover.Removals.Count);
            Assert.AreEqual(0, remover.Deprovisions.Count);
        }

        [TestMethod]
        public void Run_ReportsThatTheAppWasRemovedWhenDeprovisioningFails()
        {
            var remover = new FakeRemover
            {
                DeprovisionOutcome = new RemovalOutcome(RemovalResult.Failed, unchecked((int)0x80070005), "denied")
            };

            var outcome = RemovalRunner.Run(CatalogWithoutOldNotes(), remover, Notes, RemovalScope.AllUsers, UserOne, Timeout, deprovision: true);

            Assert.AreEqual(1, remover.Removals.Count);
            Assert.AreEqual(RemovalCodes.DeprovisionFailed, outcome.HResult);
            StringAssert.Contains(outcome.ErrorText, "0x80070005");
        }

        [TestMethod]
        public void Run_RefusesAllUsersRemovalWhenOtherUsersCannotBeListed()
        {
            var catalog = Catalog();
            catalog.ThrowForAllUsers = new UnauthorizedAccessException();
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(catalog, remover, Notes, RemovalScope.AllUsers, UserOne, Timeout);

            Assert.AreEqual(RemovalResult.Blocked, outcome.Result);
            Assert.AreEqual(RemovalCodes.OtherUsersNotListed, outcome.HResult);
            Assert.AreEqual(0, remover.Removals.Count);
        }

        [TestMethod]
        public void Run_RefusesAFrameworkWhenPackagesWereDropped()
        {
            var fixture = PackageFixture.Load();
            fixture.Packages = fixture.Packages.Where(p => p.FullName != Notes).ToList();
            var catalog = new FakeCatalog(fixture) { DroppedPackages = 1 };
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(catalog, remover, Runtime, RemovalScope.AllUsers, UserOne, Timeout);

            Assert.AreEqual(RemovalCodes.DependenciesUnknown, outcome.HResult);
            Assert.AreEqual(0, remover.Removals.Count);
        }

        [TestMethod]
        public void Run_RefusesAFrameworkWhenSomeDependenciesAreUnknown()
        {
            var fixture = PackageFixture.Load();
            fixture.Packages = fixture.Packages
                .Select(p => p.FullName == Notes ? p with { DependsOn = [], DependenciesKnown = false } : p).ToList();
            var remover = new FakeRemover();

            var outcome = RemovalRunner.Run(new FakeCatalog(fixture), remover, Runtime, RemovalScope.AllUsers, UserOne, Timeout);

            Assert.AreEqual(RemovalCodes.DependenciesUnknown, outcome.HResult);
            Assert.AreEqual(0, remover.Removals.Count);
        }

        [TestMethod]
        public void Run_ReadsTheInventoryWithoutDisplayInformation()
        {
            var catalog = Catalog();

            RemovalRunner.Run(catalog, new FakeRemover(), Notes, RemovalScope.AllUsers, UserOne, Timeout);

            Assert.AreEqual(1, catalog.LightweightCalls.Count);
            Assert.IsTrue(catalog.LightweightCalls.All(l => l));
        }

        [TestMethod]
        public void Plan_DoesNotRemoveAnything()
        {
            var plan = RemovalRunner.Plan(Catalog(), Notes, RemovalScope.AllUsers, UserOne);

            Assert.IsTrue(plan.IsAllowed);
            Assert.AreEqual(2, plan.AffectedUsers.Count);
        }
    }
}
