/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Recognizes the uninstall command that winget registers for the packages it installs itself,
    ///     for example: winget uninstall --product-code Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe
    /// </summary>
    public static class WingetUninstallString
    {
        private const string ProductCodeSwitch = "--product-code";
        private static readonly char[] ShellCharacters = { '&', '|', '<', '>', '^', '%', ';', '(', ')', '`' };

        /// <summary>
        ///     True if the whole command is exactly "winget uninstall --product-code &lt;code&gt;".
        ///     A command that only mentions winget, or that carries more arguments, is not matched.
        /// </summary>
        public static bool TryGetProductCode(string command, out string productCode)
        {
            productCode = null;
            if (string.IsNullOrWhiteSpace(command)) return false;

            var parts = command.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4) return false;

            var exe = parts[0];
            if (!exe.Equals("winget", StringComparison.OrdinalIgnoreCase) &&
                !exe.Equals("winget.exe", StringComparison.OrdinalIgnoreCase))
                return false;
            if (!parts[1].Equals("uninstall", StringComparison.OrdinalIgnoreCase)) return false;
            if (!parts[2].Equals(ProductCodeSwitch, StringComparison.OrdinalIgnoreCase)) return false;

            var code = parts[3].Trim('"');
            if (code.Length == 0 || code.IndexOfAny(ShellCharacters) >= 0 || code.Contains('"')) return false;

            productCode = code;
            return true;
        }
    }
}
