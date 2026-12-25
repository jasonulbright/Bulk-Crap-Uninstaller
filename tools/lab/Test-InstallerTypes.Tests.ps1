# Pester 5 tests of the helper functions of Test-InstallerTypes.ps1.
#
# These tests install nothing, uninstall nothing and start no program. They
# read no registry key: the one function that reads the uninstall registry is
# replaced by a mock. The folder tests create files only in the Pester
# TestDrive. Test-InstallerTypes.ps1 itself is parsed, never run.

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

    It 'refuses to run before any other step in Test-InstallerTypes.ps1' {
        # Arrange: the script is read as text and parsed. It is not run.
        $strScriptPath = Join-Path -Path $PSScriptRoot -ChildPath 'Test-InstallerTypes.ps1'
        $strText = [System.IO.File]::ReadAllText($strScriptPath)

        # Act
        $intRefusal = $strText.IndexOf('$strRefusal = Get-LabRunRefusal')
        $intFirstCase = $strText.IndexOf("`n" + '    $objResult = Invoke-InstallerTypeCase')
        $intReportWrite = $strText.IndexOf('[System.IO.File]::WriteAllText')

        # Assert
        $intRefusal | Should -BeGreaterThan 0
        $intFirstCase | Should -BeGreaterThan $intRefusal
        $intReportWrite | Should -BeGreaterThan $intRefusal
    }

    It 'gates the install on the Windows restart flags and compares rename entries per step' {
        # Arrange: the script is read as text. It is not run.
        $strText = [System.IO.File]::ReadAllText((Join-Path -Path $PSScriptRoot -ChildPath 'Test-InstallerTypes.ps1'))

        # Assert
        $strText | Should -Match 'if \(Test-RebootPending -State \$objRebootBefore\)'
        $strText | Should -Match 'Get-RebootRequest -Before \$objRebootBefore -After \$objRebootInstalled'
        $strText | Should -Match 'Get-RebootRequest -Before \$objRebootInstalled -After \(Get-PendingRebootState\)'
        $strText | Should -Not -Match 'PendingFileRenameCount'
    }

    It 'never cuts the BCU-console pipeline short' {
        $strText = [System.IO.File]::ReadAllText((Join-Path -Path $PSScriptRoot -ChildPath 'Test-InstallerTypes.ps1'))
        $strText | Should -Not -Match '(?i)Select-Object\s+-First'
        $strText | Should -Match 'Out-String'
    }
}
