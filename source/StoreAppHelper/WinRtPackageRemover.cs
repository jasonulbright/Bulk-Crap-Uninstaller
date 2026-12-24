using System;
using System.Threading;
using StoreApps;
using Windows.Foundation;
using Windows.Management.Deployment;

namespace StoreAppHelper
{
    /// <summary>
    /// Removes packages through the Windows deployment service.
    /// </summary>
    internal sealed class WinRtPackageRemover : IPackageRemover
    {
        public RemovalOutcome Remove(string fullName, RemovalScope scope, TimeSpan timeout)
        {
            var options = scope == RemovalScope.AllUsers ? RemovalOptions.RemoveForAllUsers : RemovalOptions.None;
            return Wait(() => new PackageManager().RemovePackageAsync(fullName, options), timeout);
        }

        public RemovalOutcome Deprovision(string familyName, TimeSpan timeout)
        {
            return Wait(() => new PackageManager().DeprovisionPackageForAllUsersAsync(familyName), timeout);
        }

        private static RemovalOutcome Wait(Func<IAsyncOperationWithProgress<DeploymentResult, DeploymentProgress>> start,
            TimeSpan timeout)
        {
            try
            {
                // Anything above int.MaxValue ms makes WaitOne throw after the removal already started
                if (timeout.TotalMilliseconds > int.MaxValue)
                    timeout = TimeSpan.FromMilliseconds(int.MaxValue);

                var operation = start();
                using var completed = new ManualResetEvent(false);
                operation.Completed += (_, _) => completed.Set();

                // The deployment cannot be canceled, so after a timeout it may still finish
                if (!completed.WaitOne(timeout))
                    return new RemovalOutcome(RemovalResult.TimedOut, RemovalCodes.TimedOut,
                        "The operation did not finish in time and may still complete.");

                switch (operation.Status)
                {
                    case AsyncStatus.Completed:
                        return new RemovalOutcome(RemovalResult.Succeeded);

                    case AsyncStatus.Canceled:
                        return new RemovalOutcome(RemovalResult.Canceled);

                    default:
                        var hresult = operation.ErrorCode?.HResult ?? 0;
                        string text = null;
                        try
                        {
                            var result = operation.GetResults();
                            text = result.ErrorText;
                            if (result.ExtendedErrorCode != null && result.ExtendedErrorCode.HResult != 0)
                                hresult = result.ExtendedErrorCode.HResult;
                        }
                        catch (Exception ex) when (ex is SystemException)
                        {
                            // The error text is optional, the error code from the operation is enough
                            text ??= ex.Message;
                            if (hresult == 0) hresult = ex.HResult;
                        }

                        if (hresult == 0) hresult = unchecked((int)0x80004005);
                        return new RemovalOutcome(RemovalCodes.Classify(hresult), hresult, text);
                }
            }
            catch (Exception ex) when (ex is SystemException)
            {
                var result = RemovalCodes.Classify(ex.HResult);
                return new RemovalOutcome(result == RemovalResult.Succeeded ? RemovalResult.Failed : result, ex.HResult, ex.Message);
            }
        }
    }
}
