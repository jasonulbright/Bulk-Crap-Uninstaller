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
            // The value is rounded to the digits that show before it is compared, so that a size just under the next
            // unit does not show as "1000 KB" or "1000.0 MB".
            var kb = bytes / 1024d;
            var shownKb = System.Math.Max(1, System.Math.Round(kb, System.MidpointRounding.AwayFromZero));
            if (shownKb < 1000) return string.Format(culture, Strings.Size_KB, shownKb.ToString("0", culture));
            var mb = kb / 1024d;
            var shownMb = System.Math.Round(mb, 1, System.MidpointRounding.AwayFromZero);
            if (shownMb < 1000) return string.Format(culture, Strings.Size_MB, shownMb.ToString("0.0", culture));
            return string.Format(culture, Strings.Size_GB, System.Math.Round(mb / 1024d, 2, System.MidpointRounding.AwayFromZero).ToString("0.00", culture));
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
