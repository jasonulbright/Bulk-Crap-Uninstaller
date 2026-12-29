using System;

namespace BCU.AvaloniaUI.Models
{
    public enum LeftoverSelection { Good, VeryGood, None }

    public sealed record UninstallPreferences
    {
        public bool CreateRestorePoint { get; init; }
        public bool Concurrent { get; init; }
        public int Maximum { get; init; } = 2;
        public bool OneLoud { get; init; } = true;
        public bool IntelligentSort { get; init; }
        public bool RetryQuiet { get; init; } = true;
        public bool StopStuck { get; init; } = true;
        public bool ReviewLeftovers { get; init; }
        public LeftoverSelection Selection { get; init; }
        public bool AutoClose { get; init; }

        public UninstallPreferences Sanitized() => this with
        {
            Maximum = Maximum is >= 2 and <= 8 ? Maximum : 2,
            Selection = Enum.IsDefined(Selection) ? Selection : LeftoverSelection.None
        };
    }
}
