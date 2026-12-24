using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleRegistryReferencesTests
    {
        [TestMethod]
        public void SecondUnquotedPath_InTheSameValue_IsIndexed()
        {
            var index = new RegistryReferences(new[]
            {
                @"C:\Program Files\First App\first.exe C:\Program Files\Second App\bin\second.exe"
            });

            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\First App"));
            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Second App"));
            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Second App\bin"));
        }

        [TestMethod]
        public void SecondPath_AfterAnArgument_IsIndexed()
        {
            var index = new RegistryReferences(new[]
            {
                @"C:\Program Files\Tool\tool.exe /config C:\ProgramData\Tool Data\settings.ini /x D:\Games\Tool\plugin.dll"
            });

            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Tool"));
            Assert.IsTrue(index.IsReferenced(@"C:\ProgramData\Tool Data"));
            Assert.IsTrue(index.IsReferenced(@"D:\Games\Tool"));
        }

        [TestMethod]
        public void ForwardSlashPath_IsIndexed()
        {
            var index = new RegistryReferences(new[]
            {
                "C:/Program Files/Slash App/bin/app.exe",
                "file:///D:/Games/Slash Game/save.dat",
                @"C:\Program Files\Mixed App/data\file.txt"
            });

            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Slash App"));
            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Slash App\bin"));
            Assert.IsTrue(index.IsReferenced(@"D:\Games\Slash Game"));
            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Mixed App"));
            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Mixed App\data"));
        }

        [TestMethod]
        public void ForwardSlashAndSecondPath_TogetherInOneValue()
        {
            var index = new RegistryReferences(new[] { @"C:\Program Files\One\one.exe D:/Apps/Two/two.exe" });

            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\One"));
            Assert.IsTrue(index.IsReferenced(@"D:\Apps\Two"));
        }

        [TestMethod]
        public void SplitPaths_StillMatchWholeSegmentsOnly()
        {
            var index = new RegistryReferences(new[]
            {
                @"C:\Program Files\First App\first.exe C:\Program Files\Second App\second.exe"
            });

            Assert.IsFalse(index.IsReferenced(@"C:\Program Files\First"));
            Assert.IsFalse(index.IsReferenced(@"C:\Program Files\Second"));
            Assert.IsFalse(index.IsReferenced(@"C:\Program Files\Third App"));
        }

        [TestMethod]
        public void QuotedPaths_AndEmptyValues_KeepWorking()
        {
            var index = new RegistryReferences(new[]
            {
                @"""C:\Program Files\Quoted App\app.exe"" ""D:\Other Apps\Quoted Two\two.exe"" /run",
                "", "   ", "plain text"
            });

            Assert.IsTrue(index.IsReferenced(@"C:\Program Files\Quoted App"));
            Assert.IsTrue(index.IsReferenced(@"D:\Other Apps\Quoted Two"));
        }
    }
}
