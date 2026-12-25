using System.Globalization;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.ViewModels
{
    public static class DisplayFormat
    {
        public static string Size(long bytes)
        {
            if (bytes <= 0) return Strings.Value_Empty;

            var culture = CultureInfo.CurrentCulture;
            var kb = bytes / 1024d;
            if (kb < 1000) return string.Format(culture, Strings.Size_KB, System.Math.Max(1, System.Math.Round(kb)).ToString("0", culture));
            var mb = kb / 1024d;
            if (mb < 1000) return string.Format(culture, Strings.Size_MB, mb.ToString("0.0", culture));
            return string.Format(culture, Strings.Size_GB, (mb / 1024d).ToString("0.00", culture));
        }

        public static string CertificateName(CertificateState state)
        {
            switch (state)
            {
                case CertificateState.Verified: return Strings.Certificate_Verified;
                case CertificateState.Unverified: return Strings.Certificate_Unverified;
                case CertificateState.Unregistered: return Strings.Certificate_Unregistered;
                case CertificateState.StoreApp: return Strings.Certificate_StoreApp;
                case CertificateState.CheckFailed: return Strings.Certificate_CheckFailed;
                default: return Strings.Certificate_NoCertificate;
            }
        }
    }
}
