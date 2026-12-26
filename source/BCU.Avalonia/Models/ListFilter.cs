using System;
using System.Collections.Generic;
using System.Linq;

namespace BCU.AvaloniaUI.Models
{
    /// <summary>
    ///     A set of filters that sets the switches of the "Show in list" pane, and for some sets one condition
    ///     more. The Windows Forms window has the same sets in its "Quick filters" menu.
    /// </summary>
    public enum QuickFilter
    {
        /// <summary>The switches as a new settings file has them.</summary>
        Default = 0,
        BasicApplications,
        SystemComponents,
        Everything,
        StartedAutomatically,
        WebBrowsers,

        /// <summary>Only the applications whose uninstaller is not valid ("View invalid" of the Windows Forms window).</summary>
        Invalid
    }

    /// <summary>The condition that a quick filter adds to the switches of the pane.</summary>
    public enum ListCondition
    {
        None = 0,
        SystemComponents,
        StartedAutomatically,
        WebBrowsers,
        Invalid
    }

    /// <summary>What a double click on a row of the list does. Enter on a row does the same.</summary>
    public enum ListDoubleClickAction
    {
        DoNothing = 0,

        /// <summary>Moves the focus to the details pane of the application.</summary>
        ShowDetails,

        /// <summary>Opens the confirmation of an uninstall. Nothing is uninstalled before the user confirms.</summary>
        Uninstall
    }

    /// <summary>How a condition of an advanced filter compares its text with a value. The values are those of the engine.</summary>
    public enum FilterComparison
    {
        Equals = 0,
        Any,
        Contains,
        StartsWith,
        EndsWith,
        Regex,
        GreaterThan,
        LessThan
    }

    /// <summary>One condition of a filter: a text, how it is compared, and the property that it is compared with.</summary>
    public sealed record FilterConditionModel
    {
        public string Text { get; init; } = string.Empty;
        public FilterComparison Comparison { get; init; } = FilterComparison.Any;

        /// <summary>The name of the property of the application. Empty for all properties.</summary>
        public string Property { get; init; } = string.Empty;

        /// <summary>Turn the result of the condition around.</summary>
        public bool Invert { get; init; }

        public bool Enabled { get; init; } = true;
    }

    /// <summary>
    ///     One filter of an uninstall list: it matches an application when each of its conditions matches. An
    ///     exclude filter takes the application out of the list.
    /// </summary>
    public sealed record FilterRuleModel
    {
        public string Name { get; init; } = string.Empty;
        public bool Exclude { get; init; }
        public bool Enabled { get; init; } = true;
        public IReadOnlyList<FilterConditionModel> Conditions { get; init; } = Array.Empty<FilterConditionModel>();

        public bool Equals(FilterRuleModel? other)
        {
            return other != null && Name == other.Name && Exclude == other.Exclude && Enabled == other.Enabled &&
                   Conditions.SequenceEqual(other.Conditions);
        }

        public override int GetHashCode() => HashCode.Combine(Name, Exclude, Enabled, Conditions.Count);
    }

    /// <summary>
    ///     An uninstall list: the filters of the advanced filtering. It is the content of a .bcul file. The list
    ///     shows an application that an include filter matches and no exclude filter matches. With only exclude
    ///     filters, it shows each application that none of them matches.
    /// </summary>
    public sealed record FilterListModel
    {
        public IReadOnlyList<FilterRuleModel> Rules { get; init; } = Array.Empty<FilterRuleModel>();

        public bool Equals(FilterListModel? other) => other != null && Rules.SequenceEqual(other.Rules);

        public override int GetHashCode() => Rules.Count;
    }

    /// <summary>The result of a test of the applications against the filters of an uninstall list.</summary>
    /// <param name="Ids">The keys (<see cref="ApplicationInfo.Id" />) of the applications that the filters show.</param>
    /// <param name="TimedOutRules">
    ///     The names of the filters with a regular expression that took too long. Such a test counts as no match.
    /// </param>
    public sealed record FilterMatchResult(IReadOnlySet<string> Ids, IReadOnlyList<string> TimedOutRules)
    {
        public static FilterMatchResult Empty { get; } = new(new HashSet<string>(StringComparer.Ordinal), Array.Empty<string>());
    }

    /// <summary>A property of an application that a condition can test.</summary>
    /// <param name="Id">The name of the property in a .bcul file. Empty for all properties.</param>
    /// <param name="Label">The name that the user sees.</param>
    /// <param name="Values">The only values that the property has, for example True and False. Null for free text.</param>
    public sealed record FilterProperty(string Id, string Label, IReadOnlyList<string>? Values)
    {
        public override string ToString() => Label;
    }
}
