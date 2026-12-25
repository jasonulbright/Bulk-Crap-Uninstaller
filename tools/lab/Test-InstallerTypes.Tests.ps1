# Pester 5 tests of the helper functions of Test-InstallerTypes.ps1.
#
# These tests install nothing and uninstall nothing. They never start winget
# or BCU-console: the functions that read the uninstall registry, read the
# restart state and start programs are replaced by mocks. The folder tests
# create files only in the Pester TestDrive. The tests of Invoke-LabProcess
# start only cmd.exe and the PowerShell program that runs the tests.
# Test-InstallerTypes.ps1 itself is parsed, never run.

BeforeAll {
    . (Join-Path -Path $PSScriptRoot -ChildPath 'InstallerTypeLab.Helpers.ps1')

    function New-TestEntry {
        param (
            [string]$KeyName,
            [string]$DisplayName = '',
            [string]$Publisher = '',
            [string]$InstallLocation = ''
        )

        return [pscustomobject]@{
            KeyPath = ('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{0}' -f $KeyName)
            KeyName = $KeyName
            DisplayName = $DisplayName
            Publisher = $Publisher
            DisplayVersion = ''
            InstallLocation = $InstallLocation
            UninstallString = ''
        }
    }
}

Describe 'Get-InstallerTypeCase' {
    It 'returns the five default cases with unique Ids' {
        # Act
        $arrCases = @(Get-InstallerTypeCase)

        # Assert
        $arrCases.Count | Should -Be 5
        @($arrCases | ForEach-Object { $_.Id } | Sort-Object -Unique).Count | Should -Be 5
    }

    It 'gives every case the fields that the run needs' {
        # Act
        $arrCases = @(Get-InstallerTypeCase)

        # Assert
        $arrCases.Count | Should -BeGreaterThan 0
        foreach ($objCase in $arrCases) {
            $objCase.WingetId | Should -Not -BeNullOrEmpty
            $objCase.InstallerType | Should -Not -BeNullOrEmpty
            $objCase.NamePattern | Should -Not -BeNullOrEmpty
            $objCase.BcuName | Should -BeLike $objCase.NamePattern
            @($objCase.WingetInstallerTypes).Count | Should -BeGreaterThan 0
            @($objCase.ProtectedPrograms).Count | Should -BeGreaterThan 0
        }
    }

    It 'asks winget for nullsoft in the NSIS case and never for nsis' {
        # Act
        $arrCases = @(Get-InstallerTypeCase)
        $arrNsis = @($arrCases | Where-Object { $_.InstallerType -eq 'nsis' })

        # Assert
        $arrNsis.Count | Should -Be 1
        @($arrNsis[0].WingetInstallerTypes) | Should -Contain 'nullsoft'
        @($arrCases | ForEach-Object { $_.WingetInstallerTypes }) | Should -Not -Contain 'nsis'
    }

    It 'uses only installer types that winget accepts' {
        # Arrange
        $arrAllowed = @('appx', 'burn', 'exe', 'font', 'inno', 'msi', 'msix', 'msstore', 'nullsoft', 'portable', 'wix', 'zip')

        # Act
        $arrTypes = @(Get-InstallerTypeCase | ForEach-Object { $_.WingetInstallerTypes })

        # Assert
        $arrTypes.Count | Should -BeGreaterThan 0
        foreach ($strType in $arrTypes) {
            $arrAllowed | Should -Contain $strType
        }
    }
}

Describe 'Select-InstallerTypeCase' {
    BeforeAll {
        $script:arrTable = @(Get-InstallerTypeCase)
    }

    It 'returns every case for all' {
        @(Select-InstallerTypeCase -CaseTable $script:arrTable -CaseId 'all').Count | Should -Be $script:arrTable.Count
    }

    It 'returns the named cases in table order, without regard to case' {
        # Act
        $arrSelected = @(Select-InstallerTypeCase -CaseTable $script:arrTable -CaseId 'VLC-NSIS', 'putty-msi')

        # Assert
        $arrSelected.Count | Should -Be 2
        $arrSelected[0].Id | Should -Be 'putty-msi'
        $arrSelected[1].Id | Should -Be 'vlc-nsis'
    }

    It 'throws for an unknown Id and names the known ones' {
        { Select-InstallerTypeCase -CaseTable $script:arrTable -CaseId 'no-such-case' } | Should -Throw -ExpectedMessage "*Unknown case 'no-such-case'*putty-msi*"
    }

    It 'throws for a duplicate Id' {
        # Arrange
        $arrDuplicate = @($script:arrTable[0], $script:arrTable[0])

        # Act and assert
        { Select-InstallerTypeCase -CaseTable $arrDuplicate -CaseId 'all' } | Should -Throw -ExpectedMessage '*more than once*'
    }

    It 'throws when a selected case has an empty <Field>' -TestCases @(
        @{ Field = 'WingetId' }
        @{ Field = 'InstallerType' }
        @{ Field = 'NamePattern' }
    ) {
        param ($Field)

        # Arrange
        $objBroken = [pscustomobject]@{ Id = 'broken'; WingetId = 'A.B'; InstallerType = 'msi'; WingetInstallerTypes = @('msi'); NamePattern = 'A*' }
        $objBroken.$Field = ''

        # Act and assert
        { Select-InstallerTypeCase -CaseTable @($objBroken) -CaseId 'broken' } | Should -Throw -ExpectedMessage ("*no value for '{0}'*" -f $Field)
    }

    It 'throws when a selected case has no winget installer type' {
        # Arrange
        $objBroken = [pscustomobject]@{ Id = 'broken'; WingetId = 'A.B'; InstallerType = 'msi'; WingetInstallerTypes = @(); NamePattern = 'A*' }

        # Act and assert
        { Select-InstallerTypeCase -CaseTable @($objBroken) -CaseId 'broken' } | Should -Throw -ExpectedMessage "*no value for 'WingetInstallerTypes'*"
    }

    It 'does not check a case that is not selected' {
        # Arrange
        $objBroken = [pscustomobject]@{ Id = 'broken'; WingetId = ''; InstallerType = 'msi'; WingetInstallerTypes = @('msi'); NamePattern = 'A*' }
        $arrMixed = @($script:arrTable[0], $objBroken)

        # Act and assert
        { Select-InstallerTypeCase -CaseTable $arrMixed -CaseId 'putty-msi' } | Should -Not -Throw
    }
}

Describe 'Get-LabRunRefusal' {
    It 'refuses without -ConfirmDisposableVm, also on an elevated VM' {
        Get-LabRunRefusal -ConfirmDisposableVm $false -IsElevated $true -IsVirtualMachine $true -AllowPhysicalMachine $true | Should -BeLike '*-ConfirmDisposableVm*'
    }

    It 'refuses a physical computer' {
        Get-LabRunRefusal -ConfirmDisposableVm $true -IsElevated $true -IsVirtualMachine $false -AllowPhysicalMachine $false | Should -BeLike '*virtual machine*'
    }

    It 'refuses a session that is not elevated' {
        Get-LabRunRefusal -ConfirmDisposableVm $true -IsElevated $false -IsVirtualMachine $true -AllowPhysicalMachine $false | Should -BeLike '*elevated*'
    }

    It 'allows a confirmed, elevated VM' {
        Get-LabRunRefusal -ConfirmDisposableVm $true -IsElevated $true -IsVirtualMachine $true -AllowPhysicalMachine $false | Should -BeExactly ''
    }

    It 'allows a confirmed physical computer only with -AllowPhysicalMachine' {
        Get-LabRunRefusal -ConfirmDisposableVm $true -IsElevated $true -IsVirtualMachine $false -AllowPhysicalMachine $true | Should -BeExactly ''
    }
}

Describe 'Test-VirtualMachineModel' {
    It 'is true for <Manufacturer> / <Model>' -TestCases @(
        @{ Manufacturer = 'Microsoft Corporation'; Model = 'Virtual Machine' }
        @{ Manufacturer = 'VMware, Inc.'; Model = 'VMware20,1' }
        @{ Manufacturer = 'innotek GmbH'; Model = 'VirtualBox' }
        @{ Manufacturer = 'QEMU'; Model = 'Standard PC (Q35 + ICH9, 2009)' }
        @{ Manufacturer = 'Xen'; Model = 'HVM domU' }
    ) {
        param ($Manufacturer, $Model)
        Test-VirtualMachineModel -Manufacturer $Manufacturer -Model $Model | Should -BeTrue
    }

    It 'is false for <Manufacturer> / <Model>' -TestCases @(
        @{ Manufacturer = 'Microsoft Corporation'; Model = 'Surface Laptop 5' }
        @{ Manufacturer = 'Dell Inc.'; Model = 'Precision 5680' }
        @{ Manufacturer = ''; Model = '' }
    ) {
        param ($Manufacturer, $Model)
        Test-VirtualMachineModel -Manufacturer $Manufacturer -Model $Model | Should -BeFalse
    }
}

Describe 'Get-WingetInstallOutcome' {
    It 'maps exit <ExitCode> to <Expected>' -TestCases @(
        @{ ExitCode = 0; Expected = 'Installed' }
        @{ ExitCode = -1978335216; Expected = 'NoApplicableInstaller' }
        @{ ExitCode = -1978334967; Expected = 'RebootRequested' }
        @{ ExitCode = -1978334966; Expected = 'RebootRequested' }
        @{ ExitCode = -1978334965; Expected = 'RebootRequested' }
        @{ ExitCode = -1978335135; Expected = 'AlreadyInstalled' }
        @{ ExitCode = -1978334963; Expected = 'AlreadyInstalled' }
        @{ ExitCode = -1978335212; Expected = 'Failed' }
        @{ ExitCode = 1603; Expected = 'Failed' }
    ) {
        param ($ExitCode, $Expected)
        Get-WingetInstallOutcome -ExitCode $ExitCode | Should -BeExactly $Expected
    }

    It 'uses the codes of the winget return code table' {
        # 0x8A150010 is APPINSTALLER_CLI_ERROR_NO_APPLICABLE_INSTALLER.
        Get-WingetInstallOutcome -ExitCode ([System.BitConverter]::ToInt32([System.BitConverter]::GetBytes([uint32]2316632080), 0)) | Should -BeExactly 'NoApplicableInstaller'
    }
}

