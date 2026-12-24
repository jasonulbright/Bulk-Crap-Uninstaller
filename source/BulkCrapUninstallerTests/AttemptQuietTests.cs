using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Klocman.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Junk;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class AttemptQuietTests
    {
        public static string Throwing { get { throw new COMException("shell folder unavailable"); } }
        public static string Fine => "ok";

        [TestMethod]
        public void Attempt_DoesNotWriteToStandardError()
        {
            var original = Console.Error;
            var captured = new StringWriter();
            Console.SetError(captured);
            try
            {
                var result = new[] { 1, 0, 2 }.Attempt(x => 10 / x).ToList();
                CollectionAssert.AreEqual(new[] { 10, 5 }, result);
            }
            finally
            {
                Console.SetError(original);
            }

            Assert.AreEqual(string.Empty, captured.ToString());
        }

        [TestMethod]
        public void Attempt_ReportsFailureToTrace()
        {
            var listener = new StringWriterTraceListener();
            Trace.Listeners.Add(listener);
            try
            {
                new[] { 0 }.Attempt(x => 1 / x).ToList();
            }
            finally
            {
                Trace.Listeners.Remove(listener);
            }

            StringAssert.Contains(listener.Text.ToString(), "Attempt failed, skipping");
        }

        [TestMethod]
        public void KnownFolderPath_UnavailableShellFolderIsSkippedQuietly()
        {
            var original = Console.Error;
            var captured = new StringWriter();
            Console.SetError(captured);
            string path;
            try
            {
                path = JunkManager.TryGetKnownFolderPath(typeof(AttemptQuietTests).GetProperty(nameof(Throwing)));
            }
            finally
            {
                Console.SetError(original);
            }

            Assert.IsNull(path);
            Assert.AreEqual(string.Empty, captured.ToString());
        }

        private sealed class StringWriterTraceListener : TraceListener
        {
            public readonly System.Text.StringBuilder Text = new();
            public override void Write(string message) => Text.Append(message);
            public override void WriteLine(string message) => Text.AppendLine(message);
        }
    }
}
