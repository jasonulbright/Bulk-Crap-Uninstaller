using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class WorkflowInjectionTests
    {
        [TestMethod]
        public void WorkflowEventExpressions_AreOnlyUsedAsYamlValues()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, ".github", "workflows")))
                dir = dir.Parent;
            Assert.IsNotNull(dir, "workflow directory not found");

            // Event data such as a tag name is attacker-controlled text. Inside a script line it is
            // pasted into the shell, so it must be passed through an env: value instead.
            var allowed = new Regex(@"^\s*(-\s+)?[\w-]+:\s*.*\$\{\{\s*github\.event\.[^}]*\}\}[^\r\n]*$");
            var offenders = Directory.GetFiles(Path.Combine(dir!.FullName, ".github", "workflows"))
                .Where(f => f.EndsWith(".yml") || f.EndsWith(".yaml"))
                .SelectMany(f => File.ReadAllLines(f).Select((l, i) => (f, l, i)))
                .Where(x => x.l.Contains("${{ github.event.") && !allowed.IsMatch(x.l)
                            || Regex.IsMatch(x.l, @"(echo|printf|run:).*\$\{\{\s*github\.event\."))
                .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}: {x.l.Trim()}")
                .ToList();

            Assert.AreEqual(0, offenders.Count, string.Join(Environment.NewLine, offenders));
        }
    }
}
