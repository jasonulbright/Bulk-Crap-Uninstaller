# Store apps, winget, Scoop and Chocolatey

This page describes how BCU handles applications that come from a package manager or from the Microsoft Store. It matches the code on `master`. The settings named here are listed with their defaults in [settings.md](settings.md).

## Contents
- [Windows Store apps (MSIX and APPX)](#windows-store-apps-msix-and-appx)
- [winget](#winget)
- [Scoop](#scoop)
- [Chocolatey](#chocolatey)

## Windows Store apps (MSIX and APPX)
Store apps are listed with the kind `StoreApp`. All the work is done by `StoreAppHelper.exe`, which must be in the BCU folder. Without it no Store apps are listed.

The scan of Store apps is on by default. It can be switched off in Settings.

### What the scan lists
- By default the list shows the main packages that Windows reports as usable. Packages that are disabled or not available are skipped.
- **Store app components** is off by default. When it is on, the list also shows framework, resource and optional packages. The package type column tells them apart.
- A package whose folder is missing is still listed, without an install location. This lets you remove a broken registration.
- The list gets the install date and the version of the package.
- Four columns describe Store apps: scope (who has the package), package type, data size (the size of `%LOCALAPPDATA%\Packages\<family>` for the current user) and family name. They are hidden by default. Right-click the list header to show them.
- The scope column shows this user, other users, or nobody (staged). A package that Windows installs for new users is marked "and new users".

### Per user and all users
- **Store apps of all users** is on by default. Reading the packages of other users needs administrator rights.
- Without administrator rights the scan lists the packages of the current user only. A notice appears in the status bar of the main window: "Administrator rights are needed to list the Store apps of all users. Only the Store apps of the current user are shown." Click the notice, or use the View menu, to read the full text.
- When the setting is off, only the apps of the account that runs BCU are listed.

### Scan messages
The scan can report problems. They are shown in the same status bar notice, and the list can then be incomplete:

| Message | Cause |
|---|---|
| Administrator rights are needed to list the Store apps of all users. Only the Store apps of the current user are shown. | The helper was refused access to other users. |
| Searching for Windows Store apps took too long and was stopped. The list of Store apps is incomplete. | The helper did not finish in time. |
| Searching for Windows Store apps failed (details). The list of Store apps is incomplete. | The helper returned an error. |

### Removal scope
When Store apps are part of an uninstall, BCU asks once:

- **Only for the account that runs BCU**. This is the default choice.
- **For all users of this PC**.

The dialog lists each app with the accounts that have it. Apps that are protected are not offered.

BCU-console always removes a Store app for the current user. It has no scope option. It lists Store components with `--store-components`, see [console.md](console.md#scan-options).

### Removal planner: what is refused
Before a package is removed, a planner checks it. This happens in the helper too, so a command that is started by hand is checked as well. A package is refused when:

| Reason | Meaning |
|---|---|
| Microsoft Store | The Microsoft Store itself (`Microsoft.WindowsStore`). Windows does not support removing it. |
| Signed by Windows | The package is signed with a certificate that Windows uses for its own packages. |
| Known non-removable | The package name matches the list of packages that Windows or other packages need: App Installer (`Microsoft.DesktopAppInstaller`), `Microsoft.VCLibs.*`, `Microsoft.UI.Xaml.*`, `Microsoft.NET.Native.*`, `Microsoft.WindowsAppRuntime.*`, `MicrosoftWindows.Client.*`, `Microsoft.Windows.ShellExperienceHost` and `windows.immersivecontrolpanel`. |
| Has dependents | Another installed package depends on this one. |
| Dependencies unknown | Windows could not tell which packages depend on this one, or some package could not be listed. A dependent could be missed, so every package is refused. |
| Not installed for this user | Removal for the current user was asked for, but the current user does not have the package. Remove it for all users instead. |
| Other users not listed | Removal for all users was asked for, but only the current user could be listed. Run BCU as administrator. |

Refused and protected packages are marked as protected in the list. Windows can also refuse a removal. The helper reports that as "Windows protects this app". Two more results are not refusals:

- **The app is running.** Close it and try again.
- **Windows did not finish in time.** The removal may still complete. Refresh the list.

### Deprovisioning (opt-in)
Windows can install some Store apps for every new user of the PC. Removing an app does not stop that. Deprovisioning does.

- The choice is in the removal dialog: "Also stop Windows from installing these apps for new users".
- It is off by default. It is shown only when at least one selected app is provisioned. It is enabled only together with "For all users of this PC".
- After a successful removal for all users, BCU tells Windows to stop provisioning the app family.
- It is skipped when another package of the same family, other than a resource package, is still installed or staged. New users keep getting that package.
- It is never run after a failed removal.
- If the removal worked and deprovisioning failed, the result is an error with the text "The app was removed, but Windows can still install it for new users."

The dialog warns that a Windows update can bring an app back, and that installing it again later needs the Store or the Windows installation media.

### Leftovers of Store apps
The data size column shows the size of `%LOCALAPPDATA%\Packages\<family>`. The install folder of a Store app gets a confidence penalty in the leftover search, so it is not selected by default.

## winget
BCU uses the Windows Package Manager in two ways: to show what winget knows about an installed application, and to uninstall through winget.

### Scan (opt-in)
- **The winget scan is off by default.** Turn it on in Settings, group "Winget".
- The scan runs `WingetHelper\WingetHelper.exe`, which uses the Windows Package Manager COM interface. BCU never reads the text output of `winget list`, because it depends on the language and the window width.
- The scan reads the installed packages first. It needs no network. Then it reads the winget sources for the package id, the source and the newest version. This part needs a network connection. If it is slow or fails, the installed list is kept, without package ids. The time is limited to 30 seconds for the installed list and 2 minutes for the sources.
- The scan only reads. It never installs, updates or removes anything.
- BCU-console runs the winget scan only when `--sources winget` or `--winget` is given. See [console.md](console.md#scan-options). A scan that cannot finish is a failed source there (exit code 6).

#### Scan messages
When the scan does not finish, the status bar notice of the main window shows one of these messages. The list then has no winget columns, and the notice is shared with the Store app scan messages.

| Message | Cause |
|---|---|
| The winget scan was skipped because the winget helper is missing. Winget information is not shown. | `WingetHelper\WingetHelper.exe` is not in the BCU folder. |
| The winget scan failed or took too long. Winget information is not shown. | The helper did not finish in time. |
| Winget could not read its package sources. Winget package ids and available versions are not shown. | The installed list was read, the sources were not. |
| The winget scan failed (details). Winget information is not shown. | The helper returned an error. |

#### Columns
The scan adds three columns: **Winget ID**, **Winget source** and **Winget available version**. They are hidden by default. Right-click the list header to show them. They are also part of the export.

A package is joined to a list entry only by an exact product code, or by an install location that exactly one entry and one package have. Names are never compared. A package with no match is not shown.

#### Size of the helper
`WingetHelper` needs its own copy of the .NET runtime and the Windows SDK projection, because the main program ships a different version of the same file. A self-contained x64 publish of the helper is about 108 MB (103 MiB), in its own `WingetHelper` folder. It adds about that much to the installed size (measured: 107,996,021 bytes for the self-contained x64 publish).

### Source agreements (opt-in)
Some winget sources, for example the Microsoft Store source, need the user to accept terms.

- **Accept winget source agreements when uninstalling with winget** is off by default.
- When it is on, BCU adds `--accept-source-agreements` to the winget command. That accepts the terms in your name.
- When it is off and an uninstall needs an agreement, the uninstall stops with an error. You can read and accept the terms in a terminal by running `winget`. BCU then runs the entry's own uninstaller if it has one (see below).

### How BCU runs winget
- BCU finds `winget.exe` itself, and never starts one from the current folder. Order: the per-user App Installer alias, the entries of `PATH` (without the current folder and relative entries), the machine-wide App Installer package. If it is not found, the uninstall of a `Winget` entry fails with a message. A portable package that was meant for winget keeps its own uninstaller then.
- A package is chosen by its exact product code, or by its exact id (`--id <id> --exact`) with its source. winget can not pick a different package.
- Every run is non-interactive (`--disable-interactivity`). `--silent` is added when a quiet uninstall is wanted.
- An exit code that only asks for a restart counts as success. The result shows a note.
- Other exit codes are translated into text with the code in hex, for example "(0x8A15007D)".

### Vendor uninstaller fallback
winget refuses some uninstalls. The usual case is a package that was installed for one user while BCU runs as administrator (`0x8A15007D`, action prohibited in the administrator context).

When winget did not start any uninstaller, and the entry has an uninstaller of its own, BCU runs that uninstaller instead. The result keeps a note that says why. The codes that allow this are:

- no applications found (`0x8A150014`)
- no uninstall information found (`0x8A15002F`)
- admin context action prohibited (`0x8A15007D`)
- command requires admin (`0x8A150019`)
- source agreements not accepted (`0x8A150046`)
- multiple applications found (`0x8A150016`)

Any other code is a failure. In that case BCU does not run the own uninstaller, because winget may already have started work.

If the entry has no uninstaller of its own, the uninstall is reported as failed. For `0x8A15007D` the message includes the command to run from a normal (non-elevated) prompt: `winget uninstall --product-code <code>` or `winget uninstall --id <id> --exact`.

### Prefer winget for portable packages (opt-in)
- **Prefer winget to uninstall portable packages** is off by default. It needs the winget scan.
- When it is on, an application that winget knows as a portable package is uninstalled with winget, also when it has an uninstaller of its own.
- It applies to the bulk uninstall. BCU-console does not turn it on.
- If winget refuses, BCU falls back to the own uninstaller as described above. If there is none, the uninstall fails.

### Entries that winget registered
winget registers an uninstall command in the registry for portable packages. BCU recognizes that command by its product code, marks the entry with the kind `Winget` (shown as "Winget package") and runs `winget uninstall --product-code <code>`. These entries follow the same fallback and exit code rules. This works without the winget scan.

## Scoop
- Scoop is found through the `SCOOP` and `SCOOP_GLOBAL` environment variables, the folder of the `scoop` command on `PATH`, and the Scoop `config.json` (`root_path` and `global_path`). The default is `%USERPROFILE%\scoop`.
- BCU lists Scoop itself and every app from `scoop export`. Global apps are marked by Scoop and uninstalled with `--global`.
- An app is removed with `scoop uninstall <name>`. BCU does **not** pass `--purge`.
- **The `persist` folder is a leftover.** Scoop keeps the data of an app in `<scoop root>\persist\<name>` and leaves it when the app is removed. BCU lists that folder in the leftover window with no confidence, so it is not checked. Check it only if you want to remove the data of the app.
- When Scoop itself is uninstalled, BCU also offers the global Scoop folder.
- The scan is on by default.
- Scoop commands that do not finish within 3 minutes are stopped and reported as an error. The Scoop list is then missing from the scan. A `scoop export` that timed out, did not start or exited with an error code is a failed source: BCU-console exits with 6 and removes no leftovers (see [console.md](console.md#exit-codes)).

## Chocolatey
- BCU finds `choco.exe` on `PATH` and checks its version. Chocolatey 2 and later lists local packages with `choco list`. Older versions use the local-only switch.
- An app is removed with `choco uninstall <name> -y -r`.
- BCU adds a leftover item that runs the same uninstall with `-n --skipautouninstaller`. That removes the package record from Chocolatey after the original uninstaller has already run. Use it when Chocolatey still lists a package whose files are gone.
- The scan is on by default.
- Chocolatey commands are stopped when they do not finish. The version check has 30 seconds, the package list 3 minutes. The error is reported and the Chocolatey list is then missing from the scan. A Chocolatey command that timed out, did not start, exited with an error code, or returned no version or no list is a failed source: BCU-console exits with 6 and removes no leftovers (see [console.md](console.md#exit-codes)). The exit code 2 of `choco list` is not an error.
- A leftover item that runs a Chocolatey command is `Failed` in BCU-console when the command exits with an error code. The exit codes 3010 and 1641 only ask for a restart and are not errors.

## Exit codes of uninstallers
An uninstaller that exits with 3010 or 1641 asks for a restart. BCU counts it as completed and adds a restart note to the name of the entry in the uninstall window. This holds for every kind of uninstaller, not only for winget and Chocolatey. An NSIS uninstaller that exits with 1627 failed. BCU counts it as failed.

## Export
The export of the list (XML and JSON) has the Store app fields `StoreAppScope`, `StoreAppPackageType`, `StoreAppFamilyName` and `StoreAppDataSize` (`StoreAppDataSizeKb` in JSON). The winget columns are exported too. An entry that is not a Store app has empty values.
