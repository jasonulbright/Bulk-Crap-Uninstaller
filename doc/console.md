# BCU-console

`BCU-console.exe` is the command line interface of Bulk Crap Uninstaller. It lists installed
applications, exports them, and uninstalls the applications that an uninstall list selects. It is
designed to run unattended from scripts and scheduled tasks.

This page describes the behaviour of the current version. `BCU-console help` prints the same
switches and exit codes.

## Commands

| Command | Purpose |
|---|---|
| `help`, `/?` | Show the help text. |
| `--version` | Print the program version only. |
| `list` | List installed applications (text table, or `--format=json` / `--format=xml`). |
| `export <file>` | Write all applications to a file (XML, or JSON with `--format=json`). |
| `uninstall <list.bcul>` | Uninstall the applications that match an uninstall list. |
| `uninstall <selection options>` | Uninstall the applications that the selection options match. |
| `junk scan <what>` | List leftover files and registry entries with the confidence of each. Reads only. |
| `junk remove <what>` | Delete leftovers at or above a confidence level. Needs `--level` and `--yes`. |

## Switches

Switches can be written with a slash or with two dashes, and are not case sensitive.

| Switch | Meaning |
|---|---|
| `/Q`, `--prefer-quiet` | Use quiet uninstallers where possible. In `list` and `export` it hides scan progress. |
| `/U`, `--unattended` | Do not ask for confirmation. |
| `/V`, `--verbose` | More detail in progress and warnings. |
| `/N`, `--dry-run` | Simulate: report what would be uninstalled (and, with `/J`, which junk would be removed). Nothing is changed. |
| `/J[=<level>]`, `--junk[=<level>]` | Remove leftover files and registry entries after the uninstall. Levels, not case sensitive: `VeryGood` (default), `Good`, `Questionable`, `Bad`, `Unknown`. Numbers are rejected. |
| `--quiet` | No banner and no progress. Results, warnings and errors are still written. This is not the same as `/Q`. |
| `/F=<format>`, `--format=<format>` | `json` or `xml`. With `json`, the result of every command is one JSON document on standard output. |

### Selection options

`list` and `uninstall` select applications with the options below. Every option that is given must
match. Write a value as `--name=text` or `--name text`.

| Option | Selects applications whose... |
|---|---|
| `--name <text>` | display name contains the text (not case sensitive). |
| `--publisher <text>` | publisher contains the text. |
| `--exact` | name and publisher equal the text instead of containing it. |
| `--regex <pattern>` | display name matches the regular expression. |
| `--guid <guid>` | registry key or bundle provider key equals the GUID (an MSI product code), with or without braces. |
| `--key <name-or-path>` | registry key name or full registry path equals the text. |
| `--source <kind>` | uninstaller kind equals `Msiexec`, `InnoSetup`, `Steam`, `Nsis`, `InstallShield`, `SdbInst`, `WindowsFeature`, `WindowsUpdate`, `StoreApp`, `SimpleDelete`, `Chocolatey`, `Oculus`, `PowerShell` or `Unknown`. |
| `--installed-after <date>`, `--installed-before <date>` | install date is on or after, or on or before, the date (`yyyy-MM-dd`). Applications without an install date never match. |

For `uninstall`, a selection that matches nothing exits with 1168. A selection that matches more than
one application changes nothing and exits with 4, and the matches are listed. Pass `--all` to select
all of them. Use `--dry-run` first: its result shows each selected application and the command line
that would run. An uninstall list (`.bcul`) is not limited in this way, because the list is the
explicit selection. A list file and selection options cannot be combined.

### List output

| Option | Meaning |
|---|---|
| `--fields <list>` | Comma separated fields instead of the default columns. Text output is tab separated with a header line, JSON output holds only these properties. Use the JSON property names (`DisplayName`, `DisplayVersion`, `Publisher`, `InstallDate`, `RegistryKeyName`, ...) or the short names `name`, `version`, `size`, `key`, `kind`. Not valid with `--format=xml`. |
| `--sort <keys>` | `name`, `version`, `publisher`, `installdate`, `size` or `kind`. Add `:desc` to reverse. Separate several keys with commas. Versions compare by their numbers (1.10 is after 1.9). |

