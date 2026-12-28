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
  - DONE: built in a later pull request, with tests and a check on a real machine. The row says what is built and what is not.
  - DEFERRED: the request is valid. It needs a real machine, a large design, or the new Avalonia window. The reason names what is missing.
  - WON'T-DO: the request conflicts with a principle above, or is outside what an uninstaller does.
- A DEFERRED request is not a refusal. It stays open until its reason is removed.
- Limit: the code was read and the tests were run. BCU and the installers were not started on a real machine for this page, except for request 138, which was tested on a Windows 11 client.

## Counts

| Decision | Requests |
|---|---|
| ALREADY DONE | 4 |
| DO NOW (built) | 4 |
| DONE | 3 |
| DEFERRED | 13 |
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
| Delete used files on restart | 129 | DEFERRED | No code uses `MoveFileEx` or the pending rename list. A delayed delete runs at boot, after the confirmation and outside the guards, so it needs a design in which only items that passed the guards are queued. The effect shows only after a restart, so it needs a test machine. | `source/` has no `MoveFileEx` call |
| Registry classes and AppID | 138 | DO NOW | DONE. `ComAppIdScanner` finds the leftover AppID keys of an application that is gone: `AppID\{GUID}` and `AppID\program.exe`, in the machine and the user hive. Built: a GUID key is a leftover only when every class that names it (`CLSID\{...}\AppID`, in all four classes keys) has all its servers (LocalServer32, LocalServer, InprocServer32, InprocServer) inside the install location, or no class names it and its `DllSurrogate`, `LocalService` (the file of the service), `ServiceParameters` or `RunAs` points into the install location. A class with no server, a server that is not a full path (for example `mscoree.dll`), a server in a Windows folder, a server signed by Microsoft, a surrogate or service of another program, or a key of another program or of another name (a library, for example) that names the AppID keeps the AppID. A class value without braces counts as the same AppID. A key named after a program is a leftover only when a server in the install location starts a program with that file name and no server elsewhere does. Such a key that is not tied to a leftover AppID is Questionable, all others are Good. Applications of the publisher Microsoft, and locations that hold or sit inside another installed application, are not searched. If a part of the registry cannot be read, no AppID key is offered and every key is kept at deletion. An application that is still installed keeps its keys. The key is checked again when it is deleted, and a key that cannot be found in the new read is kept. The AppID key of the 32-bit view of the machine hive is a link to the 64-bit key on Windows 7 and later. The AppID keys of every classes key are read, and a name is offered once for each hive. `junk remove` is unchanged: only `--orphans`, and AppID keys leave through `uninstall /J` for a verified uninstall. Tested on a Windows 11 client with synthetic COM registrations of 12 test applications, and with Chrome, Firefox and Notepad++. Not built: the CLSID keys of a LocalServer32 server (`ComScanner` still reads InprocServer32 only), the keys of other user profiles, an AppID of a service-hosted class whose service is gone and whose class has no server, and the AppID of a .NET class (`mscoree.dll`). | `source/UninstallTools/Junk/Finders/Registry/ComAppIdScanner.cs`, `ComAppIdRules.cs`, `source/BulkCrapUninstallerTests/Junk/ComAppIdRulesTests.cs`, `ComAppIdRegistryTests.cs` |
| Easy mode | 183 | DEFERRED | It is a second layout of the main window and of the uninstall wizard. It is an input to the Avalonia window design. | `doc/roadmap.md` |
| Font and color settings | 268 | DEFERRED | The color mode setting exists. A font family and size setting changes every fixed layout in every language. It waits for the Avalonia theme. | `source/BulkCrapUninstaller/Forms/AppColorMode.cs` |
| WSL size | 316 | DEFERRED | The size of a WSL distribution is its virtual disk, not the install folder. It needs a machine with WSL 1 and WSL 2 to see what the Store scan returns. | none yet |
| New columns, edit of entry data | 323 | DEFERRED | Update link and support link columns need new entry properties and an Avalonia list column. Editing the uninstall data of other programs is not planned: an installer can overwrite it and a repair can fail on a changed path. | `source/UninstallTools/ApplicationUninstallerEntry.cs` |
| Uninstall entry in the shortcut menu | 331, 372 | DEFERRED | It needs a shell verb that the installer registers and a selector by install folder in the console. The installer was never run on a test machine, and a shell verb can only be checked on one. | `installer/`, `doc/console.md` (no path selector) |
| GOG Galaxy | 418 | DONE | Checked on a computer with GOG Galaxy 2.1.13 and one installed game. A game registers a normal Inno Setup uninstall key (`<product id>_is1`), a key below `GOG.com\Games`, and the file `goggame-<product id>.info` in its folder. The registry source already listed its name, publisher, version, size field, uninstall command and quiet command. One value was wrong: the registered size was 2153 KB for a folder of 1,295,544 KB. The list now shows the size of the folder for a folder with a `goggame-<id>.info` file when it is larger than the registered size. The quiet uninstall through `BCU-console uninstall /Q /U` removed the game folder contents, the uninstall key and the `GOG.com\Games` key, and left the Galaxy program files unchanged. Empty folders of the game stay (see `doc/console.md`, GOG Galaxy). Not built: a source of its own, because the registry source lists the games correctly, and a change of the Galaxy database, because the running program owns it. The library of Galaxy after the removal was not checked, because Galaxy was not opened. | `source/UninstallTools/Factory/InfoAdders/GogGameSizeAdder.cs`, `source/BulkCrapUninstallerTests/EpicGames/EpicGamesTests.cs`, `doc/console.md` (GOG Galaxy) |
| Epic Games detection and uninstall | 912, 1033 | DONE | New source `epic` and uninstaller type `EpicGames`. It lists the games of the launcher and removes them with `EpicHelper.exe`: the helper deletes the folder and then the record, and it refuses for every case that the request names (see `doc/console.md`, Games of the Epic Games launcher). Checked on a computer with Epic Games Launcher 0.139.0 and one installed game. This launcher does not write `.item` files. It writes `installations.jsonl` and adds the uninstall key `EpicGames-<artifact id>`, whose command opens the launcher and has no quiet form. BCU replaces that command for a game that the launcher records. The quiet uninstall through `BCU-console uninstall /Q /U /J=Good` removed the folder, the line of the game in `installations.jsonl`, its manifest summary and its uninstall key, and left the launcher program files and the other launcher data unchanged. Not built or not checked: a setting for this source in the Windows Forms window (the source is always on there, `--sources` turns it off in the console); the reader of the older `.item` files was written from the field names and tests with a constructed file, because no computer that was used had that launcher; what the launcher library shows after the removal (the launcher was running and was not opened, and it can keep the game in memory and write its list again when it closes); the entry for the game in `cache\disk-size-cache.json`, which stays. | `source/UninstallTools/Factory/EpicGamesFactory.cs`, `source/UninstallTools/Factory/EpicGamesReader.cs`, `source/UninstallTools/Uninstaller/EpicGamesRemoval.cs`, `source/EpicHelper/Program.cs`, `source/BulkCrapUninstallerTests/EpicGames/EpicGamesTests.cs` |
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

## Built in a later change

- GOG Galaxy (upstream request 418): the list shows the real size of a game folder that GOG Galaxy made.
- Epic Games (upstream requests 912 and 1033): the source `epic`, the uninstaller type `EpicGames`, `EpicHelper.exe`, and the replacement of the launcher command of the uninstall key. The help, `doc/console.md`, the CI build of the helper programs and the test list of helper programs name `EpicHelper.exe`.

The Avalonia window needs an entry for the source `epic` on its settings page when it reaches parity.

## Built in this change

- `BCU-console list --format=csv` (upstream issues 931 and 1074). A text cell that starts with `=`, `+`, `-` or `@` gets a leading apostrophe, so that a spreadsheet does not run it as a formula.
- `StartupEntries` in the output of `list` (upstream issue 566).

Both read data and change nothing. The Avalonia window mirrors the list and its export. When the Avalonia branch reaches parity, its parity page needs an entry for the CSV export and for the startup items of an application.
