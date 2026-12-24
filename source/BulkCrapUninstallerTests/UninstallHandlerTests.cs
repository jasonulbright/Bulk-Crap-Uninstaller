using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallerAutomatizer;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class UninstallHandlerTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private static bool RunWithTimeout(Func<bool> action)
        {
            var task = Task.Run(action);
            Assert.IsTrue(task.Wait(Timeout), "ProcessClientLines did not return, the read loop never ends");
            return task.Result;
        }

        [TestMethod]
        public void ProcessClientLines_ClientDisconnects_ReturnsFalseAfterDeliveringLines()
        {
            var received = new List<string>();
            using var reader = new StringReader("123\r\nABC\r\n");

            var stop = RunWithTimeout(() => UninstallHandler.ProcessClientLines(reader, line =>
            {
                received.Add(line);
                return false;
            }));

            Assert.IsFalse(stop);
            CollectionAssert.AreEqual(new[] { "123", "abc" }, received);
        }

        [TestMethod]
        public void ProcessClientLines_StopCommand_ReturnsTrueAndIgnoresRemainingLines()
        {
            var received = new List<string>();
            using var reader = new StringReader("1\r\nSTOP\r\n2\r\n");

            var stop = RunWithTimeout(() => UninstallHandler.ProcessClientLines(reader, line =>
            {
                received.Add(line);
                return line == "stop";
            }));

            Assert.IsTrue(stop);
            CollectionAssert.AreEqual(new[] { "1", "stop" }, received);
        }

        [TestMethod]
        public void ProcessClientLines_EmptyClient_ReturnsFalse()
        {
            using var reader = new StringReader(string.Empty);

            Assert.IsFalse(RunWithTimeout(() => UninstallHandler.ProcessClientLines(reader, _ => false)));
        }

        [TestMethod]
        public void ProcessClientLines_PipeClientCloses_ReturnsFalse()
        {
            var received = new List<string>();
            using var server = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.None);
            using var client = new AnonymousPipeClientStream(PipeDirection.Out, server.ClientSafePipeHandle);
            using var reader = new StreamReader(server);

            using (var writer = new StreamWriter(client) { AutoFlush = true })
            {
                writer.WriteLine("42");
            }

            var stop = RunWithTimeout(() => UninstallHandler.ProcessClientLines(reader, line =>
            {
                received.Add(line);
                return false;
            }));

            Assert.IsFalse(stop);
            CollectionAssert.AreEqual(new[] { "42" }, received);
        }
    }
}
