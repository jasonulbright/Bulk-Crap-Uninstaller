using UninstallTools.Properties;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Exit codes of winget that matter to BCU. Values are the HRESULT numbers published in the winget documentation.
    /// </summary>
    public enum WingetExitCode : uint
    {
        Success = 0,
        NoApplicationsFound = 0x8A150014,
        MultipleApplicationsFound = 0x8A150016,
        CommandRequiresAdmin = 0x8A150019,
        NoUninstallInfoFound = 0x8A15002F,
        ExecUninstallCommandFailed = 0x8A150030,
        SourceAgreementsNotAccepted = 0x8A150046,
        PortableUninstallFailed = 0x8A150057,
        MultipleUninstallFailed = 0x8A150066,
        AdminContextActionProhibited = 0x8A15007D,
        PackageInUse = 0x8A150101,
        RebootRequiredToFinish = 0x8A150109,

        /// <summary>
        ///     Any exit code that is not listed above.
        /// </summary>
        Other = 0xFFFFFFFF
    }

    public static class WingetExitCodes
    {
        /// <summary>
        ///     Convert a process exit code to a known winget code, or <see cref="WingetExitCode.Other" />.
        /// </summary>
        public static WingetExitCode Classify(int exitCode)
        {
            var value = unchecked((uint)exitCode);
            return value switch
            {
                0 => WingetExitCode.Success,
                (uint)WingetExitCode.NoApplicationsFound => WingetExitCode.NoApplicationsFound,
                (uint)WingetExitCode.MultipleApplicationsFound => WingetExitCode.MultipleApplicationsFound,
                (uint)WingetExitCode.CommandRequiresAdmin => WingetExitCode.CommandRequiresAdmin,
                (uint)WingetExitCode.NoUninstallInfoFound => WingetExitCode.NoUninstallInfoFound,
                (uint)WingetExitCode.ExecUninstallCommandFailed => WingetExitCode.ExecUninstallCommandFailed,
                (uint)WingetExitCode.SourceAgreementsNotAccepted => WingetExitCode.SourceAgreementsNotAccepted,
                (uint)WingetExitCode.PortableUninstallFailed => WingetExitCode.PortableUninstallFailed,
                (uint)WingetExitCode.MultipleUninstallFailed => WingetExitCode.MultipleUninstallFailed,
                (uint)WingetExitCode.AdminContextActionProhibited => WingetExitCode.AdminContextActionProhibited,
                (uint)WingetExitCode.PackageInUse => WingetExitCode.PackageInUse,
                (uint)WingetExitCode.RebootRequiredToFinish => WingetExitCode.RebootRequiredToFinish,
                _ => WingetExitCode.Other
            };
        }

        /// <summary>
        ///     True if the vendor uninstaller can be used instead after this result, because winget did not
        ///     start the package's own uninstaller or refused to run it.
        /// </summary>
        public static bool AllowsVendorFallback(WingetExitCode code)
        {
            switch (code)
            {
                case WingetExitCode.NoApplicationsFound:
                case WingetExitCode.NoUninstallInfoFound:
                case WingetExitCode.AdminContextActionProhibited:
                case WingetExitCode.CommandRequiresAdmin:
                case WingetExitCode.SourceAgreementsNotAccepted:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        ///     True if the uninstall worked. A result that asks for a restart is a success.
        /// </summary>
        public static bool IsSuccess(int exitCode)
        {
            var code = Classify(exitCode);
            return code == WingetExitCode.Success || code == WingetExitCode.RebootRequiredToFinish;
        }

        /// <summary>
        ///     Short description of the result for an error message, followed by the exit code in hex.
        /// </summary>
        public static string GetMessageWithCode(int exitCode)
        {
            var message = GetMessage(exitCode);
            return Classify(exitCode) == WingetExitCode.Other
                ? message
                : message + " (0x" + unchecked((uint)exitCode).ToString("X8") + ")";
        }

        /// <summary>
        ///     Short description of the result for an error message.
        /// </summary>
        public static string GetMessage(int exitCode)
        {
            switch (Classify(exitCode))
            {
                case WingetExitCode.NoApplicationsFound: return WingetStrings.Winget_Error_NoApplicationsFound;
                case WingetExitCode.MultipleApplicationsFound: return WingetStrings.Winget_Error_MultipleApplicationsFound;
                case WingetExitCode.CommandRequiresAdmin: return WingetStrings.Winget_Error_CommandRequiresAdmin;
                case WingetExitCode.NoUninstallInfoFound: return WingetStrings.Winget_Error_NoUninstallInfoFound;
                case WingetExitCode.ExecUninstallCommandFailed: return WingetStrings.Winget_Error_ExecUninstallCommandFailed;
                case WingetExitCode.SourceAgreementsNotAccepted: return WingetStrings.Winget_Error_SourceAgreementsNotAccepted;
                case WingetExitCode.PortableUninstallFailed: return WingetStrings.Winget_Error_PortableUninstallFailed;
                case WingetExitCode.MultipleUninstallFailed: return WingetStrings.Winget_Error_MultipleUninstallFailed;
                case WingetExitCode.AdminContextActionProhibited: return WingetStrings.Winget_Error_AdminContextActionProhibited;
                case WingetExitCode.PackageInUse: return WingetStrings.Winget_Error_PackageInUse;
                case WingetExitCode.RebootRequiredToFinish: return WingetStrings.Winget_Error_RebootRequired;
                default:
                    return string.Format(WingetStrings.Winget_Error_Other, "0x" + unchecked((uint)exitCode).ToString("X8"));
            }
        }
    }
}