### Scan sources

`--sources <list>` (for `list`, `export` and `uninstall`) scans only the named sources: `registry`,
`drives`, `predefined`, `steam`, `store`, `oculus`, `features`, `updates`, `chocolatey`, `scoop`.
`all` adds Windows updates to the default set, `default` is every source except updates. Without the
option the default set is used. A smaller set is faster and avoids helpers that need administrator
rights.

### Junk (leftovers)

Leftovers are files, folders and registry entries that an application leaves behind. Each item has a
confidence level (`VeryGood`, `Good`, `Questionable`, `Bad`, `Unknown`) that says how safe it is to
delete, and a list of reasons.

```
BCU-console junk scan <what> [--level=<level>]
BCU-console junk remove <what> --level=<level> (--yes | --dry-run) [--backup-dir <dir> | --no-backup]
```

`<what>` is exactly one of:

- selection options of installed applications (`--name`, `--guid`, ...), or an uninstall list file;
- `--app-name <name>` with optional `--app-publisher <text>` and `--app-location <path>`, for an
  application that is already uninstalled. The command refuses when an application with that name is
  still installed, because its files would then be live files;
- `--orphans`, for folders in the program folders that no installed application owns. This scan needs
  the complete list of installed applications, so it can not be combined with `--sources`. It is the
  least certain of the scans: review `junk scan --orphans` output before removing anything.

Safeguards:

- `junk remove` never deletes without `--yes`, and there is no default level. Use `--dry-run` to preview.
- `junk scan` and `junk remove --dry-run` work without elevation. `junk remove` needs an elevated
  process (exit 740 otherwise).
- With selection options, `junk remove` refuses a selection of more than one application (exit 4)
  unless `--all` is given.
- Registry items are exported to a backup folder before they are deleted (default: a time stamped
  folder under `%LOCALAPPDATA%\BCU-console\junk-backup`; change it with `--backup-dir`, or turn it
  off with `--no-backup`). An item whose backup fails is kept. Files and folders go to the Recycle Bin.
- Drive roots, Windows and system folders, known user folders and the program's own folder are never
  deleted. They are reported with the status `Protected`.
- No dialog appears if a deletion fails. The item is reported as `Failed`.

The same backup options apply to junk removal after an uninstall (`/J`). Items at or above the level
that is given to `/J` are deleted, as before.

The JSON result of the junk command has `Mode` (`scan` or `remove`), `DryRun`, `Level`, `Targets`,
`Found`, `Deleted`, `Failed`, `Protected`, `Cancelled`, `BackupDirectory` and `Items`. Each item has
`Application`, `Item`, `Type`, `Confidence`, `Score` (raw number, higher is safer), `Reasons`, `Status`
(`Found`, `WouldDelete`, `Deleted`, `Failed`, `Protected`) and `Error`. A removal that deleted some
items and failed on others exits with 2, if every attempted deletion failed 3.

An unknown switch, a switch with an invalid value, and a switch that does not take a value are
errors (exit code 87). They are not ignored.

## Output streams

- Standard output carries results only: the list, the uninstall results, the JSON document.
- Standard error carries the banner, progress, warnings and errors.
- Redirected output is UTF-8 without a byte order mark. An interactive console keeps UTF-16.

## Administrator rights

`help`, `--version`, `list`, `export`, `junk scan`, `junk remove --dry-run` and `uninstall` with `/N` run without elevation. Without
elevation some applications and details cannot be read. A note is printed, and the JSON field
`Elevated` is `false`. `uninstall` without `/N` and `junk remove` without `--dry-run` require an elevated
process and exit with code 740 otherwise.

Errors that the library handles and continues from (for example a helper that cannot start
without elevation) are written to standard error as `Warning:` lines. No dialog is shown.

## Confirmation and cancellation

