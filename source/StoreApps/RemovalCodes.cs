namespace StoreApps
{
    /// <summary>
    /// Error codes that the helper returns as its exit code and that BCU turns into text.
    /// </summary>
    public static class RemovalCodes
    {
        /// <summary>ERROR_REMOVE_FAILED: Windows protects the package.</summary>
        public const int Protected = unchecked((int)0x80073CFA);

        /// <summary>ERROR_PACKAGES_IN_USE: the app is running.</summary>
        public const int InUse = unchecked((int)0x80073D02);

        /// <summary>Win32 ERROR_TIMEOUT. The removal may still finish after the helper stopped waiting.</summary>
        public const int TimedOut = 1460;

        // Application defined codes (bit 29 set) for refusals that come from the planner, not from Windows.
        public const int HasDependents = unchecked((int)0xE0534001);
        public const int NotInstalledForUser = unchecked((int)0xE0534002);
        public const int NotFound = unchecked((int)0xE0534003);
        public const int DependenciesUnknown = unchecked((int)0xE0534005);
        public const int OtherUsersNotListed = unchecked((int)0xE0534006);

        /// <summary>The package was removed, but Windows could not be told to stop installing it for new users.</summary>
        public const int DeprovisionFailed = unchecked((int)0xE0534004);

        /// <summary>
        /// Sort an error code from the deployment service.
        /// </summary>
        public static RemovalResult Classify(int hresult)
        {
            return hresult switch
            {
                0 => RemovalResult.Succeeded,
                Protected => RemovalResult.Blocked,
                InUse => RemovalResult.InUse,
                TimedOut => RemovalResult.TimedOut,
                _ => RemovalResult.Failed
            };
        }

        public static int FromBlockReason(BlockReason reason)
        {
            return reason switch
            {
                BlockReason.None => 0,
                BlockReason.HasDependents => HasDependents,
                BlockReason.NotInstalledForUser => NotInstalledForUser,
                BlockReason.NotFound => NotFound,
                BlockReason.DependenciesUnknown => DependenciesUnknown,
                BlockReason.OtherUsersNotListed => OtherUsersNotListed,
                _ => Protected
            };
        }
    }
}
