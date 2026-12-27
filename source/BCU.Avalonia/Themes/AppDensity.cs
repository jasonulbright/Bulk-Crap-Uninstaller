using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Themes
{
    /// <summary>
    ///     The density level of the window. The Standard level is the stock values of Metrics.axaml and
    ///     DesignTokens.axaml. Another level is a resource dictionary that comes after them in the resources of the
    ///     application and replaces the keys that change (Themes/Density). Each view takes these keys with
    ///     DynamicResource, so a change shows at once and needs no restart.
    /// </summary>
    public static class AppDensity
    {
        private const string Root = "avares://BCU.Avalonia/Themes/Density/";

        private static readonly Dictionary<Application, IResourceProvider> Current = new();
        private static readonly Dictionary<Application, DensityLevel> Levels = new();

        /// <summary>The file of a level. Null for Standard, which has the values of the base files.</summary>
        public static string? FileOf(DensityLevel level)
        {
            return level switch
            {
                DensityLevel.Compact => "Compact.axaml",
                DensityLevel.Comfortable => "Comfortable.axaml",
                _ => null
            };
        }

        /// <summary>Puts the level on the application. The same level again changes nothing.</summary>
        public static void Apply(Application app, DensityLevel level)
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
            // The text size file is the last of the resources: it fixes the name line of a row for the size of the text
            AppTextSize.KeepLast(app);
        }
    }
}
