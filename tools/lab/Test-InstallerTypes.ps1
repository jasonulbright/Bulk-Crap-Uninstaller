# .SYNOPSIS
# Proves on a disposable test VM that BCU-console uninstalls real software
# of each installer type.
#
# .DESCRIPTION
# For each case the script installs one package with winget, asks for one
# installer type, runs a BCU-console dry run and then a real quiet uninstall
# with leftover removal, and verifies the result: the uninstall key and the
# install folder are gone, and every program that was registered before the
# install is still registered.
#
# The script installs and uninstalls real software. It refuses to run unless
# -ConfirmDisposableVm is passed, the computer is a virtual machine and the
# session is elevated. Never run it on a developer PC.
#
# A case that fails does not stop the other cases.
#
# .PARAMETER BcuPath
# The folder that holds BCU-console.exe and its helper programs.
#
# .PARAMETER Cases
# The Ids of the cases to run, or 'all' (default). The case table is in
# InstallerTypeLab.Helpers.ps1.
#
# .PARAMETER ConfirmDisposableVm
# Confirms that the computer is a disposable test VM. Without this switch the
# script changes nothing and exits with 2.
#
# .PARAMETER ReportPath
# The path of the JSON report. The default is
# bcu-installer-type-report.json in the temp folder.
#
# .PARAMETER AllowPhysicalMachine
# Allows a run on a computer that is not a virtual machine. Use it only for a
# disposable physical test computer.
#
# .PARAMETER WingetPath
# The winget command. The default is 'winget'.
#
# .PARAMETER SettleSeconds
# How long the verification waits for an uninstaller that finishes its work
# after its process exits. The default is 60.
#
# .EXAMPLE
# .\Test-InstallerTypes.ps1 -BcuPath C:\bcu -ConfirmDisposableVm
#
# # Runs every case, prints a table and writes the JSON report.
#
# .EXAMPLE
# .\Test-InstallerTypes.ps1 -BcuPath C:\bcu -Cases vlc-nsis, greenshot-inno -ConfirmDisposableVm -ReportPath C:\lab\report.json
#
# # Runs two cases and writes the report to C:\lab\report.json.
#
# .INPUTS
# None. You can't pipe objects to this script.
#
# .OUTPUTS
# None. The script prints a table to the console and writes the JSON report.
# The report holds one object for each case, with Case, WingetId,
# InstallerType, BcuName, InstallExit, DryRunExit, DryRunMatches, RealExit,
# Verified, Leftovers, Info, RebootRequested, RebootEntries, RebootInfo,
# Seconds, Status and Reason. Status is 'Passed', 'Failed', 'Skipped' or 'Aborted'.
#
# The exit code is 0 when no case failed or was aborted, 1 when a case failed
# or was aborted, and 2 when the script refused to run.
#
# .NOTES
# Works on Windows PowerShell 5.1 and PowerShell 7. Windows only.
#
# This script does not support positional parameters.
#
# Version: 1.0.20261224.2
[CmdletBinding(PositionalBinding = $false)]
[OutputType([void])]
param (
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$BcuPath,

    [ValidateNotNullOrEmpty()]
    [string[]]$Cases = @('all'),

    [switch]$ConfirmDisposableVm,

    [string]$ReportPath = '',

    [switch]$AllowPhysicalMachine,

    [ValidateNotNullOrEmpty()]
    [string]$WingetPath = 'winget',

    [ValidateRange(0, 3600)]
    [int]$SettleSeconds = 60
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path -Path $PSScriptRoot -ChildPath 'InstallerTypeLab.Helpers.ps1')