Describe 'Get-UninstallEntry' {
    It 'reads the three uninstall keys through the registry reader' {
        # Arrange
        Mock -CommandName Get-UninstallRegistryValue -MockWith {
            New-TestEntry -KeyName ('Entry-{0}' -f ($RootPath -replace '[^A-Za-z0-9]', '')) -DisplayName 'Contoso'
        }

        # Act
        $arrEntries = @(Get-UninstallEntry)

        # Assert
        $arrEntries.Count | Should -Be 3
        Should -Invoke -CommandName Get-UninstallRegistryValue -Times 1 -Exactly -ParameterFilter { $RootPath -eq 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall' }
        Should -Invoke -CommandName Get-UninstallRegistryValue -Times 1 -Exactly -ParameterFilter { $RootPath -eq 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall' }
        Should -Invoke -CommandName Get-UninstallRegistryValue -Times 1 -Exactly -ParameterFilter { $RootPath -eq 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall' }
    }

    It 'returns nothing when no key has entries' {
        # Arrange
        Mock -CommandName Get-UninstallRegistryValue -MockWith { }

        # Act and assert
        @(Get-UninstallEntry).Count | Should -Be 0
    }
}

Describe 'Get-AddedUninstallEntry' {
    It 'returns only the entries whose key is new' {
        # Arrange
        $arrBefore = @((New-TestEntry -KeyName 'Old' -DisplayName 'Old program'))
        $arrAfter = @((New-TestEntry -KeyName 'OLD' -DisplayName 'Old program'), (New-TestEntry -KeyName 'New' -DisplayName 'New program'))

        # Act
        $arrAdded = @(Get-AddedUninstallEntry -Before $arrBefore -After $arrAfter)

        # Assert
        $arrAdded.Count | Should -Be 1
        $arrAdded[0].DisplayName | Should -Be 'New program'
    }

    It 'returns nothing when nothing was added' {
        $arrBefore = @((New-TestEntry -KeyName 'Old' -DisplayName 'Old program'))
        @(Get-AddedUninstallEntry -Before $arrBefore -After $arrBefore).Count | Should -Be 0
    }

    It 'accepts empty readings' {
        @(Get-AddedUninstallEntry -Before @() -After @()).Count | Should -Be 0
    }
}

Describe 'Test-NameMatchesPattern' {
    It 'is true when a pattern matches' {
        Test-NameMatchesPattern -Name 'Microsoft Visual C++ 2022 X64 Minimum Runtime' -Pattern @('Windows *', 'Microsoft Visual C++*') | Should -BeTrue
    }

    It 'is false when no pattern matches' {
        Test-NameMatchesPattern -Name 'WinSCP' -Pattern @('Windows *', 'Microsoft Visual C++*') | Should -BeFalse
    }

    It 'is false for an empty pattern list' {
        Test-NameMatchesPattern -Name 'WinSCP' -Pattern @() | Should -BeFalse
    }
}

Describe 'Resolve-InstalledEntry' {
    BeforeAll {
        $script:objPuttyCase = @(Select-InstallerTypeCase -CaseTable @(Get-InstallerTypeCase) -CaseId 'putty-msi')[0]
    }

    It 'takes the name of a newer version from the registry' {
        # Arrange
        $arrAdded = @((New-TestEntry -KeyName '{11111111-1111-1111-1111-111111111111}' -DisplayName 'PuTTY release 0.86 (64-bit)' -Publisher 'Simon Tatham'))

        # Act
        $objResolved = Resolve-InstalledEntry -Case $script:objPuttyCase -AddedEntry $arrAdded -EntryBefore @()

        # Assert
        $objResolved.Reason | Should -BeExactly ''
        $objResolved.Entry.DisplayName | Should -BeExactly 'PuTTY release 0.86 (64-bit)'
    }

    It 'ignores a dependency that the installer added' {
        # Arrange
        $arrAdded = @(
            (New-TestEntry -KeyName 'VC' -DisplayName 'Microsoft Visual C++ 2022 X64 Minimum Runtime' -Publisher 'Microsoft Corporation'),
            (New-TestEntry -KeyName 'PuTTY' -DisplayName 'PuTTY release 0.85 (64-bit)' -Publisher 'Simon Tatham')
        )

        # Act
        $objResolved = Resolve-InstalledEntry -Case $script:objPuttyCase -AddedEntry $arrAdded -EntryBefore @()

        # Assert
        $objResolved.Entry.KeyName | Should -BeExactly 'PuTTY'
    }

    It 'falls back to the publisher when the name pattern matches nothing' {
        # Arrange
        $arrAdded = @((New-TestEntry -KeyName 'Renamed' -DisplayName 'Renamed terminal' -Publisher 'Simon Tatham'))

        # Act
        $objResolved = Resolve-InstalledEntry -Case $script:objPuttyCase -AddedEntry $arrAdded -EntryBefore @()

        # Assert
        $objResolved.Entry.DisplayName | Should -BeExactly 'Renamed terminal'
    }

    It 'returns no entry when nothing new matches' {
        # Arrange
        $arrAdded = @((New-TestEntry -KeyName 'Other' -DisplayName 'Other program' -Publisher 'Other publisher'))

        # Act
        $objResolved = Resolve-InstalledEntry -Case $script:objPuttyCase -AddedEntry $arrAdded -EntryBefore @()

        # Assert
        $objResolved.Entry | Should -BeNullOrEmpty
        $objResolved.Reason | Should -BeLike '*No new uninstall entry*'
    }

    It 'returns no entry when no entry was added' {
        $objResolved = Resolve-InstalledEntry -Case $script:objPuttyCase -AddedEntry @() -EntryBefore @()
        $objResolved.Entry | Should -BeNullOrEmpty
    }

    It 'returns no entry when two different new names match' {
        # Arrange
        $arrAdded = @(
            (New-TestEntry -KeyName 'A' -DisplayName 'PuTTY release 0.85 (64-bit)'),
            (New-TestEntry -KeyName 'B' -DisplayName 'PuTTY release 0.85 (32-bit)')
        )

        # Act
        $objResolved = Resolve-InstalledEntry -Case $script:objPuttyCase -AddedEntry $arrAdded -EntryBefore @()

        # Assert
        $objResolved.Entry | Should -BeNullOrEmpty
        $objResolved.Reason | Should -BeLike '*More than one new program*'
    }

    It 'accepts two new keys that share one name' {
        # Arrange
        $arrAdded = @(
            (New-TestEntry -KeyName 'A' -DisplayName 'PuTTY release 0.85 (64-bit)'),
            (New-TestEntry -KeyName 'B' -DisplayName 'PuTTY release 0.85 (64-bit)')
        )

        # Act
        $objResolved = Resolve-InstalledEntry -Case $script:objPuttyCase -AddedEntry $arrAdded -EntryBefore @()

        # Assert
        $objResolved.Entry.DisplayName | Should -BeExactly 'PuTTY release 0.85 (64-bit)'
    }

    It 'refuses a name that a program had before the install' {
        # Arrange
        $arrBefore = @((New-TestEntry -KeyName 'UserCopy' -DisplayName 'PuTTY release 0.85 (64-bit)'))
        $arrAdded = @((New-TestEntry -KeyName 'New' -DisplayName 'PuTTY release 0.85 (64-bit)'))

        # Act
        $objResolved = Resolve-InstalledEntry -Case $script:objPuttyCase -AddedEntry $arrAdded -EntryBefore $arrBefore

        # Assert
        $objResolved.Entry | Should -BeNullOrEmpty
        $objResolved.Reason | Should -BeLike '*was registered before the install*'
    }

    It 'refuses a new program that is in the protected list of the case' {
        # Arrange
        $objCase = [pscustomobject]@{ Id = 'x'; NamePattern = 'Microsoft*'; PublisherPattern = ''; ProtectedPrograms = @('Microsoft Edge*') }
        $arrAdded = @((New-TestEntry -KeyName 'Edge' -DisplayName 'Microsoft Edge'))

        # Act
        $objResolved = Resolve-InstalledEntry -Case $objCase -AddedEntry $arrAdded -EntryBefore @()

        # Assert
        $objResolved.Entry | Should -BeNullOrEmpty
        $objResolved.Reason | Should -BeLike '*protected list*'
    }
}

Describe 'ConvertFrom-BcuConsoleOutput and Get-BcuMatchCount' {
    It 'reads the document and counts one match' {
        # Arrange
        $strOutput = "{`r`n  `"SchemaVersion`": 1,`r`n  `"ExitCode`": 0,`r`n  `"Matched`": [ { `"DisplayName`": `"WinSCP`" } ]`r`n}`r`n"

        # Act
        $objDocument = ConvertFrom-BcuConsoleOutput -Text $strOutput

        # Assert
        $objDocument.ExitCode | Should -Be 0
        Get-BcuMatchCount -Document $objDocument | Should -Be 1
    }

    It 'reads a document that has text before and after it' {
        $objDocument = ConvertFrom-BcuConsoleOutput -Text "warning line`r`n{ `"Matched`": [ {}, {} ] }`r`ntrailing line"
        Get-BcuMatchCount -Document $objDocument | Should -Be 2
    }

    It 'counts zero for an empty or null Matched field' {
        Get-BcuMatchCount -Document (ConvertFrom-BcuConsoleOutput -Text '{ "Matched": [] }') | Should -Be 0
        Get-BcuMatchCount -Document (ConvertFrom-BcuConsoleOutput -Text '{ "Matched": null }') | Should -Be 0
    }

    It 'returns null for text that is not JSON, without an error' {
        { ConvertFrom-BcuConsoleOutput -Text 'no json here' } | Should -Not -Throw
        ConvertFrom-BcuConsoleOutput -Text 'no json here' | Should -BeNullOrEmpty
        ConvertFrom-BcuConsoleOutput -Text '{ broken json' | Should -BeNullOrEmpty
        ConvertFrom-BcuConsoleOutput -Text '{ "a": }' | Should -BeNullOrEmpty
        ConvertFrom-BcuConsoleOutput -Text '' | Should -BeNullOrEmpty
    }

    It 'counts -1 when the match count is unknown' {
        Get-BcuMatchCount -Document $null | Should -Be -1
        Get-BcuMatchCount -Document (ConvertFrom-BcuConsoleOutput -Text '{ "ExitCode": 87 }') | Should -Be -1
    }
}

Describe 'Test-RebootPending' {
    BeforeAll {
        function New-TestRebootState {
            param ([bool]$Cbs = $false, [bool]$WindowsUpdate = $false, [string[]]$Renames = @())
            return [pscustomobject]@{ CbsRebootPending = $Cbs; WindowsUpdateRebootRequired = $WindowsUpdate; PendingFileRenameEntries = [string[]]$Renames }
        }
    }

    It 'is false on a computer with no flag and no rename entry' {
        Test-RebootPending -State (New-TestRebootState) | Should -BeFalse
    }

    It 'is true when the servicing flag is set' {
        Test-RebootPending -State (New-TestRebootState -Cbs $true) | Should -BeTrue
    }

    It 'is true when the Windows Update flag is set' {
        Test-RebootPending -State (New-TestRebootState -WindowsUpdate $true) | Should -BeTrue
    }

    It 'is false for temp rename entries that earlier uninstallers left' {
        # Arrange: the kind of entries found on a VM after Inno Setup and NSIS uninstalls.
        $arrRenames = @(
            '\??\C:\Users\labadmin\AppData\Local\Temp\iu-14D2N.tmp\_unins.tmp',
            '\??\C:\Users\labadmin\AppData\Local\Temp\iu-14D2N.tmp',
            '\??\C:\Users\labadmin\AppData\Local\Temp\~nsu1.tmp\Un.exe'
        )

        # Act and assert
        Test-RebootPending -State (New-TestRebootState -Renames $arrRenames) | Should -BeFalse
    }

    It 'is false for a rename entry outside the temp folders that was present before' {
        Test-RebootPending -State (New-TestRebootState -Renames @('\??\C:\Program Files\Contoso\old.dll')) | Should -BeFalse
    }
}

Describe 'Test-TemporaryRenamePath' {
    It 'is true for <Path>' -TestCases @(
        @{ Path = '\??\C:\Users\labadmin\AppData\Local\Temp\iu-14D2N.tmp\_unins.tmp' }
        @{ Path = '\??\C:\Users\labadmin\AppData\Local\Temp\~nsu1.tmp\Un.exe' }
        @{ Path = '\??\C:\Users\LABADM~1\AppData\Local\Temp\file.tmp' }
        @{ Path = '\??\D:\Scratch\~nsu1.tmp\Un.exe' }
        @{ Path = '\??\D:\Scratch\~nsu1.tmp' }
        @{ Path = '\??\D:\Scratch\iu-ABCDE.tmp\_unins.tmp' }
        @{ Path = '\??\C:\Windows\Temp\setup.tmp' }
        @{ Path = '!\??\C:\Windows\Temp\setup.tmp' }
        @{ Path = 'E:\CustomTemp\a\b.tmp' }
    ) {
        param ($Path)
        Test-TemporaryRenamePath -Path $Path -TempRoot @('C:\Windows\Temp', 'E:\CustomTemp\') | Should -BeTrue
    }

    It 'is false for <Path>' -TestCases @(
        @{ Path = '\??\C:\Program Files\Contoso\contoso.dll' }
        @{ Path = '\??\C:\Windows\System32\drivers\contoso.sys' }
        @{ Path = '\??\C:\Windows\Temporary\file.tmp' }
        @{ Path = '\??\C:\Program Files\iu-tools\file.tmp' }
        @{ Path = '\??\E:\CustomTemp' }
        @{ Path = '' }
    ) {
        param ($Path)
        Test-TemporaryRenamePath -Path $Path -TempRoot @('C:\Windows\Temp', 'E:\CustomTemp\') | Should -BeFalse
    }

    It 'is false for a path outside the temp folders when no temp root is given' {
        Test-TemporaryRenamePath -Path '\??\C:\Program Files\Contoso\contoso.dll' | Should -BeFalse
    }
}

Describe 'Get-RebootRequest' {
    BeforeAll {
        function New-TestRebootState {
            param ([bool]$Cbs = $false, [bool]$WindowsUpdate = $false, [string[]]$Renames = @())
            return [pscustomobject]@{ CbsRebootPending = $Cbs; WindowsUpdateRebootRequired = $WindowsUpdate; PendingFileRenameEntries = [string[]]$Renames }
        }

        $script:arrTempRoots = @('C:\Users\labadmin\AppData\Local\Temp', 'C:\Windows\Temp')
        $script:arrOldTempEntries = @(
            '\??\C:\Users\labadmin\AppData\Local\Temp\iu-14D2N.tmp\_unins.tmp',
            '\??\C:\Users\labadmin\AppData\Local\Temp\~nsu1.tmp\Un.exe'
        )
    }

    It 'requests nothing when nothing changed' {
        # Act
        $objRequest = Get-RebootRequest -Before (New-TestRebootState) -After (New-TestRebootState) -TempRoot $script:arrTempRoots

        # Assert
        $objRequest.Requested | Should -BeFalse
        $objRequest.Flags.Count | Should -Be 0
        $objRequest.AddedEntries.Count | Should -Be 0
        $objRequest.IgnoredEntries.Count | Should -Be 0
    }

    It 'requests nothing for entries that were pending before the step' {
        # Arrange: also an entry outside the temp folders that was present before.
        $arrOld = @($script:arrOldTempEntries) + @('\??\C:\Program Files\Contoso\old.dll')

        # Act
        $objRequest = Get-RebootRequest -Before (New-TestRebootState -Renames $arrOld) -After (New-TestRebootState -Renames $arrOld) -TempRoot $script:arrTempRoots

        # Assert
        $objRequest.Requested | Should -BeFalse
        $objRequest.AddedEntries.Count | Should -Be 0
        $objRequest.IgnoredEntries.Count | Should -Be 0
    }

    It 'reports RebootRequested for an added entry outside the temp folders and lists it' {
        # Arrange
        $arrAfter = @($script:arrOldTempEntries) + @('\??\C:\Program Files\Contoso\contoso.dll')

        # Act
        $objRequest = Get-RebootRequest -Before (New-TestRebootState -Renames $script:arrOldTempEntries) -After (New-TestRebootState -Renames $arrAfter) -TempRoot $script:arrTempRoots

        # Assert
        $objRequest.Requested | Should -BeTrue
        $objRequest.AddedEntries.Count | Should -Be 1
        $objRequest.AddedEntries[0] | Should -BeExactly '\??\C:\Program Files\Contoso\contoso.dll'
        $objRequest.IgnoredEntries.Count | Should -Be 0
    }

    It 'records an added temp entry as information and requests nothing' {
        # Arrange
        $arrAfter = @($script:arrOldTempEntries) + @('\??\C:\Users\labadmin\AppData\Local\Temp\~nsu2.tmp\Un.exe', '\??\D:\Scratch\iu-ABCDE.tmp\_unins.tmp')

        # Act
        $objRequest = Get-RebootRequest -Before (New-TestRebootState -Renames $script:arrOldTempEntries) -After (New-TestRebootState -Renames $arrAfter) -TempRoot $script:arrTempRoots

        # Assert
        $objRequest.Requested | Should -BeFalse
        $objRequest.AddedEntries.Count | Should -Be 0
        $objRequest.IgnoredEntries.Count | Should -Be 2
        $objRequest.IgnoredEntries[0] | Should -BeLike '*~nsu2.tmp\Un.exe'
    }

    It 'separates added temp entries from added entries that need a restart' {
        # Arrange
        $arrAfter = @('\??\C:\Windows\Temp\setup.tmp', '\??\C:\Windows\System32\contoso.dll', '\??\C:\Windows\System32\CONTOSO.dll')

        # Act
        $objRequest = Get-RebootRequest -Before (New-TestRebootState) -After (New-TestRebootState -Renames $arrAfter) -TempRoot $script:arrTempRoots

        # Assert
        $objRequest.Requested | Should -BeTrue
        $objRequest.AddedEntries.Count | Should -Be 1
        $objRequest.IgnoredEntries.Count | Should -Be 1
    }

    It 'reports RebootRequested when the servicing flag appears' {
        # Act
        $objRequest = Get-RebootRequest -Before (New-TestRebootState) -After (New-TestRebootState -Cbs $true) -TempRoot $script:arrTempRoots

        # Assert
        $objRequest.Requested | Should -BeTrue
        $objRequest.Flags.Count | Should -Be 1
        $objRequest.Flags[0] | Should -BeExactly 'CbsRebootPending'
    }

    It 'reports RebootRequested when the Windows Update flag appears' {
        # Act
        $objRequest = Get-RebootRequest -Before (New-TestRebootState) -After (New-TestRebootState -WindowsUpdate $true) -TempRoot $script:arrTempRoots

        # Assert
        $objRequest.Requested | Should -BeTrue
        $objRequest.Flags.Count | Should -Be 1
        $objRequest.Flags[0] | Should -BeExactly 'WindowsUpdateRebootRequired'
    }

    It 'requests nothing when rename entries disappear' {
        $objRequest = Get-RebootRequest -Before (New-TestRebootState -Renames $script:arrOldTempEntries) -After (New-TestRebootState) -TempRoot $script:arrTempRoots
        $objRequest.Requested | Should -BeFalse
    }

    It 'returns string arrays, also when they are empty' {
        # Act
        $objRequest = Get-RebootRequest -Before (New-TestRebootState) -After (New-TestRebootState)

        # Assert
        , $objRequest.Flags | Should -BeOfType ([string[]])
        , $objRequest.AddedEntries | Should -BeOfType ([string[]])
        , $objRequest.IgnoredEntries | Should -BeOfType ([string[]])
    }
}

Describe 'Get-InstallFolderCandidate' {
    It 'returns the install location and the new program folders once' {
        # Arrange
        $objTarget = New-TestEntry -KeyName 'PuTTY' -DisplayName 'PuTTY' -InstallLocation '"C:\Program Files\PuTTY\"'
        $arrBefore = @('C:\Program Files\Common Files')
        $arrAfter = @('C:\Program Files\Common Files', 'C:\Program Files\putty', 'C:\Program Files (x86)\Helper')

        # Act
        $arrFolders = @(Get-InstallFolderCandidate -TargetEntry $objTarget -FolderBefore $arrBefore -FolderAfter $arrAfter)

        # Assert
        $arrFolders.Count | Should -Be 2
        $arrFolders[0] | Should -BeExactly 'C:\Program Files\PuTTY'
        $arrFolders[1] | Should -BeExactly 'C:\Program Files (x86)\Helper'
    }

    It 'never returns a folder that was present before the install' {
        # Arrange
        $objTarget = New-TestEntry -KeyName 'Shared' -DisplayName 'Shared' -InstallLocation 'C:\Program Files\Common Files\'

        # Act
        $arrFolders = @(Get-InstallFolderCandidate -TargetEntry $objTarget -FolderBefore @('C:\Program Files\Common Files') -FolderAfter @('C:\Program Files\Common Files'))

        # Assert
        $arrFolders.Count | Should -Be 0
    }

    It 'returns nothing when the entry has no install location and no folder is new' {
        $objTarget = New-TestEntry -KeyName 'NoLocation' -DisplayName 'NoLocation'
        @(Get-InstallFolderCandidate -TargetEntry $objTarget -FolderBefore @() -FolderAfter @()).Count | Should -Be 0
    }
}

Describe 'Test-UninstallResult' {
    BeforeAll {
        $script:objTarget = New-TestEntry -KeyName 'Target' -DisplayName 'Contoso Editor' -InstallLocation 'C:\Program Files\Contoso Editor'
        $script:arrProtected = @(
            (New-TestEntry -KeyName 'Keep1' -DisplayName 'Keep one'),
            (New-TestEntry -KeyName 'Keep2' -DisplayName 'Keep two'),
            (New-TestEntry -KeyName 'KB5000001')
        )
    }

    It 'verifies a clean uninstall, read through the mocked registry' {
        # Arrange
        Mock -CommandName Get-UninstallRegistryValue -MockWith { $script:arrProtected } -ParameterFilter { $RootPath -like 'HKLM:\SOFTWARE\Microsoft\*' }
        Mock -CommandName Get-UninstallRegistryValue -MockWith { }
        $arrAfter = @(Get-UninstallEntry)

        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $arrAfter -ProtectedEntry $script:arrProtected -RealExitCode 0

        # Assert
        $arrAfter.Count | Should -Be 3
        $objVerification.Verified | Should -BeTrue
        $objVerification.Leftovers.Count | Should -Be 0
        $objVerification.MissingProtected.Count | Should -Be 0
    }

    It 'reports the uninstall key that is still registered' {
        # Arrange
        Mock -CommandName Get-UninstallRegistryValue -MockWith { @($script:arrProtected) + @($script:objTarget) } -ParameterFilter { $RootPath -like 'HKLM:\SOFTWARE\Microsoft\*' }
        Mock -CommandName Get-UninstallRegistryValue -MockWith { }

        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter @(Get-UninstallEntry) -ProtectedEntry $script:arrProtected -RealExitCode 0

        # Assert
        $objVerification.Verified | Should -BeFalse
        $objVerification.Leftovers.Count | Should -Be 1
        $objVerification.Leftovers[0] | Should -BeLike 'uninstall key: *\Target'
    }

    It 'reports another key that carries the name of the target' {
        # Arrange
        $arrAfter = @($script:arrProtected) + @((New-TestEntry -KeyName 'Target_is1' -DisplayName 'Contoso Editor'))

        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $arrAfter -ProtectedEntry $script:arrProtected -RealExitCode 0

        # Assert
        $objVerification.Verified | Should -BeFalse
        $objVerification.Leftovers.Count | Should -Be 1
        $objVerification.Leftovers[0] | Should -BeLike 'uninstall key with the same name: *Target_is1'
    }

    It 'passes with an info line when an install folder is left but empty' {
        # Arrange
        $strFolder = Join-Path -Path $TestDrive -ChildPath 'EmptyLeft'
        [void](New-Item -Path $strFolder -ItemType Directory)
        $arrStates = @(Get-InstallFolderState -Folder @($strFolder) -InstallLocation $strFolder)

        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $script:arrProtected -ProtectedEntry $script:arrProtected -RealExitCode 0 -FolderState $arrStates

        # Assert
        $arrStates.Count | Should -Be 1
        $objVerification.Verified | Should -BeTrue
        $objVerification.Leftovers.Count | Should -Be 0
        $objVerification.Info.Count | Should -Be 1
        $objVerification.Info[0] | Should -BeExactly ('EmptyFolderLeft: {0}' -f $strFolder)
        Get-CaseStatus -DryRunExitCode 0 -DryRunMatchCount 1 -RealExitCode 0 -Verified $objVerification.Verified | Should -BeExactly 'Passed'
    }

    It 'passes when the folder holds only nested empty folders' {
        # Arrange
        $strFolder = Join-Path -Path $TestDrive -ChildPath 'NestedEmpty'
        [void](New-Item -Path (Join-Path -Path $strFolder -ChildPath 'a\b\c') -ItemType Directory -Force)
        [void](New-Item -Path (Join-Path -Path $strFolder -ChildPath 'd') -ItemType Directory -Force)
        $arrStates = @(Get-InstallFolderState -Folder @($strFolder))

        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $script:arrProtected -ProtectedEntry $script:arrProtected -RealExitCode 0 -FolderState $arrStates

        # Assert
        $arrStates.Count | Should -Be 1
        $arrStates[0].FileCount | Should -Be 0
        $objVerification.Verified | Should -BeTrue
        $objVerification.Info.Count | Should -Be 1
        $objVerification.Info[0] | Should -BeExactly ('EmptyFolderLeft: {0}' -f $strFolder)
    }

    It 'says that an empty folder is the vendor folder above the install folder' {
        # Arrange: VideoLAN is left and empty, VideoLAN\VLC is gone.
        $strVendor = Join-Path -Path $TestDrive -ChildPath 'VideoLAN'
        $strInstall = Join-Path -Path $strVendor -ChildPath 'VLC'
        [void](New-Item -Path $strVendor -ItemType Directory)
        $arrStates = @(Get-InstallFolderState -Folder @($strInstall, $strVendor) -InstallLocation ($strInstall + '\'))

        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $script:arrProtected -ProtectedEntry $script:arrProtected -RealExitCode 0 -FolderState $arrStates

        # Assert
        $arrStates.Count | Should -Be 1
        $arrStates[0].IsVendorParent | Should -BeTrue
        $objVerification.Verified | Should -BeTrue
        $objVerification.Info.Count | Should -Be 1
        $objVerification.Info[0] | Should -BeExactly ("EmptyFolderLeft: {0} (vendor folder above the install folder '{1}', which is gone)" -f $strVendor, $strInstall)
    }

    It 'fails when the folder still holds a file and names the file' {
        # Arrange
        $strFolder = Join-Path -Path $TestDrive -ChildPath 'OneFile'
        [void](New-Item -Path (Join-Path -Path $strFolder -ChildPath 'sub') -ItemType Directory -Force)
        $strFile = Join-Path -Path $strFolder -ChildPath 'sub\settings.ini'
        [System.IO.File]::WriteAllText($strFile, 'x')
        $arrStates = @(Get-InstallFolderState -Folder @($strFolder))

        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $script:arrProtected -ProtectedEntry $script:arrProtected -RealExitCode 0 -FolderState $arrStates

        # Assert
        $objVerification.Verified | Should -BeFalse
        $objVerification.Info.Count | Should -Be 0
        $objVerification.Leftovers.Count | Should -Be 1
        $objVerification.Leftovers[0] | Should -BeExactly ('install folder: {0} still holds 1 file(s): {1}' -f $strFolder, $strFile)
        Get-CaseStatus -DryRunExitCode 0 -DryRunMatchCount 1 -RealExitCode 0 -Verified $objVerification.Verified | Should -BeExactly 'Failed'
    }

    It 'names only the first five files and puts a program file first' {
        # Arrange
        $strFolder = Join-Path -Path $TestDrive -ChildPath 'ManyFiles'
        [void](New-Item -Path $strFolder -ItemType Directory)
        foreach ($strName in @('a.txt', 'b.txt', 'c.txt', 'd.txt', 'e.txt', 'f.txt', 'unins000.exe')) {
            [System.IO.File]::WriteAllText((Join-Path -Path $strFolder -ChildPath $strName), 'x')
        }

        # Act
        $arrStates = @(Get-InstallFolderState -Folder @($strFolder))
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $script:arrProtected -ProtectedEntry $script:arrProtected -RealExitCode 0 -FolderState $arrStates

        # Assert
        $arrStates.Count | Should -Be 1
        $arrStates[0].FileCount | Should -Be 7
        $arrStates[0].FirstFiles.Count | Should -Be 5
        $arrStates[0].FirstFiles[0] | Should -BeLike '*\unins000.exe'
        $objVerification.Verified | Should -BeFalse
        $objVerification.Leftovers.Count | Should -Be 1
        $objVerification.Leftovers[0] | Should -BeLike '*still holds 7 file(s): *unins000.exe, *a.txt, *b.txt, *c.txt, *d.txt'
        $objVerification.Leftovers[0] | Should -Not -BeLike '*e.txt*'
    }

    It 'counts a hidden file as a file' {
        # Arrange
        $strFolder = Join-Path -Path $TestDrive -ChildPath 'HiddenFile'
        [void](New-Item -Path $strFolder -ItemType Directory)
        $strFile = Join-Path -Path $strFolder -ChildPath 'hidden.dat'
        [System.IO.File]::WriteAllText($strFile, 'x')
        [System.IO.File]::SetAttributes($strFile, [System.IO.FileAttributes]::Hidden)

        # Act
        $arrStates = @(Get-InstallFolderState -Folder @($strFolder))

        # Assert
        $arrStates.Count | Should -Be 1
        $arrStates[0].FileCount | Should -Be 1
    }

    It 'gives no folder state for a folder that is gone' {
        @(Get-InstallFolderState -Folder @((Join-Path -Path $TestDrive -ChildPath 'Gone'), '')).Count | Should -Be 0
    }

    It 'reports an exit code that is not 0, also when nothing is left' {
        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $script:arrProtected -ProtectedEntry $script:arrProtected -RealExitCode 2

        # Assert
        $objVerification.Verified | Should -BeFalse
        $objVerification.Leftovers.Count | Should -Be 1
        $objVerification.Leftovers[0] | Should -BeExactly 'exit code: 2'
    }

    It 'reports a protected program that is no longer registered' {
        # Arrange: Keep two and the entry without a name are gone.
        $arrAfter = @($script:arrProtected[0])

        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $arrAfter -ProtectedEntry $script:arrProtected -RealExitCode 0

        # Assert
        $objVerification.Verified | Should -BeFalse
        $objVerification.MissingProtected.Count | Should -Be 2
        $objVerification.MissingProtected[0] | Should -BeExactly 'Keep two'
        $objVerification.MissingProtected[1] | Should -BeLike '*\KB5000001'
        $objVerification.Leftovers.Count | Should -Be 2
        $objVerification.Leftovers[0] | Should -BeExactly 'protected program no longer registered: Keep two'
    }

    It 'reports a protected folder that was removed' {
        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter $script:arrProtected -ProtectedEntry $script:arrProtected -RealExitCode 0 -MissingProtectedFolder @('C:\Program Files\Common Files')

        # Assert
        $objVerification.Verified | Should -BeFalse
        $objVerification.Leftovers.Count | Should -Be 1
        $objVerification.Leftovers[0] | Should -BeExactly 'protected folder removed: C:\Program Files\Common Files'
    }

    It 'returns string arrays, also when they are empty' {
        # Act
        $objVerification = Test-UninstallResult -TargetEntry $script:objTarget -EntryAfter @() -ProtectedEntry @() -RealExitCode 0

        # Assert
        , $objVerification.Leftovers | Should -BeOfType ([string[]])
        , $objVerification.Info | Should -BeOfType ([string[]])
        , $objVerification.MissingProtected | Should -BeOfType ([string[]])
    }
}

Describe 'Get-CaseStatus' {
    It 'passes only when every condition holds' {
        Get-CaseStatus -DryRunExitCode 0 -DryRunMatchCount 1 -RealExitCode 0 -Verified $true | Should -BeExactly 'Passed'
    }

    It 'fails for dry run exit <DryRunExitCode>, <DryRunMatchCount> match(es), real exit <RealExitCode>, verified <Verified>' -TestCases @(
        @{ DryRunExitCode = 4; DryRunMatchCount = 1; RealExitCode = 0; Verified = $true }
        @{ DryRunExitCode = 0; DryRunMatchCount = 2; RealExitCode = 0; Verified = $true }
        @{ DryRunExitCode = 0; DryRunMatchCount = 0; RealExitCode = 0; Verified = $true }
        @{ DryRunExitCode = 0; DryRunMatchCount = -1; RealExitCode = 0; Verified = $true }
        @{ DryRunExitCode = 0; DryRunMatchCount = 1; RealExitCode = 2; Verified = $true }
        @{ DryRunExitCode = 0; DryRunMatchCount = 1; RealExitCode = 0; Verified = $false }
    ) {
        param ($DryRunExitCode, $DryRunMatchCount, $RealExitCode, $Verified)
        Get-CaseStatus -DryRunExitCode $DryRunExitCode -DryRunMatchCount $DryRunMatchCount -RealExitCode $RealExitCode -Verified $Verified | Should -BeExactly 'Failed'
    }
}

Describe 'Files of the lab tool' {
    BeforeAll {
        $script:arrLabFiles = @(Get-ChildItem -LiteralPath $PSScriptRoot -File | Where-Object { $_.Extension -in @('.ps1', '.md') })
    }

    It 'holds only ASCII bytes and no byte order mark' {
        $script:arrLabFiles.Count | Should -BeGreaterThan 0
        foreach ($objFile in $script:arrLabFiles) {
            $arrBytes = [System.IO.File]::ReadAllBytes($objFile.FullName)
            @($arrBytes | Where-Object { $_ -gt 127 }).Count | Should -Be 0 -Because ('{0} must be plain ASCII' -f $objFile.Name)
        }
    }

    It 'parses without a syntax error' {
        $arrScripts = @($script:arrLabFiles | Where-Object { $_.Extension -eq '.ps1' })
        $arrScripts.Count | Should -BeGreaterThan 0
        foreach ($objFile in $arrScripts) {
            $arrTokens = $null
            $arrErrors = $null
            [void][System.Management.Automation.Language.Parser]::ParseFile($objFile.FullName, [ref]$arrTokens, [ref]$arrErrors)
            @($arrErrors).Count | Should -Be 0 -Because ('{0} must parse' -f $objFile.Name)
        }
    }
}

Describe 'ConvertTo-NativeArgumentString' {
    It 'leaves plain arguments as they are' {
        ConvertTo-NativeArgumentString -Argument @('uninstall', '--exact', '/J=VeryGood', '--format=json') | Should -BeExactly 'uninstall --exact /J=VeryGood --format=json'
    }

    It 'quotes an argument that holds a space' {
        ConvertTo-NativeArgumentString -Argument @('--name', 'PuTTY release 0.85 (64-bit)', '/N') | Should -BeExactly '--name "PuTTY release 0.85 (64-bit)" /N'
    }

    It 'escapes a double quote' {
        ConvertTo-NativeArgumentString -Argument @('a"b c') | Should -BeExactly '"a\"b c"'
    }

    It 'doubles the backslashes at the end of a quoted argument' {
        ConvertTo-NativeArgumentString -Argument @('C:\dir with space\') | Should -BeExactly '"C:\dir with space\\"'
    }

    It 'keeps an empty argument' {
        ConvertTo-NativeArgumentString -Argument @('a', '', 'b') | Should -BeExactly 'a "" b'
    }

    It 'returns an empty string for no argument' {
        ConvertTo-NativeArgumentString -Argument @() | Should -BeExactly ''
    }
}

Describe 'Invoke-LabProcess' {
    BeforeAll {
        $script:strCmd = Join-Path -Path $env:SystemRoot -ChildPath 'System32\cmd.exe'
        $script:strPowerShell = (Get-Process -Id $PID).Path
    }

    It 'returns the exit code and keeps standard output and standard error apart' {
        # Act
        $objRun = Invoke-LabProcess -FilePath $script:strCmd -ArgumentList @('/c', 'echo hello& echo oops 1>&2& exit /b 3') -TimeoutSeconds 60

        # Assert
        $objRun.TimedOut | Should -BeFalse
        $objRun.ExitCode | Should -Be 3
        $objRun.Output.Trim() | Should -BeExactly 'hello'
        $objRun.ErrorOutput.Trim() | Should -BeExactly 'oops'
    }

    It 'returns exit code 0 and all lines of a longer output' {
        # Act
        $objRun = Invoke-LabProcess -FilePath $script:strCmd -ArgumentList @('/c', 'for /L %i in (1,1,200) do @echo line %i') -TimeoutSeconds 60

        # Assert
        $objRun.ExitCode | Should -Be 0
        @($objRun.Output -split "`r?`n" | Where-Object { $_ -like 'line *' }).Count | Should -Be 200
    }

    It 'stops the process that it started when the time is up and reports the timeout' {
        # Act
        $objRun = Invoke-LabProcess -FilePath $script:strPowerShell -ArgumentList @('-NoProfile', '-NonInteractive', '-Command', 'Start-Sleep -Seconds 120') -TimeoutSeconds 2

        # Assert
        $objRun.TimedOut | Should -BeTrue
        $objRun.ExitCode | Should -Be -1
    }

    It 'throws when the program does not exist' {
        { Invoke-LabProcess -FilePath (Join-Path -Path $TestDrive -ChildPath 'no-such-program.exe') -TimeoutSeconds 5 } | Should -Throw
    }
}

Describe 'Get-ReportLeftInstalled' {
    It 'returns the names of every case once' {
        # Arrange
        $strReport = '[ { "Case": "a", "LeftInstalled": [ "VLC media player" ] }, { "Case": "b", "LeftInstalled": [] }, { "Case": "c", "LeftInstalled": [ "vlc media player", "WinSCP" ] } ]'

        # Act
        $arrNames = @(Get-ReportLeftInstalled -ReportText $strReport)

        # Assert
        $arrNames.Count | Should -Be 2
        $arrNames[0] | Should -BeExactly 'VLC media player'
        $arrNames[1] | Should -BeExactly 'WinSCP'
    }

    It 'reads a report that holds one case' {
        @(Get-ReportLeftInstalled -ReportText '[ { "Case": "a", "LeftInstalled": [ "WinSCP" ] } ]').Count | Should -Be 1
    }

    It 'returns nothing for a report of an older version, an empty report or bad text' {
        @(Get-ReportLeftInstalled -ReportText '[ { "Case": "a", "Status": "Failed" } ]').Count | Should -Be 0
        @(Get-ReportLeftInstalled -ReportText '[]').Count | Should -Be 0
        @(Get-ReportLeftInstalled -ReportText '').Count | Should -Be 0
        @(Get-ReportLeftInstalled -ReportText 'not json {').Count | Should -Be 0
        @(Get-ReportLeftInstalled -ReportText '[ 1, "text", null ]').Count | Should -Be 0
    }
}

Describe 'Get-LabExitCode' {
    It 'returns <Expected> for <Statuses>' -TestCases @(
        @{ Statuses = @('Passed', 'Passed'); Expected = 0 }
        @{ Statuses = @('Passed', 'Skipped'); Expected = 0 }
        @{ Statuses = @('Passed', 'Failed'); Expected = 1 }
        @{ Statuses = @('Skipped', 'Aborted'); Expected = 1 }
        @{ Statuses = @('Skipped', 'Skipped'); Expected = 3 }
        @{ Statuses = @(); Expected = 3 }
    ) {
        param ($Statuses, $Expected)
        $arrResults = @($Statuses | ForEach-Object { [pscustomobject]@{ Status = $_ } })
        Get-LabExitCode -Result $arrResults | Should -Be $Expected
    }
}

Describe 'Invoke-InstallerTypeCase' {
    BeforeAll {
        function New-TestRebootState {
            param ([bool]$Cbs = $false, [bool]$WindowsUpdate = $false, [string[]]$Renames = @())
            return [pscustomobject]@{ CbsRebootPending = $Cbs; WindowsUpdateRebootRequired = $WindowsUpdate; PendingFileRenameEntries = [string[]]$Renames }
        }

        function New-TestRun {
            param ([int]$ExitCode = 0, [string]$Output = '', [bool]$TimedOut = $false)
            return [pscustomobject]@{ ExitCode = $ExitCode; Output = $Output; ErrorOutput = ''; TimedOut = $TimedOut }
        }

        function Invoke-TestCase {
            param ([string[]]$KnownLeftInstalled = @(), [int]$SettleTimeoutSeconds = 0)
            return Invoke-InstallerTypeCase -Case $script:objCase -BcuConsolePath $script:strFakeBcu -WingetCommand $script:strFakeWinget -SettleTimeoutSeconds $SettleTimeoutSeconds -KnownLeftInstalled $KnownLeftInstalled
        }

        # The two program paths do not exist. A step that is not replaced by a
        # mock cannot start winget or BCU-console.
        $script:strFakeWinget = Join-Path -Path $TestDrive -ChildPath 'not-real\winget-not-real.exe'
        $script:strFakeBcu = Join-Path -Path $TestDrive -ChildPath 'not-real\BCU-console-not-real.exe'
        $script:objCase = @(Select-InstallerTypeCase -CaseTable @(Get-InstallerTypeCase) -CaseId 'putty-msi')[0]
        $script:arrBase = @((New-TestEntry -KeyName 'Keep1' -DisplayName 'Keep one'), (New-TestEntry -KeyName 'Keep2' -DisplayName 'Keep two'))
        $script:objPutty = New-TestEntry -KeyName '{PUTTY}' -DisplayName 'PuTTY release 0.86 (64-bit)' -Publisher 'Simon Tatham'
        $script:strOneMatch = '{ "ExitCode": 0, "Matched": [ { "DisplayName": "PuTTY release 0.86 (64-bit)" } ] }'
    }

    BeforeEach {
        $script:listCalls = New-Object -TypeName 'System.Collections.Generic.List[string]'
        $script:listProcessCalls = New-Object -TypeName 'System.Collections.Generic.List[pscustomobject]'

        # Readings of the uninstall keys: before, after the install, then
        # after the uninstall. The last reading repeats.
        $script:listEntryReadings = New-Object -TypeName 'System.Collections.Generic.List[object[]]'
        $script:listEntryReadings.Add([object[]]$script:arrBase)
        $script:listEntryReadings.Add([object[]](@($script:arrBase) + @($script:objPutty)))
        $script:listEntryReadings.Add([object[]]$script:arrBase)
        $script:intEntryReading = 0

        $script:listRebootStates = New-Object -TypeName 'System.Collections.Generic.List[pscustomobject]'
        $script:listRebootStates.Add((New-TestRebootState))
        $script:intRebootReading = 0

        $script:listInstallRuns = New-Object -TypeName 'System.Collections.Generic.List[pscustomobject]'
        $script:listInstallRuns.Add((New-TestRun))
        $script:intInstallRun = 0
        $script:objDryRun = New-TestRun -Output $script:strOneMatch
        $script:objRealRun = New-TestRun -Output '{ "ExitCode": 0 }'
        $script:boolDryRunThrows = $false
        $script:arrFolderStates = @()

        Mock -CommandName Get-UninstallEntry -MockWith {
            $script:listCalls.Add('ReadEntries')
            $intIndex = [System.Math]::Min($script:intEntryReading, $script:listEntryReadings.Count - 1)
            $script:intEntryReading++
            $script:listEntryReadings[$intIndex]
        }
        Mock -CommandName Get-ProgramFolder -MockWith { $env:SystemRoot }
        Mock -CommandName Get-PendingRebootState -MockWith {
            $intIndex = [System.Math]::Min($script:intRebootReading, $script:listRebootStates.Count - 1)
            $script:intRebootReading++
            $script:listRebootStates[$intIndex]
        }
        Mock -CommandName Get-InstallFolderState -MockWith { $script:arrFolderStates }
        Mock -CommandName Start-Sleep -MockWith { }
        Mock -CommandName Write-Host -MockWith { }
        Mock -CommandName Invoke-LabProcess -MockWith {
            $strKind = 'Real'
            if ($FilePath -eq $script:strFakeWinget) {
                $strKind = 'Install'
            } elseif ($ArgumentList -contains '/N') {
                $strKind = 'DryRun'
            }
            $script:listCalls.Add($strKind)
            $script:listProcessCalls.Add([pscustomobject]@{ Kind = $strKind; FilePath = $FilePath; ArgumentList = [string[]]$ArgumentList; TimeoutSeconds = $TimeoutSeconds })
            if ($strKind -eq 'Install') {
                $intIndex = [System.Math]::Min($script:intInstallRun, $script:listInstallRuns.Count - 1)
                $script:intInstallRun++
                return $script:listInstallRuns[$intIndex]
            }
            if ($strKind -eq 'DryRun') {
                if ($script:boolDryRunThrows) {
                    throw 'the dry run could not start'
                }
                return $script:objDryRun
            }
            return $script:objRealRun
        }
    }

    It 'runs install, dry run, real run and verification in this order and passes' {
        # Act
        $objResult = Invoke-TestCase

        # Assert
        ($script:listCalls -join ',') | Should -BeExactly 'ReadEntries,Install,ReadEntries,DryRun,Real,ReadEntries,ReadEntries'
        $objResult.Status | Should -BeExactly 'Passed'
        $objResult.Verified | Should -BeTrue
        $objResult.BcuName | Should -BeExactly 'PuTTY release 0.86 (64-bit)'
        $objResult.InstallExit | Should -Be 0
        $objResult.DryRunExit | Should -Be 0
        $objResult.DryRunMatches | Should -Be 1
        $objResult.RealExit | Should -Be 0
        $objResult.Reason | Should -BeExactly ''
        $objResult.LeftInstalled.Count | Should -Be 0
    }

    It 'passes the documented commands and the time limits to the programs' {
        # Act
        [void](Invoke-TestCase)

        # Assert
        $script:listProcessCalls.Count | Should -Be 3
        $objInstall = $script:listProcessCalls[0]
        $objInstall.FilePath | Should -BeExactly $script:strFakeWinget
        ($objInstall.ArgumentList -join ' ') | Should -BeExactly 'install --id PuTTY.PuTTY --exact --silent --scope machine --installer-type msi --accept-package-agreements --accept-source-agreements --disable-interactivity'
        $objInstall.TimeoutSeconds | Should -Be 600
        $objDry = $script:listProcessCalls[1]
        $objDry.FilePath | Should -BeExactly $script:strFakeBcu
        ($objDry.ArgumentList -join '|') | Should -BeExactly 'uninstall|--name|PuTTY release 0.86 (64-bit)|--exact|/N|--format=json|--quiet'
        $objDry.TimeoutSeconds | Should -Be 900
        $objReal = $script:listProcessCalls[2]
        ($objReal.ArgumentList -join '|') | Should -BeExactly 'uninstall|--name|PuTTY release 0.86 (64-bit)|--exact|/Q|/U|/J=VeryGood|--format=json|--quiet'
        $objReal.TimeoutSeconds | Should -Be 900
    }

    It 'skips without any program start when the program was installed before the run' {
        # Arrange
        $script:listEntryReadings.Clear()
        $script:listEntryReadings.Add([object[]](@($script:arrBase) + @($script:objPutty)))

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Skipped'
        $objResult.Reason | Should -BeLike "'PuTTY release 0.86 (64-bit)' was installed before the run. *"
        $objResult.Reason | Should -Not -BeLike '*earlier failed case*'
        $objResult.LeftInstalled.Count | Should -Be 0
        Should -Invoke -CommandName Invoke-LabProcess -Times 0 -Exactly
    }

    It 'says that an earlier failed case left the program and keeps it in LeftInstalled' {
        # Arrange
        $script:listEntryReadings.Clear()
        $script:listEntryReadings.Add([object[]](@($script:arrBase) + @($script:objPutty)))

        # Act
        $objResult = Invoke-TestCase -KnownLeftInstalled @('PuTTY release 0.86 (64-bit)')

        # Assert
        $objResult.Status | Should -BeExactly 'Skipped'
        $objResult.Reason | Should -BeLike "'PuTTY release 0.86 (64-bit)' was installed before the run (left by an earlier failed case).*"
        $objResult.LeftInstalled.Count | Should -Be 1
        $objResult.LeftInstalled[0] | Should -BeExactly 'PuTTY release 0.86 (64-bit)'
        Should -Invoke -CommandName Invoke-LabProcess -Times 0 -Exactly
    }

    It 'aborts without any program start when the servicing flag is set before the install' {
        # Arrange
        $script:listRebootStates.Clear()
        $script:listRebootStates.Add((New-TestRebootState -Cbs $true))

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Aborted'
        $objResult.Reason | Should -BeLike '*pending restart before the install*'
        Should -Invoke -CommandName Invoke-LabProcess -Times 0 -Exactly
    }

    It 'does not abort for temp rename entries that were pending before the install' {
        # Arrange
        $script:listRebootStates.Clear()
        $script:listRebootStates.Add((New-TestRebootState -Renames @('\??\C:\Users\labadmin\AppData\Local\Temp\~nsu1.tmp\Un.exe', '\??\C:\Users\labadmin\AppData\Local\Temp\iu-14D2N.tmp\_unins.tmp')))

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Passed'
        $objResult.RebootRequested | Should -BeFalse
    }

    It 'aborts with RebootRequested and starts no uninstall when the install adds a rename entry outside the temp folders' {
        # Arrange
        $script:listRebootStates.Add((New-TestRebootState -Renames @('\??\C:\Program Files\PuTTY\putty.exe')))
        $script:listEntryReadings.RemoveAt(2)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Aborted'
        $objResult.RebootRequested | Should -BeTrue
        $objResult.RebootEntries.Count | Should -Be 1
        $objResult.RebootEntries[0] | Should -BeExactly '\??\C:\Program Files\PuTTY\putty.exe'
        $objResult.Reason | Should -BeLike 'RebootRequested: *'
        ($script:listProcessCalls | ForEach-Object { $_.Kind }) -join ',' | Should -BeExactly 'Install'
        $objResult.LeftInstalled.Count | Should -Be 1
        $objResult.Reason | Should -BeLike '*may still be installed: PuTTY release 0.86 (64-bit).'
    }

    It 'tries the next winget installer type when the first one is not available' {
        # Arrange
        $script:listInstallRuns.Clear()
        $script:listInstallRuns.Add((New-TestRun -ExitCode -1978335216))
        $script:listInstallRuns.Add((New-TestRun))

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Passed'
        $arrInstalls = @($script:listProcessCalls | Where-Object { $_.Kind -eq 'Install' })
        $arrInstalls.Count | Should -Be 2
        $arrInstalls[0].ArgumentList | Should -Contain 'msi'
        $arrInstalls[1].ArgumentList | Should -Contain 'wix'
    }

    It 'skips and starts no uninstall when winget has no installer of the type' {
        # Arrange
        $script:listInstallRuns.Clear()
        $script:listInstallRuns.Add((New-TestRun -ExitCode -1978335216))
        $script:listEntryReadings.Clear()
        $script:listEntryReadings.Add([object[]]$script:arrBase)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Skipped'
        $objResult.InstallExit | Should -Be -1978335216
        ($script:listProcessCalls | ForEach-Object { $_.Kind }) -join ',' | Should -BeExactly 'Install,Install'
    }

    It 'fails and names the program when winget fails after the installer registered its key' {
        # Arrange
        $script:listInstallRuns.Clear()
        $script:listInstallRuns.Add((New-TestRun -ExitCode 1603))
        $script:listEntryReadings.RemoveAt(2)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.Reason | Should -BeExactly 'winget install failed with exit 1603. Programs that may still be installed: PuTTY release 0.86 (64-bit).'
        $objResult.LeftInstalled.Count | Should -Be 1
        $objResult.LeftInstalled[0] | Should -BeExactly 'PuTTY release 0.86 (64-bit)'
        ($script:listProcessCalls | ForEach-Object { $_.Kind }) -join ',' | Should -BeExactly 'Install'
    }

    It 'fails without a left-installed note when winget fails and nothing was registered' {
        # Arrange
        $script:listInstallRuns.Clear()
        $script:listInstallRuns.Add((New-TestRun -ExitCode 1603))
        $script:listEntryReadings.Clear()
        $script:listEntryReadings.Add([object[]]$script:arrBase)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.Reason | Should -BeExactly 'winget install failed with exit 1603.'
        $objResult.LeftInstalled.Count | Should -Be 0
    }

    It 'fails with timed out and starts no uninstall when winget does not finish in time' {
        # Arrange
        $script:listInstallRuns.Clear()
        $script:listInstallRuns.Add((New-TestRun -ExitCode -1 -TimedOut $true))
        $script:listEntryReadings.RemoveAt(2)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.Reason | Should -BeLike 'winget install timed out after 600 seconds.*'
        $objResult.InstallExit | Should -BeNullOrEmpty
        $objResult.LeftInstalled.Count | Should -Be 1
        ($script:listProcessCalls | ForEach-Object { $_.Kind }) -join ',' | Should -BeExactly 'Install'
    }

    It 'does not start the real run when the dry run matches two applications' {
        # Arrange
        $script:objDryRun = New-TestRun -ExitCode 4 -Output '{ "ExitCode": 4, "Matched": [ {}, {} ] }'
        $script:listEntryReadings.RemoveAt(2)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.DryRunExit | Should -Be 4
        $objResult.DryRunMatches | Should -Be 2
        $objResult.RealExit | Should -BeNullOrEmpty
        ($script:listProcessCalls | ForEach-Object { $_.Kind }) -join ',' | Should -BeExactly 'Install,DryRun'
        $objResult.Reason | Should -BeLike '*Nothing was uninstalled. Programs that may still be installed: PuTTY release 0.86 (64-bit).'
        $objResult.LeftInstalled.Count | Should -Be 1
    }

    It 'does not start the real run when the dry run output cannot be read' {
        # Arrange
        $script:objDryRun = New-TestRun -Output 'not json'
        $script:listEntryReadings.RemoveAt(2)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.DryRunMatches | Should -Be -1
        ($script:listProcessCalls | ForEach-Object { $_.Kind }) -join ',' | Should -BeExactly 'Install,DryRun'
    }

    It 'fails with timed out when the dry run does not finish in time' {
        # Arrange
        $script:objDryRun = New-TestRun -ExitCode -1 -TimedOut $true
        $script:listEntryReadings.RemoveAt(2)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.Reason | Should -BeLike 'The BCU-console dry run timed out after 900 seconds.*'
        ($script:listProcessCalls | ForEach-Object { $_.Kind }) -join ',' | Should -BeExactly 'Install,DryRun'
    }

    It 'fails with timed out and names the program when the real run does not finish in time' {
        # Arrange
        $script:objRealRun = New-TestRun -ExitCode -1 -TimedOut $true
        $script:listEntryReadings.RemoveAt(2)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.Reason | Should -BeLike 'The BCU-console uninstall timed out after 900 seconds.*may still be installed: PuTTY release 0.86 (64-bit).'
        $objResult.RealExit | Should -BeNullOrEmpty
        $objResult.LeftInstalled.Count | Should -Be 1
    }

    It 'fails and names the program when a step throws after the install' {
        # Arrange
        $script:boolDryRunThrows = $true
        $script:listEntryReadings.RemoveAt(2)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.Reason | Should -BeExactly 'Unexpected error: the dry run could not start. Programs that may still be installed: PuTTY release 0.86 (64-bit).'
        $objResult.LeftInstalled.Count | Should -Be 1
    }

    It 'fails and names the program when the uninstall key is still registered after the real run' {
        # Arrange
        $script:listEntryReadings.RemoveAt(2)

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.Verified | Should -BeFalse
        $objResult.Leftovers.Count | Should -Be 1
        $objResult.Leftovers[0] | Should -BeLike 'uninstall key: *'
        $objResult.Reason | Should -BeLike 'The uninstall is not verified: uninstall key: *. Programs that may still be installed: PuTTY release 0.86 (64-bit).'
        $objResult.LeftInstalled.Count | Should -Be 1
    }

    It 'fails when the real run exits with an error, also when the program is gone' {
        # Arrange
        $script:objRealRun = New-TestRun -ExitCode 2

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Failed'
        $objResult.RealExit | Should -Be 2
        $objResult.Reason | Should -BeExactly 'The uninstall is not verified: exit code: 2.'
        $objResult.LeftInstalled.Count | Should -Be 0
    }

    It 'passes with an info line when only an empty install folder is left' {
        # Arrange
        $script:arrFolderStates = @([pscustomobject]@{ Path = 'C:\Program Files\PuTTY'; FileCount = 0; FirstFiles = [string[]]@(); IsVendorParent = $false; InstallLocation = '' })

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Passed'
        $objResult.Info.Count | Should -Be 1
        $objResult.Info[0] | Should -BeExactly 'EmptyFolderLeft: C:\Program Files\PuTTY'
    }

    It 'passes and lists a dependency that the package installed and the uninstall left' {
        # Arrange
        $objDependency = New-TestEntry -KeyName 'VC' -DisplayName 'Microsoft Visual C++ 2022 X64 Minimum Runtime' -Publisher 'Microsoft Corporation'
        $script:listEntryReadings.Clear()
        $script:listEntryReadings.Add([object[]]$script:arrBase)
        $script:listEntryReadings.Add([object[]](@($script:arrBase) + @($objDependency, $script:objPutty)))
        $script:listEntryReadings.Add([object[]](@($script:arrBase) + @($objDependency)))

        # Act
        $objResult = Invoke-TestCase

        # Assert
        $objResult.Status | Should -BeExactly 'Passed'
        $objResult.LeftInstalled.Count | Should -Be 1
        $objResult.LeftInstalled[0] | Should -BeExactly 'Microsoft Visual C++ 2022 X64 Minimum Runtime'
        $objResult.Info.Count | Should -Be 1
        $objResult.Info[0] | Should -BeExactly 'LeftInstalled: Microsoft Visual C++ 2022 X64 Minimum Runtime'
    }
}

Describe 'Invoke-InstallerTypeLab' {
    BeforeAll {
        function New-TestCaseResult {
            param ([string]$CaseId, [string]$Status, [string[]]$LeftInstalled = @())
            return [pscustomobject]@{
                Case = $CaseId; WingetId = 'x'; InstallerType = 'msi'; BcuName = ''; InstallExit = $null; DryRunExit = $null; DryRunMatches = $null; RealExit = $null
                Verified = ($Status -eq 'Passed'); Leftovers = [string[]]@(); Info = [string[]]@(); LeftInstalled = [string[]]$LeftInstalled
                RebootRequested = $false; RebootEntries = [string[]]@(); RebootInfo = [string[]]@(); Seconds = 0; Status = $Status; Reason = ''
            }
        }

        # A folder with an empty file named BCU-console.exe and a command file
        # in place of winget. Neither can install or uninstall anything, also
        # if a mock is not in effect.
        $script:strBcuFolder = Join-Path -Path $TestDrive -ChildPath 'bcu'
        [void](New-Item -Path $script:strBcuFolder -ItemType Directory)
        [System.IO.File]::WriteAllText((Join-Path -Path $script:strBcuFolder -ChildPath 'BCU-console.exe'), '')
        $script:strFakeWinget = Join-Path -Path $TestDrive -ChildPath 'fake-winget.cmd'
        [System.IO.File]::WriteAllText($script:strFakeWinget, "@exit /b 1`r`n")
    }

    BeforeEach {
        $script:strReport = Join-Path -Path $TestDrive -ChildPath ('report-{0}.json' -f [System.Guid]::NewGuid().ToString('N'))
        $script:hashtableStatus = @{}
        $script:listCaseCalls = New-Object -TypeName 'System.Collections.Generic.List[pscustomobject]'
        $script:objModel = [pscustomobject]@{ Manufacturer = 'Microsoft Corporation'; Model = 'Virtual Machine' }
        $script:boolElevated = $true

        Mock -CommandName Invoke-InstallerTypeCase -MockWith {
            $script:listCaseCalls.Add([pscustomobject]@{ CaseId = $Case.Id; BcuConsolePath = $BcuConsolePath; WingetCommand = $WingetCommand; SettleTimeoutSeconds = $SettleTimeoutSeconds; InstallTimeoutSeconds = $InstallTimeoutSeconds; UninstallTimeoutSeconds = $UninstallTimeoutSeconds; KnownLeftInstalled = [string[]]$KnownLeftInstalled })
            $strStatus = 'Passed'
            if ($script:hashtableStatus.ContainsKey($Case.Id)) {
                $strStatus = $script:hashtableStatus[$Case.Id]
            }
            $arrLeft = @()
            if ($strStatus -eq 'Failed') {
                $arrLeft = @(('left by {0}' -f $Case.Id))
            }
            New-TestCaseResult -CaseId $Case.Id -Status $strStatus -LeftInstalled $arrLeft
        }
        Mock -CommandName Get-LabComputerModel -MockWith { $script:objModel }
        Mock -CommandName Test-LabSessionElevated -MockWith { $script:boolElevated }
        Mock -CommandName Write-Host -MockWith { }
        Mock -CommandName Write-Warning -MockWith { }
    }

    It 'refuses with 2 before any other step when -ConfirmDisposableVm is absent' {
        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
        Should -Invoke -CommandName Get-LabComputerModel -Times 0 -Exactly
        Test-Path -LiteralPath $script:strReport | Should -BeFalse
        Should -Invoke -CommandName Write-Warning -Times 1 -Exactly -ParameterFilter { $Message -like 'Refused: *-ConfirmDisposableVm*' }
    }

    It 'refuses with 2 on a computer that is not a virtual machine' {
        # Arrange
        $script:objModel = [pscustomobject]@{ Manufacturer = 'Dell Inc.'; Model = 'Precision 5680' }

        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
        Test-Path -LiteralPath $script:strReport | Should -BeFalse
    }

    It 'refuses with 2 in a session that is not elevated' {
        # Arrange
        $script:boolElevated = $false

        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
    }

    It 'exits with 2 and runs no case when BCU-console.exe is not in the folder' {
        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $TestDrive -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
    }

    It 'exits with 2 and runs no case when winget is not available' {
        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath (Join-Path -Path $TestDrive -ChildPath 'no-winget.exe') -ConfirmDisposableVm $true

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
    }

    It 'exits with 2 and runs no case for an unknown case Id' {
        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true -Cases 'putty-msi', 'no-such-case'

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
        Should -Invoke -CommandName Write-Warning -Times 1 -Exactly -ParameterFilter { $Message -like "Refused: Unknown case 'no-such-case'*" }
    }

    It 'exits with 2 and runs no case when the report file cannot be written' {
        # Arrange
        $strBadReport = Join-Path -Path $TestDrive -ChildPath 'no-such-folder\report.json'

        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $strBadReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
        Should -Invoke -CommandName Write-Warning -Times 1 -Exactly -ParameterFilter { $Message -like 'Refused: the report file *' }
    }

    It 'exits with 0, runs the selected cases in order and writes the report' {
        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true -Cases 'vlc-nsis', 'putty-msi' -SettleSeconds 5 -InstallTimeoutSeconds 11 -UninstallTimeoutSeconds 22

        # Assert
        $intExitCode | Should -Be 0
        $script:listCaseCalls.Count | Should -Be 2
        $script:listCaseCalls[0].CaseId | Should -BeExactly 'putty-msi'
        $script:listCaseCalls[1].CaseId | Should -BeExactly 'vlc-nsis'
        $script:listCaseCalls[0].BcuConsolePath | Should -BeExactly (Join-Path -Path $script:strBcuFolder -ChildPath 'BCU-console.exe')
        $script:listCaseCalls[0].WingetCommand | Should -BeExactly $script:strFakeWinget
        $script:listCaseCalls[0].SettleTimeoutSeconds | Should -Be 5
        $script:listCaseCalls[0].InstallTimeoutSeconds | Should -Be 11
        $script:listCaseCalls[0].UninstallTimeoutSeconds | Should -Be 22
        $arrReport = @(Get-Content -LiteralPath $script:strReport -Raw | ConvertFrom-Json | ForEach-Object { $_ })
        $arrReport.Count | Should -Be 2
        $arrReport[0].Case | Should -BeExactly 'putty-msi'
        $arrReport[0].Status | Should -BeExactly 'Passed'
        @($arrReport[0].PSObject.Properties.Name) | Should -Contain 'LeftInstalled'
    }

    It 'uses the default time limits of 600 and 900 seconds' {
        # Act
        [void](Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true -Cases 'putty-msi')

        # Assert
        $script:listCaseCalls.Count | Should -Be 1
        $script:listCaseCalls[0].InstallTimeoutSeconds | Should -Be 600
        $script:listCaseCalls[0].UninstallTimeoutSeconds | Should -Be 900
    }

    It 'exits with 1 when a case failed and still runs the other cases' {
        # Arrange
        $script:hashtableStatus['putty-msi'] = 'Failed'

        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true

        # Assert
        $intExitCode | Should -Be 1
        $script:listCaseCalls.Count | Should -Be 5
    }

    It 'exits with 1 when a case was aborted' {
        # Arrange
        $script:hashtableStatus['vlc-nsis'] = 'Aborted'

        # Act and assert
        Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true | Should -Be 1
    }

    It 'exits with 3 and warns when every case was skipped' {
        # Arrange
        foreach ($objCase in @(Get-InstallerTypeCase)) {
            $script:hashtableStatus[$objCase.Id] = 'Skipped'
        }

        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true

        # Assert
        $intExitCode | Should -Be 3
        Should -Invoke -CommandName Write-Warning -Times 1 -Exactly -ParameterFilter { $Message -like 'Every case was skipped*' }
    }

    It 'gives the programs that the earlier report lists as left installed to the next run' {
        # Arrange: the first run fails one case and writes the report.
        $script:hashtableStatus['putty-msi'] = 'Failed'
        [void](Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true -Cases 'putty-msi')
        $script:listCaseCalls.Clear()

        # Act
        [void](Invoke-InstallerTypeLab -BcuPath $script:strBcuFolder -ReportPath $script:strReport -WingetPath $script:strFakeWinget -ConfirmDisposableVm $true -Cases 'putty-msi')

        # Assert
        $script:listCaseCalls.Count | Should -Be 1
        $script:listCaseCalls[0].KnownLeftInstalled.Count | Should -Be 1
        $script:listCaseCalls[0].KnownLeftInstalled[0] | Should -BeExactly 'left by putty-msi'
    }
}

Describe 'Import-InstallerTypeCaseFile' {
    BeforeAll {
        function New-TestCaseFile {
            param ([string]$Text)
            $strFile = Join-Path -Path $TestDrive -ChildPath ('cases-{0}.json' -f [System.Guid]::NewGuid().ToString('N'))
            [System.IO.File]::WriteAllText($strFile, $Text)
            return $strFile
        }

        $script:strTwoCases = @'
{
  "cases": [
    { "id": "one-msi", "upstreamIssue": 818, "program": "One", "wingetId": "Contoso.One", "url": null, "installerType": "msi", "wingetInstallerTypes": ["msi", "wix"], "silentArgs": "/qn", "needsReboot": false, "runner": "harness", "namePattern": "One*", "publisherPattern": "Contoso*", "expectInList": true, "expectUninstallExit": 0, "notes": "" },
    { "id": "two-manual", "upstreamIssue": 716, "program": "Two", "wingetId": "Contoso.Two", "url": null, "installerType": "exe", "wingetInstallerTypes": ["exe"], "silentArgs": "/S", "needsReboot": false, "runner": "manual", "namePattern": "Two*", "publisherPattern": "", "expectInList": false, "expectUninstallExit": null, "notes": "" },
    { "id": "three-reboot", "upstreamIssue": 86, "program": "Three", "wingetId": "Contoso.Three", "url": null, "installerType": "inno", "wingetInstallerTypes": ["inno"], "silentArgs": "", "needsReboot": true, "runner": "harness", "namePattern": "Three*", "publisherPattern": "", "expectInList": true, "expectUninstallExit": null, "notes": "skip: needs reboot" },
    { "id": "four-url", "upstreamIssue": 325, "program": "Four", "wingetId": null, "url": "https://example.com/", "installerType": "exe", "wingetInstallerTypes": [], "silentArgs": "", "needsReboot": false, "runner": "harness", "namePattern": "Four*", "publisherPattern": "", "expectInList": true, "expectUninstallExit": null, "notes": "" }
  ]
}
'@
    }

    It 'returns only the cases that have the runner harness, a winget Id and no restart' {
        # Arrange
        $strFile = New-TestCaseFile -Text $script:strTwoCases

        # Act
        $arrCases = @(Import-InstallerTypeCaseFile -Path $strFile)

        # Assert
        $arrCases.Count | Should -Be 1
        $arrCases[0].Id | Should -Be 'one-msi'
    }

    It 'gives a case the fields that the run needs' {
        # Arrange
        $strFile = New-TestCaseFile -Text $script:strTwoCases

        # Act
        $objCase = @(Import-InstallerTypeCaseFile -Path $strFile)[0]

        # Assert
        $objCase.WingetId | Should -Be 'Contoso.One'
        $objCase.InstallerType | Should -Be 'msi'
        @($objCase.WingetInstallerTypes) | Should -Be @('msi', 'wix')
        $objCase.NamePattern | Should -Be 'One*'
        $objCase.PublisherPattern | Should -Be 'Contoso*'
        $objCase.BcuName | Should -Be ''
        $objCase.UpstreamIssue | Should -Be '818'
        @($objCase.ProtectedPrograms) | Should -Be @(@(Get-InstallerTypeCase)[0].ProtectedPrograms)
        @(Select-InstallerTypeCase -CaseTable @($objCase) -CaseId 'all').Count | Should -Be 1
    }

    It 'throws when the file does not exist' {
        { Import-InstallerTypeCaseFile -Path (Join-Path -Path $TestDrive -ChildPath 'missing.json') } | Should -Throw -ExpectedMessage '*does not exist*'
    }

    It 'throws when the file is not valid JSON' {
        # Arrange
        $strFile = New-TestCaseFile -Text '{ "cases": [ '

        # Act and assert
        { Import-InstallerTypeCaseFile -Path $strFile } | Should -Throw -ExpectedMessage '*not valid JSON*'
    }

    It 'throws when the file has no cases list' {
        # Arrange
        $strFile = New-TestCaseFile -Text '{ "items": [] }'

        # Act and assert
        { Import-InstallerTypeCaseFile -Path $strFile } | Should -Throw -ExpectedMessage "*no 'cases' list*"
    }

    It 'throws when an id is in the file more than once, also for a manual case' {
        # Arrange
        $strFile = New-TestCaseFile -Text '{ "cases": [ { "id": "same", "runner": "manual" }, { "id": "SAME", "runner": "manual" } ] }'

        # Act and assert
        { Import-InstallerTypeCaseFile -Path $strFile } | Should -Throw -ExpectedMessage '*more than once*'
    }

    It 'throws when a case has no id' {
        # Arrange
        $strFile = New-TestCaseFile -Text '{ "cases": [ { "runner": "manual" } ] }'

        # Act and assert
        { Import-InstallerTypeCaseFile -Path $strFile } | Should -Throw -ExpectedMessage '*no id*'
    }
}

Describe 'The repro case file' {
    BeforeAll {
        $script:strCaseFolder = Join-Path -Path $PSScriptRoot -ChildPath 'cases'
        $script:strReproFile = Join-Path -Path $script:strCaseFolder -ChildPath 'repro-cases.json'
        $script:arrAllCases = @((ConvertFrom-Json -InputObject ([System.IO.File]::ReadAllText($script:strReproFile))).cases)
        $script:arrRunnable = @(Import-InstallerTypeCaseFile -Path $script:strReproFile)
    }

    It 'holds only ASCII bytes and no byte order mark, like every file in the cases folder' {
        $arrFiles = @(Get-ChildItem -LiteralPath $script:strCaseFolder -File)
        $arrFiles.Count | Should -BeGreaterThan 1
        foreach ($objFile in $arrFiles) {
            $arrBytes = [System.IO.File]::ReadAllBytes($objFile.FullName)
            @($arrBytes | Where-Object { $_ -gt 127 }).Count | Should -Be 0 -Because ('{0} must be plain ASCII' -f $objFile.Name)
        }
    }

    It 'gives every case all fields of the schema' {
        $arrFields = @('id', 'upstreamIssue', 'program', 'wingetId', 'url', 'installerType', 'wingetInstallerTypes', 'silentArgs', 'needsReboot', 'runner', 'namePattern', 'publisherPattern', 'expectInList', 'expectUninstallExit', 'notes')
        $script:arrAllCases.Count | Should -BeGreaterThan 0
        foreach ($objCase in $script:arrAllCases) {
            foreach ($strField in $arrFields) {
                $objCase.PSObject.Properties[$strField] | Should -Not -BeNullOrEmpty -Because ("the case '{0}' needs the field '{1}'" -f $objCase.id, $strField)
            }
            $objCase.id | Should -Match '^[a-z0-9]+(-[a-z0-9]+)*$'
            $objCase.upstreamIssue | Should -BeOfType ([System.ValueType])
            $objCase.program | Should -Not -BeNullOrEmpty
            $objCase.notes | Should -Not -BeNullOrEmpty
            $objCase.needsReboot | Should -BeOfType ([bool])
            $objCase.expectInList | Should -BeOfType ([bool])
            $objCase.runner | Should -BeIn @('harness', 'manual')
        }
    }

    It 'gives every case a winget Id or a vendor URL' {
        foreach ($objCase in $script:arrAllCases) {
            ((-not [string]::IsNullOrEmpty([string]$objCase.wingetId)) -or ([string]$objCase.url -like 'https://*')) | Should -BeTrue -Because ("the case '{0}' needs a source" -f $objCase.id)
        }
    }

    It 'marks every case that needs a restart as manual, with the skip text in its notes' {
        $arrReboot = @($script:arrAllCases | Where-Object { $_.needsReboot })
        $arrReboot.Count | Should -BeGreaterThan 0
        foreach ($objCase in $arrReboot) {
            $objCase.runner | Should -Be 'manual'
            $objCase.notes | Should -BeLike 'skip: needs reboot*'
        }
    }

    It 'holds cases that the script can run, and every one passes the case check' {
        $script:arrRunnable.Count | Should -BeGreaterThan 0
        @(Select-InstallerTypeCase -CaseTable $script:arrRunnable -CaseId 'all').Count | Should -Be $script:arrRunnable.Count
    }

    It 'uses only installer types that winget accepts in the cases that the script can run' {
        $arrAllowed = @('appx', 'burn', 'exe', 'font', 'inno', 'msi', 'msix', 'msstore', 'nullsoft', 'portable', 'wix', 'zip')
        foreach ($objCase in $script:arrRunnable) {
            foreach ($strType in @($objCase.WingetInstallerTypes)) {
                $arrAllowed | Should -Contain $strType
            }
        }
    }

    It 'has no runnable case whose name pattern is a protected program' {
        foreach ($objCase in $script:arrRunnable) {
            foreach ($strPattern in @($objCase.ProtectedPrograms)) {
                ($objCase.NamePattern -like $strPattern) | Should -BeFalse -Because ("the script refuses the names of the case '{0}'" -f $objCase.Id)
            }
        }
    }
}

Describe 'Invoke-InstallerTypeLab with a case file' {
    BeforeAll {
        $script:strBcuFolderForFile = Join-Path -Path $TestDrive -ChildPath 'bcu-file'
        [void](New-Item -Path $script:strBcuFolderForFile -ItemType Directory)
        [System.IO.File]::WriteAllText((Join-Path -Path $script:strBcuFolderForFile -ChildPath 'BCU-console.exe'), '')
        $script:strFakeWingetForFile = Join-Path -Path $TestDrive -ChildPath 'fake-winget-file.cmd'
        [System.IO.File]::WriteAllText($script:strFakeWingetForFile, "@exit /b 1`r`n")
        $script:strFileCases = Join-Path -Path $TestDrive -ChildPath 'lab-cases.json'
        [System.IO.File]::WriteAllText($script:strFileCases, '{ "cases": [ { "id": "file-one", "wingetId": "Contoso.One", "installerType": "msi", "wingetInstallerTypes": ["msi"], "needsReboot": false, "runner": "harness", "namePattern": "One*", "publisherPattern": "" }, { "id": "file-manual", "wingetId": "Contoso.Two", "installerType": "exe", "wingetInstallerTypes": ["exe"], "needsReboot": false, "runner": "manual", "namePattern": "Two*", "publisherPattern": "" } ] }')
        $script:strOnlyManual = Join-Path -Path $TestDrive -ChildPath 'lab-manual.json'
        [System.IO.File]::WriteAllText($script:strOnlyManual, '{ "cases": [ { "id": "file-manual", "wingetId": "Contoso.Two", "runner": "manual" } ] }')
    }

    BeforeEach {
        $script:strReportForFile = Join-Path -Path $TestDrive -ChildPath ('report-file-{0}.json' -f [System.Guid]::NewGuid().ToString('N'))
        $script:listFileCaseIds = New-Object -TypeName 'System.Collections.Generic.List[string]'

        Mock -CommandName Invoke-InstallerTypeCase -MockWith {
            $script:listFileCaseIds.Add([string]$Case.Id)
            [pscustomobject]@{
                Case = $Case.Id; WingetId = $Case.WingetId; InstallerType = $Case.InstallerType; BcuName = ''; InstallExit = $null; DryRunExit = $null; DryRunMatches = $null; RealExit = $null
                Verified = $true; Leftovers = [string[]]@(); Info = [string[]]@(); LeftInstalled = [string[]]@()
                RebootRequested = $false; RebootEntries = [string[]]@(); RebootInfo = [string[]]@(); Seconds = 0; Status = 'Passed'; Reason = ''
            }
        }
        Mock -CommandName Get-LabComputerModel -MockWith { [pscustomobject]@{ Manufacturer = 'Microsoft Corporation'; Model = 'Virtual Machine' } }
        Mock -CommandName Test-LabSessionElevated -MockWith { $true }
        Mock -CommandName Write-Host -MockWith { }
        Mock -CommandName Write-Warning -MockWith { }
    }

    It 'runs the runnable cases of the file and not the default cases' {
        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolderForFile -CaseFile $script:strFileCases -ConfirmDisposableVm $true -ReportPath $script:strReportForFile -WingetPath $script:strFakeWingetForFile

        # Assert
        $intExitCode | Should -Be 0
        @($script:listFileCaseIds) | Should -Be @('file-one')
    }

    It 'refuses with 2 when -Cases names a manual case of the file' {
        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolderForFile -CaseFile $script:strFileCases -Cases 'file-manual' -ConfirmDisposableVm $true -ReportPath $script:strReportForFile -WingetPath $script:strFakeWingetForFile

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
        Should -Invoke -CommandName Write-Warning -Times 1 -Exactly -ParameterFilter { $Message -like "Refused: Unknown case 'file-manual'*" }
    }

    It 'refuses with 2 when the file does not exist' {
        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolderForFile -CaseFile (Join-Path -Path $TestDrive -ChildPath 'no-such.json') -ConfirmDisposableVm $true -ReportPath $script:strReportForFile -WingetPath $script:strFakeWingetForFile

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
        Should -Invoke -CommandName Write-Warning -Times 1 -Exactly -ParameterFilter { $Message -like 'Refused: *does not exist*' }
    }

    It 'refuses with 2 when the file holds no case that the script can run' {
        # Act
        $intExitCode = Invoke-InstallerTypeLab -BcuPath $script:strBcuFolderForFile -CaseFile $script:strOnlyManual -ConfirmDisposableVm $true -ReportPath $script:strReportForFile -WingetPath $script:strFakeWingetForFile

        # Assert
        $intExitCode | Should -Be 2
        Should -Invoke -CommandName Invoke-InstallerTypeCase -Times 0 -Exactly
        Should -Invoke -CommandName Write-Warning -Times 1 -Exactly -ParameterFilter { $Message -like 'Refused: *holds no case that this script can run*' }
    }

    It 'passes -CaseFile from the script to the lab function' {
        # Arrange
        $strScript = [System.IO.File]::ReadAllText((Join-Path -Path $PSScriptRoot -ChildPath 'Test-InstallerTypes.ps1'))

        # Assert
        $strScript | Should -Match '\[string\]\$CaseFile = '''''
        $strScript | Should -Match 'CaseFile = \$CaseFile'
    }
}
