# Helper functions of Test-InstallerTypes.ps1.
#
# This file is dot-sourced by Test-InstallerTypes.ps1 and by
# Test-InstallerTypes.Tests.ps1. It only defines functions. Loading it runs
# no installer and no uninstaller, and changes nothing on the computer.
# Invoke-InstallerTypeLab and Invoke-InstallerTypeCase install and uninstall
# software when they are called.

function Get-InstallerTypeCase {
    # .SYNOPSIS
    # Returns the default case table of the installer type test.
    #
    # .DESCRIPTION
    # Each case names one winget package and the installer type that the test
    # asks winget for. The names in BcuName are the names that BCU-console
    # listed on 2026-12-24. They are documentation only: the test reads the
    # real name from the registry after the install.
    #
    # .EXAMPLE
    # $arrCases = @(Get-InstallerTypeCase)
    #
    # # $arrCases[0].Id is 'putty-msi'.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] One object for each case with the properties Id,
    # WingetId, InstallerType, WingetInstallerTypes, BcuName, NamePattern,
    # PublisherPattern and ProtectedPrograms.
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
    [OutputType([pscustomobject])]
    param ()

    Set-StrictMode -Version Latest

    # A resolved target name that matches one of these patterns is refused.
    # These are shared components that an installer can add as a dependency.
    $arrSharedComponentPatterns = @(
        'Microsoft Visual C++*',
        'Microsoft .NET*',
        'Microsoft Windows Desktop Runtime*',
        'Microsoft ASP.NET*',
        'Microsoft Edge*',
        'Windows *'
    )

    $arrDefinitions = @(
        @{ Id = 'putty-msi'; WingetId = 'PuTTY.PuTTY'; InstallerType = 'msi'; WingetInstallerTypes = @('msi', 'wix'); BcuName = 'PuTTY release 0.85 (64-bit)'; NamePattern = 'PuTTY release*'; PublisherPattern = 'Simon Tatham*' },
        @{ Id = 'winscp-msi'; WingetId = 'WinSCP.WinSCP'; InstallerType = 'msi'; WingetInstallerTypes = @('msi', 'wix'); BcuName = 'WinSCP'; NamePattern = 'WinSCP*'; PublisherPattern = 'Martin Prikryl*' },
        @{ Id = 'notepadpp-msi'; WingetId = 'Notepad++.Notepad++'; InstallerType = 'msi'; WingetInstallerTypes = @('msi', 'wix'); BcuName = 'Notepad++ (x64)'; NamePattern = 'Notepad++*'; PublisherPattern = 'Notepad++*' },
        @{ Id = 'greenshot-inno'; WingetId = 'Greenshot.Greenshot'; InstallerType = 'inno'; WingetInstallerTypes = @('inno'); BcuName = 'Greenshot 1.3.328'; NamePattern = 'Greenshot*'; PublisherPattern = 'Greenshot*' },
        @{ Id = 'vlc-nsis'; WingetId = 'VideoLAN.VLC'; InstallerType = 'nsis'; WingetInstallerTypes = @('nullsoft'); BcuName = 'VLC media player'; NamePattern = 'VLC media player*'; PublisherPattern = 'VideoLAN*' }
    )

    foreach ($hashtableDefinition in $arrDefinitions) {
        [pscustomobject]@{
            Id = [string]$hashtableDefinition['Id']
            WingetId = [string]$hashtableDefinition['WingetId']
            InstallerType = [string]$hashtableDefinition['InstallerType']
            WingetInstallerTypes = [string[]]$hashtableDefinition['WingetInstallerTypes']
            BcuName = [string]$hashtableDefinition['BcuName']
            NamePattern = [string]$hashtableDefinition['NamePattern']
            PublisherPattern = [string]$hashtableDefinition['PublisherPattern']
            ProtectedPrograms = [string[]]$arrSharedComponentPatterns
        }
    }
}


function Import-InstallerTypeCaseFile {
    # .SYNOPSIS
    # Reads a JSON case file and returns the cases that the test can run.
    #
    # .DESCRIPTION
    # A case file holds a 'cases' list. Each item has the fields id,
    # upstreamIssue, program, wingetId, url, installerType,
    # wingetInstallerTypes, silentArgs, needsReboot, runner, namePattern,
    # publisherPattern, expectInList, expectUninstallExit and notes.
    #
    # The function returns a case object for each item whose runner is
    # 'harness', whose needsReboot is not true and that has a wingetId. The
    # other items are manual cases: a person runs them with the steps in
    # their notes. The function throws when the file does not exist, is not
    # valid JSON, has no 'cases' list or holds an id more than once.
    #
    # The returned objects have the shape of Get-InstallerTypeCase, with the
    # same protected program patterns, and the extra property UpstreamIssue.
    # BcuName is empty: the test reads the real name from the registry.
    #
    # .PARAMETER Path
    # The path of the case file.
    #
    # .EXAMPLE
    # $arrCases = @(Import-InstallerTypeCaseFile -Path '.\cases\repro-cases.json')
    #
    # # $arrCases holds the cases of the file that the test can run.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] One object for each runnable case with the properties
    # Id, WingetId, InstallerType, WingetInstallerTypes, BcuName,
    # NamePattern, PublisherPattern, ProtectedPrograms and UpstreamIssue.
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.0.20261225.0
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([pscustomobject])]
    param (
        [Parameter(Mandatory = $true)]
        [ValidateNotNullOrEmpty()]
        [string]$Path
    )

    Set-StrictMode -Version Latest

    $strPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path)
    if (-not (Test-Path -LiteralPath $strPath -PathType Leaf)) {
        throw ("The case file '{0}' does not exist." -f $strPath)
    }

    $objDocument = $null
    try {
        $objDocument = ConvertFrom-Json -InputObject ([System.IO.File]::ReadAllText($strPath)) -ErrorAction Stop
    } catch {
        throw ("The case file '{0}' is not valid JSON: {1}" -f $strPath, $_.Exception.Message)
    }

    $objCasesProperty = $null
    if ($objDocument -is [pscustomobject]) {
        $objCasesProperty = $objDocument.PSObject.Properties['cases']
    }
    if ($null -eq $objCasesProperty) {
        throw ("The case file '{0}' has no 'cases' list." -f $strPath)
    }

    $arrProtectedPrograms = [string[]]@(@(Get-InstallerTypeCase)[0].ProtectedPrograms)
    $arrFieldNames = @('id', 'upstreamIssue', 'wingetId', 'installerType', 'wingetInstallerTypes', 'needsReboot', 'runner', 'namePattern', 'publisherPattern')
    $hashtableSeenIds = @{}

    foreach ($objItem in @($objCasesProperty.Value)) {
        $hashtableValues = @{}
        foreach ($strFieldName in $arrFieldNames) {
            $objProperty = $objItem.PSObject.Properties[$strFieldName]
            if ($null -ne $objProperty) {
                $hashtableValues[$strFieldName] = $objProperty.Value
            } else {
                $hashtableValues[$strFieldName] = $null
            }
        }

        $strId = [string]$hashtableValues['id']
        if ([string]::IsNullOrEmpty($strId)) {
            throw ("The case file '{0}' holds a case with no id." -f $strPath)
        }
        $strKey = $strId.ToLowerInvariant()
        if ($hashtableSeenIds.ContainsKey($strKey)) {
            throw ("The case file '{0}' holds the id '{1}' more than once." -f $strPath, $strId)
        }
        $hashtableSeenIds[$strKey] = $true

        if (([string]$hashtableValues['runner'] -ne 'harness') -or ($hashtableValues['needsReboot'] -eq $true) -or [string]::IsNullOrEmpty([string]$hashtableValues['wingetId'])) {
            continue
        }

        [pscustomobject]@{
            Id = $strId
            WingetId = [string]$hashtableValues['wingetId']
            InstallerType = [string]$hashtableValues['installerType']
            WingetInstallerTypes = [string[]]@($hashtableValues['wingetInstallerTypes'] | Where-Object { -not [string]::IsNullOrEmpty([string]$_) })
            BcuName = ''
            NamePattern = [string]$hashtableValues['namePattern']
            PublisherPattern = [string]$hashtableValues['publisherPattern']
            ProtectedPrograms = $arrProtectedPrograms
            UpstreamIssue = [string]$hashtableValues['upstreamIssue']
        }
    }
}