function Invoke-LabProcess {
    # .SYNOPSIS
    # Runs a program and captures its exit code and its output.
    #
    # .DESCRIPTION
    # Standard output is captured with Out-String. The pipeline is never cut
    # short: a closed pipe makes BCU-console exit with -1. Standard error goes
    # to a temporary file so that it does not mix into a JSON document.
    #
    # .PARAMETER FilePath
    # The program to run.
    #
    # .PARAMETER ArgumentList
    # The arguments of the program.
    #
    # .EXAMPLE
    # $objRun = Invoke-LabProcess -FilePath 'C:\bcu\BCU-console.exe' -ArgumentList @('help')
    #
    # # $objRun.ExitCode is 0 and $objRun.Output holds the help text.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] An object with ExitCode ([int]), Output ([string]) and
    # ErrorOutput ([string]).
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.0.20261224.0
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([pscustomobject])]
    param (
        [Parameter(Mandatory = $true)]
        [string]$FilePath,

        [string[]]$ArgumentList = @()
    )

    # Windows PowerShell 5.1 turns a line on standard error into a terminating
    # error when the preference is Stop. The exit code decides, not the stream.
    $ErrorActionPreference = 'Continue'
    $strErrorFile = [System.IO.Path]::GetTempFileName()
    $strOutput = ''
    $strErrorOutput = ''
    $intExitCode = -1
    try {
        $strOutput = (& $FilePath @ArgumentList 2>$strErrorFile | Out-String)
        $intExitCode = $LASTEXITCODE
        $strErrorOutput = [System.IO.File]::ReadAllText($strErrorFile)
    } finally {
        Remove-Item -LiteralPath $strErrorFile -Force -ErrorAction SilentlyContinue
    }

    return [pscustomobject]@{
        ExitCode = [int]$intExitCode
        Output = [string]$strOutput
        ErrorOutput = [string]$strErrorOutput
    }
}


