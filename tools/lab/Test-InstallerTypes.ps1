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
# .PARAMETER CaseFile
# The path of a JSON case file, for example cases\repro-cases.json. When it
# is given, the cases come from this file and not from the default case
# table. The script runs only the cases of the file that have the runner
# 'harness', a winget Id and no restart. cases\README.md describes the file.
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
# .PARAMETER InstallTimeoutSeconds
# The time limit of one winget install. The default is 600. After this time
# the script stops the winget process that it started and the case fails.
#
# .PARAMETER UninstallTimeoutSeconds
# The time limit of one BCU-console run. The default is 900. After this time
# the script stops the BCU-console process that it started and the case
# fails.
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
# .EXAMPLE
# .\Test-InstallerTypes.ps1 -BcuPath C:\bcu -CaseFile .\cases\repro-cases.json -Cases libreoffice-msi -ConfirmDisposableVm
#
# # Runs one case of the case file.
#
# .INPUTS
# None. You can't pipe objects to this script.
#
# .OUTPUTS
# None. The script prints a table to the console and writes the JSON report.
# The report holds one object for each case, with Case, WingetId,
# InstallerType, BcuName, InstallExit, DryRunExit, DryRunMatches, RealExit,
# Verified, Leftovers, Info, LeftInstalled, RebootRequested, RebootEntries,
# RebootInfo, Seconds, Status and Reason. Status is 'Passed', 'Failed', 'Skipped' or 'Aborted'.
#
# Exit codes: 0 = at least one case passed and no case failed or was
# aborted. 1 = a case failed or was aborted. 2 = the script refused to run or
# a parameter is not usable (unknown case, report file not writable); nothing
# was installed. 3 = every case was skipped.
#
# .NOTES
# Works on Windows PowerShell 5.1 and PowerShell 7. Windows only.
#
# This script does not support positional parameters.
#
# Version: 1.2.20261225.0
[CmdletBinding(PositionalBinding = $false)]
[OutputType([void])]
param (
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$BcuPath,

    [ValidateNotNullOrEmpty()]
    [string[]]$Cases = @('all'),

    [string]$CaseFile = '',

    [switch]$ConfirmDisposableVm,

    [string]$ReportPath = '',

    [switch]$AllowPhysicalMachine,

    [ValidateNotNullOrEmpty()]
    [string]$WingetPath = 'winget',

    [ValidateRange(0, 3600)]
    [int]$SettleSeconds = 60,

    [ValidateRange(1, 86400)]
    [int]$InstallTimeoutSeconds = 600,

    [ValidateRange(1, 86400)]
    [int]$UninstallTimeoutSeconds = 900
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path -Path $PSScriptRoot -ChildPath 'InstallerTypeLab.Helpers.ps1')

$hashtableLabParameters = @{
    BcuPath = $BcuPath
    Cases = $Cases
    CaseFile = $CaseFile
    ConfirmDisposableVm = $ConfirmDisposableVm.IsPresent
    ReportPath = $ReportPath
    AllowPhysicalMachine = $AllowPhysicalMachine.IsPresent
    WingetPath = $WingetPath
    SettleSeconds = $SettleSeconds
    InstallTimeoutSeconds = $InstallTimeoutSeconds
    UninstallTimeoutSeconds = $UninstallTimeoutSeconds
}
$intExitCode = Invoke-InstallerTypeLab @hashtableLabParameters
exit $intExitCode
