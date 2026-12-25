# Installer type lab test

`Test-InstallerTypes.ps1` proves that `BCU-console.exe` uninstalls real software of each installer type. It installs one package for each case with winget, uninstalls it with BCU-console, and checks what is left.

**Run it only on a disposable test VM.** The script installs and uninstalls real software. It refuses to run unless you pass `-ConfirmDisposableVm`, the computer is a virtual machine, and the session is elevated. Do not run it on a developer PC.

## Files

| File | Content |
|---|---|
| `Test-InstallerTypes.ps1` | The test. Run it on the VM. |
| `InstallerTypeLab.Helpers.ps1` | The case table and the helper functions. It only defines functions. |
| `Test-InstallerTypes.Tests.ps1` | Pester 5 tests of the helper functions. They install nothing and run on any computer. |

## Requirements

- A Windows 10 or Windows 11 VM that you can discard or restore.
- Windows PowerShell 5.1 or PowerShell 7, started as administrator.
- winget, with access to the winget source.
- A published BCU folder: `BCU-console.exe` with its libraries and helper programs. Copy the whole folder.
- No pending restart of Windows. The script aborts a case when the servicing flag (`RebootPending`) or the Windows Update flag (`RebootRequired`) is set before the install. Pending file rename entries from earlier runs do not abort a case.

## Run

```powershell
.\Test-InstallerTypes.ps1 -BcuPath C:\bcu -ConfirmDisposableVm
```

| Parameter | Meaning |
|---|---|
| `-BcuPath` | The folder that holds `BCU-console.exe`. Required. |
| `-Cases` | The case Ids to run, or `all` (default). |
| `-ConfirmDisposableVm` | Confirms that the computer is a disposable test VM. Required. |
| `-ReportPath` | The path of the JSON report. Default: `bcu-installer-type-report.json` in the temp folder. |
| `-AllowPhysicalMachine` | Allows a disposable physical test computer. |
| `-WingetPath` | The winget command. Default: `winget`. |
| `-SettleSeconds` | How long the verification waits for an uninstaller that finishes after its process exits. Default: 60. |

Exit code: 0 when no case failed or was aborted, 1 when a case failed or was aborted, 2 when the script refused to run.

## Cases

| Id | winget package | Installer type | winget `--installer-type` | Name in BCU on 2026-12-24 |
|---|---|---|---|---|
| `putty-msi` | `PuTTY.PuTTY` | msi | `msi`, then `wix` | `PuTTY release 0.85 (64-bit)` |
| `winscp-msi` | `WinSCP.WinSCP` | msi | `msi`, then `wix` | `WinSCP` |
| `notepadpp-msi` | `Notepad++.Notepad++` | msi | `msi`, then `wix` | `Notepad++ (x64)` |
| `greenshot-inno` | `Greenshot.Greenshot` | inno | `inno` | `Greenshot 1.3.328` |
| `vlc-nsis` | `VideoLAN.VLC` | nsis | `nullsoft` | `VLC media player` |

These five packages were uninstalled by hand with the same commands on a Windows 11 VM on 2026-12-24. The script itself has not yet completed a run on a VM.

winget calls an NSIS installer `nullsoft` and can list an MSI as `wix`. A case therefore names one or more winget types, and the script tries them in order. There is no case for `burn` or `exe` yet. To add a case, add a row to the table in `Get-InstallerTypeCase`.

The name in the table is not used for the uninstall. After the install the script reads the `DisplayName` of the new uninstall registry entry and passes that exact text to BCU-console. A new version of a package with a new name does not break the case.

## Steps of a case