function Get-PendingRebootState {
    # .SYNOPSIS
    # Reads the pending-restart state of the computer.
    #
    # .DESCRIPTION
    # Reads the servicing flag, the Windows Update flag and the pending file
    # rename entries from the registry. The function only reads.
    #
    # .EXAMPLE
    # $objState = Get-PendingRebootState
    #
    # # $objState.CbsRebootPending is $false on a computer that needs no
    # # restart.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] An object with CbsRebootPending ([bool]),
    # WindowsUpdateRebootRequired ([bool]) and PendingFileRenameEntries
    # ([string[]], the strings of the value that are not empty).
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice.
    #
    # This function has no parameters.
    #
    # Version: 1.0.20261224.2
    [CmdletBinding()]
    [OutputType([pscustomobject])]
    param ()

    $arrRenameEntries = [string[]]@()
    $objSessionManager = Get-ItemProperty -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager' -ErrorAction SilentlyContinue
    if ($null -ne $objSessionManager) {
        $objRenameProperty = $objSessionManager.PSObject.Properties['PendingFileRenameOperations']
        if ($null -ne $objRenameProperty) {
            $arrRenameEntries = [string[]]@($objRenameProperty.Value | Where-Object { -not [string]::IsNullOrEmpty($_) })
        }
    }

    return [pscustomobject]@{
        CbsRebootPending = [bool](Test-Path -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending')
        WindowsUpdateRebootRequired = [bool](Test-Path -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')
        PendingFileRenameEntries = [string[]]$arrRenameEntries
    }
}


function Get-ProgramFolder {
    # .SYNOPSIS
    # Returns the top-level folders of the program folders of the computer.
    #
    # .DESCRIPTION
    # Lists the folders directly under Program Files and Program Files (x86).
    # The function only reads.
    #
    # .EXAMPLE
    # $arrFolders = @(Get-ProgramFolder)
    #
    # # $arrFolders holds, for example, 'C:\Program Files\Common Files'.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [string] The full path of each folder.
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice.
    #
    # This function has no parameters.
    #
    # Version: 1.0.20261224.0
    [CmdletBinding()]
    [OutputType([string])]
    param ()

    foreach ($strRoot in @($env:ProgramFiles, ${env:ProgramFiles(x86)})) {
        if ([string]::IsNullOrEmpty($strRoot) -or (-not (Test-Path -LiteralPath $strRoot))) {
            continue
        }
        foreach ($objFolder in @(Get-ChildItem -LiteralPath $strRoot -Directory -Force -ErrorAction SilentlyContinue)) {
            [string]$objFolder.FullName
        }
    }
}


function Invoke-InstallerTypeCase {
    # .SYNOPSIS
    # Runs one case: install, dry run, real uninstall, verification.
    #
    # .DESCRIPTION
    # The function installs the package of the case with winget and uninstalls
    # it with BCU-console. It never throws for a failed step: the result
    # object carries the status and the reason. It uninstalls only a program
    # that it installed itself in this call.
    #
    # .PARAMETER Case
    # The case object.
    #
    # .PARAMETER BcuConsolePath
    # The full path of BCU-console.exe.
    #
    # .PARAMETER WingetCommand
    # The winget command.
    #
    # .PARAMETER SettleTimeoutSeconds
    # How long the verification waits for the uninstall to settle.
    #
    # .EXAMPLE
    # $objResult = Invoke-InstallerTypeCase -Case $objCase -BcuConsolePath 'C:\bcu\BCU-console.exe' -WingetCommand 'winget' -SettleTimeoutSeconds 60
    #
    # # $objResult.Status is 'Passed', 'Failed', 'Skipped' or 'Aborted'.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] The result of the case, with Case, WingetId,
    # InstallerType, BcuName, InstallExit, DryRunExit, DryRunMatches,
    # RealExit, Verified, Leftovers, Info, RebootRequested, RebootEntries,
    # RebootInfo, Seconds, Status and Reason.
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.0.20261224.2
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([pscustomobject])]
    param (
        [Parameter(Mandatory = $true)]
        [object]$Case,

        [Parameter(Mandatory = $true)]
        [string]$BcuConsolePath,

        [Parameter(Mandatory = $true)]
        [string]$WingetCommand,

        [Parameter(Mandatory = $true)]
        [int]$SettleTimeoutSeconds
    )

    $objStopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $hashtableResult = [ordered]@{
        Case = [string]$Case.Id
        WingetId = [string]$Case.WingetId
        InstallerType = [string]$Case.InstallerType
        BcuName = ''
        InstallExit = $null
        DryRunExit = $null
        DryRunMatches = $null
        RealExit = $null
        Verified = $false
        Leftovers = [string[]]@()
        Info = [string[]]@()
        RebootRequested = $false
        RebootEntries = [string[]]@()
        RebootInfo = [string[]]@()
        Seconds = 0
        Status = 'Failed'
        Reason = ''
    }

    $arrTempRoots = [string[]]@($env:TEMP, $env:TMP, [System.IO.Path]::GetTempPath(), (Join-Path -Path $env:SystemRoot -ChildPath 'Temp'))
    $listRebootInfo = New-Object -TypeName 'System.Collections.Generic.List[string]'

    try {
        # State before the install. Everything in it is protected.
        $arrEntriesBefore = @(Get-UninstallEntry)
        $arrFoldersBefore = @(Get-ProgramFolder)
        $objRebootBefore = Get-PendingRebootState

        if (Test-RebootPending -State $objRebootBefore) {
            $hashtableResult['Status'] = 'Aborted'
            $hashtableResult['Reason'] = 'Windows reports a pending restart before the install (servicing or Windows Update). Restart the VM and run the case again.'
            return
        }

        $arrPresentBefore = @($arrEntriesBefore | Where-Object { (-not [string]::IsNullOrEmpty([string]$_.DisplayName)) -and ($_.DisplayName -like $Case.NamePattern) })
        if ($arrPresentBefore.Count -gt 0) {
            $hashtableResult['Status'] = 'Skipped'
            $hashtableResult['Reason'] = ("'{0}' was installed before the run. The test uninstalls only what it installed." -f $arrPresentBefore[0].DisplayName)
            return
        }

        # Install. winget names NSIS 'nullsoft' and can list an MSI as 'wix',
        # so a case can name more than one winget type.
        $strOutcome = 'NoApplicableInstaller'
        foreach ($strWingetType in @($Case.WingetInstallerTypes)) {
            $arrInstallArguments = @(
                'install', '--id', [string]$Case.WingetId, '--exact', '--silent', '--scope', 'machine',
                '--installer-type', $strWingetType,
                '--accept-package-agreements', '--accept-source-agreements', '--disable-interactivity'
            )
            Write-Host ('[{0}] winget {1}' -f $Case.Id, ($arrInstallArguments -join ' '))
            $objInstall = Invoke-LabProcess -FilePath $WingetCommand -ArgumentList $arrInstallArguments
            $hashtableResult['InstallExit'] = $objInstall.ExitCode
            $strOutcome = Get-WingetInstallOutcome -ExitCode $objInstall.ExitCode
            if ($strOutcome -ne 'NoApplicableInstaller') {
                break
            }
        }

        if ($strOutcome -eq 'NoApplicableInstaller') {
            $hashtableResult['Status'] = 'Skipped'
            $hashtableResult['Reason'] = ("winget has no '{0}' installer of {1} for this computer." -f $Case.InstallerType, $Case.WingetId)
            return
        }
        if ($strOutcome -eq 'AlreadyInstalled') {
            $hashtableResult['Status'] = 'Skipped'
            $hashtableResult['Reason'] = ('winget reports that {0} is already installed. The test uninstalls only what it installed.' -f $Case.WingetId)
            return
        }
        if ($strOutcome -eq 'RebootRequested') {
            $hashtableResult['Status'] = 'Aborted'
            $hashtableResult['RebootRequested'] = $true
            $hashtableResult['Reason'] = ('The installer asked for a restart (winget exit {0}). The program can still be installed.' -f $hashtableResult['InstallExit'])
            return
        }
        if ($strOutcome -ne 'Installed') {
            $hashtableResult['Reason'] = ('winget install failed with exit {0}.' -f $hashtableResult['InstallExit'])
            return
        }

        $arrEntriesInstalled = @(Get-UninstallEntry)
        $arrFoldersInstalled = @(Get-ProgramFolder)
        # Only what the install added counts. An entry that was pending before
        # the install never aborts the case.
        $objRebootInstalled = Get-PendingRebootState
        $objInstallRequest = Get-RebootRequest -Before $objRebootBefore -After $objRebootInstalled -TempRoot $arrTempRoots
        $listRebootInfo.AddRange([string[]]$objInstallRequest.IgnoredEntries)
        $hashtableResult['RebootInfo'] = [string[]]$listRebootInfo.ToArray()
        if ($objInstallRequest.Requested) {
            $hashtableResult['Status'] = 'Aborted'
            $hashtableResult['RebootRequested'] = $true
            $hashtableResult['RebootEntries'] = [string[]]@(@($objInstallRequest.Flags) + @($objInstallRequest.AddedEntries))
            $hashtableResult['Reason'] = ('RebootRequested: the installer left a restart pending ({0}). The program is still installed.' -f ($hashtableResult['RebootEntries'] -join '; '))
            return
        }

        # The exact name for BCU-console comes from the registry, so a new
        # version of the package does not break the case.
        $arrAdded = @(Get-AddedUninstallEntry -Before $arrEntriesBefore -After $arrEntriesInstalled)
        $objResolved = Resolve-InstalledEntry -Case $Case -AddedEntry $arrAdded -EntryBefore $arrEntriesBefore
        if ($null -eq $objResolved.Entry) {
            $hashtableResult['Reason'] = ('{0} The program is still installed.' -f $objResolved.Reason)
            return
        }
        $objTarget = $objResolved.Entry
        $strName = [string]$objTarget.DisplayName
        $hashtableResult['BcuName'] = $strName
        $arrInstallFolders = @(Get-InstallFolderCandidate -TargetEntry $objTarget -FolderBefore $arrFoldersBefore -FolderAfter $arrFoldersInstalled)

        # Dry run: exit 0 and exactly one match, or nothing is uninstalled.
        $arrDryRunArguments = @('uninstall', '--name', $strName, '--exact', '/N', '--format=json', '--quiet')
        Write-Host ('[{0}] BCU-console {1}' -f $Case.Id, ($arrDryRunArguments -join ' '))
        $objDryRun = Invoke-LabProcess -FilePath $BcuConsolePath -ArgumentList $arrDryRunArguments
        $hashtableResult['DryRunExit'] = $objDryRun.ExitCode
        $intMatchCount = Get-BcuMatchCount -Document (ConvertFrom-BcuConsoleOutput -Text $objDryRun.Output)
        $hashtableResult['DryRunMatches'] = $intMatchCount
        if (($objDryRun.ExitCode -ne 0) -or ($intMatchCount -ne 1)) {
            $hashtableResult['Reason'] = ("The dry run exited with {0} and matched {1} application(s) for '{2}'. Nothing was uninstalled. The program is still installed." -f $objDryRun.ExitCode, $intMatchCount, $strName)
            return
        }

        # Real run.
        $arrRealArguments = @('uninstall', '--name', $strName, '--exact', '/Q', '/U', '/J=VeryGood', '--format=json', '--quiet')
        Write-Host ('[{0}] BCU-console {1}' -f $Case.Id, ($arrRealArguments -join ' '))
        $objReal = Invoke-LabProcess -FilePath $BcuConsolePath -ArgumentList $arrRealArguments
        $hashtableResult['RealExit'] = $objReal.ExitCode

        # Verification. Some uninstallers finish after their process exits,
        # so the readings repeat until nothing is left or the time is up.
        $objDeadline = [System.DateTime]::UtcNow.AddSeconds($SettleTimeoutSeconds)
        $objVerification = $null
        while ($true) {
            $arrEntriesAfter = @(Get-UninstallEntry)
            $arrFolderStates = @(Get-InstallFolderState -Folder $arrInstallFolders -InstallLocation ([string]$objTarget.InstallLocation))
            $arrMissingFolders = @($arrFoldersBefore | Where-Object { -not (Test-Path -LiteralPath $_) })
            $objVerification = Test-UninstallResult -TargetEntry $objTarget -EntryAfter $arrEntriesAfter -ProtectedEntry $arrEntriesBefore -RealExitCode $objReal.ExitCode -FolderState $arrFolderStates -MissingProtectedFolder $arrMissingFolders
            if ($objVerification.Verified -or ([System.DateTime]::UtcNow -ge $objDeadline)) {
                break
            }
            Start-Sleep -Seconds 2
        }

        $listLeftovers = New-Object -TypeName 'System.Collections.Generic.List[string]'
        $listLeftovers.AddRange([string[]]$objVerification.Leftovers)
        $objUninstallRequest = Get-RebootRequest -Before $objRebootInstalled -After (Get-PendingRebootState) -TempRoot $arrTempRoots
        $listRebootInfo.AddRange([string[]]$objUninstallRequest.IgnoredEntries)
        $hashtableResult['RebootInfo'] = [string[]]$listRebootInfo.ToArray()
        if ($objUninstallRequest.Requested) {
            $hashtableResult['RebootRequested'] = $true
            $hashtableResult['RebootEntries'] = [string[]]@(@($objUninstallRequest.Flags) + @($objUninstallRequest.AddedEntries))
            $listLeftovers.Add(('RebootRequested: the uninstall left a restart pending ({0})' -f ($hashtableResult['RebootEntries'] -join '; ')))
        }

        $hashtableResult['Leftovers'] = [string[]]$listLeftovers.ToArray()
        $hashtableResult['Info'] = [string[]]$objVerification.Info
        $hashtableResult['Verified'] = ($listLeftovers.Count -eq 0)
        $hashtableResult['Status'] = Get-CaseStatus -DryRunExitCode $objDryRun.ExitCode -DryRunMatchCount $intMatchCount -RealExitCode $objReal.ExitCode -Verified $hashtableResult['Verified']
        if ($hashtableResult['Status'] -ne 'Passed') {
            $hashtableResult['Reason'] = ('The uninstall is not verified: {0}' -f ($listLeftovers -join '; '))
        }
    } catch {
        # Documented non-throwing contract: one failed case must not stop the
        # other cases. The error text goes into the result.
        Write-Debug ('Case {0} threw: {1}' -f $Case.Id, $_.Exception.ToString())
        $hashtableResult['Status'] = 'Failed'
        $hashtableResult['Reason'] = ('Unexpected error: {0}' -f $_.Exception.Message)
    } finally {
        $objStopwatch.Stop()
        $hashtableResult['Seconds'] = [int][System.Math]::Round($objStopwatch.Elapsed.TotalSeconds)
        [pscustomobject]$hashtableResult
    }
}


# Refusal checks come first. Nothing is installed or changed before them.
if ($env:OS -ne 'Windows_NT') {
    Write-Error -Message 'This script runs on Windows only.' -ErrorAction Continue
    exit 2
}

$objIdentity = [System.Security.Principal.WindowsIdentity]::GetCurrent()
$objPrincipal = New-Object -TypeName 'System.Security.Principal.WindowsPrincipal' -ArgumentList $objIdentity
$boolIsElevated = $objPrincipal.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator)
$objComputerSystem = Get-CimInstance -ClassName 'Win32_ComputerSystem'
$boolIsVirtualMachine = Test-VirtualMachineModel -Manufacturer ([string]$objComputerSystem.Manufacturer) -Model ([string]$objComputerSystem.Model)

