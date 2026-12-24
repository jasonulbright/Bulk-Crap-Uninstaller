/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;

namespace Klocman.IO
{
    public static class DirectorySizeTools
    {
        /// <summary>
        /// Sums the length of every file below <paramref name="directoryPath"/>, hidden and system files
        /// included. Directory junctions and symbolic links to directories are not followed, so a link cycle
        /// cannot loop and linked content is not counted twice. Entries that cannot be read are skipped.
        /// </summary>
        /// <exception cref="DirectoryNotFoundException">The directory does not exist.</exception>
        public static long GetDirectorySizeInBytes(string directoryPath)
        {
            var root = new DirectoryInfo(directoryPath);
            if (!root.Exists)
                throw new DirectoryNotFoundException("Could not find directory " + directoryPath);

            var options = new EnumerationOptions
            {
                AttributesToSkip = 0,
                IgnoreInaccessible = true,
                RecurseSubdirectories = false,
                ReturnSpecialDirectories = false
            };

            long total = 0;
            var pending = new Stack<DirectoryInfo>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                var current = pending.Pop();
                try
                {
                    foreach (var entry in current.EnumerateFileSystemInfos("*", options))
                    {
                        if (entry is FileInfo file)
                        {
                            try
                            {
                                total += file.Length;
                            }
                            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                            {
                                // The file vanished or is not readable, same as an inaccessible entry.
                            }
                        }
                        else if (entry is DirectoryInfo directory &&
                                 (directory.Attributes & FileAttributes.ReparsePoint) == 0)
                        {
                            pending.Push(directory);
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // The directory vanished or is not readable.
                }
            }

            return total;
        }
    }
}
