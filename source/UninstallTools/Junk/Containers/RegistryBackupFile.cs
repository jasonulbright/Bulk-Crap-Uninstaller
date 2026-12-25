using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Klocman.Tools;

namespace UninstallTools.Junk.Containers
{
    /// <summary>
    /// Names and reserves the .reg files that hold the backup of a registry key or value.
    /// </summary>
    internal static class RegistryBackupFile
    {
        /// <summary>
        /// The readable part of the name is cut to this length, so that the file name stays far below the 255 character limit of a path segment.
        /// </summary>
        internal const int MaxReadableLength = 100;

        private const int HashLength = 12;
        private const string Extension = ".reg";

        /// <summary>
        /// Create the file name of the backup of a registry key, or of one value when <paramref name="valueName"/> is not null.
        /// The readable part alone is not unique, because different characters map to the same replacement.
        /// The hash of the full key path and value name keeps two different items apart.
        /// The same rules name the backup of another item with a path, with its own <paramref name="extension"/>.
        /// </summary>
        internal static string CreateFileName(string fullRegKeyPath, string valueName = null, string extension = Extension)
        {
            ArgumentNullException.ThrowIfNull(fullRegKeyPath);

            var keyPath = fullRegKeyPath.Trim('\\');
            var readable = valueName == null ? keyPath : string.Concat(keyPath, " - ", valueName).Replace('.', '_');
            readable = PathTools.SanitizeFileName(readable);
            if (readable.Length > MaxReadableLength)
                readable = readable.Substring(0, MaxReadableLength);

            return readable.TrimEnd(' ', '.') + "_" + CreateHash(keyPath, valueName) + extension;
        }

        /// <summary>
        /// Create an empty file for the backup and return its path. An existing file is never reused,
        /// because it can hold the backup of an item that is already deleted. A number is added to the name instead.
        /// </summary>
        internal static string Reserve(string directory, string fileName)
        {
            var baseName = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);

            for (var i = 1; ; i++)
            {
                var candidate = Path.Combine(directory, i == 1 ? fileName : $"{baseName} ({i}){extension}");
                try
                {
                    using (new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        return candidate;
                }
                catch (IOException) when (File.Exists(candidate))
                {
                    // The name is taken, try the next number
                }
            }
        }

        /// <summary>
        /// Reserve a new file in the directory and let <paramref name="write"/> fill it.
        /// The reserved file is removed when nothing was written to it.
        /// </summary>
        /// <param name="write">Receives the path of the file. Returns false if it had nothing to write.</param>
        /// <returns>The path of the backup, or null if nothing was written.</returns>
        internal static string Write(string directory, string fileName, Func<string, bool> write)
        {
            var path = Reserve(directory, fileName);
            var written = false;
            try
            {
                written = write(path);
            }
            finally
            {
                if (!written)
                    Release(path);
            }
            return written ? path : null;
        }

        /// <summary>
        /// Delete a reserved file that received no backup, so that no empty file looks like a backup.
        /// </summary>
        private static void Release(string reservedPath)
        {
            try
            {
                var info = new FileInfo(reservedPath);
                if (info.Exists && info.Length == 0)
                    info.Delete();
            }
            catch (SystemException)
            {
                // The failed backup is reported by the caller, an empty file that stays is harmless
            }
        }

        private static string CreateHash(string keyPath, string valueName)
        {
            // Registry key and value names are not case sensitive. The separator cannot be part of a name.
            var identity = keyPath.ToUpperInvariant() + (valueName == null ? string.Empty : "\0" + valueName.ToUpperInvariant());
            var hash = SHA256.HashData(Encoding.Unicode.GetBytes(identity));
            return Convert.ToHexString(hash).Substring(0, HashLength).ToLowerInvariant();
        }
    }
}