$strRefusal = Get-LabRunRefusal -ConfirmDisposableVm $ConfirmDisposableVm.IsPresent -IsElevated $boolIsElevated -IsVirtualMachine $boolIsVirtualMachine -AllowPhysicalMachine $AllowPhysicalMachine.IsPresent
if (-not [string]::IsNullOrEmpty($strRefusal)) {
    Write-Error -Message $strRefusal -ErrorAction Continue
    exit 2
}

$strBcuFolder = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($BcuPath)
$strBcuConsolePath = Join-Path -Path $strBcuFolder -ChildPath 'BCU-console.exe'
if (-not (Test-Path -LiteralPath $strBcuConsolePath -PathType Leaf)) {
    Write-Error -Message ("BCU-console.exe is not in '{0}'." -f $strBcuFolder) -ErrorAction Continue
    exit 2
}
if ($null -eq (Get-Command -Name $WingetPath -ErrorAction SilentlyContinue)) {
    Write-Error -Message ("The winget command '{0}' is not available." -f $WingetPath) -ErrorAction Continue
    exit 2
}

$arrSelectedCases = @(Select-InstallerTypeCase -CaseTable @(Get-InstallerTypeCase) -CaseId $Cases)

if ([string]::IsNullOrEmpty($ReportPath)) {
    $ReportPath = Join-Path -Path ([System.IO.Path]::GetTempPath()) -ChildPath 'bcu-installer-type-report.json'
}
$strReportPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ReportPath)
$objUtf8NoBom = New-Object -TypeName 'System.Text.UTF8Encoding' -ArgumentList $false

