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

An unknown switch, a switch with an invalid value, and a switch that does not take a value are
errors (exit code 87). They are not ignored.

## Output streams

- Standard output carries results only: the list, the uninstall results, the JSON document.
- Standard error carries the banner, progress, warnings and errors.
- Redirected output is UTF-8 without a byte order mark. An interactive console keeps UTF-16.

## Administrator rights

`help`, `--version`, `list`, `export` and `uninstall` with `/N` run without elevation. Without
elevation some applications and details cannot be read. A note is printed, and the JSON field
`Elevated` is `false`. `uninstall` without `/N`, including junk removal, requires an elevated
process and exits with code 740 otherwise.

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
| 13 | UnexpectedError | Unexpected error. |
| 87 | InvalidSyntax | Invalid command, option, option value or file. |
| 740 | NotElevated | The command needs administrator rights. |
| 1168 | NoMatch | No installed application matched the uninstall list. |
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
| `Matched` | Per application: `DisplayName`, `DisplayVersion`, `Publisher`, `RegistryKeyName`, `UninstallerKind`, `Command` (the command line that runs, or would run). |
| `Results` | Per application: `DisplayName`, `Status` (`Completed`, `Failed`, `Skipped`, `Protected`, `Invalid`), `Error`. |
| `Junk` | Null unless `/J` was given. Otherwise `Level`, `Items`, `Deleted`, `Failed`. Each item has `Application`, `Item`, `Type`, `Confidence`, `Status` (`WouldDelete`, `Deleted`, `Failed`) and `Error`. |

## Examples

```bat
:: Is a program installed? (works without elevation)
BCU-console list --format=json --quiet > apps.json

:: Preview an uninstall
BCU-console uninstall cleanup.bcul /N --format=json > preview.json

:: Unattended uninstall from an elevated scheduled task
BCU-console uninstall cleanup.bcul /U /Q
if %ERRORLEVEL% neq 0 echo uninstall problem: %ERRORLEVEL%
```
