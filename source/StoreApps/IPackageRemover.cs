using System;

namespace StoreApps
{
    public enum RemovalScope
    {
        CurrentUser,
        AllUsers
    }

    public enum RemovalResult
    {
        Succeeded,
        /// <summary>Windows refuses to remove the package (for example an inbox app).</summary>
        Blocked,
        /// <summary>The package is in use and must be closed first.</summary>
        InUse,
        Failed,
        /// <summary>The call did not finish in time. The deployment may still complete.</summary>
        TimedOut,
        Canceled
    }

    public sealed record RemovalOutcome(RemovalResult Result, int HResult = 0, string ErrorText = null)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsSuccess => Result == RemovalResult.Succeeded;
    }

    /// <summary>
    /// Changes installed packages. The only production implementation talks to the Windows deployment
    /// service; tests use fakes and never reach it.
    /// </summary>
    public interface IPackageRemover
    {
        RemovalOutcome Remove(string fullName, RemovalScope scope, TimeSpan timeout);

        /// <summary>
        /// Stop Windows from installing the package family for new users. Does not remove existing installations.
        /// </summary>
        RemovalOutcome Deprovision(string familyName, TimeSpan timeout);
    }
}
