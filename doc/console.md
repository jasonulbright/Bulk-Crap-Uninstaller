# BCU-console

`BCU-console.exe` is the command line tool of Bulk Crap Uninstaller. It lists installed applications, exports them, and uninstalls them. It is made for scripts, scheduled tasks and remote sessions.

This guide matches the code on `master`. A command or option that `BCU-console help` does not show is not in the build you have.

`BCU-console help` prints the short form of this guide.

## Contents
- [Quick start](#quick-start)
- [Commands](#commands)
- [Selecting applications](#selecting-applications)
- [Scan sources](#scan-sources)
- [Switches](#switches)
- [Dry run](#dry-run)
- [Output](#output)
- [JSON output](#json-output)
- [Exit codes](#exit-codes)
- [Administrator rights](#administrator-rights)
- [Junk commands](#junk-commands)
- [Helper programs](#helper-programs)
- [Right-click menu](#right-click-menu)
- [Delete at restart](#delete-at-restart)
- [Changes from the old command line](#changes-from-the-old-command-line)

## Quick start
Show what is installed:

```
BCU-console list --sort name
BCU-console list --publisher "Contoso" --fields name,version,size --format=json
```

See what an uninstall would do. This changes nothing and needs no administrator rights:

```
BCU-console uninstall --name "Contoso Editor" --exact --dry-run
```

Run it for real from an elevated prompt:

```
BCU-console uninstall --name "Contoso Editor" --exact /Q /U
```

## Commands
| Command | What it does |
|---|---|
| `help`, `/?`, `--help`, `-h` | Prints the help text. With no arguments the tool also prints help. |
| `--version` | Prints the program version, for example `6.3.0.0`. |
| `list` | Prints installed applications. Accepts selection options, `--fields`, `--sort`, `--sources` and the [scan options](#scan-options). |
| `export <file>` | Writes the installed applications to a file. XML by default, JSON with `/F=json`. |
| `uninstall <list file>` | Uninstalls the applications that a `.bcul` uninstall list matches. |
| `uninstall <selection options>` | Uninstalls the applications that the selection options match. |
| `junk scan <what>` | Lists leftover files and registry entries with their confidence. Reads only. |
| `junk remove --orphans` | Deletes the folders in the program folders that no installed application owns. See [Junk commands](#junk-commands). |
| `junk pending` | Lists the file operations that Windows runs at the next restart. Reads only. `junk pending --remove (<path> \| --all)` cancels deletes. See [Delete at restart](#delete-at-restart). |

An uninstall list (`.bcul`) is created in the BCU window under Advanced filtering. A command line uses either a list file or selection options, not both.

A word that is not a command exits with 87.

## Selecting applications
`list` and `uninstall` accept the same options. Every option that is given must match. A value is written `--name=text` or `--name text`. Put a value that contains spaces in quotes.

| Option | Meaning |
|---|---|
| `--name <text>` | The display name contains the text. Case is ignored. The name that `list` prints is compared. When no application matches, the `DisplayName` value of the uninstall key is compared instead, see [Two names of one application](#two-names-of-one-application). |
| `--publisher <text>` | The publisher contains the text. |
| `--exact` | `--name` and `--publisher` must equal the text instead of containing it. |
| `--regex <pattern>` | The display name matches the regular expression. Case is ignored. Only the name that `list` prints is compared. A pattern that takes more than 2 seconds on one name does not match that name. |
| `--guid <guid>` | The registry key name or the bundle provider key equals the GUID (an MSI product code). |
| `--key <name-or-path>` | The registry key name or the registry path equals the text. |
| `--source <kind>` | The kind of uninstaller: `Msiexec`, `InnoSetup`, `Steam`, `Nsis`, `InstallShield`, `SdbInst`, `WindowsFeature`, `WindowsUpdate`, `StoreApp`, `SimpleDelete`, `Chocolatey`, `Oculus`, `PowerShell`, `Winget`, `Squirrel`, `EpicGames`, `Unknown`. The help text does not name `Winget`, but the option accepts it. |
| `--installed-after <date>`, `--installed-before <date>` | Install date, `yyyy-MM-dd`, inclusive. An application with no install date never matches. |
| `--folder <path>` | The install folder of the application is this folder. See [Select by path](#select-by-path). |
| `--exe <path>` | The program file is inside the install folder of the application. See [Select by path](#select-by-path). |
| `--all` | `uninstall` only. Allows a selection of more than one application. |
| `--include-protected` | `uninstall` only. Also runs the uninstallers of protected applications, see below. The .NET runtime that BCU-console runs on and the installation it runs from are never run, also with this option. |

For `uninstall`:

- A selection that matches nothing exits with 1168.
- A selection that matches more than one application changes nothing and exits with 4. The message and the JSON result list the matches. Narrow the selection with `--exact`, `--guid` or `--key`, or pass `--all`.
- A list file selects as many applications as it matches. `--all` is not needed.
- A protected application and an application with an invalid uninstaller are not run, as in the BCU window. See [Protected and invalid applications](#protected-and-invalid-applications).
- In an unattended run with `/Q`, an application that has no quiet uninstaller is not run. See [Applications with no quiet uninstaller](#applications-with-no-quiet-uninstaller).

`list` with no selection option prints every application.

### Select by path
`--folder` and `--exe` select an application by a place on the disk. The right-click menu of Explorer uses them, see [Right-click menu](#right-click-menu). Both need a full path, for example `C:\Program Files\Contoso Editor` or `C:\Program Files\Contoso Editor\editor.exe`. Case, a trailing backslash, the `\\?\` prefix, short names, links and junctions do not change the result: both sides are resolved to the real folder first.

- `--folder` matches an application when its install folder is exactly this folder. A folder below the install folder, or the folder that holds it, does not match. The install folder must be a folder of one application. The root of a drive, Program Files, ProgramData, the folders of the user profile and the other folders that hold many applications never match.
- `--exe` matches an application when the file is inside its install folder. Only an install folder that is trusted as the folder of this application alone counts (the same trust as the leftover scan: the uninstaller is in the folder, or the folder is named like the product, and no other application is in it). A program file directly in Program Files, or in a folder with no proof of ownership, matches nothing.
- A path that matches nothing exits with 1168. A path that matches more than one application changes nothing and exits with 4, for example two applications of one suite in one folder, or an install folder inside the install folder of another application. The message and the JSON result list the matches. The tool never picks one of them.
- `--all` is not valid with `--folder` or `--exe` (exit code 87). A path must select one application.
- A path that holds a quote character is refused with 87. Windows reads a quoted path that ends with a backslash (`"C:\Tools\"`) as a path with a quote at its end, and it joins the next arguments to it. The message asks for the path without the last backslash.
- With `--name`, `--publisher` and the other options, every option must match.

Example. See what the uninstall of one folder would do, then run it:

```
BCU-console uninstall --folder "C:\Program Files\Contoso Editor" --dry-run
BCU-console uninstall --folder "C:\Program Files\Contoso Editor" /Q /U
```

### Two names of one application
The name that `list` prints is not always the name in the uninstall key. The scan also reads the program files of an application, and a longer name from the version data of its main program replaces the registry name. Example: a browser whose uninstall key has the `DisplayName` value `Contoso` and whose main program has the product name `Contoso Browser` is listed as `Contoso Browser`.

`--name` compares the name that `list` prints. Only when no application at all has a listed name that matches (whatever the other options are), the text is compared with the `DisplayName` value of the uninstall key instead, with the same rule (contains, or equals with `--exact`) and the same other options. So `--name Contoso --exact` and `--name "Contoso Browser" --exact` both select this application. The registry name is a fallback and never adds an application to a selection that can find one by its listed name: if another application is listed as `Contoso`, `--name Contoso --exact` selects only that one, with and without `--all`. `--regex` compares only the listed name, so a pattern that excludes names (for example `^(?!.*Browser)`) is not widened. The exit codes do not change: no match by either name is 1168, and more than one match for `uninstall` is 4, also when the matches come from the registry name. The output always shows the listed name. The registry name is the JSON property `RegistryDisplayName` (`list --fields name,RegistryDisplayName`). It is null for an entry that has no uninstall key, such as a Store app or a folder with no uninstaller, and for a key with no `DisplayName` value.

### Updater folders
Some vendors install one updater for all of their products in `Program Files (x86)\<Vendor>\Update` (also `Updater`, `<Vendor>Update` or `<Vendor>Updater`), with no uninstall key. The scan lists this folder as an application with no uninstaller (`SimpleDelete`), which is removed by deleting the folder. While an application with an uninstall key is installed in a folder of the same vendor (`<Vendor>\<Product>`) in one of the program folders, the updater entry is protected (`IsProtected` is true): `uninstall` does not delete the folder unless `--include-protected` is given, and the BCU window hides it by default, like the other protected entries. The entry stays in the list, because the leftover checks read the list to know which folders and names are in use. When no registered application of the vendor is left, the entry is not protected.

### List output
- `--fields <list>`: comma separated fields instead of the default columns. Text output is tab separated. JSON output holds only those properties. Use the JSON property names (`DisplayName`, `DisplayVersion`, `Publisher`, `InstallDate`, `RegistryKeyName` and so on) or the short names `name`, `version`, `size`, `key`, `kind`. Not valid with `--format=xml`.
- `--format=csv`: comma separated values with a header line, for a spreadsheet or a list of programs to install again. The columns are the fields of `--fields`. Without `--fields` they are `DisplayName`, `DisplayVersion`, `Publisher`, `InstallDate`, `EstimatedSizeKb` and `UninstallerKind`. A cell that holds a comma, a quote or a line break is in quotes, and a quote inside it is written twice (RFC 4180). A text cell gets a leading apostrophe when it starts with a tab, a carriage return or a line feed, or when its text without leading white space starts with `=`, `+`, `-` or `@`, so that a spreadsheet does not run it as a formula. A missing value is an empty cell, a number and a true or false value are written as they are. The output is UTF-8 without a byte order mark. With `--duplicates` the entries are in group order and there is no group line. Print the file with any editor or spreadsheet.
- `SupportLink` and `UpdateLink` (fields for `--fields` and properties in JSON output): the support link and the update link of the application, as the Avalonia window shows them in its optional columns Support link and Update link. They come from the uninstall key values `HelpLink` and `URLUpdateInfo`. The text is trimmed. An application without the value has an empty cell in text and CSV output and `null` in JSON output. The console only prints the text: it never opens a link, and the text is not checked for a scheme (the Avalonia window opens and copies only `http` and `https` links). They come after `StartupEntries`, so a script that reads the fields by position finds the old ones where they were. Example: `BCU-console list --fields name,SupportLink,UpdateLink --format=csv`.
- `LastUsedEstimate` (field for `--fields` and property in JSON output; the last field of the list): an estimate of the last use of the application, as the Avalonia window shows it in its optional column "Last used (estimated)". The value is an ISO 8601 date and time in UTC (`2026-12-20T09:15:00Z`), or `null` in JSON output and an empty cell in text and CSV output when no source has a date. It is an estimate and can be wrong or missing: Windows has no reliable record of the last use of a program. The sources, in this order of trust: the UserAssist list of the current user matched by the full path of the program file; then, only when no path matched, the file name in the UserAssist list or in the Prefetch folder (the folder needs administrator rights and is skipped without a message when it can not be read; a generic file name such as setup or update is never matched by name, and an icon file that is a program of Windows or a shared program such as java is never matched by path). The last access time of a file is not a source, because it records reads (the scan, an antivirus, the indexer, the install) and not use, and not every file system keeps it. The date of the last write of the files of the program folder is never used either. The estimate covers only programs that the current user started from the Windows shell: starts by other users, by services and from the command line are not counted. The reads are read only and limited (20000 UserAssist values, 4096 Prefetch files, 8 program files for each application, 10 seconds), and a failure is ignored (the list is still printed). An application that is not reached before the 10 seconds end has `null`. The estimate is made only when the output has the field: JSON output without `--fields`, or `--fields` that names it. A date starts with a digit, so a spreadsheet does not read a CSV cell as a formula. Example: `BCU-console list --fields name,LastUsedEstimate --format=csv`.
- `StartupEntries` (a field for `--fields` and a property in JSON output): the startup items that the scan assigned to the application, so that a script can find the services, scheduled tasks, run keys and browser helpers of one application. Each item has `Type` (`Startup`, `Task`, `BrowserHelper`, `Service` or `Other`), `Name`, `Command`, `CommandFilePath` and `Location`. `Location` is the path of the task in the Task Scheduler library for a task, the registry key or the file for a run key or a startup folder item, and null for a service. The names of the types and the path of a task do not depend on the language. An item is assigned only when its program is inside the trusted install location of the application, or has the name of the application, by the same rule as the BCU window. The list reads no state of Windows for the items, so it does not show whether an item is disabled. The list is empty when nothing was assigned. Example: `BCU-console list --name Grafana --fields name,StartupEntries --format=json`. This is a read only view: `list` never stops, disables or deletes a service. The leftover scan (`junk scan`) does not find services: no leftover finder reads them, and the service key of Windows is a protected location.
- `--sort <keys>`: `name`, `version`, `publisher`, `installdate`, `size` or `kind`. Add `:desc` to reverse. Separate several keys with commas, for example `--sort publisher,installdate:desc`.
- `--duplicates`: show only the products that are in the list more than once: several installed versions of one program, or two entries of the same version. Two entries are the same product when all of these are equal: the name without its version number, the publisher, the architecture (`x86`, `x64`, `arm64`, from the name or from the entry) and the kind (Store app or desktop application). Two Store packages are the same product only when their package family names are also equal, because Windows gives one display name to several of its packages; the group then states the family (`package family: <name>`, `PackageFamily` in JSON). Only a version number at the end of the name is removed (`Contoso Modeler 3.6` and `Contoso Modeler 4.1` are one product). A single number at the end (`Contoso Modeler 3`, `Contoso Modeler 4`) counts as a version only when two entries have different numbers, each number is the first part of the version of its entry, and it is not a year. Otherwise the number is part of the name, so `Contoso Racing 2` is not a duplicate of `Contoso Racing`. A year or an edition stays in the name, so `Contoso Office 2019` and `Contoso Office 2022`, or `Contoso Editor` and `Contoso Editor Helper`, are different products. An x86 and an x64 installation are different products, and so are entries with different publishers. The selection options apply first, so `list --publisher Contoso --duplicates` compares only the applications of that publisher. The entries of a product are listed together, products are in name order, and `--sort` orders the entries inside each product. The table has a line that starts with `==` before each product, with the name, publisher, architecture, kind, number of entries and versions. JSON output has the same data in `DuplicateGroups`. Output with `--fields` and XML output have no such line. The option is valid for `list` only. It does not select applications for `uninstall`: review the list, then uninstall each unwanted entry with `--exact`, `--guid` or `--key`.

## Scan sources
`--sources <list>` limits which scanners run. It is valid for `list`, `export` and `uninstall`. It is not valid with `junk` or with `/J`, because the leftover scan needs the complete list of installed applications.

Names: `registry`, `drives`, `predefined`, `steam`, `store`, `oculus`, `epic`, `features`, `updates`, `chocolatey`, `scoop`, `winget`.

- `default` is every source except `updates`. It is used when `--sources` is not given.
- `all` is the default set plus Windows updates.
- A list such as `registry,steam` scans exactly those sources.
- `winget` is not a source of applications. It adds the winget package id, source and newest version to the applications that the other sources find, as the "Scan winget" setting of the BCU window does, and it needs the network. It is off unless it is named, and `default` and `all` do not include it. Next to other names it adds to them. Alone, `--sources winget` means the default sources and winget. See [package-managers.md](package-managers.md).

### Scan options
These options change what the scan reads. They are valid for `list`, `export`, `uninstall` and `junk scan`. When an option is absent, the console uses the default of the BCU window.

| Option | Meaning | Window setting |
|---|---|---|
| `--winget` | The same as naming `winget` in `--sources`. It is also valid with `junk scan` and `/J`, where `--sources` is not, because it does not change the list of applications. It is not valid with `junk remove`. | Scan winget |
| `--store-components` | Also lists framework, resource and optional Store packages. Packages that other packages need, or that Windows protects, are listed as protected. | Scan Store app components |
| `--exclude-dir <path>` | The drive scan does not read this folder or the folders below it. It can be given more than once. It needs a full path, such as `D:\Music`. A relative path exits with 87. | Excluded folders |

`--exclude-dir` is not valid with `junk remove` or with `/J`: an application in a folder that is not scanned would look uninstalled, and its files would look like leftovers. With `junk scan` it is accepted and the tool prints a warning, because the list is then for review only.

A winget scan that could not finish (the helper program is missing or fails, or the source data could not be read) is reported as a failed source, in the same way as the Store scan. See exit code 6. The warning is printed for every command.

The registry scan reads the uninstall keys in `HKLM` and `HKCU`. If one of these keys cannot be opened or listed, the registry is a failed source: all applications that are registered there are missing. See exit code 6. If only the uninstall key of a single application cannot be read, for example because access is denied, the tool prints a warning with the number of such keys and continues. That is not a failed source and does not change the exit code.

## Switches
| Switch | Long form | Meaning |
|---|---|---|
| `/Q` | `--prefer-quiet` | Use quiet uninstallers wherever possible. By default only loud ones run. With `list` and `export` it hides the scan progress. In an unattended run an application that has no quiet uninstaller is not run, see [Applications with no quiet uninstaller](#applications-with-no-quiet-uninstaller). |
| `/U` | `--unattended` | Do not ask for confirmation. Without `/U` the tool asks, and it refuses to run when standard input is redirected. |
| `/J[=<Level>]` | `--junk` | Remove leftovers after the uninstall. See below. |
| `/V` | `--verbose` | Show more detail, and full error text. |
| `/N` | `--dry-run` | Preview only. See [Dry run](#dry-run). |
| | `--elevate` | `uninstall`, `junk remove` and `junk pending --remove` only. When the command needs administrator rights and the tool has none, start an elevated copy in a new window and return its exit code. Windows asks the user. The copy has the same arguments and `--pause`. Before the prompt, `uninstall` checks the selection without rights: no match (1168) or more than one match (4) ends the run without a prompt. A declined prompt, or an elevated copy that could not start, exits with 1223 or 13, changes nothing, and keeps the message in this window until a key is pressed (`--pause`). Not valid with `--format`: the text of the copy is in its window. Without this switch the command exits with 740. |
| | `--pause` | Wait for a key before the window closes, when the program owns its window (a double click or the right-click menu). It does nothing in a shell, a script or a redirected run. |
| | `--quiet` | No banner and no progress messages. Results, warnings and errors are still written. This is not the same as `/Q`. |
| `/F=<Format>` | `--format=<Format>` | `json`, `xml` or `csv`. `csv` is valid for `list` only. The format can also be the next argument (`/F json`). The default is a text table for `list` and an XML file for `export`. |

`/U` removes the safety question. Test with `/N` first, and keep uninstall lists and selections as narrow as possible.

### Leftovers after an uninstall (/J)
`/J=<Level>` removes leftover files and registry entries of the applications that were uninstalled. The level is the lowest confidence that is removed: `VeryGood`, `Good`, `Questionable`, `Bad`, `Unknown`. The names are not case sensitive. Numbers are rejected. `/J` alone means `VeryGood`.

Use `VeryGood` or `Good` unless you checked the result with `/N`. A lower level removes items that BCU is not sure about. How confidence is decided is described in [leftovers.md](leftovers.md).

Only an application whose uninstall is verified has its leftovers offered. Its status must be `Completed`. Nothing may show that it is still installed: its uninstall key, its MSI product, its uninstaller and its main executable must be gone. At least one check must prove that it was removed. With no proof, nothing is cleaned.

An application that fails these checks stays in the list of installed applications. Its files are treated as live files.

Registry items and scheduled tasks are backed up before they are deleted. The definition of a task goes to an `.xml` file in the folder `ScheduledTasks` of the backup. Files go to the Recycle Bin. The [protected locations](#protected-locations) are never deleted. A scheduled task of Windows (below `\Microsoft\Windows`), a task that starts a shared program of Windows such as `cmd.exe` or `powershell.exe`, and a task that starts a program in the folder of an installed application are reported as `Protected`. A scheduled task has the `Type` `ScheduledTaskJunk`, and its `Item` is `Task Scheduler` followed by the path of the task. `--backup-dir <dir>` and `--no-backup` work as for `junk remove`.

`/J` cannot be combined with `--sources` or `--exclude-dir`. If a source of installed applications failed, the leftover cleanup is skipped and the exit code is 6.

### Protected and invalid applications
The BCU window gives every selected application a starting status: `Invalid` when its uninstaller is not valid, `Protected` when the application is protected (an application that Windows or another application needs, a protected Windows update, or an entry that its installer marks as protected), and `Waiting` otherwise. Only a `Waiting` entry is run. The console does the same, and it also protects a system component.

- A system component is an entry whose uninstall key has the value `SystemComponent` set to 1. The installer of a suite or of a bundle hides its packages that way, for example the MSI packages of a .NET runtime bundle, and the suite still needs them. BCU-console gives such an entry the status `Protected`. `IsProtected` is true for it in the JSON output of `list`, in the `--fields` output of `list` and in `Matched` of the uninstall result: the two commands use one rule, so a script that reads `list` knows which entries `uninstall` does not run. `SystemComponent` is also true in the list output. The XML output of `list` and the file of `export` hold the entries as the scan made them: there `IsProtected` is true only for an entry that the scan marks, and `SystemComponent` names a system component. The BCU window hides system components with its own filter and does not give them the status `Protected`.

- An application with an invalid uninstaller is never run.
- A protected application is not run unless `--include-protected` is given. This is the same choice as the "Disable protection" setting of the window.
- The .NET runtime that BCU-console runs on and the installation it runs from are never run, also with this option.
- Both are printed before the confirmation question as `Will not run, <status>: <name>`, and listed in the results with the reason. In the JSON result `Matched` has `IsProtected` and `IsValid` for every application.
- They count as not completed. A run in which nothing ran exits with 3, and a run in which only some ran exits with 2.

### Applications with no quiet uninstaller
Some applications have no quiet uninstall command, for example an InstallShield InstallScript setup or a custom uninstaller program. With `/Q` the console then falls back to the loud uninstaller, which shows its own dialogs and waits for answers.

In a run with `/Q` that nobody attends (`/U` is given, or standard input is redirected), nobody can answer these dialogs. A service or a remote session does not show them at all, and the run would wait without end. The console does not start such an uninstaller:

- The application is printed before the run as `Will not run, Skipped: <name> (no quiet uninstaller; run without /Q to use its own dialogs)`. A dry run prints the same line.
- In the results its status is `Skipped`, and `Error` holds the reason.
- It counts as not completed. A run in which nothing ran exits with 3, and a run in which only some ran exits with 2.
- An application that has a quiet uninstaller, or that is uninstalled with winget, runs as before.
- To uninstall the application, run the command without `/Q` in a session where a person can answer the dialogs.

A run without `/Q`, and a run with `/Q` that asks for confirmation, are not changed: they start the loud uninstaller.

### Games of the Epic Games launcher
The source `epic` lists the games that the Epic Games launcher records as installed. It reads files only and it does not start the launcher. It reads two kinds of record:

- The launcher 0.139.0 (data folder `%LOCALAPPDATA%\com.epicgames.eglv2`, or the folder in the value `AppDataPath` of the key `HKEY_CURRENT_USER\SOFTWARE\Epic Games\EpicGamesLauncher`) writes one line for each game to `installations.jsonl`. The title and the developer come from `cache\prod\catalog-cache.json`, and the size from `cache\manifest-summaries`. A game whose last line is not `complete` is still being installed and is not listed. This launcher also adds the uninstall key `EpicGames-<artifact id>` below `HKEY_CURRENT_USER`. Its command opens the launcher through the address `com.epicgames.launcher://`, has no quiet form, and needs the launcher. BCU replaces this command with the command of `EpicHelper.exe`, so a quiet run (`/Q`) can remove the game. The registry key stays on the entry.
- The older launcher writes one `.item` file for each game to `%ProgramData%\Epic\EpicGamesLauncher\Data\Manifests`. This reader follows the field names of that format (`DisplayName`, `AppName`, `InstallLocation`, `InstallSize`, `LaunchExecutable`, `MainGameAppName`). It was not run against a real file, because no computer that was used for this work has that launcher. Add-on content (an item whose `MainGameAppName` is another name) is not listed.

The uninstaller type is `EpicGames`. `EpicHelper.exe remove <id>` deletes the folder of the game, and then the record: the lines of the game in `installations.jsonl`, its manifest summary and its uninstall key, or every `.item` file with the same folder. Nothing is deleted when one of these is true. The exit code is 3200 and `Error` holds the reason:

- The launcher has no record of the game, or the record cannot be read.
- The folder of the entry is not exactly the folder in the record.
- The folder is the root of a drive, a folder of Windows or of the user, a link, or a folder that holds several applications (the rules of the next section).
- The folder holds the data folder of the launcher, or the folder of another game in the records.
- The folder is a library folder (for example `Epic Games`, `Games` or `Program Files`), or it is not the folder of one game. The folder of one game has the folder `.egstore` and the program that the record names as `launchExecutable`. A folder without both is refused, also when it holds only one recorded game.
- A program runs from the folder. A program whose path cannot be read counts as running when its name is the name of a program file in the folder.
- The record cannot be changed now: `installations.jsonl`, the `.item` files and the parent of the uninstall key are opened for writing before anything is deleted. If this fails, for example because the launcher holds the file, nothing is deleted.

The helper checks the rules once, deletes only the folder of the record that it checked, and checks for a running program again just before the delete. The id is accepted only with letters, digits, `_`, `.` and `-` (not `..`), and the helper reads its arguments at fixed places: `remove <id> [/silent]`. Wrong arguments give the exit code 87. An unexpected error before the first delete gives 3200, and never a crash. A second helper waits up to 60 seconds for the first, and then exits with 3200.

Every record gets the folder rules above, also a record in `%ProgramData%`. A user without administrator rights can write a forged `.item` file there, but the file cannot point the removal to a folder that has no `.egstore` folder and no launch program.

The helper holds `installations.jsonl` (or the `.item` files) open from before the first delete until the record is changed, and no other program can write to the file in that time. If another program has the file open for writing, nothing is deleted and the exit code is 3200: close the program and try again. In one check on a computer where the launcher ran (Windows Restart Manager, which does not open the file), no process was seen holding the file. This is one observation, not proof. The new content is written to a second file in the same folder and swapped in with an atomic replace, so a stop of the program or of the computer leaves the old file or the new file and never an empty file. The size and the time of the last write are compared again just before the swap, and nothing changes if they differ. The other lines stay byte for byte (byte order mark, blank lines, line ends, lines that are not understood, and the end of the file). The uninstall key is removed last, so a record that could not be changed keeps the entry in the list of installed programs.

If a file cannot be deleted, the record stays, so the launcher still lists the game, and the exit code is 3201. If the folder is deleted and the record cannot be removed, the exit code is 3202. A game whose folder is already gone loses its record only. The install-location trust, the result-set guard, the quiet and confirmation rules and the exit codes of `uninstall` work as for the other kinds. Two Epic games are never removed at the same time, because both change the same file.

BCU does not start or stop the launcher, and it does not detect that the launcher runs. The helper writes a note when the launcher runs, and the removal goes on, because the launcher normally runs. If the launcher is open while a game is removed, the launcher can keep the game in its own memory, and it can write its list again when it closes. The library of the launcher after the removal was not checked, because the launcher was not opened.

### GOG Galaxy
A game that GOG Galaxy installs registers a normal uninstall key (Inno Setup), so the registry source lists it with its name, publisher, version, uninstall command and quiet command. The size in that key is only what the installer itself wrote, a few megabytes for a game of more than a gigabyte. A game folder is recognised by the file `goggame-<product id>.info` in it. For such a folder the list shows the size of the folder when it is larger than the registered size. The games of GOG Galaxy also have the key `HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\GOG.com\Games\<product id>` and an entry in the database of Galaxy (`%ProgramData%\GOG.com\Galaxy\storage\galaxy-2.0.db`). BCU does not change the database of Galaxy: it belongs to the running program. After a quiet uninstall of a game, the uninstaller of the game removed the files, its uninstall key and its key below `GOG.com\Games`. Empty folders of the game (`__redist`, `__support`) and the pictures of the game in the cache of Galaxy stayed. The uninstall with `/J` was not run on a game, so it is not known whether it offers the empty folders. `junk scan --app-name` for such a game is refused, because its name and publisher match the installed `GOG GALAXY`.

### Applications that are removed by deleting their folder
An application that has no uninstaller (uninstaller type `SimpleDelete`) is removed by deleting its install folder with everything in it. The console and the window do not delete a folder that can hold more than the one application:

- the root of a drive or of a share, or a path that is not a full path
- a folder of Windows or of the user, for example Program Files or the user profile
- a junction, a symbolic link or another reparse point
- a folder that holds the folders of other applications: two or more subfolders with their own executable, or one more application beside the `App` and `Data` folders of a portable application. Subfolders with the names of application parts, for example `bin`, `x64`, `Tools`, `Updater` or the application name with such a word (`Editor64`, `Editor.Updater`), are not counted.

The path is resolved before the check: `.` and `..`, `/`, the `\\?\` prefix, dots and spaces at the end of a name, 8.3 short names and junctions on the way. The folder that holds a folder of the user, for example `Users` or `AppData`, is refused too.

Such an application is printed before the run as `Will not run, Skipped: <name> (<reason>)`, also with `--include-protected`. In the results its status is `Skipped`, and `Error` holds the reason. It counts as not completed, as the other entries that do not run. Delete the folder of the single application by hand.

A file or folder that cannot be deleted does not stop the delete. The other items are deleted, and the folder that holds the item stays. The application is then `Failed`. `Error` holds the number of items and the first five with the reason, for example `2 item(s) could not be deleted: C:\Tools\Editor\editor.dll (in use by another program); C:\Tools\Editor\data.db (access denied)`. Every item is printed on its own line below the result:

```
Failed: Contoso Editor - 2 item(s) could not be deleted: C:\Tools\Editor\editor.dll (in use by another program); C:\Tools\Editor\data.db (access denied)
  Not deleted (InUse): C:\Tools\Editor\editor.dll - The process cannot access the file because it is being used by another process.
  Not deleted (AccessDenied): C:\Tools\Editor\data.db - Access to the path is denied.
```

In the JSON result the items are in `FailedItems`. The reasons are:

| Reason | Meaning |
|---|---|
| `AccessDenied` | Windows refused the delete. A program file of a running program is reported like this too. |
| `InUse` | Another program holds the item open, or a folder still has content that is held open. |
| `NotFound` | Windows reports the item as missing, but its folder still lists it. A name that ends with a dot or a space does this. |
| `ReadOnly` | The item or its drive is read-only, and the read-only state could not be removed. |
| `Other` | Any other error. The text of Windows is in `Error`. |

An item that is gone when its turn comes is not a failure, and a link to a folder (a junction or a symbolic link) inside the application folder is removed without the content of its target. Close the programs that use the items, then run the uninstall again, or delete the items by hand. The exit code is 2 or 3, as for every failed uninstaller. If the list of items cannot be passed on, `Error` holds `Uninstaller returned error code: 161` and `FailedItems` is empty.

`/U` without `/Q` still starts the own dialogs of an uninstaller. They can wait without end when nobody can answer them, for example in session 0. Use `/Q` for unattended runs.

### Uninstallers that end with no result
Two cases are reported as `Failed`, with the reason in `Error`. They count as a failed uninstaller for the exit code (2 or 3).

- **An MSI package that Windows Installer did not remove.** `msiexec /X` returns the exit code 0 when a check of the package skips the removal, for example for an MSI package that an installed bundle still needs (a package of a .NET runtime bundle). BCU reads the list of installed MSI products after the run. When the product is still in the list, the status is `Failed` and the error says that the product is still installed. When the list cannot be read, the uninstall key of the entry decides. Uninstall the product that needs the package (the bundle) first. This applies to the BCU window also.
- **An uninstaller that waits for the application to close.** A quiet uninstaller can wait without end while the application runs. The quiet uninstallers of Opera and Opera Air do that while a browser window or a background process of the browser is open. BCU stops an uninstaller that did no work for the time of the stall limit, and the error is `Uninstaller timed out`. When programs from the install folder of the application ran before the uninstaller started and still run, the error names them: `Uninstaller timed out. The application is still running from "<folder>": opera.exe (16 processes). Close the application and run the uninstall again.` BCU stops only the uninstaller and the processes that the uninstaller started. It does not stop the processes of the application, and it finds them by the folder of their program file, not by their name. Close the application, or end its processes, then run the uninstall again. A program that was started as another user can be missing from the list when BCU cannot read its path.

## Dry run
`/N` or `--dry-run` runs the whole command in simulation. It scans, selects and prints which applications would be uninstalled and the command each one would run. With `/J` it also lists the leftovers that would be removed. Nothing is uninstalled and nothing is deleted. It needs no administrator rights.

Notes:

- The applications are still installed during a dry run. The leftover scan of a dry run is told that the selected applications are not installed, so it lists the items that are offered only for an application that is gone: a scheduled task in a subfolder of the Task Scheduler library, the folder of a Squirrel application and the setup information folder of InstallShield. The list can still differ from the real run in two ways. It also holds what the uninstaller itself removes in a real run, for example the uninstall key and the program folder. And a real run offers leftovers only for an application whose uninstall is verified.
- In JSON the result has `"DryRun": true`. The status of a leftover item is `WouldDelete` instead of `Deleted`.
- Without elevation some applications and details cannot be read, so a dry run can list fewer applications than a real run.
- A selection that matches several applications (exit code 4), or none, stops before the simulation. The text output then has no `Dry run finished` line.
- A per-user application can list `HKLM\SOFTWARE\Classes` keys. They are left by an older machine-wide install of the same program, so the list is correct.
- A WiX Burn bundle (Python 3.13 for example) has the kind `Msiexec`. This is intended: BCU classes every uninstaller in `Package Cache\{<id>}\*.exe` as `Msiexec`, because the bundle manages Windows Installer packages.
- `junk remove --dry-run` exits with the code the real run would give for the items it found: items that would be deleted count as deleted, so a dry run in which every item is protected exits with 5, like the real run.

## Output
- Results are written to standard output.
- The banner, progress, warnings and errors are written to standard error. `--quiet` removes the banner and the progress.
- `help` and `--version` are results. They go to standard output.
- When output is redirected, or when `--format` is used, text is UTF-8 without a byte order mark. An interactive console keeps UTF-16.
- With `/F=json` standard output holds one JSON document and nothing else. This is also true for errors, so a script can always parse standard output.
- Library errors do not open a dialog. They are written to standard error. Files are deleted through a call that shows no dialog.
- A source of installed applications that could not be read is printed as a warning on standard error.
- Ctrl+C cancels. Uninstallers that wait are skipped and none is started. Uninstallers that run get up to 60 seconds to finish. When the time is up the tool does not stop them: it leaves them running, reports them and exits with 1223. A second Ctrl+C exits at once with 1223. During a scan or a question the tool stops at once, because nothing has changed yet.

## JSON output
Every JSON document is written with indentation. Property names are as shown here. Enumerations are written as text.

Common fields:

| Field | Meaning |
|---|---|
| `SchemaVersion` | `1`. It changes only when a field is removed or changes meaning. New fields can be added without a change. |
| `Command` | `list`, `export`, `uninstall` or `junk`. |
| `Success` | `true` when the exit code is 0. |
| `ExitCode`, `ExitCodeName` | The exit code and its name, for example `1168` and `NoMatch`. |
| `Elevated` | `false` when the tool ran without administrator rights. The scan can then be incomplete. |
| `Error` | The error text, or null. |

An error document has only the common fields.

`list` adds `Count` and `Applications`. `export` adds `File`, `FileFormat` and `Count`.

`uninstall` adds:

| Field | Meaning |
|---|---|
| `DryRun` | `true` for a dry run. |
| `Cancelled` | `true` when the run was cancelled. |
| `StillRunning` | The names of the applications whose uninstaller still ran when a cancelled run stopped waiting. The tool does not stop them. Empty otherwise. |
| `Matched` | The selected applications: `DisplayName`, `DisplayVersion`, `Publisher`, `RegistryKeyName`, `UninstallerKind`, `IsProtected`, `IsValid`, `Command`. `Command` is null for an application that is skipped because it has no quiet uninstaller. |
| `Results` | One item for each selected application: `DisplayName`, `Status`, `Error`, `FailedItems`. Status is the name of the uninstall status, for example `Completed`, `Failed`, `Skipped`, `Protected`, `Invalid`. A protected or invalid application has the reason in `Error`, and so has an application that was skipped because it has no quiet uninstaller. An uninstaller that still ran when the tool stopped waiting has the status `Uninstalling`. `FailedItems` is an empty list, except for an application that is removed by deleting its folder when items could not be deleted. Each item has `Path`, `Reason` (`AccessDenied`, `InUse`, `NotFound`, `ReadOnly` or `Other`) and `Error` (the error text of Windows). See [Applications that are removed by deleting their folder](#applications-that-are-removed-by-deleting-their-folder). |
| `Junk` | Null without `/J`. Otherwise `Level`, `Items`, `Deleted`, `WouldDelete`, `Failed`, `Protected`, `Skipped`, `Listed`, `Scheduled`, `RestartRequired` and `BackupDirectory`. Each item has `Application`, `Item`, `Type`, `Confidence`, `Score`, `Reasons`, `Status` and `Error`. The status is `WouldDelete`, `Deleted`, `Failed`, `Protected`, `Skipped` (already removed) or `ScheduledForRestart`. `Note` is a remark that is not an error, for example how many entries are scheduled. `Scheduled` counts the scheduled items and `RestartRequired` is true when there are some, see [Delete at restart](#delete-at-restart). |

Example of a script that reads the result:

```
$result = BCU-console uninstall --name "Contoso Editor" --exact --dry-run --format=json --quiet | ConvertFrom-Json
if ($result.ExitCode -eq 0) { $result.Matched | Format-Table DisplayName, Command }
```

## Exit codes
| Code | Name | Meaning |
|---|---|---|
| 0 | Success | The operation completed. Every selected uninstaller completed. |
| 2 | SomeFailed | Some of the selected uninstallers or leftover items failed. |
| 3 | AllFailed | Every selected uninstaller failed, or none was run. |
| 4 | AmbiguousMatch | The selection matched more than one application and `--all` was not given. Nothing changed. |
| 5 | NothingRemoved | `junk remove` found items, and every one that was not already removed is protected (system folders, drive roots, files of installed applications). Nothing was removed and protected items remain. `junk remove --dry-run` gives 5 in the same case. |
| 6 | IncompleteScan | A source of installed applications could not be read. It threw an error, or its helper program is missing, failed or timed out. A Chocolatey or Scoop command that timed out or failed is such a source too. A winget scan that was asked for could not finish. The list of installed applications is incomplete. `junk remove` stops before it looks for leftovers, also with `--dry-run`. `uninstall` with `/J` skips the leftover cleanup. `junk scan` still lists its items, for review, and exits with 6. Without elevation some sources cannot be read at all. So this code can mean that `junk scan` or `junk remove --dry-run` needs an elevated prompt. A registry key that holds the uninstall keys (in `HKLM` or `HKCU`) and could not be read is also a failed source. For this source `list`, `export` and `uninstall` without `/J` exit with 6 too: the applications that were found are still listed or uninstalled, and 6 replaces 0 and 1168. |
| 13 | UnexpectedError | Unexpected error. |
| 87 | InvalidSyntax | Invalid command, option, option value or file. Earlier versions used 1. |
| 740 | NotElevated | The command needs administrator rights and the tool did not start elevated. |
| 1168 | NoMatch | No installed application matched the list or the selection. |
| 1223 | Cancelled | The user cancelled, by answering no or with Ctrl+C. |
| 3010 | RestartPending | Nothing failed, and at least one leftover is scheduled for deletion at the next restart (`--restart-delete`). The scheduled items are not deleted yet. The tool never restarts the computer. See [Delete at restart](#delete-at-restart). |

Only an application that ended as `Completed` counts as a success. A skipped, protected or invalid application counts as failed.

An uninstaller that exits with 3010 or 1641 asks for a restart. The application is `Completed`. The console does not print a restart note. A restart can be needed to finish the removal. An NSIS uninstaller that exits with 1627 failed: its status is `Failed`.

A quiet NSIS uninstaller that runs in place (`<uninstaller> /S`, without `_?=`) copies itself to the temporary folder and ends at once with 0. For these the exit code is not the result. After the run, the console checks that the uninstall key is gone (or, for an entry without a key, that the install folder is gone). It waits while the copy runs. An application that is still installed has the status `Failed` with the error `The NSIS uninstaller returned the exit code 0, but the application is still installed`.

A junk removal in which items failed exits with 2 when some were deleted and with 3 when none was. An item that is protected is not a failure.

## Administrator rights
The program does not ask for elevation when it starts. Each command checks what it needs.

| Without elevation | Needs elevation |
|---|---|
| `help`, `--version`, `list`, `export`, `uninstall` with `/N`, `junk scan`, `junk remove` with `--dry-run` (see below) | `uninstall` without `/N`, `junk remove` without `--dry-run` |

A command that needs elevation and does not have it exits with 740 before it scans. The commands in the left column are not stopped for missing elevation, but the helper programs ask for elevation (see [Helper programs](#helper-programs)). Without it their sources fail. `junk scan` and `junk remove --dry-run` then exit with 6, so run them from an elevated prompt to get a complete result. The other commands in the left column print a warning, and `uninstall` with `/J` exits with 6. Without elevation, some applications and details cannot be read. The tool prints a note, and the JSON field `Elevated` is `false`.

Store apps of other users are listed only when the tool is elevated. The console removes a Store app for the current user only. To remove it for all users, use the BCU window, see [package-managers.md](package-managers.md).

## Junk commands
```
BCU-console junk scan <what> [--level=<Level>]
BCU-console junk remove --orphans --level=<Level> (--yes | --dry-run)
```

`<what>` of `junk scan` is exactly one of:

| Choice | Meaning |
|---|---|
| Selection options | Applications that are installed now. |
| A `.bcul` list file | The same. |
| `--app-name <name> [--app-publisher <text>] [--app-location <path>]` | An application that is **not** installed. `--app-location` is the folder that the application was in. With `--app-location`, the scan also lists the scheduled tasks whose actions all start a program in that folder. The folder can be absent. The folder must be a folder of that application alone: its name matches `--app-name`, and it is not a shared folder. |
| `--orphans` | Folders in the program folders that no installed application owns. |

The scan options (`--winget`, `--store-components`, `--exclude-dir`) are valid with `junk scan`. `--sources` is not valid with any `junk` command.

`--app-name` is refused with exit code 87 when the name or the publisher is the name of an installed application, a part of it, or its publisher. The publisher Microsoft is the exception: it is the publisher of many applications on every computer, so a name is not refused only because it starts with `Microsoft` or because `--app-publisher` is `Microsoft Corporation`. `--app-name "Microsoft Visual Studio Code"` is accepted when no application with that name is installed, and is refused when one is. `--app-name Microsoft` alone is refused when an application of that publisher is installed.

### junk scan
It only reads and deletes nothing. It lists the leftover files and registry entries with their confidence, score and reasons. If a source of installed applications failed, the items are still listed, but the exit code is 6 and the message says not to remove them: items of an application that is missing from the list can look like leftovers. Without `--level` every item is listed. For `--orphans` the scan lists `Good` and above. Items that `junk remove` would refuse are listed with the status `Protected`. Items of a named application are for review: to remove them, use the BCU window, not `junk remove`.

### junk remove
`junk remove` deletes only one kind of leftover: folders in the program folders that no installed application owns. It needs `--orphans`.

- **`--orphans` is the only thing it accepts.** `--app-name`, `--app-publisher`, `--app-location`, the selection options, `--exact`, `--sources` and a list file are refused with exit code 87. A leftover that is found by name can still belong to a program that is in use, and no check can know every live program. The other way to remove leftovers is `uninstall ... /J=<Level>`, see [Leftovers after an uninstall](#leftovers-after-an-uninstall-j).
- **`--level` is required** and has no default. It must be `Good` or `VeryGood`. Run `junk scan --orphans --level=<Level>` first to look at the items below `Good`.
- **`--yes` or `--dry-run` is required.** Nothing is deleted without `--yes`.
- **Registry items are backed up first**, to a folder given with `--backup-dir <dir>`. The default is a time stamped folder under `%LOCALAPPDATA%\BCU-console\junk-backup`. `--no-backup` turns the backup off. An item that cannot be backed up is kept and reported as `Failed`. A value that is not text cannot be exported, so it is kept unless `--no-backup` is given.
- **Files and folders go to the Recycle Bin.** An item that does not fit into the Recycle Bin of its drive, or whose drive has no bin, is not deleted and is reported as `Failed`.
- A folder that a value in the registry points into, or that holds a path that a value names, is in use by something. It is reported as `Protected` and is kept. A path is found in a value also when the value holds several paths or uses forward slashes.
- The orphan scan skips the folders that Windows owns inside the program folders, such as `WindowsApps`, `Windows Defender`, `Common Files`, `dotnet`, `MSBuild` and `Reference Assemblies`.
- If a source of installed applications failed, `junk remove` stops before it looks for leftovers and exits with 6, also with `--dry-run`.
- `--exclude-dir` and `--winget` are not valid.
- **`--restart-delete`** is optional. An item that is in use can be scheduled for deletion at the next restart. See [Delete at restart](#delete-at-restart). The result says `ScheduledForRestart`, never `Deleted`, and the exit code is 3010.

### Protected locations
An item is reported as `Protected` and is never deleted when one of these is true:

- A file or folder is not below Program Files, Program Files (x86), ProgramData, `%APPDATA%` or `%LOCALAPPDATA%`, or it is one of those folders. This covers drive roots, the Windows folder, and every folder of a user profile outside AppData (Desktop, Documents, Downloads, OneDrive, `.ssh`, `.aws` and so on).
- It is a folder that many applications share (Temp, Programs, Packages, Common Files), the profile folder of a browser, or a folder of Windows or of a shared Microsoft component. `InstallShield Installation Information` is such a folder. One folder in it is not protected: the folder that is named after the uninstall key of the uninstalled application and that held its uninstaller.
- It is inside the folder of an installed application, its uninstaller folder or its uninstall key, or a scan found it for an installed application.
- A folder, file, key or value name in it could name an installed application, its publisher or its install folder. Names are compared without case, spacing, punctuation, and version, architecture, edition or company words, and by their first word. A generic word (`app`, `apps`, `program`, `data`, `update`, `setup` and the other words that name a kind of file or component, also with a version as in `app-1.2.3`) names an installed application only when the application has exactly that name, compared without case, spaces and punctuation: `app` is not `App Resolver`, and `Launcher_3` is `Launcher 3`. For a registry key this includes the names of all its values and subkeys, and their text data. A key that is too large to read is kept. The publisher Microsoft and the key names of a list of Windows (`SOFTWARE\Microsoft\Tracing`, `...\CurrentVersion\App Paths`) are not compared: Windows keeps the items of all applications in these lists. The names below the list are compared. For a shortcut in the Start Menu the name of the shortcut and of its folder are compared, not the `Microsoft\Windows` part of the path.
- It is a key or a value at or below `SOFTWARE\Microsoft`, at any depth. These belong to Windows or to a Microsoft product (`SMS\Mobile Client`, `Office\16.0`, `Windows NT\CurrentVersion\Winlogon`). The exception is an entry of a list in which Windows records data of other applications: a key below, or a value in or below, `Tracing`, `RADAR\HeapLeakDetection\DiagnosedApplications`, `Shared Tools\MSConfig\startupreg` and `startupfolder`, `Internet Explorer\LowRegistry\Audio\PolicyConfig\PropertyStore`, `Windows\Windows Error Reporting\LocalDumps`, `Windows NT\CurrentVersion\Image File Execution Options` and `AppCompatFlags`, and in `Windows\CurrentVersion`: `App Paths`, `Uninstall`, `Run`, `RunOnce`, `Installer\Folders`, `Installer\UserData`, `Explorer\StartupApproved`, `Explorer\UserAssist`, `Explorer\FileExts` and `Explorer\Browser Helper Objects`. The list key itself is protected. The other rules apply to an entry of a list.
- It is the data folder of an installed Store package, or the installed Store packages are not known.

### Results
The text result lists each item as `<Status> (<Confidence>): <application> - <item>`, then one summary line:

```
12 item(s): 7 deleted, 0 would be deleted, 1 failed, 2 protected, 1 already removed, 1 listed.
```

An item is `already removed` when it was gone when its turn came, for example the content of a folder that was just removed. The six counts add up to the number of items. A run with `--restart-delete` adds a seventh count, `N scheduled for restart`, after `listed`, only when there are such items. See [Delete at restart](#delete-at-restart). A real run has no `would be deleted` items and a dry run has no `deleted` items. A scan reports its items as `listed` or `protected`. The exit code is 0 when nothing failed and something was deleted or nothing was found. It is 5 when nothing was deleted and every item that was not already removed is protected. It is 2 or 3 when items failed. A dry run gives the code that the real run would give: an item that would be deleted counts as deleted. So a dry run exits with 0 when something would be deleted or nothing was found, with 5 when every item that was not already removed is protected, and with 2 or 3 when items failed.

The JSON result of `junk` has `Mode` (`scan` or `remove`), `DryRun`, `Level`, `Targets`, `Items`, `Found`, `Deleted`, `WouldDelete`, `Failed`, `Protected`, `Skipped`, `Listed`, `Scheduled`, `RestartRequired`, `Cancelled` and `BackupDirectory`. The status of an item is `Found`, `WouldDelete`, `Deleted`, `Failed`, `Protected`, `Skipped` or `ScheduledForRestart`.

A Chocolatey package item runs the package manager. If the command exits with an error code (other than the restart codes 3010 and 1641), the item is `Failed` and the message names the code.

## Right-click menu
The installer has an optional task, off by default: **Add "Uninstall with BCU" to the right-click menu of folders and programs**. It registers the verb `BCUninstallerUninstall` for all users of the computer, with the icon of BCU:

| Where | Registry key (HKLM) | Command |
|---|---|---|
| A folder | `Software\Classes\Directory\shell\BCUninstallerUninstall` | `"<BCU>\BCU-console.exe" uninstall --elevate --pause --folder "%1"` |
| The empty space in a folder | `Software\Classes\Directory\Background\shell\BCUninstallerUninstall` | `"<BCU>\BCU-console.exe" uninstall --elevate --pause --folder "%V"` |
| A program file (`.exe`) | `Software\Classes\exefile\shell\BCUninstallerUninstall` | `"<BCU>\BCU-console.exe" uninstall --elevate --pause --exe "%1"` |

What happens when the user picks the entry:

1. Windows starts `BCU-console` with the path. The tool first looks for the application without administrator rights (a dry run with no output). A path that matches nothing, or more than one application, ends here with its message and exit code 1168 or 4, and Windows shows no prompt. When one application matches, Windows asks for administrator rights (`--elevate`) and the console opens in a new window.
2. The elevated copy scans again and selects the application by the path, see [Select by path](#select-by-path). It lists the match and its uninstall command, then asks `Do you want to continue? [Y]es/[N]o`. Nothing is uninstalled before the answer.
3. A path that matches no application, or more than one, ends with a message and exit code 1168 or 4. Nothing changes. A protected application is not run, as in every `uninstall`.
4. The window stays open until a key is pressed (`--pause`).

The entry is on the classic menu. Windows 11 shows it under **Show more options**. The path is the last argument, so a path that ends with a backslash (the root of a drive in the empty space of a folder) still ends with a message in a window that waits for a key. The uninstall of BCU removes the three keys. A portable installation does not offer the task.

## Delete at restart
A leftover file or folder can be in use, for example a library that a running program has loaded. The delete fails, and it fails again until the program closes. With `--restart-delete` the tool can ask Windows to delete the item at the next restart. It uses `MoveFileEx` with `MOVEFILE_DELAY_UNTIL_REBOOT`. Windows keeps the list in `HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\PendingFileRenameOperations` and runs it early in the next start.

The option is valid for `junk remove` and for `uninstall` with `/J`. It is off by default. It does not change which items are selected or protected.

**Warning: this is a permanent delete by path.** At the restart Windows deletes the queued path for good. It does not use the Recycle Bin, and it does not look at what is at the path then. Windows deletes only the queued paths: a file that is at a queued path then (for example from a program that is installed again) is deleted too, and a queued folder is deleted when it is empty then. Files at other paths stay. The tool refuses to queue a folder when a program is installed in it at that moment. It reads the paths in the uninstall keys of the registry (install location, icon, uninstall command, modify path) when it queues. It does not see a program whose install location is a parent folder, or an MSI entry without a path, and it cannot see an installation that happens after that. Restart soon, or cancel the deletes (see [Cancel the queued deletes](#cancel-the-queued-deletes)). Every later run of `BCU-console` prints one line while deletes that BCU queued still wait.

An item is scheduled only when all of these are true:

- It passed every check of the run: the leftover was found by the scan, the confidence is at the level that was asked for, the item is not protected (see [Protected locations](#protected-locations)), it does not belong to an installed application, and the user confirmed the run (`--yes`, `/U` or the question).
- The normal delete was tried and failed.
- At least one file or folder of the item is in use now: another program holds it open, or runs from it, or has loaded it. A delete that failed for another reason (an access control list, a read-only drive) is not scheduled. A delayed delete would not help.
- The item is inside the folder of the removed program. For `uninstall` with `/J` that is the install folder of the application, and only when the folder has strong trust as the folder of this application alone (a weak guess is not enough). For `junk remove --orphans` it is the orphan folder itself. A leftover outside that folder (for example in `%APPDATA%`) is not scheduled and is reported as `Failed`.
- The folder of the program is below Program Files or Program Files (x86) (also the folder of `%ProgramW6432%` and `Program Files (Arm)`, when the computer has them), and is not one of them. ProgramData, `%APPDATA%` and `%LOCALAPPDATA%` are not allowed: a user can write there and can replace a folder with a junction after the item was queued, and Windows would then delete the target of the junction at the restart. Only administrators can write below Program Files. It is not a drive root, a known folder of the user, or a system folder. The item is on a fixed local drive. No part of the path is a link, a junction or a short name.
- The item holds at most 4096 files and folders.
- The list of the restart stays small. When the new entries would take it above 262144 characters, the whole item is refused and nothing is queued.
- No program is installed in the folder of the program now.

Windows deletes only empty folders at the restart, and it runs the list in order. The tool queues every file first, then the folders from the deepest to the item. A link inside the item is queued as a link and its target is never read. If the list cannot be written part way, the entries that were added by this run are taken back and the item is `Failed`. An entry that is already in the list is not added a second time.

The result:

- The status of the item is `ScheduledForRestart`. It is never `Deleted`: nothing is deleted before the restart. `Note` says how many entries are in the list.
- The exit code is 3010 when nothing failed and at least one item is scheduled. A failed item gives 2 or 3 as before. In JSON, `Scheduled` counts the items and `RestartRequired` is true. The text summary adds `N scheduled for restart` and a line that says that a restart is needed.
- The tool never restarts the computer, and it does not ask for a restart.

`junk pending` lists what waits for the restart: the path, the operation (`Delete` or `Rename`), whether the path exists now, and whether BCU queued the delete (`QueuedByBcu`). The list is the list of the computer, so it also holds the operations of other programs. In JSON it is `Operations` with `Count`. After the restart, the scheduled items are gone. Windows removes the value when it is done.

### Cancel the queued deletes
`junk pending --remove <path>` removes the delete entries for the path and for everything below it. `junk pending --remove --all` removes the delete entries that BCU queued. BCU keeps the paths that it queued in `%ProgramData%\BCU-console\restart-queue.txt`, because the list of Windows does not say who wrote an entry. Both forms need administrator rights, and `--elevate` asks for them.

The file is trusted only when the folder and the file belong to SYSTEM or the administrators, and only administrators can write to the folder (BCU creates the folder with these rights). A user can create `%ProgramData%\BCU-console` before BCU does. For such a file, a file larger than 1 MB or a file that cannot be read, BCU ignores the record, prints one warning line to the error output, and treats no entry as queued by BCU. A delete is also taken back, and the item fails, when the record cannot be written after the entry was queued.

- Only entries of the kind delete are removed. A rename and every entry of another program stay as they are, with their flags and empty texts. A last text without a partner is kept.
- The value is read again before it is written. When another program changed it in between, the work starts again once. If it changes again, the command stops with exit code 13 (`UnexpectedError`) and changes nothing.
- A path that matches no delete exits with 1168 (`NoMatch`). `--all` with nothing to remove exits with 0. The path must be a full path. It must not hold a quote or a wildcard, and it must not be a drive root. Without `--remove`, a path or `--all` is an error (exit code 87).
- In JSON, `Removed` is the number of entries that were removed, and `Operations` lists them.

```
BCU-console junk remove --orphans --level=Good --restart-delete --yes
BCU-console junk pending --format=json
```

The Avalonia and Windows Forms windows do not offer the delete at restart yet.

## Helper programs
BCU-console reads some sources through small helper programs. They must be in the same folder as `BCU-console.exe`:

| File | Used for |
|---|---|
| `StoreAppHelper.exe` | Store apps, listing and removal |
| `SteamHelper.exe` | Steam games |
| `OculusHelper.exe` | Oculus apps |
| `EpicHelper.exe` | Removal of games of the Epic Games launcher |
| `ScriptHelper.exe` | Script based entries |
| `WinUpdateHelper.exe` | Windows updates |
| `UninstallerAutomatizer.exe` | Quiet automation of loud uninstallers |
| `UniversalUninstaller.exe` | Entries that are removed by deleting a folder |

A normal installation or the published folder holds all of them. Copy the whole folder, not only `BCU-console.exe`: it will not start without its libraries. If you copy the console without the helper programs, `list` and `export` still run, but they list fewer applications. A missing `ScriptHelper.exe`, `StoreAppHelper.exe`, `SteamHelper.exe` or `OculusHelper.exe` is a failed source: a warning is printed and the junk commands exit with 6. A missing `WinUpdateHelper.exe` silently removes the Windows updates. Without `UninstallerAutomatizer.exe` the quiet automation does not work, and without `UniversalUninstaller.exe` the entries that are removed by deleting a folder do not work.

For `junk remove` this is dangerous, because a missing source makes an installed application look uninstalled. The junk commands treat a missing helper as an incomplete scan and exit with 6 instead of removing anything.

`WingetHelper\WingetHelper.exe` (in the `WingetHelper` folder) is used when `winget` is named in `--sources` or `--winget` is given. If it is missing, that is a failed source and the winget data is not added.

## Changes from the old command line
The old command line is the one of version 6.3. Scripts that parse its output or its exit codes may need changes.

| Before | Now |
|---|---|
| Text output was UTF-16. Only a run with `--format` wrote UTF-8 without a byte order mark. | Output is UTF-8 without a byte order mark when standard output or standard error is redirected, or when `--format` is used. An interactive console keeps UTF-16. |
| The banner and the progress lines went to standard output, except in a run with `--format`. | They always go to standard error. Standard output holds results only. `--quiet` removes them. |
| Errors and the help text for an unknown command went to standard output. | Errors go to standard error as `Error: <text>`. With `--format=json` they are also a JSON document on standard output. |
| An unknown command printed the help and exited with 1. | It exits with 87. |
| A run finished with 0 even when uninstallers failed. A real run that matched nothing also returned 0. | Failures return 2 or 3. A selection that matches nothing returns 1168, also in a real run. A dry run that matches nothing returns 1168 (it returned 1). |
| Only 0, 1, 13, 87 and 1223 were used. | 0, 2, 3, 4, 5, 6, 13, 87, 740, 1168 and 1223 are used. See [Exit codes](#exit-codes). |
| `list /F=json` printed a bare JSON array. | It prints a document with the common fields, `Count` and `Applications`. The array is the value of `Applications`. |
| `export /F=json` printed nothing on standard output. | It writes the file as before and prints a result document with `File`, `FileFormat` and `Count`. The file still holds a bare array. |
| `uninstall` printed text only. | `uninstall /F=json` prints the matched applications, the result of each one and the leftovers. |
| There was no check for administrator rights. A command could fail late. | `uninstall` without `/N` checks first and exits with 740. |
| An uninstall needed a `.bcul` file. | `uninstall` also takes selection options. `list` takes them too. |
| The junk level was read with the .NET enumeration parser, so a number such as `9` was accepted. | Only the level names are accepted. |
| Every source except Windows updates was scanned. | The same is still the default. `--sources` limits it. |
| An error dialog from the library could block a script. | Library errors go to standard error. No command opens a dialog. |
| `uninstall` ran the uninstaller of a protected application when the selection matched it. | A protected application and an application with an invalid uninstaller are not run, unless `--include-protected` is given for the protected one. |
| Ctrl+C ended the program at once. Uninstallers that ran were left running without notice. | They get up to 60 seconds. The ones that still run are reported and not stopped. |
| `/J` removed the leftovers of every matched application. | Only an application whose uninstall is verified has its leftovers offered. |