function Select-InstallerTypeCase {
    # .SYNOPSIS
    # Selects cases from a case table by Id and checks each selected case.
    #
    # .DESCRIPTION
    # Returns the cases whose Id is named in CaseId, in the order of the case
    # table. The value 'all' selects every case. The Id comparison is not case
    # sensitive. The function throws when an Id is not in the table, when two
    # cases share an Id, or when a selected case has an empty required field.
    #
    # .PARAMETER CaseTable
    # The case objects, as Get-InstallerTypeCase returns them.
    #
    # .PARAMETER CaseId
    # The Ids to select, or 'all'.
    #
    # .EXAMPLE
    # $arrSelected = @(Select-InstallerTypeCase -CaseTable $arrCases -CaseId 'vlc-nsis')
    #
    # # $arrSelected.Count is 1.
    #
    # .EXAMPLE
    # $arrSelected = @(Select-InstallerTypeCase -CaseTable $arrCases -CaseId 'all')
    #
    # # $arrSelected holds every case of $arrCases.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] The selected case objects, unchanged.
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
        [object[]]$CaseTable,

        [Parameter(Mandatory = $true)]
        [string[]]$CaseId
    )

    Set-StrictMode -Version Latest

    $arrRequiredFields = @('Id', 'WingetId', 'InstallerType', 'WingetInstallerTypes', 'NamePattern')
    $hashtableSeenIds = @{}
    foreach ($objCase in $CaseTable) {
        $strKey = ([string]$objCase.Id).ToLowerInvariant()
        if ($hashtableSeenIds.ContainsKey($strKey)) {
            throw ("The case table holds the Id '{0}' more than once." -f $objCase.Id)
        }
        $hashtableSeenIds[$strKey] = $true
    }

    $boolSelectAll = $false
    foreach ($strCaseId in $CaseId) {
        if ($strCaseId -eq 'all') {
            $boolSelectAll = $true
        } elseif (-not $hashtableSeenIds.ContainsKey($strCaseId.ToLowerInvariant())) {
            $strKnownIds = (@($CaseTable | ForEach-Object { $_.Id }) -join ', ')
            throw ("Unknown case '{0}'. Known cases: {1}." -f $strCaseId, $strKnownIds)
        }
    }

    foreach ($objCase in $CaseTable) {
        if (-not ($boolSelectAll -or ($CaseId -contains $objCase.Id))) {
            continue
        }
        foreach ($strField in $arrRequiredFields) {
            $objProperty = $objCase.PSObject.Properties[$strField]
            if (($null -eq $objProperty) -or ($null -eq $objProperty.Value) -or (@($objProperty.Value).Count -eq 0) -or ([string]::IsNullOrEmpty([string]@($objProperty.Value)[0]))) {
                throw ("The case '{0}' has no value for '{1}'." -f $objCase.Id, $strField)
            }
        }
        $objCase
    }
}


function Get-LabRunRefusal {
    # .SYNOPSIS
    # Returns the reason why the test must not run on this computer.
    #
    # .DESCRIPTION
    # The test installs and uninstalls real software. It runs only when the
    # caller confirmed a disposable virtual machine, the session is elevated,
    # and the computer is a virtual machine or the caller allowed a physical
    # one. The function returns the first reason that forbids the run.
    #
    # .PARAMETER ConfirmDisposableVm
    # True when the caller passed -ConfirmDisposableVm.
    #
    # .PARAMETER IsElevated
    # True when the session has administrator rights.
    #
    # .PARAMETER IsVirtualMachine
    # True when the computer model names a virtual machine.
    #
    # .PARAMETER AllowPhysicalMachine
    # True when the caller passed -AllowPhysicalMachine.
    #
    # .EXAMPLE
    # $strRefusal = Get-LabRunRefusal -ConfirmDisposableVm $false -IsElevated $true -IsVirtualMachine $true -AllowPhysicalMachine $false
    #
    # # $strRefusal names the missing -ConfirmDisposableVm parameter.
    #
    # .EXAMPLE
    # $strRefusal = Get-LabRunRefusal -ConfirmDisposableVm $true -IsElevated $true -IsVirtualMachine $true -AllowPhysicalMachine $false
    #
    # # $strRefusal is an empty string: the run is allowed.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [string] The reason for the refusal, or an empty string when the run is
    # allowed.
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
    [OutputType([string])]
    param (
        [Parameter(Mandatory = $true)]
        [bool]$ConfirmDisposableVm,

        [Parameter(Mandatory = $true)]
        [bool]$IsElevated,

        [Parameter(Mandatory = $true)]
        [bool]$IsVirtualMachine,

        [Parameter(Mandatory = $true)]
        [bool]$AllowPhysicalMachine
    )

    Set-StrictMode -Version Latest

    if (-not $ConfirmDisposableVm) {
        return 'This test installs and uninstalls real software. Run it only on a disposable test VM, and pass -ConfirmDisposableVm to confirm that.'
    }
    if ((-not $IsVirtualMachine) -and (-not $AllowPhysicalMachine)) {
        return 'This computer does not look like a virtual machine. The test does not run on a developer PC. Pass -AllowPhysicalMachine only for a disposable physical test computer.'
    }
    if (-not $IsElevated) {
        return 'The test needs an elevated session: a real uninstall with BCU-console needs administrator rights.'
    }
    return ''
}


function Test-VirtualMachineModel {
    # .SYNOPSIS
    # Tests whether a computer manufacturer and model name a virtual machine.
    #
    # .DESCRIPTION
    # Compares the manufacturer and the model of Win32_ComputerSystem with the
    # names that Hyper-V, VMware, VirtualBox, QEMU, KVM, Xen and Parallels
    # report.
    #
    # .PARAMETER Manufacturer
    # The Manufacturer value of Win32_ComputerSystem.
    #
    # .PARAMETER Model
    # The Model value of Win32_ComputerSystem.
    #
    # .EXAMPLE
    # $boolIsVirtual = Test-VirtualMachineModel -Manufacturer 'Microsoft Corporation' -Model 'Virtual Machine'
    #
    # # $boolIsVirtual is $true.
    #
    # .EXAMPLE
    # $boolIsVirtual = Test-VirtualMachineModel -Manufacturer 'Microsoft Corporation' -Model 'Surface Laptop 5'
    #
    # # $boolIsVirtual is $false.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [bool] $true when the values name a virtual machine, $false otherwise.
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
    [OutputType([bool])]
    param (
        [AllowEmptyString()]
        [string]$Manufacturer = '',

        [AllowEmptyString()]
        [string]$Model = ''
    )

    Set-StrictMode -Version Latest

    if ($Model -match '(?i)virtual machine|vmware|virtualbox|kvm|qemu|hvm domu|parallels|bochs|standard pc') {
        return $true
    }
    if ($Manufacturer -match '(?i)vmware|innotek|qemu|xen|parallels|oracle corporation') {
        return $true
    }
    return $false
}


function Get-WingetInstallOutcome {
    # .SYNOPSIS
    # Maps the exit code of winget install to an outcome name.
    #
    # .DESCRIPTION
    # The codes are from the return code table of the winget client:
    # 0x8A150010 (no applicable installer), 0x8A150109, 0x8A15010A and
    # 0x8A15010B (restart needed or started), 0x8A150061 and 0x8A15010D
    # (already installed).
    #
    # .PARAMETER ExitCode
    # The exit code of winget.
    #
    # .EXAMPLE
    # $strOutcome = Get-WingetInstallOutcome -ExitCode -1978335216
    #
    # # $strOutcome is 'NoApplicableInstaller'.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [string] One of 'Installed', 'NoApplicableInstaller', 'RebootRequested',
    # 'AlreadyInstalled' or 'Failed'.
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
    [OutputType([string])]
    param (
        [Parameter(Mandatory = $true)]
        [int]$ExitCode
    )

    Set-StrictMode -Version Latest

    switch ($ExitCode) {
        0 { return 'Installed' }
        -1978335216 { return 'NoApplicableInstaller' }
        -1978334967 { return 'RebootRequested' }
        -1978334966 { return 'RebootRequested' }
        -1978334965 { return 'RebootRequested' }
        -1978335135 { return 'AlreadyInstalled' }
        -1978334963 { return 'AlreadyInstalled' }
    }
    return 'Failed'
}


function Get-UninstallRegistryValue {
    # .SYNOPSIS
    # Reads the subkeys of one Uninstall registry key.
    #
    # .DESCRIPTION
    # Returns one object for each subkey of RootPath. A root key that does not
    # exist gives no output. The function only reads. It is the single place
    # where the uninstall registry is read, so that tests can replace it.
    #
    # .PARAMETER RootPath
    # The registry provider path of an Uninstall key, for example
    # 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall'.
    #
    # .EXAMPLE
    # $arrEntries = @(Get-UninstallRegistryValue -RootPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall')
    #
    # # Each object has KeyPath, KeyName, DisplayName, Publisher,
    # # DisplayVersion, InstallLocation and UninstallString.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] One object for each subkey. A value that is absent is an
    # empty string.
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
        [ValidateNotNullOrEmpty()]
        [string]$RootPath
    )

    Set-StrictMode -Version Latest

    if (-not (Test-Path -LiteralPath $RootPath)) {
        return
    }

    $arrValueNames = @('DisplayName', 'Publisher', 'DisplayVersion', 'InstallLocation', 'UninstallString')
    foreach ($objKey in @(Get-ChildItem -LiteralPath $RootPath -ErrorAction SilentlyContinue)) {
        $hashtableEntry = [ordered]@{
            KeyPath = [string]$objKey.Name
            KeyName = [string]$objKey.PSChildName
        }
        foreach ($strValueName in $arrValueNames) {
            # GetValue returns $null for an absent value and does not throw.
            $hashtableEntry[$strValueName] = [string]$objKey.GetValue($strValueName, '')
        }
        [pscustomobject]$hashtableEntry
    }
}


function Get-UninstallEntry {
    # .SYNOPSIS
    # Returns every entry of the uninstall registry keys of the computer.
    #
    # .DESCRIPTION
    # Reads the 64-bit and the 32-bit Uninstall key of the computer and the
    # Uninstall key of the current user. The function only reads.
    #
    # .EXAMPLE
    # $arrBefore = @(Get-UninstallEntry)
    #
    # # $arrBefore holds one object for each registered program or component.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] One object for each uninstall subkey, with KeyPath,
    # KeyName, DisplayName, Publisher, DisplayVersion, InstallLocation and
    # UninstallString.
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
    [OutputType([pscustomobject])]
    param ()

    Set-StrictMode -Version Latest

    $arrRootPaths = @(
        'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall',
        'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall',
        'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall'
    )
    foreach ($strRootPath in $arrRootPaths) {
        Get-UninstallRegistryValue -RootPath $strRootPath
    }
}


