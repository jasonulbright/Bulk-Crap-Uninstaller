# Repro cases

`repro-cases.json` lists real programs that upstream reports name. Each case says how to install the program on a test VM and what to verify with `BCU-console.exe`. The file is data. It installs nothing.

**Run the cases only on a disposable test VM.** The same rules as in `..\README.md` apply. Do not run them on a developer PC.

## Fields

| Field | Meaning |
|---|---|
| `id` | The case Id. Lower case words with hyphens. Unique in the file. |
| `upstreamIssue` | The number of the upstream issue that names the program. |
| `program` | The name of the program. |
| `wingetId` | The winget package Id, or `null` when the program is not in winget. |
| `url` | The vendor page for a manual download, or `null`. Each case has a `wingetId` or a `url`. |
| `installerType` | `msi`, `inno`, `nsis`, `burn`, `exe` or `zip`. |
| `wingetInstallerTypes` | The values for `winget install --installer-type`, in the order to try. winget calls NSIS `nullsoft` and can list an MSI as `wix`. |
| `silentArgs` | The silent arguments of the installer, for an install by hand. winget uses its own arguments from the package manifest. |
| `needsReboot` | `true` when the install or the uninstall needs a restart. The notes of such a case start with `skip: needs reboot`. |
| `runner` | `harness`: `Test-InstallerTypes.ps1` can run the case. `manual`: a person runs the steps in `notes`. |
| `namePattern` | A wildcard pattern for the `DisplayName` of the uninstall entry. |
| `publisherPattern` | A wildcard pattern for the publisher, used when no name matches. Can be empty. |
| `expectInList` | `true` when `BCU-console list` must show the program after the install in the way that the case describes. |
| `expectUninstallExit` | The exit code that `BCU-console uninstall` must return, or `null` when the report does not make it known. |
| `notes` | What the report says and what to verify. |

The package Ids, installer types and silent arguments come from the public winget package manifests, read on the date in `manifestsReadOn`. They were not run. A package can change.

## Run the harness cases

`Test-InstallerTypes.ps1` reads the file with `-CaseFile`. It runs only the cases that have the runner `harness`, a `wingetId` and no restart.

```powershell
cd tools\lab
.\Test-InstallerTypes.ps1 -BcuPath C:\bcu -CaseFile .\cases\repro-cases.json -ConfirmDisposableVm -ReportPath C:\lab\repro-report.json
```

Run one case or some cases with `-Cases`:

```powershell
.\Test-InstallerTypes.ps1 -BcuPath C:\bcu -CaseFile .\cases\repro-cases.json -Cases libreoffice-msi, opera-machine -ConfirmDisposableVm
```

`-Cases` with the Id of a manual case is refused with exit code 2 and the list of the Ids that can run.

For each case the script does the steps of `..\README.md`: install with winget for the machine scope, find the new uninstall entry, dry run, `uninstall --name <name> --exact /Q /U /J=VeryGood`, then verify that the entry and the install folder are gone and that every program from before the install is still there. The answers to the questions of a case are in the report:

| Question | Report field |
|---|---|
| Is the program listed? Is the name right? | `BcuName`, `DryRunExit`, `DryRunMatches` (must be 1) |
| Does `uninstall /Q /U` work? | `RealExit`, compare with `expectUninstallExit` |
| Are leftovers found? | `Leftovers`, `Info` |
| Is nothing else removed? | `Verified` and `Leftovers` (a protected program or folder that is gone is listed) |
| Does it need a restart? | `RebootRequested`, `RebootEntries` |

A case whose install asks for a restart ends as `Aborted` and its program stays installed. The pending restart then aborts every later case, so one such case ends an `all` run. For this reason a case that installs drivers, a VPN or network filter, a hypervisor or an emulator, a large suite, or a download above about 500 MB has the runner `manual`. Keep such a case manual, or run it alone and last.

A case can end with the status `Skipped` when winget has no installer of the named type for the machine scope. Then install the program by hand with `silentArgs` and do the manual steps.

The script does not compare `RealExit` with `expectUninstallExit` and does not read `expectInList`. Compare them by hand when you read the report.

## Run a manual case

1. Read the uninstall keys before the install, so you know what the case adds.
2. Install the program: `winget install --id <wingetId> --exact --silent`, or download it from `url` and start it with `silentArgs`.
3. Do the steps in `notes`.
4. List: `BCU-console.exe list --format=json --quiet`. Check the name.
5. Dry run: `BCU-console.exe uninstall --name "<DisplayName>" --exact /N --format=json --quiet`. It must match one application.
6. Uninstall: `BCU-console.exe uninstall --name "<DisplayName>" --exact /Q /U /J=VeryGood --format=json --quiet`. Record the exit code.
7. Check that the uninstall entry and the install folder are gone and that no other program is gone.
8. Leftovers of the program that is now gone: `BCU-console.exe junk scan --app-name "<name>" --app-publisher "<publisher>" --format=json --quiet`. It reads only and deletes nothing.
9. Remove by hand what the case left on the VM.

Do not pipe the output of BCU-console into `Select-Object -First`. Send it to a file and read the file.

## Cases with `needsReboot`

The notes of these cases start with `skip: needs reboot`. Do not run them on a VM that other sessions use. Run them on a VM that only this test uses and that can restart.

## Add a case

Add an object to `cases` with every field of the table. Keep the file plain ASCII. Then run the unit tests, which check the file:

```powershell
Invoke-Pester -Path .\tools\lab\Test-InstallerTypes.Tests.ps1
```