# The report file must be writable before any software is installed.
[System.IO.File]::WriteAllText($strReportPath, '[]', $objUtf8NoBom)

$listResults = New-Object -TypeName 'System.Collections.Generic.List[pscustomobject]'
foreach ($objCase in $arrSelectedCases) {
    $objResult = Invoke-InstallerTypeCase -Case $objCase -BcuConsolePath $strBcuConsolePath -WingetCommand $WingetPath -SettleTimeoutSeconds $SettleSeconds
    $listResults.Add($objResult)
    Write-Host ('[{0}] {1} {2}' -f $objResult.Case, $objResult.Status, $objResult.Reason)

    # The report is rewritten after each case, so a run that stops early
    # still leaves the results of the finished cases.
    $strJson = ConvertTo-Json -InputObject @($listResults.ToArray()) -Depth 5
    [System.IO.File]::WriteAllText($strReportPath, $strJson, $objUtf8NoBom)
}

$strTable = ($listResults | Format-Table -Property Case, InstallerType, DryRunExit, RealExit, Verified, Seconds, Status -AutoSize | Out-String)
Write-Host $strTable
foreach ($objResult in $listResults) {
    if (-not [string]::IsNullOrEmpty($objResult.Reason)) {
        Write-Host ('{0}: {1}' -f $objResult.Case, $objResult.Reason)
    }
    foreach ($strInfo in @($objResult.Info)) {
        Write-Host ('{0}: {1}' -f $objResult.Case, $strInfo)
    }
}
Write-Host ('Report: {0}' -f $strReportPath)

$arrNotAccepted = @($listResults | Where-Object { ($_.Status -eq 'Failed') -or ($_.Status -eq 'Aborted') })
if ($arrNotAccepted.Count -gt 0) {
    exit 1
}
exit 0
