using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>One column of the program list as the window lays it out.</summary>
    /// <param name="Key">The name of a <see cref="Models.ListColumn" />, or <see cref="ColumnLayout.CheckKey" /> or <see cref="ColumnLayout.FillKey" />.</param>
    /// <param name="Width">The width of the column. A column that does not show has the width 0.</param>
    /// <param name="IsVisible">False for a column that the window is too narrow for, and for the check boxes when they are off.</param>
    public sealed record ColumnTrack(string Key, GridLength Width, double MinWidth, double MaxWidth, bool IsVisible);

    /// <summary>
    ///     The columns of the program list from left to right. The column names and each row use the same layout,
    ///     so a name is always above the cells of its column.
    /// </summary>
    public sealed class ColumnLayout : IEquatable<ColumnLayout>
    {
        public const string CheckKey = "Check";
        public const string FillKey = "Fill";

        public ColumnLayout(IReadOnlyList<ColumnTrack> tracks)
        {
            Tracks = tracks ?? throw new ArgumentNullException(nameof(tracks));
        }

        public IReadOnlyList<ColumnTrack> Tracks { get; }

        public int IndexOf(string key)
        {
            for (var i = 0; i < Tracks.Count; i++)
            {
                if (string.Equals(Tracks[i].Key, key, StringComparison.Ordinal)) return i;
            }
            return -1;
        }

        /// <summary>True when the layout has the column and shows it.</summary>
        public bool Shows(string key)
        {
            var index = IndexOf(key);
            return index >= 0 && Tracks[index].IsVisible;
        }

        public bool Equals(ColumnLayout? other) => other != null && Tracks.SequenceEqual(other.Tracks);

        public override bool Equals(object? obj) => Equals(obj as ColumnLayout);

        public override int GetHashCode() => Tracks.Count;
    }

    /// <summary>
    ///     A grid whose columns come from a <see cref="ColumnLayout" />. Each child names its column with
    ///     <see cref="KeyProperty" />. The grid puts the child in that column, and hides the child when the layout
    ///     does not show the column. A child without a key is left as it is.
    /// </summary>
    public class ColumnGrid : Grid
    {
        public static readonly StyledProperty<ColumnLayout?> LayoutProperty =
            AvaloniaProperty.Register<ColumnGrid, ColumnLayout?>(nameof(Layout));

        public static readonly AttachedProperty<string?> KeyProperty =
            AvaloniaProperty.RegisterAttached<ColumnGrid, Control, string?>("Key");

        public ColumnLayout? Layout
        {
            get => GetValue(LayoutProperty);
            set => SetValue(LayoutProperty, value);
        }

        public static string? GetKey(Control control) => control.GetValue(KeyProperty);

        public static void SetKey(Control control, string? value) => control.SetValue(KeyProperty, value);

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == LayoutProperty) ApplyLayout();
        }

        private void ApplyLayout()
        {
            var layout = Layout;
            if (layout == null) return;

            var definitions = new ColumnDefinitions();
            foreach (var track in layout.Tracks)
            {
                var definition = new ColumnDefinition { Width = track.Width };
                if (track.MinWidth > 0) definition.MinWidth = track.MinWidth;
                if (!double.IsInfinity(track.MaxWidth) && track.MaxWidth > 0) definition.MaxWidth = track.MaxWidth;
                definitions.Add(definition);
            }
            ColumnDefinitions = definitions;

            foreach (var child in Children)
            {
                var key = GetKey(child);
                if (string.IsNullOrEmpty(key)) continue;

                var index = layout.IndexOf(key);
                var shows = index >= 0 && layout.Tracks[index].IsVisible;
                if (index >= 0) SetColumn(child, index);
                child.IsVisible = shows;
            }
        }
    }
}
