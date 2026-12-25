using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using Klocman.IO;

namespace UniversalUninstaller
{
    /// <summary>The file system calls of the delete, so that a test can make any of them fail without touching a real file.</summary>
    internal interface IDeleteFileSystem
    {
        /// <summary>The full paths of the files and folders directly in a folder.</summary>
        IReadOnlyList<string> GetEntries(string directory);

        FileAttributes GetAttributes(string path);
        void SetAttributes(string path, FileAttributes attributes);
        void DeleteFile(string path);

        /// <summary>Delete an empty folder, or a link to a folder without its target.</summary>
        void DeleteDirectory(string path);

        void Sleep(int milliseconds);
    }

    internal sealed class PhysicalDeleteFileSystem : IDeleteFileSystem
    {
        public IReadOnlyList<string> GetEntries(string directory) => Directory.GetFileSystemEntries(directory);
        public FileAttributes GetAttributes(string path) => File.GetAttributes(path);
        public void SetAttributes(string path, FileAttributes attributes) => File.SetAttributes(path, attributes);
        public void DeleteFile(string path) => File.Delete(path);
        public void DeleteDirectory(string path) => Directory.Delete(path, false);
        public void Sleep(int milliseconds) => Thread.Sleep(milliseconds);
    }

    /// <summary>
    ///     Deletes files and folders with their content. An item that cannot be deleted does not stop the run:
    ///     the other items are still deleted, and every item that is left is returned with the reason.
    /// </summary>
    internal sealed class DeleteEngine
    {
        // The delete of a file returns before the file is gone from its folder
        internal const int EmptyWaitStep = 100;
        internal const int EmptyWaitLimit = 5000;

        private const int ErrorFileNotFound = 2;
        private const int ErrorPathNotFound = 3;
        private const int ErrorAccessDenied = 5;
        private const int ErrorWriteProtect = 19;
        private const int ErrorSharingViolation = 32;
        private const int ErrorLockViolation = 33;
        private const int ErrorDirNotEmpty = 145;
        private const int ErrorUserMappedFile = 1224;

        private readonly IDeleteFileSystem _fileSystem;
        private readonly List<DeleteFailure> _failures = new();

        public DeleteEngine(IDeleteFileSystem fileSystem)
        {
            _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        }

        /// <summary>Delete the items. The result lists every item that is still there, in the order of the run.</summary>
        public IReadOnlyList<DeleteFailure> Delete(IEnumerable<string> paths)
        {
            if (paths == null) throw new ArgumentNullException(nameof(paths));

            _failures.Clear();
            foreach (var path in paths)
                DeleteItem(path);
            return _failures.ToList();
        }

        /// <returns>True if the item is gone.</returns>
        private bool DeleteItem(string path)
        {
            var readOnly = false;
            try
            {
                var attributes = _fileSystem.GetAttributes(path);

                if ((attributes & FileAttributes.ReadOnly) != 0)
                {
                    // The delete of a read-only item fails with access denied
                    try
                    {
                        _fileSystem.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
                    }
                    catch (Exception ex) when (IsFileSystemError(ex))
                    {
                        readOnly = true;
                    }
                }

                if ((attributes & FileAttributes.Directory) == 0)
                {
                    _fileSystem.DeleteFile(path);
                    return true;
                }

                // A junction or a symbolic link is removed as a link. Its target is not part of the folder.
                if ((attributes & FileAttributes.ReparsePoint) == 0)
                {
                    var contentGone = true;
                    foreach (var entry in _fileSystem.GetEntries(path))
                        contentGone &= DeleteItem(entry);

                    // The folder stays because of its content, which is already in the list
                    if (!contentGone)
                        return false;

                    WaitUntilEmpty(path);
                }

                _fileSystem.DeleteDirectory(path);
                return true;
            }
            catch (Exception ex) when (IsFileSystemError(ex))
            {
                var reason = Classify(ex, readOnly);
                if (reason == DeleteFailureReason.NotFound && IsGone(path))
                    return true;

                _failures.Add(new DeleteFailure(path, reason, ex.Message));
                return false;
            }
        }

        private void WaitUntilEmpty(string directory)
        {
            for (var waited = 0; waited < EmptyWaitLimit; waited += EmptyWaitStep)
            {
                if (_fileSystem.GetEntries(directory).Count == 0)
                    return;
                _fileSystem.Sleep(EmptyWaitStep);
            }
        }

        /// <summary>
        ///     An item that another program removed during the run is not a failure. An item that its folder still
        ///     lists is one, for example a name that ends with a dot or a space.
        /// </summary>
        private bool IsGone(string path)
        {
            var parent = Path.GetDirectoryName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrEmpty(parent))
                return false;

            var name = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            try
            {
                return !_fileSystem.GetEntries(parent).Any(x => string.Equals(
                    x.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), name, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex) when (IsFileSystemError(ex))
            {
                return Classify(ex, false) == DeleteFailureReason.NotFound;
            }
        }

        private static bool IsFileSystemError(Exception ex) =>
            ex is IOException or UnauthorizedAccessException or SecurityException or NotSupportedException or ArgumentException;

        internal static DeleteFailureReason Classify(Exception ex, bool readOnly)
        {
            if (ex is FileNotFoundException or DirectoryNotFoundException)
                return DeleteFailureReason.NotFound;

            // The low word of an HRESULT that wraps a system error is the system error
            var code = (ex.HResult & unchecked((int)0xFFFF0000)) == unchecked((int)0x80070000) ? ex.HResult & 0xFFFF : 0;
            switch (code)
            {
                case ErrorFileNotFound:
                case ErrorPathNotFound:
                    return DeleteFailureReason.NotFound;
                case ErrorWriteProtect:
                    return DeleteFailureReason.ReadOnly;
                case ErrorSharingViolation:
                case ErrorLockViolation:
                case ErrorUserMappedFile:
                case ErrorDirNotEmpty:
                    return DeleteFailureReason.InUse;
                case ErrorAccessDenied:
                    return readOnly ? DeleteFailureReason.ReadOnly : DeleteFailureReason.AccessDenied;
            }

            if (ex is UnauthorizedAccessException or SecurityException)
                return readOnly ? DeleteFailureReason.ReadOnly : DeleteFailureReason.AccessDenied;

            return DeleteFailureReason.Other;
        }
    }
}
