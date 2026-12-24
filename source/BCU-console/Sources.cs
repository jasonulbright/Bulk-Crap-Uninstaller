using System;
using System.Collections.Generic;
using System.Linq;

namespace BCU_console
{
    /// <summary>Which scanners look for applications.</summary>
    internal sealed class SourceSelection
    {
        public static readonly string[] Names =
            { "registry", "drives", "predefined", "steam", "store", "oculus", "features", "updates", "chocolatey", "scoop" };

        public bool Registry { get; set; }
        public bool Drives { get; set; }
        public bool Predefined { get; set; }
        public bool Steam { get; set; }
        public bool Store { get; set; }
        public bool Oculus { get; set; }
        public bool Features { get; set; }
        public bool Updates { get; set; }
        public bool Chocolatey { get; set; }
        public bool Scoop { get; set; }

        /// <summary>What the console scanned before this option existed: everything except Windows updates.</summary>
        public static SourceSelection Default() => new()
        {
            Registry = true, Drives = true, Predefined = true, Steam = true, Store = true, Oculus = true,
            Features = true, Updates = false, Chocolatey = true, Scoop = true
        };

        public static SourceSelection All()
        {
            var result = Default();
            result.Updates = true;
            return result;
        }

        /// <summary>
        ///     "registry,steam" scans exactly those sources. "all" and "default" are also accepted, alone.
        /// </summary>
        public static bool TryParse(string text, out SourceSelection selection, out string error)
        {
            selection = null;
            error = null;
            var parts = (text ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                error = "--sources needs at least one source name";
                return false;
            }

            if (parts.Length == 1 && parts[0].Equals("default", StringComparison.OrdinalIgnoreCase))
            {
                selection = Default();
                return true;
            }
            if (parts.Length == 1 && parts[0].Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                selection = All();
                return true;
            }

            var result = new SourceSelection();
            foreach (var part in parts)
            {
                switch (part.ToLowerInvariant())
                {
                    case "registry": result.Registry = true; break;
                    case "drives": result.Drives = true; break;
                    case "predefined": result.Predefined = true; break;
                    case "steam": result.Steam = true; break;
                    case "store": result.Store = true; break;
                    case "oculus": result.Oculus = true; break;
                    case "features": result.Features = true; break;
                    case "updates": result.Updates = true; break;
                    case "chocolatey": result.Chocolatey = true; break;
                    case "scoop": result.Scoop = true; break;
                    default:
                        error = $"Unknown source \"{part}\" in --sources. Valid sources are: {string.Join(", ", Names)}, all, default";
                        return false;
                }
            }
            selection = result;
            return true;
        }

        public IReadOnlyList<string> Enabled() => new[]
        {
            Registry ? "registry" : null, Drives ? "drives" : null, Predefined ? "predefined" : null,
            Steam ? "steam" : null, Store ? "store" : null, Oculus ? "oculus" : null,
            Features ? "features" : null, Updates ? "updates" : null, Chocolatey ? "chocolatey" : null,
            Scoop ? "scoop" : null
        }.Where(x => x != null).ToList();
    }
}
