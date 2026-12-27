using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Themes
{
    /// <summary>
    ///     The text size of the window. Standard is the stock type ramp of Metrics.axaml. Larger and Largest are a
    ///     resource dictionary that comes after the base files and after the density file in the resources of the
    ///     application and replaces the keys of the type ramp (Themes/TextSize). Each view takes these keys with
    ///     DynamicResource, so a change shows at once and needs no restart. A style class on the window lets the
    ///     labels of a setting row wrap on as many lines as the text needs (see AppStyles.axaml).
    /// </summary>
    public static class AppTextSize
    {
        private const string Root = "avares://BCU.Avalonia/Themes/TextSize/";

        private static readonly Dictionary<Application, IResourceProvider> Current = new();
        private static readonly Dictionary<Application, TextSizeLevel> Levels = new();

        /// <summary>The scale of a level against the stock ramp.</summary>
        public static double ScaleOf(TextSizeLevel level)
        {
            return level switch
            {
                TextSizeLevel.Larger => 1.15,
                TextSizeLevel.Largest => 1.30,
                _ => 1
            };
        }

        /// <summary>The file of a level. Null for Standard, which has the values of the base file.</summary>
        public static string? FileOf(TextSizeLevel level)
        {
            return level switch
            {
                TextSizeLevel.Larger => "Larger.axaml",
                TextSizeLevel.Largest => "Largest.axaml",
                _ => null
            };
        }

        /// <summary>The style class that a window has for a level. Null for Standard.</summary>
        public static string? ClassOf(TextSizeLevel level)
        {
            return level switch
            {
                TextSizeLevel.Larger => "textLarger",
                TextSizeLevel.Largest => "textLargest",
                _ => null
            };
        }

        /// <summary>Puts the level on the application. The same level again changes nothing.</summary>
        public static void Apply(Application app, TextSizeLevel level)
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

        /// <summary>
        ///     Moves the dictionary of the level to the end of the resources, so that it wins over a density file that
        ///     was added later. The density calls this after it changed its own dictionary.
        /// </summary>
        public static void KeepLast(Application app)
        {
            if (!(app.Resources is ResourceDictionary resources)) return;
            if (!Current.TryGetValue(app, out var dictionary)) return;

            var merged = resources.MergedDictionaries;
            if (merged.Count > 0 && ReferenceEquals(merged[merged.Count - 1], dictionary)) return;
            merged.Remove(dictionary);
            merged.Add(dictionary);
        }
    }
}