function Get-AddedUninstallEntry {
    # .SYNOPSIS
    # Returns the uninstall entries that are new since an earlier reading.
    #
    # .DESCRIPTION
    # An entry is new when its KeyPath is not in the earlier reading. The
    # comparison is not case sensitive.
    #
    # .PARAMETER Before
    # The entries of the earlier reading.
    #
    # .PARAMETER After
    # The entries of the later reading.
    #
    # .EXAMPLE
    # $arrAdded = @(Get-AddedUninstallEntry -Before $arrBefore -After $arrAfter)
    #
    # # $arrAdded holds the entries that an installer registered.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] The entries of After whose KeyPath is not in Before.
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
        [AllowEmptyCollection()]
        [object[]]$Before = @(),

        [AllowEmptyCollection()]
        [object[]]$After = @()
    )

    Set-StrictMode -Version Latest

    $hashtableBeforePaths = @{}
    foreach ($objEntry in $Before) {
        $hashtableBeforePaths[([string]$objEntry.KeyPath).ToLowerInvariant()] = $true
    }
    foreach ($objEntry in $After) {
        if (-not $hashtableBeforePaths.ContainsKey(([string]$objEntry.KeyPath).ToLowerInvariant())) {
            $objEntry
        }
    }
}


function Test-NameMatchesPattern {
    # .SYNOPSIS
    # Tests whether a name matches one of several wildcard patterns.
    #
    # .DESCRIPTION
    # Uses the -like operator, so the comparison is not case sensitive. An
    # empty pattern list matches nothing.
    #
    # .PARAMETER Name
    # The name to test.
    #
    # .PARAMETER Pattern
    # The wildcard patterns.
    #
    # .EXAMPLE
    # $boolProtected = Test-NameMatchesPattern -Name 'Microsoft Edge' -Pattern @('Microsoft Edge*')
    #
    # # $boolProtected is $true.
    #
    # .EXAMPLE
    # $boolProtected = Test-NameMatchesPattern -Name 'WinSCP' -Pattern @('Microsoft Edge*')
    #
    # # $boolProtected is $false.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [bool] $true when a pattern matches, $false otherwise.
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
    [OutputType([bool])]
    param (
        [AllowEmptyString()]
        [string]$Name = '',

        [AllowEmptyCollection()]
        [string[]]$Pattern = @()
    )

    Set-StrictMode -Version Latest

    foreach ($strPattern in $Pattern) {
        if ((-not [string]::IsNullOrEmpty($strPattern)) -and ($Name -like $strPattern)) {
            return $true
        }
    }
    return $false
}


function Resolve-InstalledEntry {
    # .SYNOPSIS
    # Finds the uninstall entry that the install of a case registered.
    #
    # .DESCRIPTION
    # Looks only at entries that are new since the reading before the install.
    # It first takes the new entries whose DisplayName matches the NamePattern
    # of the case. When none matches, it takes the new entries whose Publisher
    # matches the PublisherPattern. The result is usable only when exactly one
    # DisplayName remains, when that name is not a protected program of the
    # case, and when no program that was present before has the same name. The
    # last rule keeps an exact-name uninstall from matching older software.
    #
    # .PARAMETER Case
    # The case object.
    #
    # .PARAMETER AddedEntry
    # The uninstall entries that are new since the reading before the install.
    #
    # .PARAMETER EntryBefore
    # The uninstall entries of the reading before the install.
    #
    # .EXAMPLE
    # $objResolved = Resolve-InstalledEntry -Case $objCase -AddedEntry $arrAdded -EntryBefore $arrBefore
    #
    # # $objResolved.Entry.DisplayName is the exact name for BCU-console, for
    # # example 'PuTTY release 0.86 (64-bit)'. $objResolved.Reason is ''.
    #
    # .EXAMPLE
    # $objResolved = Resolve-InstalledEntry -Case $objCase -AddedEntry @() -EntryBefore $arrBefore
    #
    # # $objResolved.Entry is $null and $objResolved.Reason says that no new
    # # uninstall entry matches the case.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] An object with Entry (the uninstall entry, or $null) and
    # Reason (an empty string, or why no entry is usable).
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
        [object]$Case,

        [AllowEmptyCollection()]
        [object[]]$AddedEntry = @(),

        [AllowEmptyCollection()]
        [object[]]$EntryBefore = @()
    )

    Set-StrictMode -Version Latest

    $arrNamed = @($AddedEntry | Where-Object { -not [string]::IsNullOrEmpty([string]$_.DisplayName) })
    $arrCandidates = @($arrNamed | Where-Object { $_.DisplayName -like $Case.NamePattern })
    $objPublisherProperty = $Case.PSObject.Properties['PublisherPattern']
    if (($arrCandidates.Count -eq 0) -and ($null -ne $objPublisherProperty) -and (-not [string]::IsNullOrEmpty([string]$objPublisherProperty.Value))) {
        $arrCandidates = @($arrNamed | Where-Object { $_.Publisher -like $objPublisherProperty.Value })
    }

    if ($arrCandidates.Count -eq 0) {
        return [pscustomobject]@{
            Entry = $null
            Reason = ("No new uninstall entry matches the name pattern '{0}' or the publisher of the case." -f $Case.NamePattern)
        }
    }

    $arrDistinctNames = @($arrCandidates | ForEach-Object { [string]$_.DisplayName } | Sort-Object -Unique)
    if ($arrDistinctNames.Count -gt 1) {
        return [pscustomobject]@{
            Entry = $null
            Reason = ('More than one new program matches the case: {0}.' -f ($arrDistinctNames -join '; '))
        }
    }

    $objEntry = $arrCandidates[0]
    $strName = [string]$objEntry.DisplayName

    $objProtectedProperty = $Case.PSObject.Properties['ProtectedPrograms']
    if (($null -ne $objProtectedProperty) -and (Test-NameMatchesPattern -Name $strName -Pattern @($objProtectedProperty.Value))) {
        return [pscustomobject]@{
            Entry = $null
            Reason = ("The new program '{0}' is in the protected list of the case." -f $strName)
        }
    }

    $arrSameNameBefore = @($EntryBefore | Where-Object { [string]$_.DisplayName -eq $strName })
    if ($arrSameNameBefore.Count -gt 0) {
        return [pscustomobject]@{
            Entry = $null
            Reason = ("A program with the name '{0}' was registered before the install. An exact-name uninstall would match it too." -f $strName)
        }
    }

    return [pscustomobject]@{
        Entry = $objEntry
        Reason = ''
    }
}


function ConvertFrom-BcuConsoleOutput {
    # .SYNOPSIS
    # Reads the JSON result document from the output text of BCU-console.
    #
    # .DESCRIPTION
    # BCU-console writes one JSON document when it runs with --format=json.
    # The function takes the text from the first '{' to the last '}' and
    # parses it. It returns $null when the text holds no JSON document. It
    # does not throw on bad input.
    #
    # .PARAMETER Text
    # The captured standard output of BCU-console.
    #
    # .EXAMPLE
    # $objDocument = ConvertFrom-BcuConsoleOutput -Text $strOutput
    #
    # # $objDocument.ExitCode and $objDocument.Matched are the documented
    # # fields of doc/console.md.
    #
    # .EXAMPLE
    # $objDocument = ConvertFrom-BcuConsoleOutput -Text 'no json here'
    #
    # # $objDocument is $null.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] The parsed document, or $null when there is none.
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice. A parse error is not rethrown: the documented contract
    # is to return $null for text that is not a JSON document.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.0.20261224.0
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([pscustomobject])]
    param (
        [AllowEmptyString()]
        [string]$Text = ''
    )

    Set-StrictMode -Version Latest

    $intStart = $Text.IndexOf('{')
    $intEnd = $Text.LastIndexOf('}')
    if (($intStart -lt 0) -or ($intEnd -le $intStart)) {
        return $null
    }

    try {
        return ($Text.Substring($intStart, $intEnd - $intStart + 1) | ConvertFrom-Json -ErrorAction Stop)
    } catch {
        Write-Debug ('The BCU-console output is not a JSON document: {0}' -f $_.Exception.Message)
        return $null
    }
}


function Get-BcuMatchCount {
    # .SYNOPSIS
    # Returns the number of applications that a BCU-console uninstall matched.
    #
    # .DESCRIPTION
    # Counts the items of the Matched field of the uninstall result document.
    # Returns -1 when the document is $null or has no Matched field, so that a
    # caller that requires exactly one match fails on unreadable output.
    #
    # .PARAMETER Document
    # The parsed result document, or $null.
    #
    # .EXAMPLE
    # $intMatches = Get-BcuMatchCount -Document $objDocument
    #
    # # $intMatches is 1 when the selection matched one application.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [int] The number of matched applications, or -1 when it is unknown.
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
    [OutputType([int])]
    param (
        [AllowNull()]
        [object]$Document = $null
    )

    Set-StrictMode -Version Latest

    if ($null -eq $Document) {
        return -1
    }
    $objMatchedProperty = $Document.PSObject.Properties['Matched']
    if ($null -eq $objMatchedProperty) {
        return -1
    }
    if ($null -eq $objMatchedProperty.Value) {
        return 0
    }
    return @($objMatchedProperty.Value).Count
}


