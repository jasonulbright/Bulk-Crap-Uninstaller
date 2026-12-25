using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UniversalUninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     A file system in memory for the delete of the folder delete helper. The paths never exist on a disk,
    ///     and every call can be made to fail.
    /// </summary>
    internal sealed class FakeDeleteFileSystem : IDeleteFileSystem
    {
        public const int SharingViolation = unchecked((int)0x80070020);
        public const int WriteProtect = unchecked((int)0x80070013);
        private const int DirNotEmpty = unchecked((int)0x80070091);

        private readonly Dictionary<string, FileAttributes> _items = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>The delete of these items throws the given error.</summary>
        public Dictionary<string, Exception> DeleteErrors { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>A change of the attributes of these items throws the given error.</summary>
        public Dictionary<string, Exception> AttributeErrors { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>The listing of these folders throws the given error.</summary>
        public Dictionary<string, Exception> ListErrors { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>The delete of these files works, but the folder keeps listing them, as for a file that is still open.</summary>
        public HashSet<string> ListedAfterDelete { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>These files are removed by something else at the moment of the delete, which then reports them as missing.</summary>
        public HashSet<string> RemovedByOthers { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<string> DeleteCalls { get; } = new();
        public int Slept { get; private set; }

        public bool Exists(string path) => _items.ContainsKey(path);
        public FileAttributes AttributesOf(string path) => _items[path];

        public FakeDeleteFileSystem AddFile(string path, FileAttributes attributes = FileAttributes.Normal)
        {
            AddParents(path);
            _items[path] = attributes & ~FileAttributes.Directory;
            return this;
        }

        public FakeDeleteFileSystem AddDirectory(string path, FileAttributes attributes = 0)
        {
            AddParents(path);
            _items[path] = attributes | FileAttributes.Directory;
            return this;
        }

        private void AddParents(string path)
        {
            for (var parent = Path.GetDirectoryName(path); !string.IsNullOrEmpty(parent); parent = Path.GetDirectoryName(parent))
            {
                if (!_items.ContainsKey(parent))
                    _items[parent] = FileAttributes.Directory;
            }
        }

        public IReadOnlyList<string> GetEntries(string directory)
        {
            if (ListErrors.TryGetValue(directory, out var error))
                throw error;
            if (!_items.TryGetValue(directory, out var attributes) || (attributes & FileAttributes.Directory) == 0)
                throw new DirectoryNotFoundException("Could not find a part of the path '" + directory + "'.");

            return _items.Keys
                .Where(x => string.Equals(Path.GetDirectoryName(x), directory, StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public FileAttributes GetAttributes(string path)
        {
            if (!_items.TryGetValue(path, out var attributes))
                throw new FileNotFoundException("Could not find file '" + path + "'.");
            return attributes;
        }

        public void SetAttributes(string path, FileAttributes attributes)
        {
            if (AttributeErrors.TryGetValue(path, out var error))
                throw error;
            GetAttributes(path);
            _items[path] = attributes;
        }

        public void DeleteFile(string path)
        {
            DeleteCalls.Add(path);
            if (RemovedByOthers.Contains(path))
            {
                _items.Remove(path);
                throw new FileNotFoundException("Could not find file '" + path + "'.");
            }
            if (DeleteErrors.TryGetValue(path, out var error))
                throw error;
            if (!ListedAfterDelete.Contains(path))
                _items.Remove(path);
        }

        public void DeleteDirectory(string path)
        {
            DeleteCalls.Add(path);
            if (DeleteErrors.TryGetValue(path, out var error))
                throw error;

            var attributes = GetAttributes(path);
            // The delete of a link removes the link and leaves the content of its target
            if ((attributes & FileAttributes.ReparsePoint) == 0 && GetEntries(path).Count > 0)
                throw new IOException("The directory is not empty. : '" + path + "'", DirNotEmpty);
            _items.Remove(path);
        }

        public void Sleep(int milliseconds) => Slept += milliseconds;
    }
}
