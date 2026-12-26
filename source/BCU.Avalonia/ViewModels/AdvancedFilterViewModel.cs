using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>A way to compare the text of a condition, with the name that the user sees.</summary>
    public sealed record ComparisonOption(FilterComparison Value, string Label)
    {
        public override string ToString() => Label;
    }

    /// <summary>Include or exclude, with the name that the user sees.</summary>
    public sealed record FilterKindOption(bool Exclude, string Label)
    {
        public override string ToString() => Label;
    }

    /// <summary>One condition of a filter in the advanced filter dialog.</summary>
    public sealed class FilterConditionViewModel : ObservableObject
    {
        private readonly bool _enabled;
        private string _text;
        private FilterProperty _property;
        private ComparisonOption _comparison;
        private bool _invert;

        internal FilterConditionViewModel(FilterConditionModel model, AdvancedFilterViewModel owner, Action<FilterConditionViewModel> remove)
        {
            Properties = owner.Properties;
            Comparisons = owner.Comparisons;
            _text = model.Text;
            _property = Properties.FirstOrDefault(x => string.Equals(x.Id, model.Property, StringComparison.OrdinalIgnoreCase)) ?? Properties[0];
            _comparison = Comparisons.FirstOrDefault(x => x.Value == model.Comparison) ?? Comparisons[0];
            _invert = model.Invert;
            _enabled = model.Enabled;
            RemoveCommand = new RelayCommand(() => remove(this));
        }

        public IReadOnlyList<FilterProperty> Properties { get; }
        public IReadOnlyList<ComparisonOption> Comparisons { get; }

        /// <summary>The text that the value of the application is compared with.</summary>
        public string Text
        {
            get => _text;
            set => SetProperty(ref _text, value ?? string.Empty);
        }

        public FilterProperty Property
        {
            get => _property;
            set
            {
                // A list control sets null while its items change. The property then stays as it is.
                if (value == null || !SetProperty(ref _property, value)) return;
                OnPropertyChanged(nameof(ValueHint));
            }
        }

        public ComparisonOption Comparison
        {
            get => _comparison;
            set
            {
                if (value != null) SetProperty(ref _comparison, value);
            }
        }

        /// <summary>Turn the result around: the condition matches when the comparison does not.</summary>
        public bool Invert
        {
            get => _invert;
            set => SetProperty(ref _invert, value);
        }

        /// <summary>The values that the property can have, for example "True, False". Empty for free text.</summary>
        public string ValueHint => _property.Values == null
            ? Strings.Filter_ValueWatermark
            : string.Join(", ", _property.Values);

        public ICommand RemoveCommand { get; }

        internal FilterConditionModel ToModel() => new()
        {
            Text = _text,
            Property = _property.Id,
            Comparison = _comparison.Value,
            Invert = _invert,
            Enabled = _enabled
        };
    }

    /// <summary>One filter in the advanced filter dialog: a name, include or exclude, and its conditions.</summary>
    public sealed class FilterRuleViewModel : ObservableObject
    {
        private readonly AdvancedFilterViewModel _owner;
        private string _name;
        private FilterKindOption _kind;
        private bool _enabled;

        internal FilterRuleViewModel(FilterRuleModel model, AdvancedFilterViewModel owner, Action<FilterRuleViewModel> remove)
        {
            _owner = owner;
            _name = model.Name;
            Kinds = owner.Kinds;
            _kind = Kinds.First(x => x.Exclude == model.Exclude);
            _enabled = model.Enabled;
            Conditions = new ObservableCollection<FilterConditionViewModel>(
                model.Conditions.Select(x => new FilterConditionViewModel(x, owner, RemoveCondition)));
            AddConditionCommand = new RelayCommand(() => AddCondition());
            RemoveCommand = new RelayCommand(() => remove(this));
        }

        public IReadOnlyList<FilterKindOption> Kinds { get; }
        public ObservableCollection<FilterConditionViewModel> Conditions { get; }

        public string Name
        {
            get => _name;
            set
            {
                if (!SetProperty(ref _name, value ?? string.Empty)) return;
                OnPropertyChanged(nameof(GroupName));
            }
        }

        /// <summary>An include filter shows the applications that it matches. An exclude filter takes them out.</summary>
        public FilterKindOption Kind
        {
            get => _kind;
            set
            {
                if (value != null) SetProperty(ref _kind, value);
            }
        }

        public bool Enabled
        {
            get => _enabled;
            set => SetProperty(ref _enabled, value);
        }

        /// <summary>The name of the group of controls of the filter for a screen reader.</summary>
        public string GroupName => string.Format(CultureInfo.CurrentCulture, Strings.Filter_GroupName, _name);

        public ICommand AddConditionCommand { get; }
        public ICommand RemoveCommand { get; }

        public FilterConditionViewModel AddCondition()
        {
            var condition = new FilterConditionViewModel(new FilterConditionModel { Comparison = FilterComparison.Contains }, _owner, RemoveCondition);
            Conditions.Add(condition);
            return condition;
        }

        private void RemoveCondition(FilterConditionViewModel condition) => Conditions.Remove(condition);

        internal FilterRuleModel ToModel() => new()
        {
            Name = _name,
            Exclude = _kind.Exclude,
            Enabled = _enabled,
            Conditions = Conditions.Select(x => x.ToModel()).ToList()
        };
    }

    /// <summary>
    ///     The advanced filter dialog: the filters of an uninstall list. It opens and saves a .bcul file. The list
    ///     changes only when the user applies the filters.
    /// </summary>
    public sealed class AdvancedFilterViewModel : DialogViewModel
    {
        /// <summary>The kind of file of an uninstall list.</summary>
        public static FileKind UninstallListKind => new(Strings.Filter_FileKind, new[] { "*.bcul" });

        private readonly IListFilterService _service;
        private readonly IFilePicker? _picker;
        private readonly Action<FilterListModel?, bool> _close;
        private string _message = string.Empty;
        private bool _hasProblem;

        /// <param name="close">
        ///     Gets the filters and true when the user applies them. Gets null and true when the user removes
        ///     the filter from the list. Gets null and false when the user cancels.
        /// </param>
        /// <param name="problem">
        ///     A problem of the last test of the filters that the dialog shows when it opens, for example the names of
        ///     the filters with a regular expression that took too long. Null for none.
        /// </param>
        public AdvancedFilterViewModel(FilterListModel? current, IListFilterService service, IFilePicker? picker,
            Action<FilterListModel?, bool> close, string? problem = null)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _picker = picker;
            _close = close ?? throw new ArgumentNullException(nameof(close));

            Properties = service.Properties;
            Comparisons = new[]
            {
                new ComparisonOption(FilterComparison.Contains, Strings.Filter_Contains),
                new ComparisonOption(FilterComparison.Equals, Strings.Filter_Equals),
                new ComparisonOption(FilterComparison.Any, Strings.Filter_Any),
                new ComparisonOption(FilterComparison.StartsWith, Strings.Filter_StartsWith),
                new ComparisonOption(FilterComparison.EndsWith, Strings.Filter_EndsWith),
                new ComparisonOption(FilterComparison.Regex, Strings.Filter_Regex),
                new ComparisonOption(FilterComparison.GreaterThan, Strings.Filter_GreaterThan),
                new ComparisonOption(FilterComparison.LessThan, Strings.Filter_LessThan)
            };
            Kinds = new[]
            {
                new FilterKindOption(false, Strings.Filter_Include),
                new FilterKindOption(true, Strings.Filter_Exclude)
            };

            Rules = new ObservableCollection<FilterRuleViewModel>();
            Rules.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoRules));
            SetRules(current);
            HadFilter = current != null && current.Rules.Count > 0;

            ApplyCommand = new RelayCommand(Apply);
            CancelCommand = new RelayCommand(() => _close(null, false));
            ClearCommand = new RelayCommand(() => _close(null, true), () => HadFilter);
            AddRuleCommand = new RelayCommand(() => AddRule());
            OpenListCommand = new RelayCommand(() => _ = OpenListAsync(), () => _picker != null);
            SaveListCommand = new RelayCommand(() => _ = SaveListAsync(), () => _picker != null);
            if (!string.IsNullOrEmpty(problem)) Report(problem, true);
        }

        public IReadOnlyList<FilterProperty> Properties { get; }
        public IReadOnlyList<ComparisonOption> Comparisons { get; }
        public IReadOnlyList<FilterKindOption> Kinds { get; }
        public ObservableCollection<FilterRuleViewModel> Rules { get; }

        public bool HasNoRules => Rules.Count == 0;

        /// <summary>True when the list had an advanced filter when the dialog opened.</summary>
        public bool HadFilter { get; }

        /// <summary>The result of the last file action, or why it failed. Empty when there is none.</summary>
        public string Message
        {
            get => _message;
            private set
            {
                if (SetProperty(ref _message, value)) OnPropertyChanged(nameof(HasMessage));
            }
        }

        public bool HasMessage => _message.Length > 0;

        /// <summary>True when <see cref="Message" /> reports a failure.</summary>
        public bool HasProblem
        {
            get => _hasProblem;
            private set => SetProperty(ref _hasProblem, value);
        }

        /// <summary>Gives the list the filters of the dialog and closes the dialog. With no filter, the list has no advanced filter.</summary>
        public ICommand ApplyCommand { get; }

        public override ICommand CancelCommand { get; }

        /// <summary>Takes the advanced filter off the list and closes the dialog.</summary>
        public ICommand ClearCommand { get; }

        public ICommand AddRuleCommand { get; }
        public ICommand OpenListCommand { get; }
        public ICommand SaveListCommand { get; }

        public FilterListModel Result() => new() { Rules = Rules.Select(x => x.ToModel()).ToList() };

        public FilterRuleViewModel AddRule()
        {
            var number = Rules.Count + 1;
            var rule = new FilterRuleViewModel(new FilterRuleModel
            {
                Name = string.Format(CultureInfo.CurrentCulture, Strings.Filter_NewName, number)
            }, this, RemoveRule);
            rule.AddCondition();
            Rules.Add(rule);
            return rule;
        }

        private void RemoveRule(FilterRuleViewModel rule) => Rules.Remove(rule);

        private void SetRules(FilterListModel? list)
        {
            Rules.Clear();
            foreach (var rule in list?.Rules ?? Array.Empty<FilterRuleModel>())
                Rules.Add(new FilterRuleViewModel(rule, this, RemoveRule));
        }

        private void Apply()
        {
            var result = Result();
            _close(result.Rules.Count == 0 ? null : result, true);
        }

        /// <summary>Asks for an uninstall list file and puts its filters in the dialog.</summary>
        public async Task OpenListAsync()
        {
            if (_picker == null) return;

            string? path;
            try
            {
                path = await _picker.PickOpenFileAsync(Strings.Filter_OpenTitle, UninstallListKind);
            }
            catch (Exception ex)
            {
                Report(string.Format(CultureInfo.CurrentCulture, Strings.Filter_OpenFailed, ex.Message), true);
                return;
            }
            if (string.IsNullOrWhiteSpace(path)) return;

            // The read of the file is not on the thread of the user interface
            var service = _service;
            var (list, problem) = await Task.Run(() =>
            {
                var loaded = service.Load(path, out var reason);
                return (loaded, reason);
            });
            if (list == null)
            {
                Report(string.Format(CultureInfo.CurrentCulture, Strings.Filter_OpenFailed, problem), true);
                return;
            }

            SetRules(list);
            Report(string.Format(CultureInfo.CurrentCulture, Strings.Filter_Opened, Path.GetFileName(path), list.Rules.Count), false);
        }

        /// <summary>Asks for a file and writes the filters of the dialog to it as an uninstall list.</summary>
        public async Task SaveListAsync()
        {
            if (_picker == null) return;

            string? path;
            try
            {
                path = await _picker.PickSaveFileAsync(Strings.Filter_SaveTitle, UninstallListKind, Strings.Filter_FileName, "bcul");
            }
            catch (Exception ex)
            {
                Report(string.Format(CultureInfo.CurrentCulture, Strings.Filter_SaveFailed, ex.Message), true);
                return;
            }
            if (string.IsNullOrWhiteSpace(path)) return;

            var problem = _service.Save(path, Result());
            Report(problem == null
                ? string.Format(CultureInfo.CurrentCulture, Strings.Filter_Saved, Path.GetFileName(path))
                : string.Format(CultureInfo.CurrentCulture, Strings.Filter_SaveFailed, problem), problem != null);
        }

        private void Report(string message, bool isProblem)
        {
            HasProblem = isProblem;
            Message = message;
        }
    }
}
