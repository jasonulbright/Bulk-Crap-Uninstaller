using System.Collections.Generic;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     The slider of the density setting. A screen reader reads the name of the level ("Compact", "Standard",
    ///     "Comfortable") as the value text, not only the number of the step. The text comes from
    ///     <see cref="ValueText" />, which the window binds to the name of the level.
    /// </summary>
    public sealed class DensitySlider : Slider
    {
        public static readonly Avalonia.StyledProperty<string?> ValueTextProperty =
            Avalonia.AvaloniaProperty.Register<DensitySlider, string?>(nameof(ValueText));

        /// <summary>The name of the level that the slider is on, in the language of the window.</summary>
        public string? ValueText
        {
            get => GetValue(ValueTextProperty);
            set => SetValue(ValueTextProperty, value);
        }

        /// <summary>
        ///     The parts of the template (the two track buttons and the thumb) are for the pointer. A screen reader gets
        ///     the slider itself, so the parts are left out of the accessible tree, as the buttons of a scroll bar are.
        /// </summary>
        protected override void OnApplyTemplate(Avalonia.Controls.Primitives.TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            foreach (var name in new[] { "PART_DecreaseButton", "PART_IncreaseButton", "thumb", "SliderThumb" })
                if (e.NameScope.Find<Control>(name) is { } part)
                    AutomationProperties.SetAccessibilityView(part, AccessibilityView.Raw);
        }

        /// <summary>The slider has the style and the template of a slider.</summary>
        protected override System.Type StyleKeyOverride => typeof(Slider);

        protected override Avalonia.Automation.Peers.AutomationPeer OnCreateAutomationPeer()
        {
            return new DensitySliderPeer(this);
        }

        private sealed class DensitySliderPeer : RangeBaseAutomationPeer, IValueProvider
        {
            private readonly DensitySlider _owner;

            public DensitySliderPeer(DensitySlider owner) : base(owner)
            {
                _owner = owner;
            }

            string? IValueProvider.Value => _owner.ValueText;

            bool IValueProvider.IsReadOnly => !_owner.IsEnabled;

            void IValueProvider.SetValue(string? value)
            {
                // The value text is the name of a level. Only the slider position changes it.
            }
        }
    }
}
