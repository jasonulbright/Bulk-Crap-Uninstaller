using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Keeps the settings in one JSON file. A file that is missing, damaged or not readable gives the default
    ///     settings. The file holds no command and no path that the program runs.
    /// </summary>
    public sealed class JsonSettingsStore : ISettingsStore
    {
        public const string FolderName = "BCU-Avalonia";
        public const string FileName = "settings.json";

        /// <summary>A settings file is a few hundred bytes. A larger file is not a settings file.</summary>
        internal const long MaximumFileLength = 64 * 1024;

        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly string _path;

        public JsonSettingsStore() : this(DefaultPath)
        {
        }

        public JsonSettingsStore(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A file path is needed.", nameof(path));
            _path = path;
        }

        /// <summary>The settings file below the local application data folder of the user.</summary>
        public static string DefaultPath =>
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), FolderName, FileName);

        public string Path => _path;

        public AppSettings Load()
        {
            try
            {
                var file = new FileInfo(_path);
                if (!file.Exists || file.Length > MaximumFileLength) return new AppSettings();

                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path), Options);
                return settings == null ? new AppSettings() : settings.Sanitized();
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                return new AppSettings();
            }
        }

        public bool Save(AppSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            var temporary = _path + ".tmp";
            try
            {
                var folder = System.IO.Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

                // The file is replaced in one step, so that a write that is cut off leaves the old file
                File.WriteAllText(temporary, JsonSerializer.Serialize(settings.Sanitized(), Options));
                File.Move(temporary, _path, true);
                return true;
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                try
                {
                    File.Delete(temporary);
                }
                catch (Exception cleanup) when (IsExpected(cleanup))
                {
                    // The temporary file stays. The next save writes it again.
                }
                return false;
            }
        }

        private static bool IsExpected(Exception ex)
        {
            return ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException
                or ArgumentException or System.Security.SecurityException;
        }
    }
}
