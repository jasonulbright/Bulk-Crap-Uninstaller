/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;
using Klocman.Extensions;

namespace UninstallTools.Factory
{
    public class ApplicationUninstallerFactoryCache
    {
        private ApplicationUninstallerFactoryCache(string filename, Dictionary<string, ApplicationUninstallerEntry> cacheData)
        {
            Filename = filename;
            Cache = cacheData;
        }

        public ApplicationUninstallerFactoryCache(string filename) : this(filename, new Dictionary<string, ApplicationUninstallerEntry>())
        {
        }

        public ApplicationUninstallerEntry TryGetCachedItem(ApplicationUninstallerEntry notCachedEntry)
        {
            var id = notCachedEntry?.GetCacheId();

            if (!string.IsNullOrEmpty(id) && Cache.TryGetValue(id, out var matchedEntry))
                return matchedEntry;

            return null;
        }

        public void TryCacheItem(ApplicationUninstallerEntry item)
        {
            var id = item?.GetCacheId();
            if (!string.IsNullOrEmpty(id))
                Cache[id] = item;
        }

        private Dictionary<string, ApplicationUninstallerEntry> Cache { get; }

        public string Filename { get; set; }
        public bool SerializeIcons { get; set; }

        private static byte[] SerializeIcon(Icon ic)
        {
            using (var stream = new MemoryStream())
            {
                ic.Save(stream);
                return stream.ToArray();
            }
        }

        private static Icon DeserializeIcon(byte[] bytes)
        {
            using (var stream = new MemoryStream(bytes, false))
                return new Icon(stream);
        }

        public void Read()
        {
            try
            {
                List<CacheEntry> result;
                using (var reader = XmlReader.Create(Filename, new XmlReaderSettings { CheckCharacters = false }))
                    result = (List<CacheEntry>)new XmlSerializer(typeof(List<CacheEntry>)).Deserialize(reader);

                Cache.Clear();

                // Ignore entries if more than 1 have the same cache id
                foreach (var group in result
                                      .GroupBy(x => x.Entry.GetCacheId())
                                      .Where(g => g.Key != null && g.CountEquals(1)))
                {
                    var cacheEntry = group.Single();

                    if (SerializeIcons && cacheEntry.Icon != null)
                        cacheEntry.Entry.IconBitmap = DeserializeIcon(cacheEntry.Icon);

                    Cache.Add(group.Key, cacheEntry.Entry);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($@"Failed to load cache from {Filename} - {e}");
                Cache.Clear();
                File.Delete(Filename);
            }
        }

        public void Save()
        {
            var entries = Cache.Select(x => new CacheEntry(
                x.Value,
                SerializeIcons && x.Value.IconBitmap != null ? SerializeIcon(x.Value.IconBitmap) : null))
                .ToList();

            // A failed write must not leave half of a file in place of the cache
            var temporaryFilename = Filename + ".tmp";
            try
            {
                // A registry value can hold a control character. The writer stores it as a character reference
                // instead of failing, and the reader in Read accepts it.
                using (var writer = XmlWriter.Create(temporaryFilename, new XmlWriterSettings { CheckCharacters = false, Indent = true }))
                    new XmlSerializer(typeof(List<CacheEntry>)).Serialize(writer, entries);

                File.Move(temporaryFilename, Filename, true);
            }
            finally
            {
                if (File.Exists(temporaryFilename))
                    File.Delete(temporaryFilename);
            }
        }

        public class CacheEntry
        {
            public CacheEntry()
            {
            }

            public CacheEntry(ApplicationUninstallerEntry entry, byte[] icon)
            {
                Entry = entry;
                Icon = icon;
            }

            public ApplicationUninstallerEntry Entry { get; set; }
            public byte[] Icon { get; set; }
        }

        public void Delete()
        {
            Cache.Clear();

            try
            {
                File.Delete(Filename);
            }
            catch
            {
                System.Threading.Thread.Sleep(50);
                File.Delete(Filename);
            }
        }
    }
}