Without `/U` the program asks for confirmation before uninstalling, and again before junk removal.
If standard input is redirected it cannot ask, so it stops with exit code 87. Use `/U` for
unattended runs, or `/N` for a preview.

Ctrl+C cancels. Waiting uninstallers are skipped, running ones are allowed to finish, junk removal
does not start, and the exit code is 1223. A second Ctrl+C exits immediately. Ctrl+C during the scan
or at a prompt exits at once, because nothing has been changed.

## Exit codes

| Code | Name | Meaning |
|---|---|---|
| 0 | Success | The operation completed. Every selected uninstaller completed. |
| 2 | SomeFailed | Some of the selected uninstallers or junk items failed. |
| 3 | AllFailed | All of the selected uninstallers failed. |
| 4 | AmbiguousMatch | The selection matched more than one application and `--all` was not given. |
| 13 | UnexpectedError | Unexpected error. |
| 87 | InvalidSyntax | Invalid command, option, option value or file. |
| 740 | NotElevated | The command needs administrator rights. |
| 1168 | NoMatch | No installed application matched the uninstall list or the selection. |
| 1223 | Cancelled | Cancelled by the user (answering no, or Ctrl+C). |

An application counts as failed unless its status is `Completed`. A skipped, protected or invalid
application is therefore a failure. Code 1 of earlier versions is no longer used.

## JSON output

With `--format=json` every command writes one JSON document to standard output, also on errors.
All documents start with the same fields:

| Field | Type | Meaning |
|---|---|---|
| `SchemaVersion` | number | 1. Changes only when a field is removed or changes meaning. New fields can be added. |
| `Command` | string | `list`, `export` or `uninstall`. |
| `Success` | boolean | True when `ExitCode` is 0. |
| `ExitCode` | number | The process exit code. |
| `ExitCodeName` | string | Name from the table above. |
| `Elevated` | boolean | False when the scan ran without administrator rights. |
| `Error` | string or null | Error message. |

`list` adds `Count` and `Applications` (one object per application, with the fields that earlier
versions wrote as a bare array). `export` adds `File`, `FileFormat` and `Count`. `uninstall` adds:

| Field | Meaning |
|---|---|
| `DryRun`, `Cancelled` | Flags. |
| `Matched` | Per selected application (also when a selection is refused as ambiguous): `DisplayName`, `DisplayVersion`, `Publisher`, `RegistryKeyName`, `UninstallerKind`, `Command` (the command line that runs, or would run). |
| `Results` | Per application: `DisplayName`, `Status` (`Completed`, `Failed`, `Skipped`, `Protected`, `Invalid`), `Error`. |
| `Junk` | Null unless `/J` was given. Otherwise `Level`, `Items`, `Deleted`, `Failed`. Each item has `Application`, `Item`, `Type`, `Confidence`, `Status` (`WouldDelete`, `Deleted`, `Failed`) and `Error`. |

## Examples

```bat
:: Is a program installed? (works without elevation)
BCU-console list --format=json --quiet > apps.json

:: Find applications of one publisher, newest install first
BCU-console list --publisher Contoso --sort installdate:desc --fields name,version,installdate

:: Preview an uninstall by name, then run it
BCU-console uninstall --name "Contoso Editor" --exact /N --format=json > preview.json
BCU-console uninstall --name "Contoso Editor" --exact /U

:: Preview an uninstall list
BCU-console uninstall cleanup.bcul /N --format=json > preview.json

:: Leftovers of an application that is already uninstalled: look first, then remove
BCU-console junk scan --app-name "Contoso Editor" --format=json > leftovers.json
BCU-console junk remove --app-name "Contoso Editor" --level=VeryGood --yes

:: Folders in the program folders that no installed application owns (review before removing)
BCU-console junk scan --orphans --level=Good

:: Unattended uninstall from an elevated scheduled task
BCU-console uninstall cleanup.bcul /U /Q
if %ERRORLEVEL% neq 0 echo uninstall problem: %ERRORLEVEL%
```
