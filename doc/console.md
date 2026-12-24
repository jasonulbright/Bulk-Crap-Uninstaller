# BCU-console

`BCU-console.exe` is the command line tool of Bulk Crap Uninstaller. It lists installed applications, exports them, and uninstalls them. It is made for scripts, scheduled tasks and remote sessions.

This guide matches the code on `master`. Two commands, `junk scan` and `junk remove`, are in pull request #43 and are marked **in review** below. They are not in a release yet. If a command here is missing from `BCU-console help`, it is one of those.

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
- [Junk commands (in review)](#junk-commands-in-review)
- [Helper programs](#helper-programs)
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
| `help`, `/?` | Prints the help text. With no arguments the tool also prints help. |
| `--version` | Prints the program version, for example `6.3.0.0`. |
| `list` | Prints installed applications. Accepts selection options, `--fields`, `--sort`, `--sources`. |
| `export <file>` | Writes the installed applications to a file. XML by default, JSON with `/F=json`. |
| `uninstall <list file>` | Uninstalls the applications that a `.bcul` uninstall list matches. |
| `uninstall <selection options>` | Uninstalls the applications that the selection options match. |
| `junk scan`, `junk remove` | Find and remove leftovers. **In review (#43).** |

An uninstall list (`.bcul`) is created in the BCU window under Advanced filtering. A command line uses either a list file or selection options, not both.

A word that is not a command exits with 87.

## Selecting applications
`list` and `uninstall` accept the same options. Every option that is given must match. A value is written `--name=text` or `--name text`. Put a value that contains spaces in quotes.

| Option | Meaning |
|---|---|
| `--name <text>` | The display name contains the text. Case is ignored. |
| `--publisher <text>` | The publisher contains the text. |
| `--exact` | `--name` and `--publisher` must equal the text instead of containing it. |
| `--regex <pattern>` | The display name matches the regular expression. Case is ignored. A pattern that takes more than 2 seconds on one name does not match that name. |
| `--guid <guid>` | The registry key name or the bundle provider key equals the GUID (an MSI product code). |
| `--key <name-or-path>` | The registry key name or the registry path equals the text. |
| `--source <kind>` | The kind of uninstaller: `Msiexec`, `InnoSetup`, `Steam`, `Nsis`, `InstallShield`, `SdbInst`, `WindowsFeature`, `WindowsUpdate`, `StoreApp`, `SimpleDelete`, `Chocolatey`, `Oculus`, `PowerShell`, `Winget`, `Unknown`. The help text does not name `Winget`, but the option accepts it. |
| `--installed-after <date>`, `--installed-before <date>` | Install date, `yyyy-MM-dd`, inclusive. An application with no install date never matches. |
| `--all` | `uninstall` only. Allows a selection of more than one application. |

For `uninstall`:

- A selection that matches nothing exits with 1168.
- A selection that matches more than one application changes nothing and exits with 4. The message and the JSON result list the matches. Narrow the selection with `--exact`, `--guid` or `--key`, or pass `--all`.
- A list file selects as many applications as it matches. `--all` is not needed.

`list` with no selection option prints every application.

### List output
- `--fields <list>`: comma separated fields instead of the default columns. Text output is tab separated. JSON output holds only those properties. Use the JSON property names (`DisplayName`, `DisplayVersion`, `Publisher`, `InstallDate`, `RegistryKeyName` and so on) or the short names `name`, `version`, `size`, `key`, `kind`. Not valid with `--format=xml`.
- `--sort <keys>`: `name`, `version`, `publisher`, `installdate`, `size` or `kind`. Add `:desc` to reverse. Separate several keys with commas, for example `--sort publisher,installdate:desc`.

## Scan sources
`--sources <list>` limits which scanners run. It is valid for `list`, `export` and `uninstall`.

Names: `registry`, `drives`, `predefined`, `steam`, `store`, `oculus`, `features`, `updates`, `chocolatey`, `scoop`.

- `default` is every source except `updates`. It is used when `--sources` is not given.
- `all` is the default set plus Windows updates.
- A list such as `registry,steam` scans exactly those sources.

The console does not scan winget. The winget scan is a setting of the BCU window, see [package-managers.md](package-managers.md).

## Switches
| Switch | Long form | Meaning |
|---|---|---|
| `/Q` | `--prefer-quiet` | Use quiet uninstallers wherever possible. By default only loud ones run. With `list` and `export` it hides the scan progress. |
| `/U` | `--unattended` | Do not ask for confirmation. Without `/U` the tool asks, and it refuses to run when standard input is redirected. |
| `/J[=<Level>]` | `--junk` | Remove leftovers after the uninstall. See below. |
| `/V` | `--verbose` | Show more detail, and full error text. |
| `/N` | `--dry-run` | Preview only. See [Dry run](#dry-run). |
| | `--quiet` | No banner and no progress messages. Results, warnings and errors are still written. This is not the same as `/Q`. |
| `/F=<Format>` | `--format=<Format>` | `json` or `xml`. The default is a text table for `list` and an XML file for `export`. |

`/U` removes the safety question. Test with `/N` first, and keep uninstall lists and selections as narrow as possible.

### Leftovers after an uninstall (/J)
`/J=<Level>` removes leftover files and registry entries of the applications that were uninstalled. The level is the lowest confidence that is removed: `VeryGood`, `Good`, `Questionable`, `Bad`, `Unknown`. The names are not case sensitive. Numbers are rejected. `/J` alone means `VeryGood`.

Use `VeryGood` or `Good` unless you checked the result with `/N`. A lower level removes items that BCU is not sure about. How confidence is decided is described in [leftovers.md](leftovers.md).

## Dry run
`/N` or `--dry-run` runs the whole command in simulation. It scans, selects and prints which applications would be uninstalled and the command each one would run. With `/J` it also lists the leftovers that would be removed. Nothing is uninstalled and nothing is deleted. It needs no administrator rights.

Notes:

- The applications are still installed during a dry run. The leftovers it finds can differ from the leftovers found after a real uninstall.
- In JSON the result has `"DryRun": true`. The status of a leftover item is `WouldDelete` instead of `Deleted`.
- Without elevation some applications and details cannot be read, so a dry run can list fewer applications than a real run.

## Output
- Results are written to standard output.
- The banner, progress, warnings and errors are written to standard error. `--quiet` removes the banner and the progress.
- `help` and `--version` are results. They go to standard output.
- When output is redirected, or when `--format` is used, text is UTF-8 without a byte order mark. An interactive console keeps UTF-16.
- With `/F=json` standard output holds one JSON document and nothing else. This is also true for errors, so a script can always parse standard output.
- Library errors do not open a dialog. They are written to standard error. One exception on `master`: `/J` deletes files through a call that can show a Windows error dialog. In review (#43): no dialogs.
- Ctrl+C cancels. Uninstallers that wait are skipped. Uninstallers that run are allowed to finish. A second Ctrl+C exits at once with 1223. During a scan or a question the tool stops at once, because nothing has changed yet.

## JSON output
Every JSON document is written with indentation. Property names are as shown here. Enumerations are written as text.

Common fields:

| Field | Meaning |
|---|---|
| `SchemaVersion` | `1`. It changes only when a field is removed or changes meaning. New fields can be added without a change. |
| `Command` | `list`, `export` or `uninstall` (and `junk` when it is released). |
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
| `Matched` | The selected applications: `DisplayName`, `DisplayVersion`, `Publisher`, `RegistryKeyName`, `UninstallerKind`, `Command`. |
| `Results` | One item for each application that ran: `DisplayName`, `Status`, `Error`. Status is the name of the uninstall status, for example `Completed`, `Failed`, `Skipped`, `Protected`, `Invalid`. |
| `Junk` | Null without `/J`. Otherwise `Level`, `Items`, `Deleted`, `Failed`. Each item has `Application`, `Item`, `Type`, `Confidence`, `Status` (`WouldDelete`, `Deleted` or `Failed`) and `Error`. In review (#43): the statuses `Found` and `Protected`, and the fields `Score` and `Reasons`, are added. |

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
| 3 | AllFailed | Every selected uninstaller failed. |
| 4 | AmbiguousMatch | The selection matched more than one application and `--all` was not given. Nothing changed. |
| 13 | UnexpectedError | Unexpected error. |
| 87 | InvalidSyntax | Invalid command, option, option value or file. Earlier versions used 1. |
| 740 | NotElevated | The command needs administrator rights and the tool did not start elevated. |
| 1168 | NoMatch | No installed application matched the list or the selection. |
| 1223 | Cancelled | The user cancelled, by answering no or with Ctrl+C. |

Only an application that ended as `Completed` counts as a success. A skipped, protected or invalid application counts as failed.

The junk commands (in review) add codes 5 and 6, see [Junk commands](#junk-commands-in-review).

## Administrator rights
The program does not ask for elevation when it starts. Each command checks what it needs.

| Without elevation | Needs elevation |
|---|---|
| `help`, `--version`, `list`, `export`, `uninstall` with `/N` | `uninstall` without `/N` |

A command that needs elevation and does not have it exits with 740 before it scans. Without elevation, some applications and details cannot be read. The tool prints a note, and the JSON field `Elevated` is `false`.

Store apps of other users are listed only when the tool is elevated. The console removes a Store app for the current user only. To remove it for all users, use the BCU window, see [package-managers.md](package-managers.md).

## Junk commands (in review)
> **In review.** `junk scan` and `junk remove` are in pull request #43. The text below is taken from that branch. It can change before it is merged.

```
BCU-console junk scan <what> [--level=<Level>]
BCU-console junk remove <what> --level=<Level> (--yes | --dry-run)
```

`<what>` is exactly one of:

| Choice | Meaning |
|---|---|
| Selection options | Applications that are installed now. `junk scan` only. |
| A `.bcul` list file | The same. `junk scan` only. |
| `--app-name <name> [--app-publisher <text>]` | An application that is **not** installed. `junk scan` also accepts `--app-location <path>`, the folder that the application was in. |
| `--orphans` | Folders in the program folders that no installed application owns. |

### junk scan
It only reads. It lists the leftover files and registry entries with their confidence, score and reasons. Without `--level` every item is listed. For `--orphans` the scan lists `Good` and above. Items that `junk remove` would refuse are listed with the status `Protected`.

### junk remove
It deletes leftovers. These rules apply:

- **`--yes` or `--dry-run` is required.** Nothing is deleted without `--yes`.
- **`--level` is required.** There is no default. Run `junk scan` first to see the confidence of each item.
- **It never works on installed applications.** It refuses a selection of installed applications, a list file and `--app-location`. It refuses `--app-name` when an installed application has the same or a similar name, publisher or install folder name. The refusal exits with 87. To remove the leftovers of an installed application, uninstall it with `/J=<Level>`.
- `--orphans` needs `--level=Good` or `--level=VeryGood`.
- **Registry items are backed up first**, to a folder given with `--backup-dir <dir>`. The default is a time stamped folder under `%LOCALAPPDATA%\BCU-console\junk-backup`. `--no-backup` turns the backup off. An item that cannot be backed up is kept and reported as `Failed`. A value that is not text cannot be exported, so it is kept unless `--no-backup` is given.
- **Files and folders go to the Recycle Bin.** An item that does not fit into the Recycle Bin of its drive, or whose drive has no bin, is not deleted and is reported as `Failed`.
- `--sources` is not valid. The leftover scan needs the complete list of installed applications.

### Protected locations
An item is reported as `Protected` and is never deleted when one of these is true:

- A file or folder is not below Program Files, Program Files (x86), ProgramData, `%APPDATA%` or `%LOCALAPPDATA%`, or it is one of those folders. This covers drive roots, the Windows folder, and every folder of a user profile outside AppData (Desktop, Documents, Downloads, OneDrive, `.ssh`, `.aws` and so on).
- It is a folder that many applications share (Temp, Programs, Packages, Common Files), the profile folder of a browser, or a folder of Windows or of a shared Microsoft component.
- It is inside the folder of an installed application, its uninstaller folder or its uninstall key, or a scan found it for an installed application.
- A folder, file, key or value name in it could name an installed application, its publisher or its install folder. Names are compared without case, spacing, punctuation, and version, architecture, edition or company words, and by their first word. For a registry key this includes the names of all its values and subkeys, and their text data. A key that is too large to read is kept.
- It is the data folder of an installed Store package, or the installed Store packages are not known.

### Leftovers with /J
`uninstall ... /J=<Level>` on `master` looks for leftovers of every matched application, including ones that failed. In review (#43): only applications whose status is `Completed` have their leftovers removed, with the protections and the backup described above.

### Extra exit codes
| Code | Name | Meaning |
|---|---|---|
| 5 | NothingRemoved | `junk remove` found items but every one is protected, so nothing was removed. |
| 6 | IncompleteScan | A source of installed applications could not be read (it threw an error, or its helper program is missing, failed or timed out). The list of installed applications is incomplete. `junk remove`, also with `--dry-run`, stops before it looks for leftovers. `uninstall` with `/J` skips the leftover cleanup. Without elevation some sources cannot be read at all, so this code can mean that `junk remove --dry-run` needs an elevated prompt. |

When items fail and some were deleted, the exit code is 2. When all fail it is 3.

### Junk administrator rights
`junk scan` and `junk remove --dry-run` work without elevation. `junk remove` without `--dry-run` needs an elevated prompt and exits with 740 otherwise.

The JSON result of `junk` has `Mode` (`scan` or `remove`), `DryRun`, `Level`, `Targets`, `Items`, `Found`, `Deleted`, `Failed`, `Protected`, `Cancelled` and `BackupDirectory`. The status of an item is `Found`, `WouldDelete`, `Deleted`, `Failed` or `Protected`.

## Helper programs
BCU-console reads some sources through small helper programs. They must be in the same folder as `BCU-console.exe`:

| File | Used for |
|---|---|
| `StoreAppHelper.exe` | Store apps, listing and removal |
| `SteamHelper.exe` | Steam games |
| `OculusHelper.exe` | Oculus apps |
| `ScriptHelper.exe` | Script based entries |
| `WinUpdateHelper.exe` | Windows updates |
| `UninstallerAutomatizer.exe` | Quiet automation of loud uninstallers |
| `UniversalUninstaller.exe` | Entries that are removed by deleting a folder |

A normal installation or the published folder holds all of them. Copy the whole folder, not only `BCU-console.exe`: it will not start without its libraries. If you copy the console without the helper programs, the scan does not fail. It lists fewer applications, because each missing helper silently removes its source.

For `junk remove` this is dangerous, because a missing source makes an installed application look uninstalled. The junk commands (in review) treat a missing helper as an incomplete scan and exit with 6 instead of removing anything.

`WingetHelper\WingetHelper.exe` is used only by the BCU window.

## Changes from the old command line
The old command line is the one of version 6.3. Scripts that parse its output or its exit codes may need changes.

| Before | Now |
|---|---|
| Text output was UTF-16. Only a run with `--format` wrote UTF-8 without a byte order mark. | Output is UTF-8 without a byte order mark when standard output or standard error is redirected, or when `--format` is used. An interactive console keeps UTF-16. |
| The banner and the progress lines went to standard output, except in a run with `--format`. | They always go to standard error. Standard output holds results only. `--quiet` removes them. |
| Errors and the help text for an unknown command went to standard output. | Errors go to standard error as `Error: <text>`. With `--format=json` they are also a JSON document on standard output. |
| An unknown command printed the help and exited with 1. | It exits with 87. |
| A run finished with 0 even when uninstallers failed. A real run that matched nothing also returned 0. | Failures return 2 or 3. A selection that matches nothing returns 1168, also in a real run. A dry run that matches nothing returns 1168 (it returned 1). |
| Only 0, 1, 13, 87 and 1223 were used. | 0, 2, 3, 4, 13, 87, 740, 1168 and 1223 are used. See [Exit codes](#exit-codes). |
| `list /F=json` printed a bare JSON array. | It prints a document with the common fields, `Count` and `Applications`. The array is the value of `Applications`. |
| `export /F=json` printed nothing on standard output. | It writes the file as before and prints a result document with `File`, `FileFormat` and `Count`. The file still holds a bare array. |
| `uninstall` printed text only. | `uninstall /F=json` prints the matched applications, the result of each one and the leftovers. |
| There was no check for administrator rights. A command could fail late. | `uninstall` without `/N` checks first and exits with 740. |
| An uninstall needed a `.bcul` file. | `uninstall` also takes selection options. `list` takes them too. |
| The junk level was read with the .NET enumeration parser, so a number such as `9` was accepted. | Only the level names are accepted. |
| Every source except Windows updates was scanned. | The same is still the default. `--sources` limits it. |
| An error dialog from the library could block a script. | Library errors go to standard error. `/J` can still show a Windows error dialog when a file cannot be deleted. In review (#43): no dialogs. |
