# Feature request decisions

This page records what this fork does with the feature requests that were put aside during the catch-up of the upstream backlog. Each request has one decision and one reason. The reasons are kept here, in this repository. Nothing is posted on the upstream repository.

## Method

- Scope: the 34 requests below. They are the feature requests of size M or L that were skipped as "out of scope for the catch-up", the requests that duplicate them, and the other feature requests of the same group. The ledger has 34 items, counting duplicates.
- Evidence: each request was checked against the code on `master`. A request that the code already meets is marked ALREADY DONE and names the command or file.
- Principles that decide a request:
  - Data safety. Nothing deletes user data without the install-location trust, the result-set guard and a confirmation (see `leftovers.md` and `console.md`).
  - Command line parity. A function of the window needs a command line form, and a new function starts on the command line when it can.
  - Minimal dependencies. A request that needs a new component, or a signed release channel, is not built.
  - Maintainability. A request that cannot be tested without a real machine is not built blind.
- Decisions:
  - ALREADY DONE: the code on `master` meets the request.
  - DO NOW: built in the pull request that added this page, with tests.
  - DEFERRED: the request is valid. It needs a real machine, a large design, or the new Avalonia window. The reason names what is missing.
  - WON'T-DO: the request conflicts with a principle above, or is outside what an uninstaller does.
- A DEFERRED request is not a refusal. It stays open until its reason is removed.
- Limit: the code was read and the tests were run. BCU and the installers were not started on a real machine for this page.

## Counts

| Decision | Requests |
|---|---|
| ALREADY DONE | 4 |
| DO NOW (built) | 6 |
| DEFERRED | 14 |
| WON'T-DO | 10 |
| Total | 34 |

## Decisions

