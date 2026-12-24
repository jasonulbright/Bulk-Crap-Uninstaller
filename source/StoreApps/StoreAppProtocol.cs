using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StoreApps
{
    /// <summary>
    /// Failure reported by the helper. <see cref="HResult"/> is the Windows error code in the form 0xXXXXXXXX
    /// if one is known.
    /// </summary>
    public sealed record ProtocolError(string HResult, string Text, string Kind);

    /// <summary>
    /// Everything the helper wrote to its output.
    /// </summary>
    public sealed class ProtocolOutput
    {
        public List<PackageRecord> Packages { get; } = [];
        public ProtocolError Error { get; set; }
        public RemovalOutcome Outcome { get; set; }
        public RemovalPlan Plan { get; set; }

        /// <summary>Lines that could not be understood.</summary>
        public int SkippedLines { get; set; }
    }

    /// <summary>
    /// Helper output format: one JSON object per line, each with exactly one of the properties
    /// "package", "error", "plan" or "outcome". Strings are escaped, so a value never spans lines.
    /// </summary>
    public static class StoreAppProtocol
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };

        private sealed class Line
        {
            public PackageRecord Package { get; set; }
            public ProtocolError Error { get; set; }
            public RemovalOutcome Outcome { get; set; }
            public RemovalPlan Plan { get; set; }
        }

        public static string WritePackage(PackageRecord package) =>
            JsonSerializer.Serialize(new Line { Package = package }, Options);

        public static string WriteError(ProtocolError error) =>
            JsonSerializer.Serialize(new Line { Error = error }, Options);

        public static string WritePlan(RemovalPlan plan) =>
            JsonSerializer.Serialize(new Line { Plan = plan }, Options);

        public static string WriteOutcome(RemovalOutcome outcome) =>
            JsonSerializer.Serialize(new Line { Outcome = outcome }, Options);

        /// <summary>
        /// True if the output is in this format. The older helper output starts with a field name instead.
        /// </summary>
        public static bool IsProtocolOutput(string output)
        {
            if (string.IsNullOrWhiteSpace(output)) return false;
            return output.AsSpan().TrimStart().StartsWith("{");
        }

        public static ProtocolOutput Read(string output)
        {
            var result = new ProtocolOutput();
            if (string.IsNullOrEmpty(output)) return result;

            foreach (var rawLine in output.Split('\n'))
            {
                var text = rawLine.Trim();
                if (text.Length == 0) continue;

                Line line;
                try
                {
                    line = JsonSerializer.Deserialize<Line>(text, Options);
                }
                catch (JsonException)
                {
                    result.SkippedLines++;
                    continue;
                }

                if (line?.Package != null) result.Packages.Add(line.Package);
                else if (line?.Error != null) result.Error = line.Error;
                else if (line?.Outcome != null) result.Outcome = line.Outcome;
                else if (line?.Plan != null) result.Plan = line.Plan;
                else result.SkippedLines++;
            }

            return result;
        }

        /// <summary>
        /// Format an error code as 0xXXXXXXXX.
        /// </summary>
        public static string FormatHResult(int hresult) =>
            "0x" + unchecked((uint)hresult).ToString("X8", CultureInfo.InvariantCulture);
    }
}