1. Read the uninstall registry keys (`HKLM`, `HKLM\WOW6432Node`, `HKCU`) and the top-level folders of Program Files. Everything in this reading is protected.
2. Skip the case if a program that matches the case is already installed. The script uninstalls only what it installed.
3. Run `winget install --id <id> --exact --silent --scope machine --installer-type <type> --accept-package-agreements --accept-source-agreements --disable-interactivity`.
4. Skip the case if winget has no installer of that type. Abort the case with `RebootRequested` if the installer asks for a restart or leaves one pending (see [Restart checks](#restart-checks)).
5. Find the new uninstall entry by the name pattern of the case, or by its publisher. Stop if no entry or more than one name matches, if the name is in the protected list of the case, or if a program with the same name was registered before.
6. Dry run: `BCU-console.exe uninstall --name <name> --exact /N --format=json --quiet`. It must exit with 0 and match exactly 1 application. If not, nothing is uninstalled.
7. Real run: `BCU-console.exe uninstall --name <name> --exact /Q /U /J=VeryGood --format=json --quiet`.
8. Verify: the exit code is 0, the uninstall key is gone, no key with the same name is left, no install folder still holds a file, the uninstall left no restart pending, and every program and folder of step 1 is still there.

A failed case does not stop the other cases.

## Results

The script prints a table and writes a JSON report. The report is rewritten after each case.

| Field | Meaning |
|---|---|
| `Case`, `WingetId`, `InstallerType` | The case. |
| `BcuName` | The exact name that was passed to BCU-console. Empty when the case stopped before the dry run. |
| `InstallExit` | The exit code of winget. |
| `DryRunExit`, `DryRunMatches` | The exit code of the dry run and the number of applications it matched (-1 when the output could not be read). |
| `RealExit` | The exit code of the real run. |
| `Verified` | `true` when nothing is left and nothing protected changed. |
| `Leftovers` | One line for each problem that the verification found. |
| `Info` | Notes that do not fail the case, for example `EmptyFolderLeft: <path>`. |
| `RebootRequested` | `true` when the install or the uninstall of the case asked for a restart. |
| `RebootEntries` | The flags and the pending file rename entries that the step added and that need a restart. |
| `RebootInfo` | The pending file rename entries that the case added for temporary files. They are information only. |
| `Seconds` | The measured duration of the case. |
| `Status` | `Passed`, `Failed`, `Skipped` or `Aborted`. |
| `Reason` | Why the case did not pass. |

A case with the status `Failed` or `Aborted` can leave its program installed. The reason says so. Restore the VM before the next run.

## Install folder check

The install folders of a case are the `InstallLocation` of its uninstall entry and the top-level Program Files folders that the install created.

- A folder that still holds a file anywhere below it fails the case. The reason names the number of files and the first five, with program files (`.exe`) first, so an uninstaller or a main executable that is left is named.
- A folder that still exists but holds no file anywhere below it does not fail the case. It is recorded in `Info` as `EmptyFolderLeft: <path>`. Nested empty folders count as empty.
- When the empty folder is a vendor folder above the install folder (for example `VideoLAN` above `VideoLAN\VLC`), the info line says so.

## Restart checks

- Before the install, only the two Windows flags count: `Component Based Servicing\RebootPending` and `WindowsUpdate\Auto Update\RebootRequired`.
- The `PendingFileRenameOperations` value is compared before and after each install and each uninstall. Only an entry that the step added counts. An entry that was present before the step never aborts a case.
- An added entry for a temporary file does not count. It is a path under `%TEMP%`, under the Temp folder of Windows, under an `AppData\Local\Temp` folder, or inside a `~nsu*` (NSIS) or `iu-*.tmp` (Inno Setup) folder. Uninstallers schedule the delete of their own temporary copy in this way. Such entries are listed in `RebootInfo`.
- An added entry outside these folders, or a flag that the step set, gives `RebootRequested`. After an install the case is `Aborted`. After an uninstall the case is `Failed` and `Leftovers` lists the entries.

## Notes for changes

- Do not pipe the output of BCU-console into `Select-Object -First`. That closes the pipe and BCU-console exits with -1. The script captures the output with `Out-String`.
- The files are plain ASCII and work on Windows PowerShell 5.1.

## Helper tests

The Pester tests cover the case table, the selection of cases, the refusal rules, the name lookup and the verification logic. They replace the registry reader with a mock. They start no installer and no uninstaller.

```powershell
Invoke-Pester -Path .\tools\lab\Test-InstallerTypes.Tests.ps1
```
