using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BCU.AvaloniaUI.Models
{
    /// <summary>A column of the program list. The first six are the columns that the list shows by default.</summary>
    public enum ListColumn
    {
        Name = 0,
        Publisher,
        Certificate,
        Version,
        Installed,
        Size,
        Kind,
        Architecture,
        Startup,
        InstallLocation,
        InstallSource,
        UninstallCommand,
        QuietUninstallCommand,
        RegistryKey,
        Website,
        SystemComponent,
        Integrity,
        Protected,
        ProductCode,
        CustomNote,
        SupportLink,
        UpdateLink,
        LastUsed
    }

    /// <summary>
    ///     The choice of the user for one column: shown or not, and its width. The name column has no width of
    ///     its own: it takes the free width of the list.
    /// </summary>
    public sealed record ColumnState(ListColumn Column, bool IsVisible, double Width);

    /// <summary>A shown column in the settings file, with its width.</summary>
    public sealed record ColumnSetting(ListColumn Column, double Width);

    /// <summary>
    ///     The choice of columns in the settings file: the shown columns from left to right. It holds names of
    ///     columns and numbers only, and no text of the user.
    /// </summary>
    public sealed class ColumnSettings : IEquatable<ColumnSettings>
    {
        public IReadOnlyList<ColumnSetting> Shown { get; init; } = Array.Empty<ColumnSetting>();

        public bool Equals(ColumnSettings? other)
        {
            return other != null && (Shown ?? Array.Empty<ColumnSetting>()).SequenceEqual(other.Shown ?? Array.Empty<ColumnSetting>());
        }

        public override bool Equals(object? obj) => Equals(obj as ColumnSettings);

        public override int GetHashCode() => Shown?.Count ?? 0;
    }

    /// <summary>
    ///     The columns of the program list: the default set, and the form that the settings file keeps.
    /// </summary>
    public static class ListColumns
    {
        public const double MinimumWidth = 48;
        public const double MaximumWidth = 800;

        /// <summary>The step of a width. Each width is a multiple of it, so an edge falls on a whole pixel at each display scale.</summary>
        public const double WidthStep = 4;

        private static readonly (ListColumn Column, bool IsVisible, double Width)[] DefaultSet =
        {
            (ListColumn.Name, true, 0),
            (ListColumn.Publisher, true, 160),
            (ListColumn.Certificate, true, 112),
            (ListColumn.Version, true, 96),
            (ListColumn.Installed, true, 96),
            (ListColumn.Size, true, 72),
            (ListColumn.Kind, false, 144),
            (ListColumn.Architecture, false, 104),
            (ListColumn.Startup, false, 96),
            (ListColumn.InstallLocation, false, 240),
            (ListColumn.InstallSource, false, 200),
            (ListColumn.UninstallCommand, false, 240),
            (ListColumn.QuietUninstallCommand, false, 240),
            (ListColumn.RegistryKey, false, 240),
            (ListColumn.Website, false, 200),
            (ListColumn.SupportLink, false, 200),
            (ListColumn.UpdateLink, false, 200),
            (ListColumn.LastUsed, false, 176),
            (ListColumn.SystemComponent, false, 152),
            (ListColumn.Integrity, false, 144),
            (ListColumn.Protected, false, 96),
            (ListColumn.ProductCode, false, 296),
            (ListColumn.CustomNote, false, 200)
        };

        /// <summary>Every column in the default order, with the default choice and width.</summary>
        public static IReadOnlyList<ColumnState> Defaults { get; } =
            DefaultSet.Select(x => new ColumnState(x.Column, x.IsVisible, x.Width)).ToList();

        public static double DefaultWidth(ListColumn column) => DefaultSet.First(x => x.Column == column).Width;

        /// <summary>A width in the permitted range and on the step. The name column has no width.</summary>
        public static double CleanWidth(ListColumn column, double width)
        {
            if (column == ListColumn.Name) return 0;
            if (double.IsNaN(width) || double.IsInfinity(width)) return DefaultWidth(column);

            var stepped = Math.Round(width / WidthStep, MidpointRounding.AwayFromZero) * WidthStep;
            return Math.Clamp(stepped, MinimumWidth, MaximumWidth);
        }

        /// <summary>
        ///     Every column once: the given columns in their order with clean widths, then each column that is
        ///     missing, not shown, in the default order. The name column is always shown.
        /// </summary>
        public static IReadOnlyList<ColumnState> Normalize(IEnumerable<ColumnState>? columns)
        {
            var result = new List<ColumnState>(DefaultSet.Length);
            var seen = new HashSet<ListColumn>();
            foreach (var state in columns ?? Array.Empty<ColumnState>())
            {
                if (state == null || !Enum.IsDefined(state.Column) || !seen.Add(state.Column)) continue;
                result.Add(new ColumnState(state.Column, state.IsVisible || state.Column == ListColumn.Name,
                    CleanWidth(state.Column, state.Width)));
            }

            foreach (var item in DefaultSet)
            {
                if (seen.Add(item.Column))
                    result.Add(new ColumnState(item.Column, item.Column == ListColumn.Name, item.Width));
            }
            return result;
        }

        /// <summary>
        ///     The columns for a value of the settings file. Null, or a value with no known column, gives the
        ///     default columns. A second use of a column is ignored and a width out of range is corrected.
        /// </summary>
        public static IReadOnlyList<ColumnState> FromSettings(ColumnSettings? settings)
        {
            var shown = (settings?.Shown ?? Array.Empty<ColumnSetting>())
                .Where(x => x != null && Enum.IsDefined(x.Column))
                .Select(x => new ColumnState(x.Column, true, x.Width))
                .ToList();
            return shown.Count == 0 ? Defaults : Normalize(shown);
        }

        /// <summary>The value for the settings file. Null for the default columns, so that a new default reaches a user who changed nothing.</summary>
        public static ColumnSettings? ToSettings(IReadOnlyList<ColumnState>? columns)
        {
            var normalized = Normalize(columns);
            if (normalized.SequenceEqual(Defaults)) return null;

            return new ColumnSettings
            {
                Shown = normalized.Where(x => x.IsVisible).Select(x => new ColumnSetting(x.Column, x.Width)).ToList()
            };
        }
    }
}
