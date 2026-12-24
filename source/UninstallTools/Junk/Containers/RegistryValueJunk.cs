/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Klocman.Extensions;
using Klocman.Tools;
using Microsoft.Win32;

namespace UninstallTools.Junk.Containers
{
    public class RegistryValueJunk : RegistryKeyJunk
    {
        public RegistryValueJunk(string containingKeyPath, string valueName, ApplicationUninstallerEntry application,
            IJunkCreator source) : base(containingKeyPath, application, source)
        {
            ValueName = valueName;
        }

        public string ValueName { get; }

        /// <summary>
        /// If not null, overrides ValueName in GetDisplayName
        /// </summary>
        public string DisplayValueName { get; set; }

        public override void Backup(string backupDirectory)
        {
            using var key = OpenRegKey();

            var valueKind = key.GetValueKind(ValueName);
            switch (valueKind)
            {
                case RegistryValueKind.ExpandString:
                case RegistryValueKind.String:
                    var targetValue = key.GetStringSafe(ValueName);
                    var dir = CreateBackupDirectory(backupDirectory);
                    var fileName = PathTools.SanitizeFileName(string.Concat(FullRegKeyPath, " - ", ValueName)
                                                                    .TrimStart('\\').Replace('.', '_')) + ".reg";
                    RegistryTools.ExportRegistryStringValues(Path.Combine(dir, fileName), FullRegKeyPath,
                                                             new KeyValuePair<string, string>(ValueName, targetValue));
                    break;
                case RegistryValueKind.None:
                case RegistryValueKind.Binary:
                    // "OpenWithProgids" values have the type REG_NONE and no data. Without a file they could not be restored.
                    var data = key.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as byte[];
                    var binaryDir = CreateBackupDirectory(backupDirectory);
                    var binaryFileName = PathTools.SanitizeFileName(string.Concat(FullRegKeyPath, " - ", ValueName)
                                                                    .TrimStart('\\').Replace('.', '_')) + ".reg";
                    File.WriteAllText(Path.Combine(binaryDir, binaryFileName),
                        CreateBinaryValueExport(FullRegKeyPath, ValueName, valueKind, data), System.Text.Encoding.Unicode);
                    break;
                case RegistryValueKind.MultiString:
                case RegistryValueKind.DWord:
                case RegistryValueKind.QWord:
                case RegistryValueKind.Unknown:
                default:
                    Debug.Fail($"Unsupported type {valueKind} of value {ValueName}");
                    break;
            }
        }

        /// <summary>
        /// Create the text of a .reg file that restores a REG_NONE or REG_BINARY value.
        /// </summary>
        internal static string CreateBinaryValueExport(string containingKeyPath, string valueName, RegistryValueKind valueKind, byte[] data)
        {
            if (valueKind != RegistryValueKind.None && valueKind != RegistryValueKind.Binary)
                throw new ArgumentOutOfRangeException(nameof(valueKind), valueKind, "Only REG_NONE and REG_BINARY values are supported");

            var builder = new System.Text.StringBuilder();
            builder.AppendLine("Windows Registry Editor Version 5.00");
            builder.AppendLine();
            builder.AppendLine($"[{containingKeyPath}]");
            builder.Append(string.IsNullOrEmpty(valueName)
                ? "@"
                : "\"" + valueName.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"");
            builder.Append(valueKind == RegistryValueKind.None ? "=hex(0):" : "=hex:");
            builder.AppendLine(string.Join(",", (data ?? []).Select(x => x.ToString("x2"))));
            return builder.ToString();
        }

        public override string GetDisplayName()
        {
            return base.GetDisplayName() + " => " + (DisplayValueName ?? ValueName);
        }

        public override void Delete()
        {
            using (var key = RegistryTools.OpenRegistryKey(FullRegKeyPath, true))
            {
                key?.DeleteValue(ValueName);
            }
        }
    }
}