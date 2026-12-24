/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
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
                    // Reading the expanded text would lose the variables and write the value back as a plain string
                    var expandable = key.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                    var expandDir = CreateBackupDirectory(backupDirectory);
                    var expandFileName = PathTools.SanitizeFileName(string.Concat(FullRegKeyPath, " - ", ValueName)
                                                                    .TrimStart('\\').Replace('.', '_')) + ".reg";
                    File.WriteAllText(Path.Combine(expandDir, expandFileName),
                        CreateBinaryValueExport(FullRegKeyPath, ValueName, valueKind, CreateExpandStringBytes(expandable)),
                        System.Text.Encoding.Unicode);
                    break;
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
                default:
                    EnsureCanBackup(valueKind, ValueName);
                    break;
            }
        }

        /// <summary>
        /// Check if <see cref="Backup"/> writes a file for a value of this type.
        /// </summary>
        internal static bool CanBackup(RegistryValueKind valueKind)
        {
            return valueKind is RegistryValueKind.String or RegistryValueKind.ExpandString
                or RegistryValueKind.None or RegistryValueKind.Binary;
        }

        /// <summary>
        /// A value that cannot be exported must not be removed as if a backup existed, so the backup fails.
        /// </summary>
        /// <exception cref="NotSupportedException">No backup can be written for a value of this type.</exception>
        internal static void EnsureCanBackup(RegistryValueKind valueKind, string valueName)
        {
            if (!CanBackup(valueKind))
                throw new NotSupportedException($"Cannot create a backup of the registry value \"{valueName}\" because its type {valueKind} is not supported.");
        }

        /// <summary>
        /// The data of a REG_EXPAND_SZ value as stored: UTF-16LE text with a terminating NUL.
        /// </summary>
        internal static byte[] CreateExpandStringBytes(string value) =>
            System.Text.Encoding.Unicode.GetBytes((value ?? string.Empty) + "\0");

        /// <summary>
        /// Create the text of a .reg file that restores a REG_NONE, REG_BINARY or REG_EXPAND_SZ value.
        /// Pass the stored bytes for the last one, see <see cref="CreateExpandStringBytes"/>.
        /// </summary>
        internal static string CreateBinaryValueExport(string containingKeyPath, string valueName, RegistryValueKind valueKind, byte[] data)
        {
            if (valueKind != RegistryValueKind.None && valueKind != RegistryValueKind.Binary && valueKind != RegistryValueKind.ExpandString)
                throw new ArgumentOutOfRangeException(nameof(valueKind), valueKind, "Only REG_NONE, REG_BINARY and REG_EXPAND_SZ values are supported");

            var builder = new System.Text.StringBuilder();
            builder.AppendLine("Windows Registry Editor Version 5.00");
            builder.AppendLine();
            builder.AppendLine($"[{containingKeyPath}]");
            builder.Append(RegistryTools.FormatRegValueName(valueName));
            builder.Append(valueKind switch
            {
                RegistryValueKind.None => "=hex(0):",
                RegistryValueKind.ExpandString => "=hex(2):",
                _ => "=hex:"
            });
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