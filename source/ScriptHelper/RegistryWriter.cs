using Microsoft.Win32;

namespace ScriptHelper
{
    internal static class RegistryWriter
    {
        /// <summary>
        /// Writes values to an existing key. Returns false and writes nothing if the key does not exist.
        /// The key is opened for writing, because RegistryKey.SetValue throws on a read-only handle.
        /// </summary>
        public static bool SetValues(RegistryKey root, string subKeyPath, params (string Name, object Value, RegistryValueKind Kind)[] values)
        {
            using var key = root.OpenSubKey(subKeyPath, true);
            if (key == null) return false;

            foreach (var (name, value, kind) in values)
                key.SetValue(name, value, kind);

            return true;
        }
    }
}
