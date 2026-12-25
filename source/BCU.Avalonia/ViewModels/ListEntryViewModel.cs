namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     One line of the program list: a group header or an application.
    /// </summary>
    public abstract class ListEntryViewModel : ObservableObject
    {
        /// <summary>False for a group header, which takes no focus and no selection.</summary>
        public abstract bool IsSelectable { get; }

        /// <summary>Text that a screen reader says for the line.</summary>
        public abstract string AccessibleName { get; }
    }

    public sealed class GroupHeaderViewModel : ListEntryViewModel
    {
        public GroupHeaderViewModel(string title)
        {
            Title = title;
        }

        public string Title { get; }

        public override bool IsSelectable => false;

        public override string AccessibleName => Title;
    }
}
