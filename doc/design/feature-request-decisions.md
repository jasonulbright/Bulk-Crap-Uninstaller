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
  - DONE IN AVALONIA: a request that was DEFERRED because it needed the Avalonia window. The Avalonia window meets it. The row names what existed and what was added. The Windows Forms window is not changed.
  - DEFERRED: the request is valid. It needs a real machine, a large design, or the new Avalonia window. The reason names what is missing.
  - WON'T-DO: the request conflicts with a principle above, or is outside what an uninstaller does.
- A DEFERRED request is not a refusal. It stays open until its reason is removed.
- Limit: the code was read and the tests were run. BCU and the installers were not started on a real machine for this page.

## Counts

| Decision | Requests |
|---|---|
| ALREADY DONE | 4 |
| DO NOW (built) | 3 |
| DONE IN AVALONIA | 3 |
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
| Delete used files on restart | 129 | DEFERRED | No code uses `MoveFileEx` or the pending rename list. A delayed delete runs at boot, after the confirmation and outside the guards, so it needs a design in which only items that passed the guards are queued. The effect shows only after a restart, so it needs a test machine. | `source/` has no `MoveFileEx` call |
| Registry classes and AppID | 138 | DEFERRED | `ComScanner` handles CLSID, TypeLib, ProgID, Interface and ShellEx of a server inside the install location. An AppID can be shared by several classes, and a wrong match removes the COM registration of a live program. It needs real registry data from a test machine. | `source/UninstallTools/Junk/Finders/Registry/ComScanner.cs` |
| Easy mode | 183 | DEFERRED | It is a second layout of the main window and of the uninstall wizard. It is an input to the Avalonia window design. | `doc/roadmap.md` |
| Font and color settings | 268 | DEFERRED | The color mode setting exists. A font family and size setting changes every fixed layout in every language. It waits for the Avalonia theme. | `source/BulkCrapUninstaller/Forms/AppColorMode.cs` |
| WSL size | 316 | DEFERRED | The size of a WSL distribution is its virtual disk, not the install folder. It needs a machine with WSL 1 and WSL 2 to see what the Store scan returns. | none yet |
| New columns, edit of entry data | 323 | DEFERRED | Update link and support link columns need new entry properties and an Avalonia list column. Editing the uninstall data of other programs is not planned: an installer can overwrite it and a repair can fail on a changed path. | `source/UninstallTools/ApplicationUninstallerEntry.cs` |
| Uninstall entry in the shortcut menu | 331, 372 | DEFERRED | It needs a shell verb that the installer registers and a selector by install folder in the console. The installer was never run on a test machine, and a shell verb can only be checked on one. | `installer/`, `doc/console.md` (no path selector) |
| GOG Galaxy | 418 | DEFERRED | GOG games register normal uninstall entries, and a custom games folder can be set. A dedicated source needs a machine with Galaxy to see what is missing. | none yet |
| Epic Games detection and uninstall | 912, 1033 | DEFERRED | There is no Epic source. A correct removal must also remove the launcher manifest, and the launcher has no uninstall command line. It needs a test machine with the launcher. | none yet |
| Hunter mode and desktop icons | 514 | DEFERRED | A shortcut dropped on the target dialog is resolved today. A permanent floating target is a new window for Avalonia. | `source/BulkCrapUninstaller/Controls/FileTargeter.cs` |
| Search bar on the home page | 532 | DONE IN AVALONIA | Existed before this change: the search box (`SearchBox`) is in the title bar of the Avalonia window, outside the settings pane. Hiding the settings pane, the command bar or the status bar does not hide it, and advanced filtering does not hide it (the search text still applies). Changed: the key Ctrl+F gives the focus to the search box from each place of the window and selects its text. It does nothing while a dialog or the uninstall flow is open. No layout change and no new string. The Windows Forms window keeps the box in its sidebar. | `source/BCU.Avalonia/Views/MainWindow.axaml` (`SearchBox`), `MainWindow.axaml.cs` (`AddListKeys`, `FocusSearch`), `SearchShortcutHeadlessTests.cs` |
| Remember window and column sizes | 567 | DONE IN AVALONIA | Existed before this change: the size and the maximized state of the main window, and the shown columns of the list with their order and widths (the columns dialog), in `settings.json`. Added: the position of the window (`WindowLeft`, `WindowTop`, device pixels, saved when the window closes while it is not maximized or minimized). At start `WindowPlacement` checks the saved values against the screens: a place that is off every screen (the top edge and 96 x 48 pixels of the window must be on a working area), or a size larger than the working area of that screen, gives the default size, centred. A size below the minimum (1040 x 560) is raised to it. The old file without a position keeps all other settings, and a damaged position value is dropped and keeps the other settings. The leftover, details and other dialogs have no size to keep: in the Avalonia window they are layers over the main window or panes of fixed design width, they are not windows, and they follow the size of the main window. No setting was added for them. | `source/BCU.Avalonia/Views/WindowPlacement.cs`, `MainWindow.axaml.cs` (`ApplyWindowState`, `SaveWindowState`), `Models/AppSettings.cs`, `WindowMemoryTests.cs` |
| Wrap long paths in the leftover window | 634 | DONE IN AVALONIA | Existed before this change: the path of a leftover item wrapped (`TextWrapping="Wrap"`) and the row grew with it. Changed: the shown path has a break opportunity after each separator (`PathText.Breakable`, a zero width space), so a line breaks between folders and not inside a name, and a part of 24 characters or more with no separator breaks inside. The same holds for the paths in the results of the removal. The full path is the tooltip and the accessible name of the text, and the check box of the row still has the full path in its name. The row keeps the minimum height of `DESIGN.md` (`RowHeight`, 40 at the Standard density) and grows only as far as its text needs. Tested in all 23 languages at the display scales 1 and 2 (with the real font where `BCU_DESIGN_SHOTS` is set). | `source/BCU.Avalonia/ViewModels/PathText.cs`, `UninstallFlowRows.cs` (`PathDisplay`), `MainWindow.axaml`, `LeftoverPathWrapHeadlessTests.cs` |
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
