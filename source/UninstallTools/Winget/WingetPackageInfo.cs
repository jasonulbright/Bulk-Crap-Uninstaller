using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     One installed package as reported by the winget helper. This file is compiled into both the helper
    ///     and the main application, so it must only depend on the base class library.
    /// </summary>
    public sealed class WingetPackageInfo
    {
        /// <summary>
        ///     Identifier of the installed item, for example ARP\Machine\X64\Git_is1.
        /// </summary>
        public string LocalId { get; set; }

        /// <summary>
        ///     Package id in a winget source, for example Git.Git. Null if no source matches the installed item.
        /// </summary>
        public string Id { get; set; }

        public string Name { get; set; }
        public string Version { get; set; }

        /// <summary>
        ///     Product codes of the installed item. For add/remove programs entries this is the registry key name in lower case.
        /// </summary>
        public string[] ProductCodes { get; set; } = [];

        /// <summary>
        ///     "machine" or "user". Empty if winget did not say.
        /// </summary>
        public string Scope { get; set; }

        public string InstallLocation { get; set; }

        /// <summary>
        ///     For example exe, msi, msix, portable.
        /// </summary>
        public string InstallerType { get; set; }

        /// <summary>
        ///     Name of the winget source that has the package, for example winget. Null if no source matches.
        /// </summary>
        public string Source { get; set; }

        /// <summary>
        ///     Newest version in the source. Null if unknown.
        /// </summary>
        public string AvailableVersion { get; set; }

        public bool UpdateAvailable { get; set; }
    }

    /// <summary>
    ///     JSON line protocol between the winget helper and the application. Every line is one JSON object with
    ///     a "type" of "package" or "error".
    /// </summary>
    public static class WingetHelperProtocol
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private sealed class Line
        {
            public string Type { get; set; }
            public WingetPackageInfo Package { get; set; }
            public string Code { get; set; }
            public string Message { get; set; }
        }

        public static void WritePackage(TextWriter writer, WingetPackageInfo package)
        {
            writer.WriteLine(JsonSerializer.Serialize(new Line { Type = "package", Package = package }, Options));
        }

        public static void WriteError(TextWriter writer, string code, string message)
        {
            writer.WriteLine(JsonSerializer.Serialize(new Line { Type = "error", Code = code, Message = message }, Options));
        }

        /// <summary>
        ///     Read helper output. Lines that are not valid protocol lines are ignored.
        /// </summary>
        /// <param name="output">Whole output of the helper.</param>
        /// <param name="errors">Error lines reported by the helper, as "code: message".</param>
        public static List<WingetPackageInfo> Parse(string output, out List<string> errors)
        {
            var packages = new List<WingetPackageInfo>();
            errors = [];
            if (string.IsNullOrWhiteSpace(output)) return packages;

            foreach (var rawLine in output.Split('\r', '\n'))
            {
                var text = rawLine.Trim().TrimStart('\uFEFF');
                if (!text.StartsWith('{')) continue;

                Line line;
                try
                {
                    line = JsonSerializer.Deserialize<Line>(text, Options);
                }
                catch (JsonException)
                {
                    continue;
                }

                if (line == null) continue;
                if (string.Equals(line.Type, "package", StringComparison.Ordinal) && line.Package != null)
                {
                    line.Package.ProductCodes ??= [];
                    packages.Add(line.Package);
                }
                else if (string.Equals(line.Type, "error", StringComparison.Ordinal))
                {
                    errors.Add((line.Code ?? "") + ": " + (line.Message ?? ""));
                }
            }
            return packages;
        }
    }
}
