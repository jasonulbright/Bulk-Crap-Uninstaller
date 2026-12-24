using System;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ActiveRuntimeProtectionTests
    {
        private static readonly Version Runtime = new(8, 0, 34, 0);

        [TestMethod]
        [DataRow("Microsoft .NET Runtime - 8.0.34 (x64)")]
        [DataRow("Microsoft Windows Desktop Runtime - 8.0.34 (x64)")]
        [DataRow("Microsoft .NET Host - 8.0.34 (x64)")]
        [DataRow("Microsoft .NET Host FX Resolver - 8.0.34 (x64)")]
        [DataRow("microsoft .net runtime - 8.0.34 (X64)")]
        [DataRow("  Microsoft .NET Runtime - 8.0.34 (x64)  ")]
        public void IsActiveRuntimeName_MatchingRuntime_IsProtected(string name)
        {
            Assert.IsTrue(ActiveRuntimeProtection.IsActiveRuntimeName(name, Runtime, Architecture.X64));
        }

        [TestMethod]
        [DataRow("Microsoft .NET Runtime - 8.0.33 (x64)")]
        [DataRow("Microsoft .NET Runtime - 9.0.1 (x64)")]
        [DataRow("Microsoft .NET Runtime - 8.0.34 (x86)")]
        [DataRow("Microsoft .NET Runtime - 8.0.34 (arm64)")]
        [DataRow("Microsoft ASP.NET Core Runtime - 8.0.34 (x64)")]
        [DataRow("Microsoft .NET SDK 8.0.34 (x64)")]
        [DataRow("Microsoft .NET Runtime - 8.0.340 (x64)")]
        [DataRow("Microsoft .NET Runtime - 8.0.34")]
        [DataRow("Notepad++ (64-bit x64)")]
        [DataRow("")]
        [DataRow(null)]
        public void IsActiveRuntimeName_OtherEntries_AreNotProtected(string name)
        {
            Assert.IsFalse(ActiveRuntimeProtection.IsActiveRuntimeName(name, Runtime, Architecture.X64));
        }

        [TestMethod]
        public void IsActiveRuntimeName_Arm64Process_MatchesArm64Entries()
        {
            Assert.IsTrue(ActiveRuntimeProtection.IsActiveRuntimeName("Microsoft .NET Runtime - 8.0.34 (arm64)", Runtime, Architecture.Arm64));
            Assert.IsFalse(ActiveRuntimeProtection.IsActiveRuntimeName("Microsoft .NET Runtime - 8.0.34 (x64)", Runtime, Architecture.Arm64));
        }

        [TestMethod]
        [DataRow(@"C:\Program Files\dotnet\shared\Microsoft.NETCore.App\8.0.34\", true)]
        [DataRow(@"c:\program files (x86)\dotnet\shared\microsoft.netcore.app\8.0.34\", true)]
        [DataRow(@"D:\Tools\BCU\", false)]
        [DataRow(@"D:\Tools\BCU\win-x64\", false)]
        [DataRow(null, false)]
        public void IsFrameworkDependent_DetectsSharedInstallation(string runtimeDirectory, bool expected)
        {
            Assert.AreEqual(expected, ActiveRuntimeProtection.IsFrameworkDependent(runtimeDirectory));
        }

        [TestMethod]
        public void MarkProtectedEntries_OnlyMarksActiveRuntime()
        {
            var active = new ApplicationUninstallerEntry { DisplayName = "Microsoft Windows Desktop Runtime - 8.0.34 (x64)" };
            var otherVersion = new ApplicationUninstallerEntry { DisplayName = "Microsoft Windows Desktop Runtime - 6.0.36 (x64)" };
            var unrelated = new ApplicationUninstallerEntry { DisplayName = "7-Zip 23.01" };

            ActiveRuntimeProtection.MarkProtectedEntries(new[] { active, otherVersion, unrelated }, Runtime, Architecture.X64);

            Assert.IsTrue(active.IsProtected);
            Assert.IsFalse(otherVersion.IsProtected);
            Assert.IsFalse(unrelated.IsProtected);
        }
    }
}
