using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Themes
{
    /// <summary>
    ///     The size of the application icon in the rows of the list. Small is the base value of DesignTokens.axaml. Another size is
    ///     a resource dictionary that comes after the base files in the resources of the application and replaces the key
    ///     RowIconSize (Themes/IconSize). The rows take the key with DynamicResource, so a change shows at once and needs no
    ///     restart.
    /// </summary>
    public static class AppIconSize
    {
        private const string Root = "avares://BCU.Avalonia/Themes/IconSize/";

        private static readonly Dictionary<Application, IResourceProvider> Current = new();
        private static readonly Dictionary<Application, IconSizeLevel> Levels = new();

        /// <summary>The size in device independent pixels of a level at the density of any level.</summary>
        public static double SizeOf(IconSizeLevel level)
        {
            return level switch
            {
                IconSizeLevel.Medium => 32,
                IconSizeLevel.Large => 40,
                _ => 24
            };
        }

        /// <summary>The file of a level. Null for Small, which has the value of the base file.</summary>
        public static string? FileOf(IconSizeLevel level)
        {
            return level switch
            {
                IconSizeLevel.Medium => "Medium.axaml",
                IconSizeLevel.Large => "Large.axaml",
                _ => null
            };
        }

        /// <summary>Puts the size on the application. The same size again changes nothing.</summary>
        public static void Apply(Application app, IconSizeLevel level)
        {
            if (!(app.Resources is ResourceDictionary resources)) return;

            if (Levels.TryGetValue(app, out var applied) && applied == level) return;
            Levels[app] = level;

            var merged = resources.MergedDictionaries;
            if (Current.TryGetValue(app, out var old))
            {
                merged.Remove(old);
                Current.Remove(app);
            }

            var file = FileOf(level);
            if (file == null) return;

            var include = new ResourceInclude(new Uri(Root)) { Source = new Uri(Root + file) };
            var dictionary = include.Loaded;
            merged.Add(dictionary);
            Current[app] = dictionary;
        }
    }
}