| Item | Upstream issues | Decision | Reason | Evidence |
|---|---|---|---|---|
| Leftover scan without uninstall | 736 | ALREADY DONE | `junk scan --app-name` scans an application that is not installed. `junk scan --orphans` and `junk remove --orphans` find folders that no application owns. A general registry cleaner is not planned: with no application to compare with, a result cannot be verified. | `doc/console.md` (Junk commands), `source/BCU-console/JunkExecutor.cs` |
| Empty folder after the uninstall | 162 | ALREADY DONE | `junk scan --orphans` finds an empty folder in the program folders and marks it with the confidence record `IsEmptyFolder`. A scan before the uninstall (snapshot) is a different design and is not planned. | `source/UninstallTools/Junk/ProgramFilesOrphans.cs` |
| Duplicate application finder | 568 | ALREADY DONE | `list --duplicates` lists the products that are installed more than once. It never selects applications for `uninstall`. A filter in the window waits for the Avalonia list. | `source/BCU-console/Query.cs` (`DuplicateFinder`), `doc/console.md` (List output) |
| Context menu entries as leftovers | 890 | ALREADY DONE | `ShellVerbScanner` offers a verb only when every command of it starts a program inside the trusted install location. | `source/UninstallTools/Junk/Finders/Registry/ShellVerbScanner.cs` |
| Service detection and removal | 566 | DO NOW | The scan already assigns services, tasks, run keys and browser helpers to an application. The list now shows them (`StartupEntries`). The change is read only. Stopping a service before an uninstall is not added: a wrong stop can break the uninstaller. The leftover scan does not cover services: no leftover finder reads them, and the service key of Windows is a protected location. A service of an uninstalled application is not found as a leftover. | `source/UninstallTools/ApplicationEntrySerializer.cs`, `source/BulkCrapUninstallerTests/ConsoleStartupEntriesTests.cs` |
| Print the list | 931 | DO NOW | `list` already writes text and JSON. `list --format=csv` adds a table that a spreadsheet or an editor can print. The data is read only. | `source/BCU-console/Query.cs` (`ToCsv`), `source/BulkCrapUninstallerTests/ConsoleCsvTests.cs` |
| Print list in the window | 1074 | DO NOW | The data part is `list --format=csv`. A Print command in the window needs a new menu item and strings in all languages, and it waits for the Avalonia list. | same as 931 |
| Delete used files on restart | 129 | DO NOW (built) | Built for the command line. `junk remove --orphans --restart-delete` and `uninstall ... /J=<Level> --restart-delete` queue a leftover that is in use for the next restart. Only an item that passed every check is queued: the scan found it, the level and the confirmation are met, it is not protected, and it is inside the folder of the removed program. That folder must have strong trust, must be below Program Files or Program Files (x86), and must have no program installed in it when the item is queued. Files are queued first, folders last. The result is `ScheduledForRestart` with exit code 3010, never `Deleted`. The delete is permanent and by path at the next boot (no Recycle Bin). A program installed again in that folder before the restart is deleted too. `junk pending` lists the queue, and `junk pending --remove` cancels deletes. The tool never restarts the computer. Verified on a lab computer (2026-12-28): a locked file, a loaded library, a folder with locked files and a path of 343 characters with unicode and space names were queued; refusals were checked; after the restart exactly the 24 queued entries were gone, the files that were not queued were still there, and `junk pending` was empty. The delete of an installed-again program and `junk pending --remove` were verified with tests, not on the lab computer. Not built: a button in the Windows Forms or the Avalonia window, and a delete at restart for registry items. | `source/UninstallTools/Junk/RestartDelete.cs`, `source/BCU-console/JunkExecutor.cs`, `doc/console.md` (Delete at restart) |
| Registry classes and AppID | 138 | DEFERRED | `ComScanner` handles CLSID, TypeLib, ProgID, Interface and ShellEx of a server inside the install location. An AppID can be shared by several classes, and a wrong match removes the COM registration of a live program. It needs real registry data from a test machine. | `source/UninstallTools/Junk/Finders/Registry/ComScanner.cs` |
| Easy mode | 183 | DEFERRED | It is a second layout of the main window and of the uninstall wizard. It is an input to the Avalonia window design. | `doc/roadmap.md` |
| Font and color settings | 268 | DEFERRED | The color mode setting exists. A font family and size setting changes every fixed layout in every language. It waits for the Avalonia theme. | `source/BulkCrapUninstaller/Forms/AppColorMode.cs` |
| WSL size | 316 | DEFERRED | The size of a WSL distribution is its virtual disk, not the install folder. It needs a machine with WSL 1 and WSL 2 to see what the Store scan returns. | none yet |
| New columns, edit of entry data | 323 | DEFERRED | Update link and support link columns need new entry properties and an Avalonia list column. Editing the uninstall data of other programs is not planned: an installer can overwrite it and a repair can fail on a changed path. | `source/UninstallTools/ApplicationUninstallerEntry.cs` |
| Uninstall entry in the shortcut menu | 331, 372 | DO NOW (built) | Built. The console selects an application by install folder (`--folder`) or by program file (`--exe`), and a path that matches nothing or more than one application changes nothing (exit codes 1168 and 4). The installer has an optional task that registers the entry "Uninstall with BCU" for folders, for the empty space of a folder and for programs, for all users. The entry starts `BCU-console uninstall --elevate --pause`. The tool looks for the match first and asks for administrator rights only when something matches. The question "Do you want to continue?" is shown before anything is removed. Verified on a lab computer (2026-12-28): the installer registered the three entries and the uninstall of BCU removed them; the registered command lines were started in the signed-in session the way Explorer starts them, once with the answer No (nothing changed, exit code 1223) and once with Yes (the test program was uninstalled). Not verified: the entry in the Explorer menu was not looked at, and the C++ launcher was not part of the lab run (the files were published with `dotnet publish`). Not built: an entry for shortcut files (`.lnk`), for other file types, and the new Windows 11 menu (the entry is under "Show more options"). | `installer/BcuSetup.iss`, `source/BCU-console/Query.cs`, `doc/console.md` (Right-click menu) |
| GOG Galaxy | 418 | DEFERRED | GOG games register normal uninstall entries, and a custom games folder can be set. A dedicated source needs a machine with Galaxy to see what is missing. | none yet |
| Epic Games detection and uninstall | 912, 1033 | DEFERRED | There is no Epic source. A correct removal must also remove the launcher manifest, and the launcher has no uninstall command line. It needs a test machine with the launcher. | none yet |
| Hunter mode and desktop icons | 514 | DEFERRED | A shortcut dropped on the target dialog is resolved today. A permanent floating target is a new window for Avalonia. | `source/BulkCrapUninstaller/Controls/FileTargeter.cs` |
| Search bar on the home page | 532 | DEFERRED | The window has a search box (`filterEditor1`) in the settings sidebar. The setting `ToolbarsShowSettings` shows the sidebar, and the sidebar is hidden while advanced filtering is open. A search box that is always in the window needs a new layout, so it waits for Avalonia. | `source/BulkCrapUninstaller/Forms/Windows/MainWindow.cs` (`RefreshSidebarVisibility`), `MainWindow.Designer.cs` |
| Remember window and column sizes | 567 | DEFERRED | The main window size, position, state and list columns are saved. The leftover and details windows need new settings and a screen bounds check. It is window code, so it waits for Avalonia. | `source/BulkCrapUninstaller/Functions/Tools/SettingTools.cs` |
| Wrap long paths in the leftover window | 634 | DEFERRED | The list control has no good cell renderer for it. It is an input to the Avalonia leftover window. | none yet |
| Larger, more attractive icons | 685 | DEFERRED | The list control supports only details view or large icon view. It is an input to the Avalonia list. | none yet |
| Last used column | 941 | DEFERRED | Windows has no reliable source: last access time is off by default, and Prefetch and UserAssist are incomplete. It can only be an optional, estimated Avalonia column. | none yet |
| Remove plug-ins and extensions of browsers | 144, 186 | WON'T-DO | A browser profile and its sync service own the extensions. Deleting from outside breaks integrity checks and sync restores the item. Each application stores add-ons in its own format, so there is no common detection. Upstream issue 186 duplicates 144. | none |
| Inno Setup leftovers | 198 | WON'T-DO | The key `Software\Jordan Russell` does not match the publisher of the entry. A match by the company name inside the program files needs a read of every file, and a publisher key can serve several products. The low confidence is correct for it. | none |
| Font family and size option | 405 | WON'T-DO | It duplicates upstream issue 268 and has the same reason. | see 268 |
| Script for network in standby | 431 | WON'T-DO | It changes a power policy. It is not an uninstall function. | none |
| Batch create application shortcuts | 506 | WON'T-DO | It is a launcher function. BCU removes programs and does not manage how they start. | none |
| Read the applications of another account | 683 | WON'T-DO | The entries are in the registry hive of that account. BCU would have to load the hive of an account that is not signed in and write to it, which can damage the profile. Run BCU as the account that installed the application. | none |
| Context menu manager | 756 | WON'T-DO | A manager for all menu entries is a shell tweak tool. A wrong delete removes Windows menu items. The leftover part is done (upstream issue 890). | see 890 |
| In-application update | 1013 | WON'T-DO | It must download and start an installer with administrator rights. That needs signed releases and a verified download path, and this fork has no release. The update check opens the release page. | none |
| Windows 11 style | 1038 | WON'T-DO | It is a large custom-drawn change of the Windows Forms window that could not be checked. The Avalonia window is the planned path. | `doc/roadmap.md` |

## Built in this change

- `BCU-console list --format=csv` (upstream issues 931 and 1074). A text cell that starts with `=`, `+`, `-` or `@` gets a leading apostrophe, so that a spreadsheet does not run it as a formula.
- `StartupEntries` in the output of `list` (upstream issue 566).

Both read data and change nothing. The Avalonia window mirrors the list and its export. When the Avalonia branch reaches parity, its parity page needs an entry for the CSV export and for the startup items of an application.

## Built for the shortcut menu and the delete at restart

- `--folder` and `--exe` selectors, `--elevate` and `--pause`, and the installer task "Add Uninstall with BCU to the right-click menu" (upstream requests 331 and 372).
- `--restart-delete`, the status `ScheduledForRestart`, exit code 3010 and `junk pending` (upstream request 129).
