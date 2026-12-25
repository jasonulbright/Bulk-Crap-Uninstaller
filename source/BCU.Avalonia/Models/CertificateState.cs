namespace BCU.AvaloniaUI.Models
{
    /// <summary>
    ///     The state that the certificate column and the quick filters show for an application.
    /// </summary>
    public enum CertificateState
    {
        /// <summary>No certificate was found for the uninstaller.</summary>
        NoCertificate = 0,
        Verified,
        Unverified,
        /// <summary>The application is on the drive but not in any list of installed applications.</summary>
        Unregistered,
        StoreApp,
        /// <summary>The certificate could not be read or verified, so its state is not known.</summary>
        CheckFailed
    }
}
