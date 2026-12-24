using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace UninstallTools.Winget
{
    public enum WingetScope
    {
        User,
        Machine
    }

    public sealed class WingetUninstallOptions
    {
        /// <summary>
        ///     Exact product code, as registered by winget for portable packages. Used instead of the id when set.
        /// </summary>
        public string ProductCode { get; set; }

        /// <summary>
        ///     Exact package id, for example Publisher.Package.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        ///     Name of the source to search, for example winget. Empty means all sources, except for winget
        ///     community packages found by product code, where the winget source is used.
        /// </summary>
        public string Source { get; set; }

        /// <summary>
        ///     Only match packages installed in this scope.
        /// </summary>
        public WingetScope? Scope { get; set; }

        /// <summary>
        ///     Ask the package's uninstaller to run without a user interface.
        /// </summary>
        public bool Silent { get; set; }

        /// <summary>
        ///     Delete all files in the package folder. Only meaningful for portable packages.
        /// </summary>
        public bool Purge { get; set; }

        /// <summary>
        ///     Add --accept-source-agreements. Must only be set when the user has turned this on in the settings.
        /// </summary>
        public bool AcceptSourceAgreements { get; set; }

        /// <summary>
        ///     Where winget should write its log. Empty means winget decides.
        /// </summary>
        public string LogPath { get; set; }
    }

    public static class WingetUninstallCommand
    {
        private const string CommunitySourceSuffix = "_Microsoft.Winget.Source_8wekyb3d8bbwe";

        /// <summary>
        ///     Build the winget arguments for one uninstall. Every run is non-interactive. The package is always chosen
        ///     by its exact product code or exact id, so that winget can not pick a different package.
        /// </summary>
        /// <exception cref="ArgumentException">Neither or both of product code and id are set, or a value is not usable.</exception>
        public static IReadOnlyList<string> Build(WingetUninstallOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));

            var hasCode = !string.IsNullOrEmpty(options.ProductCode);
            var hasId = !string.IsNullOrEmpty(options.Id);
            if (hasCode == hasId)
                throw new ArgumentException("Exactly one of the product code and the id is required.", nameof(options));

            var args = new List<string> { "uninstall" };

            string source = options.Source;
            if (hasCode)
            {
                ValidateValue(options.ProductCode, nameof(options.ProductCode));
                args.Add("--product-code");
                args.Add(options.ProductCode);

                if (string.IsNullOrEmpty(source) &&
                    options.ProductCode.EndsWith(CommunitySourceSuffix, StringComparison.OrdinalIgnoreCase))
                    source = "winget";
            }
            else
            {
                ValidateValue(options.Id, nameof(options.Id));
                args.Add("--id");
                args.Add(options.Id);
                args.Add("--exact");
            }

            if (!string.IsNullOrEmpty(source))
            {
                ValidateValue(source, nameof(options.Source));
                args.Add("--source");
                args.Add(source);
            }

            if (options.Scope != null)
            {
                args.Add("--scope");
                args.Add(options.Scope == WingetScope.User ? "user" : "machine");
            }

            if (options.Silent) args.Add("--silent");
            if (options.Purge) args.Add("--purge");

            args.Add("--disable-interactivity");

            if (options.AcceptSourceAgreements) args.Add("--accept-source-agreements");

            if (!string.IsNullOrEmpty(options.LogPath))
            {
                args.Add("--log");
                args.Add(options.LogPath);
            }

            return args;
        }

        private static void ValidateValue(string value, string name)
        {
            if (value.StartsWith("-", StringComparison.Ordinal) || value.Any(c => char.IsControl(c) || c == '"'))
                throw new ArgumentException("The value can not be used as a winget argument.", name);
        }

        /// <summary>
        ///     Join arguments into a command line, quoting the ones that contain spaces or quotation marks.
        /// </summary>
        public static string ToCommandLine(IEnumerable<string> args)
        {
            var result = new StringBuilder();
            foreach (var arg in args)
            {
                if (result.Length > 0) result.Append(' ');
                if (arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '"' }) < 0)
                {
                    result.Append(arg);
                    continue;
                }

                result.Append('"');
                var backslashes = 0;
                foreach (var c in arg)
                {
                    if (c == '\\')
                    {
                        backslashes++;
                        continue;
                    }

                    if (c == '"')
                        result.Append('\\', backslashes * 2 + 1).Append('"');
                    else
                        result.Append('\\', backslashes).Append(c);
                    backslashes = 0;
                }
                result.Append('\\', backslashes * 2).Append('"');
            }
            return result.ToString();
        }
    }
}