function Test-TemporaryRenamePath {
    # .SYNOPSIS
    # Tests whether a pending file rename entry names a temporary file.
    #
    # .DESCRIPTION
    # An uninstaller that removes its own program file schedules the delete of
    # a copy in a temporary folder for the next restart. Such an entry needs no
    # restart. The entry is temporary when its path is under one of the
    # TempRoot folders, under an AppData\Local\Temp folder, or inside a folder
    # that the NSIS uninstaller (~nsu*) or the Inno Setup uninstaller
    # (iu-*.tmp) creates. The prefixes '\??\' and '!' of the registry value
    # are ignored.
    #
    # .PARAMETER Path
    # One string of the PendingFileRenameOperations value.
    #
    # .PARAMETER TempRoot
    # The temporary folders of the computer, for example the values of TEMP
    # and of the Temp folder of Windows.
    #
    # .EXAMPLE
    # $boolTemporary = Test-TemporaryRenamePath -Path '\??\C:\Users\labadmin\AppData\Local\Temp\~nsu1.tmp\Un.exe' -TempRoot @('C:\Users\labadmin\AppData\Local\Temp')
    #
    # # $boolTemporary is $true.
    #
    # .EXAMPLE
    # $boolTemporary = Test-TemporaryRenamePath -Path '\??\C:\Program Files\Contoso\contoso.dll' -TempRoot @('C:\Windows\Temp')
    #
    # # $boolTemporary is $false.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [bool] $true when the entry names a temporary file, $false otherwise.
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
    [OutputType([bool])]
    param (
        [AllowEmptyString()]
        [string]$Path = '',

        [AllowEmptyCollection()]
        [string[]]$TempRoot = @()
    )

    Set-StrictMode -Version Latest

    $strPath = $Path.Trim()
    if ($strPath.StartsWith('!')) {
        $strPath = $strPath.Substring(1)
    }
    if ($strPath.StartsWith('\??\')) {
        $strPath = $strPath.Substring(4)
    }
    if ([string]::IsNullOrEmpty($strPath)) {
        return $false
    }

    foreach ($strRoot in $TempRoot) {
        if ([string]::IsNullOrEmpty($strRoot)) {
            continue
        }
        $strPrefix = $strRoot.TrimEnd('\') + '\'
        if ($strPath.StartsWith($strPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
            return $true
        }
    }

    if ($strPath -match '(?i)\\AppData\\Local\\Temp\\') {
        return $true
    }
    return ($strPath -match '(?i)\\(~nsu[^\\]*|iu-[^\\]*\.tmp)(\\|$)')
}


function Get-RebootRequest {
    # .SYNOPSIS
    # Decides whether a step asked for a restart, from two readings.
    #
    # .DESCRIPTION
    # Compares the pending-restart state before and after one install or one
    # uninstall. The step asked for a restart when the servicing flag or the
    # Windows Update flag changed from false to true, or when the step added a
    # pending file rename entry that is not a temporary file. An entry that
    # was present before the step never counts. An added entry that names a
    # temporary file does not count either: it is returned as information.
    #
    # .PARAMETER Before
    # The state before the step, with CbsRebootPending,
    # WindowsUpdateRebootRequired and PendingFileRenameEntries.
    #
    # .PARAMETER After
    # The state after the step.
    #
    # .PARAMETER TempRoot
    # The temporary folders of the computer.
    #
    # .EXAMPLE
    # $objRequest = Get-RebootRequest -Before $objStateBefore -After $objStateAfter -TempRoot @($env:TEMP)
    #
    # # $objRequest.Requested is $true when the step asked for a restart.
    # # $objRequest.AddedEntries lists the entries that need the restart.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] An object with Requested ([bool]), Flags ([string[]],
    # the names of the flags that the step set), AddedEntries ([string[]], the
    # added rename entries that need a restart) and IgnoredEntries
    # ([string[]], the added rename entries that name temporary files).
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
        [object]$Before,

        [Parameter(Mandatory = $true)]
        [object]$After,

        [AllowEmptyCollection()]
        [string[]]$TempRoot = @()
    )

    Set-StrictMode -Version Latest

    $listFlags = New-Object -TypeName 'System.Collections.Generic.List[string]'
    $listAdded = New-Object -TypeName 'System.Collections.Generic.List[string]'
    $listIgnored = New-Object -TypeName 'System.Collections.Generic.List[string]'

    if ((-not $Before.CbsRebootPending) -and $After.CbsRebootPending) {
        $listFlags.Add('CbsRebootPending')
    }
    if ((-not $Before.WindowsUpdateRebootRequired) -and $After.WindowsUpdateRebootRequired) {
        $listFlags.Add('WindowsUpdateRebootRequired')
    }

    $hashtableBefore = @{}
    foreach ($strEntry in @($Before.PendingFileRenameEntries)) {
        if (-not [string]::IsNullOrEmpty($strEntry)) {
            $hashtableBefore[$strEntry.ToLowerInvariant()] = $true
        }
    }
    $hashtableSeen = @{}
    foreach ($strEntry in @($After.PendingFileRenameEntries)) {
        if ([string]::IsNullOrEmpty($strEntry)) {
            continue
        }
        $strKey = $strEntry.ToLowerInvariant()
        if ($hashtableBefore.ContainsKey($strKey) -or $hashtableSeen.ContainsKey($strKey)) {
            continue
        }
        $hashtableSeen[$strKey] = $true
        if (Test-TemporaryRenamePath -Path $strEntry -TempRoot $TempRoot) {
            $listIgnored.Add($strEntry)
        } else {
            $listAdded.Add($strEntry)
        }
    }

    return [pscustomobject]@{
        Requested = (($listFlags.Count -gt 0) -or ($listAdded.Count -gt 0))
        Flags = [string[]]$listFlags.ToArray()
        AddedEntries = [string[]]$listAdded.ToArray()
        IgnoredEntries = [string[]]$listIgnored.ToArray()
    }
}


function Test-RebootPending {
    # .SYNOPSIS
    # Tests whether Windows itself reports a pending restart.
    #
    # .DESCRIPTION
    # A restart is pending when the servicing flag or the Windows Update flag
    # is set. Pending file rename entries do not count here: uninstallers of
    # earlier runs leave harmless entries for temporary files. Those entries
    # are compared before and after each step with Get-RebootRequest.
    #
    # .PARAMETER State
    # The state, with CbsRebootPending and WindowsUpdateRebootRequired.
    #
    # .EXAMPLE
    # $boolPending = Test-RebootPending -State $objState
    #
    # # $boolPending is $false on a computer that needs no restart, also when
    # # pending file rename entries exist.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [bool] $true when a restart is pending, $false otherwise.
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.0.20261224.1
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([bool])]
    param (
        [Parameter(Mandatory = $true)]
        [object]$State
    )

    Set-StrictMode -Version Latest

    return ([bool]$State.CbsRebootPending -or [bool]$State.WindowsUpdateRebootRequired)
}


function Test-UninstallResult {
    # .SYNOPSIS
    # Decides whether an uninstall is verified and lists what is left.
    #
    # .DESCRIPTION
    # An uninstall is verified when the exit code of the real run is 0, the
    # uninstall key of the target is gone, no program with the name of the
    # target is registered, no install folder of the target still holds a
    # file, and every program and folder that was present before the install
    # is still there. An install folder that still exists but holds no file
    # anywhere below it does not fail the verification: it is reported in
    # Info as 'EmptyFolderLeft'. The function reads nothing itself: the caller
    # passes the readings.
    #
    # .PARAMETER TargetEntry
    # The uninstall entry of the program under test, as it was after the
    # install.
    #
    # .PARAMETER EntryAfter
    # The uninstall entries after the uninstall.
    #
    # .PARAMETER ProtectedEntry
    # The uninstall entries that were present before the install. None of
    # them was installed by the test.
    #
    # .PARAMETER RealExitCode
    # The exit code of the real BCU-console run.
    #
    # .PARAMETER FolderState
    # The install folders of the target that still exist, as
    # Get-InstallFolderState returns them: Path, FileCount, FirstFiles,
    # IsVendorParent and InstallLocation.
    #
    # .PARAMETER MissingProtectedFolder
    # The folders that were present before the install and are gone.
    #
    # .EXAMPLE
    # $objVerification = Test-UninstallResult -TargetEntry $objTarget -EntryAfter $arrAfter -ProtectedEntry $arrBefore -RealExitCode 0
    #
    # # $objVerification.Verified is $true and $objVerification.Leftovers is
    # # empty when the program is gone and nothing else changed.
    #
    # .EXAMPLE
    # $objVerification = Test-UninstallResult -TargetEntry $objTarget -EntryAfter $arrAfter -ProtectedEntry $arrBefore -RealExitCode 0 -FolderState $arrFolderStates
    #
    # # When a folder of $arrFolderStates holds files,
    # # $objVerification.Verified is $false and $objVerification.Leftovers
    # # names the folder and its first five files. When the folders are
    # # empty, Verified is $true and $objVerification.Info holds one
    # # 'EmptyFolderLeft: <path>' line for each folder.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] An object with Verified ([bool]), Leftovers
    # ([string[]], one line for each problem), Info ([string[]], notes that
    # do not fail the verification) and MissingProtected ([string[]], the
    # names or key paths of protected programs that are no longer
    # registered).
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.1.20261224.0
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([pscustomobject])]
    param (
        [Parameter(Mandatory = $true)]
        [object]$TargetEntry,

        [AllowEmptyCollection()]
        [object[]]$EntryAfter = @(),

        [AllowEmptyCollection()]
        [object[]]$ProtectedEntry = @(),

        [Parameter(Mandatory = $true)]
        [int]$RealExitCode,

        [AllowEmptyCollection()]
        [object[]]$FolderState = @(),

        [AllowEmptyCollection()]
        [string[]]$MissingProtectedFolder = @()
    )

    Set-StrictMode -Version Latest

    $listLeftovers = New-Object -TypeName 'System.Collections.Generic.List[string]'
    $listMissingProtected = New-Object -TypeName 'System.Collections.Generic.List[string]'
    $listInfo = New-Object -TypeName 'System.Collections.Generic.List[string]'

    if ($RealExitCode -ne 0) {
        $listLeftovers.Add(('exit code: {0}' -f $RealExitCode))
    }

    $hashtableAfterPaths = @{}
    foreach ($objEntry in $EntryAfter) {
        $hashtableAfterPaths[([string]$objEntry.KeyPath).ToLowerInvariant()] = $true
    }

    $strTargetPath = [string]$TargetEntry.KeyPath
    if ($hashtableAfterPaths.ContainsKey($strTargetPath.ToLowerInvariant())) {
        $listLeftovers.Add(('uninstall key: {0}' -f $strTargetPath))
    }
    foreach ($objEntry in $EntryAfter) {
        if (([string]$objEntry.DisplayName -eq [string]$TargetEntry.DisplayName) -and ([string]$objEntry.KeyPath -ne $strTargetPath)) {
            $listLeftovers.Add(('uninstall key with the same name: {0}' -f $objEntry.KeyPath))
        }
    }

    foreach ($objFolderState in $FolderState) {
        if ([int]$objFolderState.FileCount -gt 0) {
            $listLeftovers.Add(('install folder: {0} still holds {1} file(s): {2}' -f $objFolderState.Path, $objFolderState.FileCount, (@($objFolderState.FirstFiles) -join ', ')))
        } elseif ($objFolderState.IsVendorParent) {
            # An empty folder is not a leftover file. Some uninstallers keep
            # the vendor folder above the folder that they remove.
            $listInfo.Add(("EmptyFolderLeft: {0} (vendor folder above the install folder '{1}', which is gone)" -f $objFolderState.Path, $objFolderState.InstallLocation))
        } else {
            $listInfo.Add(('EmptyFolderLeft: {0}' -f $objFolderState.Path))
        }
    }

    foreach ($objEntry in $ProtectedEntry) {
        $strPath = [string]$objEntry.KeyPath
        if (-not $hashtableAfterPaths.ContainsKey($strPath.ToLowerInvariant())) {
            $strLabel = [string]$objEntry.DisplayName
            if ([string]::IsNullOrEmpty($strLabel)) {
                $strLabel = $strPath
            }
            $listMissingProtected.Add($strLabel)
            $listLeftovers.Add(('protected program no longer registered: {0}' -f $strLabel))
        }
    }

    foreach ($strFolder in $MissingProtectedFolder) {
        $listLeftovers.Add(('protected folder removed: {0}' -f $strFolder))
    }

    return [pscustomobject]@{
        Verified = ($listLeftovers.Count -eq 0)
        Leftovers = [string[]]$listLeftovers.ToArray()
        Info = [string[]]$listInfo.ToArray()
        MissingProtected = [string[]]$listMissingProtected.ToArray()
    }
}


