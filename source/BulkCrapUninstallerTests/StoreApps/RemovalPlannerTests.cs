using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class RemovalPlannerTests
    {
        private const string UserOne = "S-1-5-21-1000-1000-1000-1001";
        private const string UserTwo = "S-1-5-21-1000-1000-1000-1002";
        private const string Notes = "Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe";
        private const string OldNotes = "Contoso.Notes_2.0.0.0_x64__8wekyb3d8bbwe";
        private const string Runtime = "Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe";
        private const string Store = "Microsoft.WindowsStore_22601.1401.5.0_x64__8wekyb3d8bbwe";

        private static readonly PackageFixture Fixture = PackageFixture.Load();

        private static RemovalPlan Plan(string fullName, RemovalScope scope = RemovalScope.CurrentUser, string sid = UserOne) =>
            RemovalPlanner.Plan(fullName, scope, Fixture.Packages, sid);

        private static PackageRecord Pkg(string name, PackageSignature signature = PackageSignature.Store) => new()
        {
            FullName = name + "_1.0.0.0_x64__abc",
            Name = name,
            Signature = signature
        };

        [TestMethod]
        public void Plan_AllowsAnOrdinaryAppForTheCurrentUser()
        {
            var plan = Plan(Notes);

            Assert.IsTrue(plan.IsAllowed);
            Assert.AreEqual(UserOne, plan.AffectedUsers.Single().Sid);
        }

        [TestMethod]
        public void Plan_AllUsersListsEveryUserWhoLosesTheApp()
        {
            var plan = Plan(Notes, RemovalScope.AllUsers);

            Assert.IsTrue(plan.IsAllowed);
            CollectionAssert.AreEquivalent(new[] { UserOne, UserTwo }, plan.AffectedUsers.Select(u => u.Sid).ToList());
        }

        [TestMethod]
        public void Plan_NeverAllowsTheStoreItself()
        {
            foreach (var scope in new[] { RemovalScope.CurrentUser, RemovalScope.AllUsers })
            {
                var plan = Plan(Store, scope);
                Assert.IsFalse(plan.IsAllowed);
                Assert.AreEqual(BlockReason.StoreApp, plan.Reason);
            }
        }

        [TestMethod]
        public void Plan_StoreNameWinsOverSignatureAndCase()
        {
            var package = Pkg("microsoft.windowsstore", PackageSignature.Store);

            Assert.AreEqual(BlockReason.StoreApp, RemovalPlanner.GetFixedBlock(package));
        }

        [TestMethod]
        public void Plan_BlocksSystemSignedPackages()
        {
            var package = Pkg("Contoso.InboxApp", PackageSignature.System);

            Assert.AreEqual(BlockReason.SystemSigned, RemovalPlanner.GetFixedBlock(package));
        }

        [TestMethod]
        [DataRow("Microsoft.DesktopAppInstaller")]
        [DataRow("Microsoft.VCLibs.140.00.UWPDesktop")]
        [DataRow("Microsoft.VCLibs.140.00")]
        [DataRow("Microsoft.UI.Xaml.2.8")]
        [DataRow("Microsoft.NET.Native.Runtime.2.2")]
        [DataRow("Microsoft.WindowsAppRuntime.1.5")]
        [DataRow("MicrosoftWindows.Client.CBS")]
        [DataRow("Microsoft.Windows.ShellExperienceHost")]
        [DataRow("windows.immersivecontrolpanel")]
        [DataRow("MICROSOFT.VCLIBS.140.00")]
        public void GetFixedBlock_BlocksKnownNonRemovablePackages(string name)
        {
            Assert.AreEqual(BlockReason.KnownNonRemovable, RemovalPlanner.GetFixedBlock(Pkg(name)));
        }

        [TestMethod]
        [DataRow("Microsoft.VCLibsExtra")]
        [DataRow("Contoso.Microsoft.VCLibs.140")]
        [DataRow("Microsoft.DesktopAppInstallerPlus")]
        [DataRow("Microsoft.WindowsCalculator")]
        [DataRow("")]
        public void GetFixedBlock_DoesNotBlockSimilarNames(string name)
        {
            Assert.AreEqual(BlockReason.None, RemovalPlanner.GetFixedBlock(Pkg(name)));
        }

        [TestMethod]
        public void Plan_BlocksAPackageThatOthersDependOn()
        {
            var plan = Plan(Runtime, RemovalScope.AllUsers);

            Assert.AreEqual(BlockReason.HasDependents, plan.Reason);
            CollectionAssert.AreEqual(new[] { Notes }, plan.Dependents.ToList());
        }

        [TestMethod]
        public void Plan_AllowsAFrameworkNobodyDependsOn()
        {
            var packages = Fixture.Packages.Where(p => p.FullName != Notes).ToList();

            var plan = RemovalPlanner.Plan(Runtime, RemovalScope.AllUsers, packages, UserOne);

            Assert.IsTrue(plan.IsAllowed);
            Assert.AreEqual(0, plan.Dependents.Count);
        }

        [TestMethod]
        public void Plan_DependencyOnADifferentVersionDoesNotBlock()
        {
            var packages = Fixture.Packages.Select(p => p.FullName == Notes
                ? p with { DependsOn = ["Contoso.Runtime_0.9.0.0_x64__8wekyb3d8bbwe"] }
                : p).ToList();

            var plan = RemovalPlanner.Plan(Runtime, RemovalScope.AllUsers, packages, UserOne);

            Assert.IsTrue(plan.IsAllowed);
        }

        [TestMethod]
        public void Plan_BlocksCurrentUserRemovalOfAPackageTheUserDoesNotHave()
        {
            var plan = Plan(OldNotes, RemovalScope.CurrentUser);

            Assert.AreEqual(BlockReason.NotInstalledForUser, plan.Reason);
        }

        [TestMethod]
        public void Plan_AllowsAllUsersRemovalOfAStagedOnlyPackage()
        {
            var plan = Plan(OldNotes, RemovalScope.AllUsers);

            Assert.IsTrue(plan.IsAllowed);
            Assert.AreEqual("S-1-5-18", plan.AffectedUsers.Single().Sid);
        }

        [TestMethod]
        public void Plan_AllowsCurrentUserRemovalWhenUsersAreUnknown()
        {
            var packages = new[] { Fixture.Get(Notes) with { Users = [] } };

            var plan = RemovalPlanner.Plan(Notes, RemovalScope.CurrentUser, packages, UserTwo);

            Assert.IsTrue(plan.IsAllowed);
        }

        [TestMethod]
        public void Plan_IgnoresStagedRegistrationOfTheCurrentUser()
        {
            var package = Fixture.Get(Notes) with { Users = [new PackageUser(UserOne, "Staged")] };

            var plan = RemovalPlanner.Plan(Notes, RemovalScope.CurrentUser, [package], UserOne);

            Assert.AreEqual(BlockReason.NotInstalledForUser, plan.Reason);
        }

        [TestMethod]
        public void Plan_FixedBlockWinsOverNotInstalledForUser()
        {
            var plan = Plan(Store, RemovalScope.CurrentUser, UserTwo);

            Assert.AreEqual(BlockReason.StoreApp, plan.Reason);
        }

        [TestMethod]
        [DataRow(PackageKind.Framework)]
        [DataRow(PackageKind.Resource)]
        [DataRow(PackageKind.Optional)]
        public void Plan_BlocksComponentsWhenSomeDependenciesAreUnknown(PackageKind kind)
        {
            var component = Pkg("Contoso.Component") with { Kind = kind };
            var unreadable = Pkg("Contoso.Unreadable") with { DependenciesKnown = false };

            var plan = RemovalPlanner.Plan(component.FullName, RemovalScope.AllUsers, [component, unreadable], null);

            Assert.AreEqual(BlockReason.DependenciesUnknown, plan.Reason);
        }

        [TestMethod]
        public void Plan_BlocksComponentsWhenPackagesWereDropped()
        {
            var component = Pkg("Contoso.Component") with { Kind = PackageKind.Framework };

            var plan = RemovalPlanner.Plan(component.FullName, RemovalScope.AllUsers, [component], null, droppedPackages: 1);

            Assert.AreEqual(BlockReason.DependenciesUnknown, plan.Reason);
        }

        [TestMethod]
        public void Plan_BlocksAComponentWhoseOwnDependenciesAreUnknown()
        {
            var component = Pkg("Contoso.Component") with { Kind = PackageKind.Framework, DependenciesKnown = false };

            var plan = RemovalPlanner.Plan(component.FullName, RemovalScope.AllUsers, [component], null);

            Assert.AreEqual(BlockReason.DependenciesUnknown, plan.Reason);
        }

        [TestMethod]
        public void Plan_BlocksMainPackagesForUnknownDependenciesOrDroppedPackages()
        {
            var main = Pkg("Contoso.App");
            var unreadable = Pkg("Contoso.Unreadable") with { DependenciesKnown = false };

            Assert.AreEqual(BlockReason.DependenciesUnknown,
                RemovalPlanner.Plan(main.FullName, RemovalScope.AllUsers, [main, unreadable], null).Reason);
            Assert.AreEqual(BlockReason.DependenciesUnknown,
                RemovalPlanner.Plan(main.FullName, RemovalScope.AllUsers, [main], null, droppedPackages: 2).Reason);
        }

        [TestMethod]
        public void Plan_BlocksAllUsersRemovalWhenOtherUsersWereNotListed()
        {
            var plan = RemovalPlanner.Plan(Notes, RemovalScope.AllUsers, Fixture.Packages, UserOne, allUsersListed: false);

            Assert.AreEqual(BlockReason.OtherUsersNotListed, plan.Reason);
        }

        [TestMethod]
        public void Plan_AllowsCurrentUserRemovalWhenOtherUsersWereNotListed()
        {
            var plan = RemovalPlanner.Plan(Notes, RemovalScope.CurrentUser, Fixture.Packages, UserOne, allUsersListed: false);

            Assert.IsTrue(plan.IsAllowed);
        }

        [TestMethod]
        public void Plan_ReportsUnknownPackage()
        {
            var plan = Plan("Missing_1.0.0.0_x64__abc");

            Assert.AreEqual(BlockReason.NotFound, plan.Reason);
            Assert.IsNull(plan.Package);
        }

        [TestMethod]
        public void Plan_MatchesFullNameIgnoringCase()
        {
            Assert.IsTrue(Plan(Notes.ToUpperInvariant()).IsAllowed);
        }

        [TestMethod]
        public void RemovalCodes_ClassifyKnownCodes()
        {
            Assert.AreEqual(RemovalResult.Succeeded, RemovalCodes.Classify(0));
            Assert.AreEqual(RemovalResult.Blocked, RemovalCodes.Classify(unchecked((int)0x80073CFA)));
            Assert.AreEqual(RemovalResult.InUse, RemovalCodes.Classify(unchecked((int)0x80073D02)));
            Assert.AreEqual(RemovalResult.TimedOut, RemovalCodes.Classify(1460));
            Assert.AreEqual(RemovalResult.Failed, RemovalCodes.Classify(unchecked((int)0x80070005)));
        }

        [TestMethod]
        public void RemovalCodes_EveryBlockReasonHasAnExitCode()
        {
            var codes = new[] { BlockReason.StoreApp, BlockReason.SystemSigned, BlockReason.KnownNonRemovable,
                    BlockReason.HasDependents, BlockReason.NotInstalledForUser, BlockReason.NotFound,
                    BlockReason.DependenciesUnknown, BlockReason.OtherUsersNotListed }
                .Select(RemovalCodes.FromBlockReason).ToList();

            Assert.IsTrue(codes.All(c => c != 0));
            Assert.AreEqual(RemovalCodes.Protected, RemovalCodes.FromBlockReason(BlockReason.StoreApp));
            Assert.AreEqual(RemovalCodes.HasDependents, RemovalCodes.FromBlockReason(BlockReason.HasDependents));
        }
    }
}