function Get-InstallFolderCandidate {
    # .SYNOPSIS
    # Returns the folders that the install of a case created.
    #
    # .DESCRIPTION
    # The candidates are the InstallLocation of the target entry and the
    # top-level program folders that are new since the reading before the
    # install. A folder that was present before the install is never a
    # candidate, so a shared folder is not reported as a leftover. Each folder
    # is returned once, without a trailing backslash.
    #
    # .PARAMETER TargetEntry
    # The uninstall entry of the program under test.
    #
    # .PARAMETER FolderBefore
    # The top-level program folders before the install.
    #
    # .PARAMETER FolderAfter
    # The top-level program folders after the install.
    #
    # .EXAMPLE
    # $arrFolders = @(Get-InstallFolderCandidate -TargetEntry $objTarget -FolderBefore $arrFoldersBefore -FolderAfter $arrFoldersAfter)
    #
    # # $arrFolders holds, for example, 'C:\Program Files\PuTTY'.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [string] The full path of each folder that the install created.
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
    [OutputType([string])]
    param (
        [Parameter(Mandatory = $true)]
        [object]$TargetEntry,

        [AllowEmptyCollection()]
        [string[]]$FolderBefore = @(),

        [AllowEmptyCollection()]
        [string[]]$FolderAfter = @()
    )

    Set-StrictMode -Version Latest

    $hashtableBefore = @{}
    foreach ($strFolder in $FolderBefore) {
        $hashtableBefore[$strFolder.TrimEnd('\').ToLowerInvariant()] = $true
    }

    $hashtableEmitted = @{}
    $listCandidates = New-Object -TypeName 'System.Collections.Generic.List[string]'
    $strInstallLocation = ([string]$TargetEntry.InstallLocation).Trim().Trim('"').TrimEnd('\')
    if (-not [string]::IsNullOrEmpty($strInstallLocation)) {
        $listCandidates.Add($strInstallLocation)
    }
    foreach ($strFolder in $FolderAfter) {
        $listCandidates.Add($strFolder.TrimEnd('\'))
    }

    foreach ($strCandidate in $listCandidates) {
        $strKey = $strCandidate.ToLowerInvariant()
        if ($hashtableBefore.ContainsKey($strKey) -or $hashtableEmitted.ContainsKey($strKey)) {
            continue
        }
        $hashtableEmitted[$strKey] = $true
        $strCandidate
    }
}


function Get-InstallFolderState {
    # .SYNOPSIS
    # Reads what is left in the install folders of a case.
    #
    # .DESCRIPTION
    # Returns one object for each folder of Folder that still exists. The
    # object holds the number of files anywhere below the folder and the full
    # paths of the first five. Program files (.exe) are listed first, so an
    # uninstaller or a main executable that is left is named. A folder that
    # holds only folders has the file count 0. A folder is a vendor parent
    # when it is above the InstallLocation, for example 'VideoLAN' above
    # 'VideoLAN\VLC'. The function only reads.
    #
    # .PARAMETER Folder
    # The folders that the install created.
    #
    # .PARAMETER InstallLocation
    # The InstallLocation of the uninstall entry of the program, or an empty
    # string.
    #
    # .EXAMPLE
    # $arrStates = @(Get-InstallFolderState -Folder @('C:\Program Files\VideoLAN') -InstallLocation 'C:\Program Files\VideoLAN\VLC')
    #
    # # For an empty folder, $arrStates[0].FileCount is 0 and
    # # $arrStates[0].IsVendorParent is $true.
    #
    # .EXAMPLE
    # $arrStates = @(Get-InstallFolderState -Folder @('C:\Program Files\Gone'))
    #
    # # $arrStates.Count is 0: a folder that does not exist gives no output.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] One object for each existing folder, with Path
    # ([string]), FileCount ([int]), FirstFiles ([string[]], at most five),
    # IsVendorParent ([bool]) and InstallLocation ([string]).
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice. A folder that cannot be read throws: an unreadable
    # folder must not count as empty.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.0.20261224.0
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([pscustomobject])]
    param (
        [AllowEmptyCollection()]
        [string[]]$Folder = @(),

        [AllowEmptyString()]
        [string]$InstallLocation = ''
    )

    Set-StrictMode -Version Latest

    $strInstallLocation = $InstallLocation.Trim().Trim('"').TrimEnd('\')
    foreach ($strFolder in $Folder) {
        if ([string]::IsNullOrEmpty($strFolder) -or (-not (Test-Path -LiteralPath $strFolder -PathType Container))) {
            continue
        }
        $strPath = $strFolder.TrimEnd('\')
        $arrFiles = @(Get-ChildItem -LiteralPath $strPath -Recurse -File -Force -ErrorAction Stop |
                Sort-Object -Property @{ Expression = { $_.Extension -ne '.exe' } }, FullName)
        $arrFirstFiles = [string[]]@($arrFiles | Select-Object -First 5 | ForEach-Object { [string]$_.FullName })
        $boolIsVendorParent = ((-not [string]::IsNullOrEmpty($strInstallLocation)) -and $strInstallLocation.StartsWith(($strPath + '\'), [System.StringComparison]::OrdinalIgnoreCase))

        [pscustomobject]@{
            Path = [string]$strPath
            FileCount = [int]$arrFiles.Count
            FirstFiles = $arrFirstFiles
            IsVendorParent = [bool]$boolIsVendorParent
            InstallLocation = [string]$strInstallLocation
        }
    }
}


function Get-CaseStatus {
    # .SYNOPSIS
    # Returns the status of a case that ran to the verification step.
    #
    # .DESCRIPTION
    # A case passes only when the dry run exited with 0 and matched exactly
    # one application, the real run exited with 0, and the verification found
    # nothing left.
    #
    # .PARAMETER DryRunExitCode
    # The exit code of the dry run.
    #
    # .PARAMETER DryRunMatchCount
    # The number of applications that the dry run matched.
    #
    # .PARAMETER RealExitCode
    # The exit code of the real run.
    #
    # .PARAMETER Verified
    # The Verified value of Test-UninstallResult.
    #
    # .EXAMPLE
    # $strStatus = Get-CaseStatus -DryRunExitCode 0 -DryRunMatchCount 1 -RealExitCode 0 -Verified $true
    #
    # # $strStatus is 'Passed'.
    #
    # .EXAMPLE
    # $strStatus = Get-CaseStatus -DryRunExitCode 0 -DryRunMatchCount 1 -RealExitCode 2 -Verified $false
    #
    # # $strStatus is 'Failed'.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [string] 'Passed' or 'Failed'.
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
    [OutputType([string])]
    param (
        [Parameter(Mandatory = $true)]
        [int]$DryRunExitCode,

        [Parameter(Mandatory = $true)]
        [int]$DryRunMatchCount,

        [Parameter(Mandatory = $true)]
        [int]$RealExitCode,

        [Parameter(Mandatory = $true)]
        [bool]$Verified
    )

    Set-StrictMode -Version Latest

    if (($DryRunExitCode -eq 0) -and ($DryRunMatchCount -eq 1) -and ($RealExitCode -eq 0) -and $Verified) {
        return 'Passed'
    }
    return 'Failed'
}


function ConvertTo-NativeArgumentString {
    # .SYNOPSIS
    # Joins arguments into one Windows command line string.
    #
    # .DESCRIPTION
    # Quotes each argument that is empty or holds a space, a tab or a double
    # quote, by the rules of the Microsoft C runtime: a double quote becomes
    # \", and backslashes before a double quote or at the end of a quoted
    # argument are doubled. Windows PowerShell 5.1 does not quote the
    # ArgumentList of Start-Process, so the caller passes this string.
    #
    # .PARAMETER Argument
    # The arguments.
    #
    # .EXAMPLE
    # $strArguments = ConvertTo-NativeArgumentString -Argument @('uninstall', '--name', 'PuTTY release 0.85 (64-bit)', '/N')
    #
    # # $strArguments is: uninstall --name "PuTTY release 0.85 (64-bit)" /N
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [string] The command line string. It is empty when there is no argument.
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
    [OutputType([string])]
    param (
        [AllowEmptyCollection()]
        [AllowEmptyString()]
        [string[]]$Argument = @()
    )

    Set-StrictMode -Version Latest

    $listParts = New-Object -TypeName 'System.Collections.Generic.List[string]'
    foreach ($strArgument in $Argument) {
        if ([string]::IsNullOrEmpty($strArgument)) {
            $listParts.Add('""')
        } elseif ($strArgument -notmatch '[\s"]') {
            $listParts.Add($strArgument)
        } else {
            $strEscaped = $strArgument -replace '(\\*)"', '$1$1\"'
            $strEscaped = $strEscaped -replace '(\\+)$', '$1$1'
            $listParts.Add(('"{0}"' -f $strEscaped))
        }
    }
    return ($listParts -join ' ')
}


function Invoke-LabProcess {
    # .SYNOPSIS
    # Runs a program with a time limit and captures its exit code and output.
    #
    # .DESCRIPTION
    # Starts the program and keeps its process object. Standard output and
    # standard error go to two temporary files, so no pipe can be closed
    # early (a closed pipe makes BCU-console exit with -1) and standard error
    # does not mix into a JSON document. When the program does not exit in
    # time, the function stops that one process through the process object
    # that it holds. It never looks for a process by name and it does not
    # stop a process that the program started.
    #
    # .PARAMETER FilePath
    # The program to run.
    #
    # .PARAMETER ArgumentList
    # The arguments of the program.
    #
    # .PARAMETER TimeoutSeconds
    # The time limit.
    #
    # .EXAMPLE
    # $objRun = Invoke-LabProcess -FilePath 'C:\bcu\BCU-console.exe' -ArgumentList @('help') -TimeoutSeconds 60
    #
    # # $objRun.ExitCode is 0, $objRun.TimedOut is $false and $objRun.Output
    # # holds the help text.
    #
    # .EXAMPLE
    # $objRun = Invoke-LabProcess -FilePath $strProgram -ArgumentList $arrArguments -TimeoutSeconds 1
    #
    # # For a program that runs longer than 1 second, $objRun.TimedOut is
    # # $true and $objRun.ExitCode is -1.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] An object with ExitCode ([int], -1 after a timeout),
    # Output ([string]), ErrorOutput ([string]) and TimedOut ([bool]).
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice. An error while the timed-out process is stopped is not
    # rethrown: the process can exit between the time check and the stop, and
    # the result reports the timeout in both cases.
    #
    # This function does not support positional parameters.
    #
    # Version: 2.0.20261224.0
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([pscustomobject])]
    param (
        [Parameter(Mandatory = $true)]
        [ValidateNotNullOrEmpty()]
        [string]$FilePath,

        [AllowEmptyCollection()]
        [AllowEmptyString()]
        [string[]]$ArgumentList = @(),

        [Parameter(Mandatory = $true)]
        [ValidateRange(1, 86400)]
        [int]$TimeoutSeconds
    )

    Set-StrictMode -Version Latest

    $strOutputFile = [System.IO.Path]::GetTempFileName()
    $strErrorFile = [System.IO.Path]::GetTempFileName()
    $objProcess = $null
    $boolTimedOut = $false
    $intExitCode = -1
    $strOutput = ''
    $strErrorOutput = ''
    try {
        $hashtableStart = @{
            FilePath = $FilePath
            RedirectStandardOutput = $strOutputFile
            RedirectStandardError = $strErrorFile
            NoNewWindow = $true
            PassThru = $true
            ErrorAction = 'Stop'
        }
        $strArguments = ConvertTo-NativeArgumentString -Argument $ArgumentList
        if (-not [string]::IsNullOrEmpty($strArguments)) {
            $hashtableStart['ArgumentList'] = $strArguments
        }
        $objProcess = Start-Process @hashtableStart

        # Windows PowerShell 5.1 loses the exit code unless the handle is
        # read while the process object is new.
        [void]$objProcess.Handle

        if ($objProcess.WaitForExit($TimeoutSeconds * 1000)) {
            $intExitCode = [int]$objProcess.ExitCode
        } else {
            $boolTimedOut = $true
            try {
                $objProcess.Kill()
                [void]$objProcess.WaitForExit(10000)
            } catch {
                Write-Debug ('The timed-out process was not stopped: {0}' -f $_.Exception.Message)
            }
        }

        # A process that the program started can still hold the files open.
        $objEncoding = [System.Console]::OutputEncoding
        foreach ($strFile in @($strOutputFile, $strErrorFile)) {
            $strText = ''
            $objStream = New-Object -TypeName 'System.IO.FileStream' -ArgumentList @($strFile, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
            try {
                $objReader = New-Object -TypeName 'System.IO.StreamReader' -ArgumentList @($objStream, $objEncoding)
                $strText = $objReader.ReadToEnd()
            } finally {
                $objStream.Dispose()
            }
            if ($strFile -eq $strOutputFile) {
                $strOutput = $strText
            } else {
                $strErrorOutput = $strText
            }
        }
    } finally {
        if ($null -ne $objProcess) {
            $objProcess.Dispose()
        }
        Remove-Item -LiteralPath $strOutputFile -Force -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath $strErrorFile -Force -ErrorAction SilentlyContinue
    }

    return [pscustomobject]@{
        ExitCode = [int]$intExitCode
        Output = [string]$strOutput
        ErrorOutput = [string]$strErrorOutput
        TimedOut = [bool]$boolTimedOut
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

    Set-StrictMode -Version Latest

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

    Set-StrictMode -Version Latest

    foreach ($strRoot in @($env:ProgramFiles, ${env:ProgramFiles(x86)})) {
        if ([string]::IsNullOrEmpty($strRoot) -or (-not (Test-Path -LiteralPath $strRoot))) {
            continue
        }
        foreach ($objFolder in @(Get-ChildItem -LiteralPath $strRoot -Directory -Force -ErrorAction SilentlyContinue)) {
            [string]$objFolder.FullName
        }
    }
}


function Get-ReportLeftInstalled {
    # .SYNOPSIS
    # Reads the programs that an earlier run reported as left installed.
    #
    # .DESCRIPTION
    # Parses the text of a JSON report of Test-InstallerTypes.ps1 and returns
    # the names of the LeftInstalled field of every case. Text that is not a
    # report gives no output. The function does not throw on bad input.
    #
    # .PARAMETER ReportText
    # The text of the report file.
    #
    # .EXAMPLE
    # $arrKnown = @(Get-ReportLeftInstalled -ReportText $strReportText)
    #
    # # $arrKnown holds, for example, 'VLC media player'.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [string] Each name once.
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice. A parse error is not rethrown: the documented contract
    # is to return nothing for text that is not a report.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.0.20261224.0
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([string])]
    param (
        [AllowEmptyString()]
        [string]$ReportText = ''
    )

    Set-StrictMode -Version Latest

    if ([string]::IsNullOrEmpty($ReportText.Trim())) {
        return
    }
    $arrCases = @()
    try {
        $arrCases = @($ReportText | ConvertFrom-Json -ErrorAction Stop)
    } catch {
        Write-Debug ('The earlier report is not a JSON document: {0}' -f $_.Exception.Message)
        return
    }

    $hashtableSeen = @{}
    # Windows PowerShell 5.1 returns a JSON array as one object, so the
    # result is flattened before the cases are read.
    $listCases = New-Object -TypeName 'System.Collections.Generic.List[object]'
    foreach ($objItem in $arrCases) {
        foreach ($objInner in @($objItem)) {
            $listCases.Add($objInner)
        }
    }

    foreach ($objCase in $listCases) {
        if (($null -eq $objCase) -or ($objCase -isnot [pscustomobject])) {
            continue
        }
        $objProperty = $objCase.PSObject.Properties['LeftInstalled']
        if (($null -eq $objProperty) -or ($null -eq $objProperty.Value)) {
            continue
        }
        foreach ($objName in @($objProperty.Value)) {
            $strName = [string]$objName
            if ((-not [string]::IsNullOrEmpty($strName)) -and (-not $hashtableSeen.ContainsKey($strName.ToLowerInvariant()))) {
                $hashtableSeen[$strName.ToLowerInvariant()] = $true
                $strName
            }
        }
    }
}


function Get-LabExitCode {
    # .SYNOPSIS
    # Returns the exit code of a run from the results of its cases.
    #
    # .DESCRIPTION
    # 1 when a case failed or was aborted. 3 when no case failed and no case
    # passed, so every case was skipped and the run proved nothing. 0
    # otherwise.
    #
    # .PARAMETER Result
    # The result objects of the cases.
    #
    # .EXAMPLE
    # $intExitCode = Get-LabExitCode -Result $arrResults
    #
    # # $intExitCode is 0 when at least one case passed and none failed.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [int] 0 = at least one case passed and no case failed or was aborted,
    # 1 = a case failed or was aborted, 3 = every case was skipped.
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
    [OutputType([int])]
    param (
        [AllowEmptyCollection()]
        [object[]]$Result = @()
    )

    Set-StrictMode -Version Latest

    $arrNotAccepted = @($Result | Where-Object { ($_.Status -eq 'Failed') -or ($_.Status -eq 'Aborted') })
    if ($arrNotAccepted.Count -gt 0) {
        return 1
    }
    $arrPassed = @($Result | Where-Object { $_.Status -eq 'Passed' })
    if ($arrPassed.Count -eq 0) {
        return 3
    }
    return 0
}


function Test-LabSessionElevated {
    # .SYNOPSIS
    # Tests whether the session has administrator rights.
    #
    # .DESCRIPTION
    # Reads the Windows identity of the session. The function only reads.
    #
    # .EXAMPLE
    # $boolIsElevated = Test-LabSessionElevated
    #
    # # $boolIsElevated is $true in an elevated session.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [bool] $true when the session is elevated, $false otherwise.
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
    [OutputType([bool])]
    param ()

    Set-StrictMode -Version Latest

    $objIdentity = [System.Security.Principal.WindowsIdentity]::GetCurrent()
    $objPrincipal = New-Object -TypeName 'System.Security.Principal.WindowsPrincipal' -ArgumentList $objIdentity
    return [bool]$objPrincipal.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator)
}


function Get-LabComputerModel {
    # .SYNOPSIS
    # Reads the manufacturer and the model of the computer.
    #
    # .DESCRIPTION
    # Reads Win32_ComputerSystem. The function only reads.
    #
    # .EXAMPLE
    # $objModel = Get-LabComputerModel
    #
    # # On a Hyper-V VM, $objModel.Model is 'Virtual Machine'.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [pscustomobject] An object with Manufacturer ([string]) and Model
    # ([string]).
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
    [OutputType([pscustomobject])]
    param ()

    Set-StrictMode -Version Latest

    $objComputerSystem = Get-CimInstance -ClassName 'Win32_ComputerSystem'
    return [pscustomobject]@{
        Manufacturer = [string]$objComputerSystem.Manufacturer
        Model = [string]$objComputerSystem.Model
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
    # After an install attempt the function compares the uninstall keys with
    # the reading before the install, also when a later step failed. The
    # programs that are new and still registered are returned in LeftInstalled
    # and named in the reason.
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
    # .PARAMETER InstallTimeoutSeconds
    # The time limit of one winget install.
    #
    # .PARAMETER UninstallTimeoutSeconds
    # The time limit of one BCU-console run.
    #
    # .PARAMETER KnownLeftInstalled
    # The names of the programs that an earlier run reported as left
    # installed.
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
    # RealExit, Verified, Leftovers, Info, LeftInstalled, RebootRequested,
    # RebootEntries, RebootInfo, Seconds, Status and Reason.
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice. Errors are not rethrown: one failed case must not stop
    # the other cases, so the error text goes into the result.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.1.20261224.0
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
        [ValidateRange(0, 3600)]
        [int]$SettleTimeoutSeconds,

        [ValidateRange(1, 86400)]
        [int]$InstallTimeoutSeconds = 600,

        [ValidateRange(1, 86400)]
        [int]$UninstallTimeoutSeconds = 900,

        [AllowEmptyCollection()]
        [string[]]$KnownLeftInstalled = @()
    )

    Set-StrictMode -Version Latest
    $ErrorActionPreference = 'Stop'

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
        LeftInstalled = [string[]]@()
        RebootRequested = $false
        RebootEntries = [string[]]@()
        RebootInfo = [string[]]@()
        Seconds = 0
        Status = 'Failed'
        Reason = ''
    }
    $arrTempRoots = [string[]]@($env:TEMP, $env:TMP, [System.IO.Path]::GetTempPath(), (Join-Path -Path $env:SystemRoot -ChildPath 'Temp'))
    $listRebootInfo = New-Object -TypeName 'System.Collections.Generic.List[string]'
    $arrEntriesBefore = @()
    $boolInstallAttempted = $false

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

        $arrPresentBefore = @($arrEntriesBefore | Where-Object { (-not [string]::IsNullOrEmpty([string]$_.DisplayName)) -and ($_.DisplayName -like $Case.NamePattern) } | ForEach-Object { [string]$_.DisplayName } | Sort-Object -Unique)
        if ($arrPresentBefore.Count -gt 0) {
            $hashtableResult['Status'] = 'Skipped'
            $arrKnownPresent = @($arrPresentBefore | Where-Object { $KnownLeftInstalled -contains $_ })
            if ($arrKnownPresent.Count -gt 0) {
                # The name stays in the report, so the next run knows it too.
                $hashtableResult['LeftInstalled'] = [string[]]$arrKnownPresent
                $hashtableResult['Reason'] = ("'{0}' was installed before the run (left by an earlier failed case). The test uninstalls only what it installed in the same run. Remove the program or restore the VM." -f ($arrKnownPresent -join "', '"))
            } else {
                $hashtableResult['Reason'] = ("'{0}' was installed before the run. The test uninstalls only what it installed." -f ($arrPresentBefore -join "', '"))
            }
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
            $boolInstallAttempted = $true
            $objInstall = Invoke-LabProcess -FilePath $WingetCommand -ArgumentList $arrInstallArguments -TimeoutSeconds $InstallTimeoutSeconds
            if ($objInstall.TimedOut) {
                $hashtableResult['Reason'] = ('winget install timed out after {0} seconds. The winget process was stopped. An installer that winget started can still run.' -f $InstallTimeoutSeconds)
                return
            }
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
            $hashtableResult['Reason'] = ('RebootRequested: the installer asked for a restart (winget exit {0}).' -f $hashtableResult['InstallExit'])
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
            $hashtableResult['Reason'] = ('RebootRequested: the installer left a restart pending ({0}).' -f ($hashtableResult['RebootEntries'] -join '; '))
            return
        }

        # The exact name for BCU-console comes from the registry, so a new
        # version of the package does not break the case.
        $arrAdded = @(Get-AddedUninstallEntry -Before $arrEntriesBefore -After $arrEntriesInstalled)
        $objResolved = Resolve-InstalledEntry -Case $Case -AddedEntry $arrAdded -EntryBefore $arrEntriesBefore
        if ($null -eq $objResolved.Entry) {
            $hashtableResult['Reason'] = [string]$objResolved.Reason
            return
        }
        $objTarget = $objResolved.Entry
        $strName = [string]$objTarget.DisplayName
        $hashtableResult['BcuName'] = $strName
        $arrInstallFolders = @(Get-InstallFolderCandidate -TargetEntry $objTarget -FolderBefore $arrFoldersBefore -FolderAfter $arrFoldersInstalled)

        # Dry run: exit 0 and exactly one match, or nothing is uninstalled.
        $arrDryRunArguments = @('uninstall', '--name', $strName, '--exact', '/N', '--format=json', '--quiet')
        Write-Host ('[{0}] BCU-console {1}' -f $Case.Id, ($arrDryRunArguments -join ' '))
        $objDryRun = Invoke-LabProcess -FilePath $BcuConsolePath -ArgumentList $arrDryRunArguments -TimeoutSeconds $UninstallTimeoutSeconds
        if ($objDryRun.TimedOut) {
            $hashtableResult['Reason'] = ('The BCU-console dry run timed out after {0} seconds. The BCU-console process was stopped. Nothing was uninstalled.' -f $UninstallTimeoutSeconds)
            return
        }
        $hashtableResult['DryRunExit'] = $objDryRun.ExitCode
        $intMatchCount = Get-BcuMatchCount -Document (ConvertFrom-BcuConsoleOutput -Text $objDryRun.Output)
        $hashtableResult['DryRunMatches'] = $intMatchCount
        if (($objDryRun.ExitCode -ne 0) -or ($intMatchCount -ne 1)) {
            $hashtableResult['Reason'] = ("The dry run exited with {0} and matched {1} application(s) for '{2}'. Nothing was uninstalled." -f $objDryRun.ExitCode, $intMatchCount, $strName)
            return
        }

        # Real run.
        $arrRealArguments = @('uninstall', '--name', $strName, '--exact', '/Q', '/U', '/J=VeryGood', '--format=json', '--quiet')
        Write-Host ('[{0}] BCU-console {1}' -f $Case.Id, ($arrRealArguments -join ' '))
        $objReal = Invoke-LabProcess -FilePath $BcuConsolePath -ArgumentList $arrRealArguments -TimeoutSeconds $UninstallTimeoutSeconds
        if ($objReal.TimedOut) {
            $hashtableResult['Reason'] = ('The BCU-console uninstall timed out after {0} seconds. The BCU-console process was stopped. An uninstaller that it started can still run.' -f $UninstallTimeoutSeconds)
            return
        }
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
            $hashtableResult['Reason'] = ('The uninstall is not verified: {0}.' -f ($listLeftovers -join '; '))
        }
    } catch {
        Write-Debug ('Case {0} threw: {1}' -f $Case.Id, $_.Exception.ToString())
        $hashtableResult['Status'] = 'Failed'
        $hashtableResult['Reason'] = ('Unexpected error: {0}.' -f ([string]$_.Exception.Message).TrimEnd('.', ' '))
    } finally {
        # After an install attempt, name what is new and still registered,
        # whatever step failed. This also covers an installer that registers
        # its key and then exits with an error.
        if ($boolInstallAttempted -and ($hashtableResult['Status'] -ne 'Skipped')) {
            try {
                $arrLeft = @(Get-AddedUninstallEntry -Before $arrEntriesBefore -After @(Get-UninstallEntry) | ForEach-Object {
                        if ([string]::IsNullOrEmpty([string]$_.DisplayName)) { [string]$_.KeyName } else { [string]$_.DisplayName }
                    } | Sort-Object -Unique)
                $hashtableResult['LeftInstalled'] = [string[]]$arrLeft
                if ($arrLeft.Count -gt 0) {
                    if ($hashtableResult['Status'] -eq 'Passed') {
                        $hashtableResult['Info'] = [string[]]@(@($hashtableResult['Info']) + @(('LeftInstalled: {0}' -f ($arrLeft -join '; '))))
                    } else {
                        $hashtableResult['Reason'] = (('{0} Programs that may still be installed: {1}.' -f $hashtableResult['Reason'], ($arrLeft -join '; '))).Trim()
                    }
                }
            } catch {
                Write-Debug ('Case {0}: the uninstall keys could not be read after the case: {1}' -f $Case.Id, $_.Exception.Message)
                $hashtableResult['Reason'] = (('{0} The uninstall keys could not be read after the case, so a program of this case may still be installed.' -f $hashtableResult['Reason'])).Trim()
            }
        }
        $objStopwatch.Stop()
        $hashtableResult['Seconds'] = [int][System.Math]::Round($objStopwatch.Elapsed.TotalSeconds)
        [pscustomobject]$hashtableResult
    }
}


function Invoke-InstallerTypeLab {
    # .SYNOPSIS
    # Runs the installer type test and returns its exit code.
    #
    # .DESCRIPTION
    # This is the body of Test-InstallerTypes.ps1. It checks first whether the
    # run is allowed. Nothing is installed, changed or written before these
    # checks. It then runs the selected cases, prints a table and writes the
    # JSON report after each case.
    #
    # .PARAMETER BcuPath
    # The folder that holds BCU-console.exe and its helper programs.
    #
    # .PARAMETER Cases
    # The Ids of the cases to run, or 'all'.
    #
    # .PARAMETER CaseFile
    # The path of a JSON case file. When it is not empty, the cases come from
    # this file and not from the default case table. Only the cases of the
    # file that Import-InstallerTypeCaseFile returns can run.
    #
    # .PARAMETER ConfirmDisposableVm
    # True when the caller confirmed a disposable test VM.
    #
    # .PARAMETER ReportPath
    # The path of the JSON report. An empty string means
    # bcu-installer-type-report.json in the temp folder.
    #
    # .PARAMETER AllowPhysicalMachine
    # True when the caller allowed a computer that is not a virtual machine.
    #
    # .PARAMETER WingetPath
    # The winget command.
    #
    # .PARAMETER SettleSeconds
    # How long the verification waits for an uninstall to settle.
    #
    # .PARAMETER InstallTimeoutSeconds
    # The time limit of one winget install.
    #
    # .PARAMETER UninstallTimeoutSeconds
    # The time limit of one BCU-console run.
    #
    # .EXAMPLE
    # $intExitCode = Invoke-InstallerTypeLab -BcuPath 'C:\bcu' -Cases 'all' -ConfirmDisposableVm $true
    #
    # # $intExitCode is 0 when at least one case passed and none failed.
    #
    # .INPUTS
    # None. You can't pipe objects to this function.
    #
    # .OUTPUTS
    # [int] 0 = at least one case passed and no case failed or was aborted,
    # 1 = a case failed or was aborted, 2 = the run was refused or its
    # parameters are not usable (nothing was installed), 3 = every case was
    # skipped.
    #
    # .NOTES
    # PRIVATE/INTERNAL HELPER - This function is not part of the public API
    # surface. Parameters, return shape, and positional contract may change
    # without notice. A case table error and a report file error are not
    # rethrown: the documented contract is the exit code 2 with a warning.
    #
    # This function does not support positional parameters.
    #
    # Version: 1.1.20261225.0
    [CmdletBinding(PositionalBinding = $false)]
    [OutputType([int])]
    param (
        [Parameter(Mandatory = $true)]
        [ValidateNotNullOrEmpty()]
        [string]$BcuPath,

        [ValidateNotNullOrEmpty()]
        [string[]]$Cases = @('all'),

        [AllowEmptyString()]
        [string]$CaseFile = '',

        [bool]$ConfirmDisposableVm = $false,

        [AllowEmptyString()]
        [string]$ReportPath = '',

        [bool]$AllowPhysicalMachine = $false,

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

    # Refusal checks come first.
    if ($env:OS -ne 'Windows_NT') {
        Write-Warning 'Refused: this script runs on Windows only.'
        return 2
    }
    $boolIsVirtualMachine = $false
    $boolIsElevated = $false
    if ($ConfirmDisposableVm) {
        $objModel = Get-LabComputerModel
        $boolIsVirtualMachine = Test-VirtualMachineModel -Manufacturer ([string]$objModel.Manufacturer) -Model ([string]$objModel.Model)
        $boolIsElevated = Test-LabSessionElevated
    }
    $strRefusal = Get-LabRunRefusal -ConfirmDisposableVm $ConfirmDisposableVm -IsElevated $boolIsElevated -IsVirtualMachine $boolIsVirtualMachine -AllowPhysicalMachine $AllowPhysicalMachine
    if (-not [string]::IsNullOrEmpty($strRefusal)) {
        Write-Warning ('Refused: {0}' -f $strRefusal)
        return 2
    }

    $strBcuFolder = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($BcuPath)
    $strBcuConsolePath = Join-Path -Path $strBcuFolder -ChildPath 'BCU-console.exe'
    if (-not (Test-Path -LiteralPath $strBcuConsolePath -PathType Leaf)) {
        Write-Warning ("Refused: BCU-console.exe is not in '{0}'." -f $strBcuFolder)
        return 2
    }
    $objWingetCommand = Get-Command -Name $WingetPath -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -eq $objWingetCommand) {
        Write-Warning ("Refused: the winget command '{0}' is not available." -f $WingetPath)
        return 2
    }
    $strWingetCommand = [string]$objWingetCommand.Source

    $arrSelectedCases = @()
    try {
        $arrCaseTable = @(Get-InstallerTypeCase)
        if (-not [string]::IsNullOrEmpty($CaseFile)) {
            $arrCaseTable = @(Import-InstallerTypeCaseFile -Path $CaseFile)
            if ($arrCaseTable.Count -eq 0) {
                throw ("The case file '{0}' holds no case that this script can run." -f $CaseFile)
            }
        }
        $arrSelectedCases = @(Select-InstallerTypeCase -CaseTable $arrCaseTable -CaseId $Cases)
    } catch {
        Write-Debug ('Case selection failed: {0}' -f $_.Exception.ToString())
        Write-Warning ('Refused: {0}' -f $_.Exception.Message)
        return 2
    }

    $strReport = $ReportPath
    if ([string]::IsNullOrEmpty($strReport)) {
        $strReport = Join-Path -Path ([System.IO.Path]::GetTempPath()) -ChildPath 'bcu-installer-type-report.json'
    }
    $strReportPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($strReport)
    $objUtf8NoBom = New-Object -TypeName 'System.Text.UTF8Encoding' -ArgumentList $false

    # The report of an earlier run names the programs that it left installed.
    # The report file must be writable before any software is installed.
    $arrKnownLeftInstalled = [string[]]@()
    try {
        if (Test-Path -LiteralPath $strReportPath -PathType Leaf) {
            $arrKnownLeftInstalled = [string[]]@(Get-ReportLeftInstalled -ReportText ([System.IO.File]::ReadAllText($strReportPath)))
        }
        [System.IO.File]::WriteAllText($strReportPath, '[]', $objUtf8NoBom)
    } catch {
        Write-Debug ('Report file error: {0}' -f $_.Exception.ToString())
        Write-Warning ("Refused: the report file '{0}' cannot be written: {1}" -f $strReportPath, $_.Exception.Message)
        return 2
    }

    $listResults = New-Object -TypeName 'System.Collections.Generic.List[pscustomobject]'
    foreach ($objCase in $arrSelectedCases) {
        $objResult = Invoke-InstallerTypeCase -Case $objCase -BcuConsolePath $strBcuConsolePath -WingetCommand $strWingetCommand -SettleTimeoutSeconds $SettleSeconds -InstallTimeoutSeconds $InstallTimeoutSeconds -UninstallTimeoutSeconds $UninstallTimeoutSeconds -KnownLeftInstalled $arrKnownLeftInstalled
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

    $intExitCode = Get-LabExitCode -Result @($listResults.ToArray())
    if ($intExitCode -eq 3) {
        Write-Warning 'Every case was skipped. The run proved nothing.'
    }
    return $intExitCode
}
