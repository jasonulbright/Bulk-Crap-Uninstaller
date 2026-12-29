# Avalonia window: parity with the Windows Forms main window

This page compares the Avalonia window (`source/BCU.Avalonia`) with the main window of the Windows Forms application (`source/BulkCrapUninstaller`). It lists each feature of the Windows Forms main window, the status in the Avalonia window, and the engine code that an implementation must reuse.

The Windows Forms application stays the supported user interface. This page is a work list, not a plan with dates.

## Status values

| Status | Meaning |
|---|---|
| Done | The Avalonia window has the feature. Differences are named. |
| Partial | A part of the feature is there. The row names the missing part. |
| Missing | The Avalonia window does not have the feature. |

"Reuse" names the class that holds the logic today. A class in `BulkCrapUninstaller` (the Windows Forms project) cannot be referenced from the Avalonia project. Such a class must first move into `UninstallTools` or `KlocTools` without a change of behavior, as `ExternalCommands.ResolveFile` did.

## Counts

Counted on 2026-12-29 from the rows of the tables on this page. A row is one line of a table with a status in its Avalonia column. The status tables, the language audit and the lists at the end are not counted. Each row that is marked Missing was checked against the code of `source/BCU.Avalonia`: no command, setting or text for it exists there.

| Section | Done | Partial | Missing | Not planned | Rows |
|---|---|---|---|---|---|
| Toolbar | 11 | 1 | 0 | 0 | 12 |
| List and columns | 29 | 3 | 1 | 1 | 34 |
| Filters | 7 | 2 | 0 | 0 | 9 |
| File menu | 6 | 0 | 0 | 0 | 6 |
| Context menu and Basic operations menu | 7 | 0 | 6 | 1 | 14 |
| Advanced operations menu | 2 | 0 | 4 | 0 | 6 |
| Tools menu | 3 | 1 | 2 | 0 | 6 |
| Windows features and Store apps | 2 | 2 | 1 | 0 | 5 |
| Uninstall flow and advanced uninstall options | 13 | 0 | 4 | 0 | 17 |
| Junk (leftover) scan options | 4 | 0 | 3 | 0 | 7 |
| Settings | 7 | 2 | 7 | 0 | 16 |
| Help menu | 1 | 0 | 1 | 0 | 2 |
| Command line arguments | 0 | 0 | 1 | 0 | 1 |
| Total | 92 | 11 | 30 | 2 | 135 |

Partial (11): Settings (toolbar and tools menu, counted twice, one row in each section), Custom note, Groups, Tree map, Show updates, Show Windows features, Windows features and updates in the list, message preferences, and uninstall settings.

Not planned (2): User rating and Rate.

Missing (30), by section:

- List and columns: Auto-resize all columns.
- Context menu: Copy to clipboard of one value (program name, product code, full registry path, uninstall string), Copy to clipboard: Advanced, Open in Explorer for the uninstaller location and the source location, Search online, Exclude and Include as commands of a row, Run.
- Advanced operations: Rename, Delete registry key, Create backup, Take ownership.
- Tools: Clean up "Program Files" folders, and the five Windows tools (Troubleshoot uninstallation problems, Disk Cleanup, Install .NET 3.5, Programs and Features, System Recovery).
- Windows features and Store apps: the Store app scan options.
- Uninstall flow: quiet automation and its daemon, prevent shutdown, winget options, and the switch to disable the protection of entries (missing on purpose).
- Leftovers: open an item in Explorer or Regedit and copy its path, export the list of items, leftover scan without an uninstall.
- Settings: Application detection, Folders, Caches, saved external commands (missing on purpose), Miscellaneous (the update check, statistics and ratings contact a server and are not planned), Reset settings, Setup wizard on the first start.
- Help menu: Check for updates, Submit feedback, Uninstall BCUninstaller, the debug window.
- Command line arguments: load a `.bcul` list from the command line.

A row in this page that changes status needs a new count here.

## Rules for each new feature

- The window reaches the engine only through an interface in `Services` (`IApplicationSource`, `IUninstallService`, `IApplicationTools`, `IApplicationActions`, `IWindowPicker`, `ISettingsStore`, `IListFilterService`, `IFilePicker`, `IStartupSystem`). Each interface has a fake for the tests and for `--sample-data`.
- A feature that changes the computer asks first, lists what it changes, and refuses in the service also.
- Each text is in `Properties/Strings.resx`. Each control has an accessible name. A row is a closed rounded outline. A state is a text, not only a color.

## Toolbar

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Reload uninstallers | Done. Key F5. Also in the menu of a row. | `ApplicationUninstallerFactory` through `EngineApplicationSource` |
| Select all, Deselect all | Done. They act on the shown rows. Keys Ctrl+A and Ctrl+Shift+A (not while a text box has the focus). Also in the menu of a row. | none |
| Invert selection | Done. It acts on the shown rows. A row that a filter hides keeps its check. Key Ctrl+I (not while a text box has the focus). Also in the menu of a row. | none (view model only) |
| Uninstall, Uninstall quietly | Done. One flow with a quiet switch. | `UninstallManager.CreateBulkUninstallTask`, `UninstallTargets`, `UninstallWait` |
| Modify | Done. "More commands" menu and context menu. A dialog shows the command line and asks first. The command needs administrator rights, and a protected application is refused. The Windows Forms window first looks for running uninstallers. The Avalonia window does not. | `SingleEntryActions.CheckModify`, `UninstallManager.Modify` |
| Properties | Done. A dialog with four pages: overview (the full property list), uninstaller file, certificate, registry. "Copy" copies the rows of a page. Key: Alt+Enter. | `UninstallTools.AppPropertiesGatherer`, `CertificateProperties` |
| Uninstall by window, directory, or file | Done in another form. Three commands. "By window" shows a list of the open windows with their program files. The Windows Forms window uses a target that the user drags onto a window. The application that is found goes to the confirmation of the uninstall flow. A drive and a system folder are not searched. While the search runs, "Stop the search" in the command bar and Escape end the wait at once, and the window closes without a wait. The engine checks the cancel before each folder. The scan of one folder is not interrupted: its result is dropped. | `ApplicationLookup.GetApplicationsFromDirectories`, `GetApplicationsFromFile`, `DirectoryFactory` |
| Hunter mode (upstream request 514) | Done. A small window that stays on top. The user drags a crosshair onto a program window, or drops a shortcut, a program file or a folder on it. The application is selected in the list, or a message says that no installed application matches. The button Uninstall opens the normal confirmation. The button "Choose a window from a list" is the way with the keyboard. Opened from "More" in the command bar and from the menu of the view bar. The Windows Forms window has the older target dialog. | see "Toolbar" |
| Settings | Partial. See "Settings". | `Properties.Settings` values, `UninstallToolsGlobalConfig` |
| Help | Done. A page with the keys and the commands, and a button that opens the manual. Key: F1. | `doc/BCU_manual.html` |
| Easy mode (no Windows Forms feature; upstream request 183) | Done in the Avalonia window only. A toggle button in the command bar and a check item in the view options menu (one saved value, live). The list shows name, publisher, install date and size, without system components, protected items and tweaks. The filter pane, the quick filters, the view bar, the advanced filter, the size map, the details pane and the menu of a row are hidden. The confirmation has one check box for leftover files, and a finished run lists the verified leftovers. The engine calls and the guards are the same. | `MainWindowViewModel.Easy.cs`, `UninstallFlowViewModel` |
| Search box | Done. It searches name, publisher and the other texts of a row. It is in the title bar, so it shows with the settings pane hidden. Ctrl+F gives it the focus and selects its text. | none |
| Advanced filtering | Done. A dialog edits the filters (include or exclude) and their conditions (property, comparison, value, invert). While a filter is on, it takes the place of the view and of the "Show in list" switches, and a bar in the list card says so. The search box and the certificate chips still apply. Differences: the filter is not kept between runs, and the `Enabled` value of a filter or a condition has no control (a value from a file is kept). | `UninstallTools.Lists.UninstallList`, `Filter`, `FilterCondition` through `IListFilterService` |

## List and columns

The Windows Forms list has 21 columns. The Avalonia list shows six columns by default and has 23 columns to choose from (all but the user rating, and three more that the Windows Forms list does not have: Support link, Update link and Last used (estimated)). "Chooser" in the table means: the column is off by default and the Columns dialog turns it on. The six default columns, the two link columns and the estimated last use sort the list. The details pane shows the values for the selected application.

| Windows Forms column | Avalonia | Reuse |
|---|---|---|
| Name | Done (column, sort). | `ApplicationUninstallerEntry.DisplayName` |
| Publisher | Done (column, sort). | `Publisher` |
| Certificate | Done (column, sort, text badge, quick filter). | `IsCertificateValid`, `GetCertificate` |
| Version | Done (column, sort by the numbers of the parts). | `DisplayVersion` |
| Install date | Done (column, sort). | `InstallDate` |
| Size | Done (column, sort, size map). | `EstimatedSize` |
| Startup | Done (chooser, details pane): the count of startup entries. | `StartupEntries` |
| 64bit | Done (chooser, details pane), as the architecture. | `Is64Bit` |
| Uninstall command | Done (chooser, details pane). | `UninstallString` |
| About URL | Done (chooser, details pane). "Open web page" opens it. See "Context menu". | `AboutUrl` |
| Install source | Done (chooser, details pane). | `InstallSource` |
| Support link (no Windows Forms column; request 323) | Done in the Avalonia window only (chooser, sort, details pane). Hidden by default. A cell shows the link text cut with an ellipsis, the full link is the tooltip and the accessible name, and an entry with no link has an empty cell. The row menu has Open and Copy, for http and https links only; no other scheme is opened or copied, and no link opens by itself. The console has the field `SupportLink` in `list --fields` and in the JSON output. | `ApplicationUninstallerEntry.SupportLink` (registry value `HelpLink`), `ApplicationLinks`, `SafeLauncher.CheckUrl` |
| Update link (no Windows Forms column; request 323) | Done in the Avalonia window only, with the same behavior as the support link. The console has the field `UpdateLink`. | `ApplicationUninstallerEntry.UpdateLink` (registry value `URLUpdateInfo`) |
| Last used, estimated (no Windows Forms column; request 941) | Done in the Avalonia window only (chooser, sort, details pane). Hidden by default. The header says "estimated". The cell shows a date, or is empty when no source has one. The tooltip of a cell names the source (the UserAssist list by path, the UserAssist list by file name, or the Prefetch folder) and says that the date can be wrong or missing and that only starts by the current user from the shell count (not other users, services or the command line). An application that was not checked because the 10 second limit ended says "Not checked: time limit reached", and the status text says how many. The estimate is made only when the column is shown or the list is sorted by it (showing it later scans once more). The last access time of a file is not a source: it records reads, not use. Sorted with the most recent first; an entry with no estimate comes last in both orders. The sources are read only and limited, and the Prefetch folder is skipped when it is not readable. The date of the last write of the program folder is never used. The console has the field `LastUsedEstimate` in `list --fields` and in the JSON output. | `LastUsedEstimator`, `ApplicationUninstallerEntry.LastUsedEstimate` (internal), `ListColumn.LastUsed` |
| Install location | Done (chooser, details pane). "Open install folder" opens it. | `InstallLocation` |
| Uninstaller kind | Done (chooser, details pane). | `UninstallerKind` |
| Registry key | Done (chooser, details pane): the full path. "Open registry key" opens it. | `RegistryPath`, `RegistryKeyName` |
| Quiet uninstall command | Done (chooser, details pane). The details pane also says whether a quiet uninstall is possible. | `QuietUninstallString`, `QuietUninstallPossible` |
| User rating | Not planned. `UninstallerRatingManager` reads and sends the ratings through the HTTP client of the Windows Forms program (`Program.HomeServerClient`) with a user id. A move would give the Avalonia window a network dependency that it does not have. | `Functions/Ratings` (Windows Forms project) |
| System component | Done (chooser, details pane): Yes or No. A switch shows or hides these applications. | `SystemComponent` |
| Integrity | Done (chooser, details pane), with the texts of the Windows Forms column: good, invalid uninstaller, unregistered, or both. | `IsValid`, `IsRegistered` (the rule of the Windows Forms column) |
| Protected | Done (chooser, details pane): Yes or No. A switch shows or hides these applications, and the uninstall flow shows them as Skipped. | `IsProtected` |
| Product code | Done (chooser, details pane). The Properties dialog and the command line of the MsiExec dialogs also show it. | `BundleProviderKey` |
| Custom note | Partial (chooser, details pane). The note is read. It cannot be written. | `CustomNotesManager.GetNote` |

| Windows Forms list feature | Avalonia | Reuse |
|---|---|---|
| Sort by a click on a column header | Done for the six default columns and the two link columns. A second use turns the order around. The header says the state as text for a screen reader and shows a mark. | none |
| Sort order kept between runs | Done (`Sort`, `ReverseSort` in the settings file). | `ISettingsStore` |
| Choice, order and width of columns | Done in another form. The Columns dialog (menu of the view bar) turns each column on or off, moves it up or down, and sets its width (48 to 800, in steps of 4). The name column always shows and takes the room that is left. The choice is kept in the settings file; the default is the six columns as before. A drag of a column header or of its edge is missing. | `ISettingsStore` |
| Auto-resize all columns | Missing. The widths follow the list card: a column shows only when the name keeps room, so no column name is cut. A window that is too narrow hides columns from the end of the order of the user. | none |
| Groups | Partial. Groups by first letter for the order by name. The Windows Forms groups follow the sorted column. | none |
| Check boxes | Done. "Check boxes" in the menu of the view bar turns them off. Then the selected rows are the marked applications (Ctrl and Shift select more than one), and a row that a filter hides loses its mark. | none |
| Color legend, row colors | Done in another form: the certificate state is a text badge in each row. | none |
| Tree map | Partial. The size map shows one bar for each application. Nested rectangles are missing. | `EstimatedSize` |
| Double click action | Done. A setting of the settings pane: show the details (default), uninstall, or nothing. Enter on a row does the same. Only "Uninstall" changes the marks: a row that is not checked becomes the only checked row, so the confirmation is for that application. "Show the details" and "Do nothing" keep the marks of the user. Differences: "Show the details" moves the focus to the details pane, because the Properties window is missing; "Uninstall" opens the confirmation of the flow. | the rule of `UninstallerListDoubleClickAction` |
| Status bar: counts and total size | Done. | none |

## Filters (View and Quick filters menus)

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Hide Microsoft applications | Done. | `ApplicationUninstallerEntry.Publisher` test of `UninstallerListViewUpdater` |
| Show system components, protected, tweaks, Store apps, unregistered | Done (switches of the "Show in list" pane). | entry values |
| Show updates | Partial. The scan uses the engine defaults, which include Windows updates. The window has no switch and no text badge for them. | `WindowsUpdateFactory`, `UninstallToolsGlobalConfig.ScanWinUpdates`, `ApplicationUninstallerEntry.IsUpdate` |
| Show Windows features | Partial. The scan uses the engine defaults, which include Windows features. The window has no switch and no text badge for them. | `WindowsFeatureFactory`, `UninstallToolsGlobalConfig.ScanWinFeatures` |
| View invalid | Done as the view "Only invalid uninstallers". An invalid uninstaller is shown as Skipped in the flow. | `IsValid` |
| Quick filters: default, only basic applications, only system components, everything, only started automatically, only web browsers | Done as the "View" box of the view bar, next to the certificate chips. A view sets the "Show in list" switches as the Windows Forms menu does, and the last three add a condition. A switch that the user changes gives the view "Custom". Difference: the default view is the default of the Avalonia switches, which shows Microsoft applications; the Windows Forms default filter hides them. | the presets of `MainWindow` quick filters (Windows Forms project), copied as values; `StartupEntries`, `IsWebBrowser` |
| Certificate filter | Done (chips). The Windows Forms window has no such filter. | none |
| Show toolbar, settings sidebar, status bar | Done. Three switches in the menu of the view bar, kept in the settings file. F6 goes through the regions that show. Without the command bar each of its commands keeps a path. The menu of a row has each command of the command bar and of its "More commands" menu, except the startup manager. The menu of the view bar has a "More commands" submenu with the 10 commands that need no row: Reload, Export, Uninstall, Uninstall quietly, Uninstall by window, by folder and by file, Startup manager, Help and About. The startup manager is in this submenu and in the "More" menu of the command bar only. The keys F5 (Reload), Ctrl+A (Select all), Ctrl+Shift+A (Select none), Ctrl+I (Invert selection), F1 (Help) and Alt+Enter (Properties) also work. The three keys that change the marks do nothing for the list while a text box has the focus. Without the status bar the status text stays a live region for a screen reader, and a status text that reports a failure shows in a message bar in the place of the status bar until the next status text or until the user closes it. While the message bar shows, only the message bar announces the text. | `ISettingsStore` |
| Use system theme | Done in another form: light, dark and system theme, Mica or solid background. A contrast theme of Windows applies while it is on, with the Windows system colors. Checked with the four contrast themes of Windows (High Contrast Black, High Contrast White, High Contrast #1 and #2) on a hosted x64 runner (`source/BCU.Avalonia/DESIGN.md` section 9). The color of a link in a contrast theme is not measured: the main window shows no link. | none |

## File menu

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Reload uninstallers | Done. | see "Toolbar" |
| Open uninstall list (`.bcul`) | Done. "Open uninstall list" (menu of the view bar) asks for a file and makes its filters the advanced filter. The Advanced filter dialog also opens a list and saves the filters as a `.bcul` file in the format of the engine. A file that is no uninstall list changes nothing and the status bar gives the reason. A file above 1 MB is not read (`UninstallListFilterService.MaximumFileLength`). The read of the file and the test of the applications run on a background thread; a newer filter stops the test of an older one, and the list keeps its content until the result is there. A regular expression has a time limit of 250 ms for each value (`FilterCondition.RegexMatchTimeout`) and runs without backtracking where the pattern permits it. A test that reaches the limit counts as no match; after two such tests the condition is not tested again in that run, and the bar of the filter, the status text and the dialog name the filter. Known difference: the Windows Forms window has the same time limit for each value, but no limit for the count of such tests (`FilterCondition.MaxRegexTimeouts` is 0 there), and it tests on its user interface thread. A pattern that needs backtracking and is slow can thus still hold that window for 250 ms for each value. | `UninstallList.ReadFromFile`, `SaveToFile` through `IListFilterService`; `IFilePicker` |
| Export data of selected uninstallers (XML) | Done in another form: "Export" writes the checked applications, or the shown ones, as JSON or CSV. The JSON is the text that the console writes for `export <file> /F=json`. The XML form of the Windows Forms window is not written. | `ApplicationEntrySerializer.SerializeApplicationEntriesToJson`, `ApplicationEntrySerializer.ToJsonModel` |
| Export to a batch uninstall script | Done. The script has the lines of the Windows Forms window. The window counts the commands before it asks for a file, and the status line and the title of the save dialog say that the program does not run the file. Intended differences: the file has the OEM code page, which the command prompt reads a batch file with (the Windows Forms window writes UTF-8). A script with a character that the code page does not have is not written. In both windows a command with a line break is not written, and a REM line names its application. | `UninstallScriptExport.ToBatchUninstallScript` |
| Create a PowerShell remove script for Store apps | Done. One `Remove-AppxPackage` line for each checked Store app. A package name with a character that is not a letter, a digit, `.`, `_`, `~` or `-` is not written: this is an intended difference. The file is UTF-8 with a byte order mark. The window counts the commands before it asks for a file. | `StoreAppFactory.ToPowerShellRemoveCommands` |
| Exit | Done (window close). | none |

## Context menu and Basic operations menu

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Uninstall, Uninstall quietly | Done in the command bar and in the menu of a row. | see "Toolbar" |
| Uninstall manually | Done. The leftover steps of the uninstall flow list the items of the checked applications with a warning. No uninstaller runs. No item is selected at the start, and the removal needs a confirmation that names the applications as still installed. Without administrator rights the list is a preview. A protected application is not searched. Nothing is offered after an incomplete scan of the list. The Windows Forms window can also remove the entry of the application from the list. The Avalonia window does not. | `JunkManager.FindJunk`, `ApplicationLookup.GetEntriesThatProtectFolders`, `JunkExecutor` |
| MsiExec: install or configure, uninstall, quiet uninstall | Done. A dialog shows the command line and asks first. The commands need administrator rights, and a protected application is refused. | `SingleEntryActions.CheckMsi`, `GetMsiCommandLine`, `UninstallManager.UninstallUsingMsi`, `MsiUninstallModes` |
| Copy to clipboard: full information | Done. "Copy details" copies the values of the details pane as text, one line for each value. | `ApplicationRowViewModel.DetailsText` |
| Copy to clipboard: program name, product code, full registry path, uninstall string | Missing as separate commands. "Copy details" has the name, the registry path and the uninstall command. | entry values |
| Copy to clipboard: Advanced | Missing. | `AdvancedClipboardCopy` control (Windows Forms project) |
| Open in Explorer: install location | Done. "Open install folder". Only a folder on a local drive that exists is opened. A network path is refused: this is an intended difference. | `SafeLauncher`, `ApplicationUninstallerEntry.InstallLocation` |
| Open in Explorer: uninstaller location, source location | Missing. | `SafeLauncher` with `UninstallerLocation`, `InstallSource` |
| Open web page | Done. The URL comes from the registry of the application, so only an `http` or `https` address with no user name, no white space and no quote character is given to the shell. Each other value is refused: this is an intended difference. | `SafeLauncher.CheckUrl`, `ApplicationUninstallerEntry.AboutUrl` |
| Search online | Missing. | `Settings.MiscSearchEngineUrl` |
| Rate | Not planned. See "User rating". | `Functions/Ratings` |
| Properties | Done. See "Toolbar". | `AppPropertiesGatherer` |
| Exclude, Include (advanced filtering) | Missing as commands of a row. The Advanced filter dialog makes include and exclude filters. | `UninstallList` |
| Run | Missing. | `ApplicationUninstallerEntry.SortedExecutables` |

## Advanced operations menu

Each of these changes the computer or opens a tool that does.

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Rename | Missing. | `UninstallManager.Rename` |
| Disable autostart | Done in the startup manager (see "Tools menu"): the "Disable" and "Enable" button of a startup entry, a scheduled task or a browser helper. | `StartupEntryBase.Disabled` through `IStartupSystem.SetEnabled` |
| Delete registry key | Missing. | `ApplicationUninstallerEntry.OpenRegKey`, registry backup code of `JunkExecutor` |
| Create backup | Missing. | `RegistryTools.ExportRegistry` |
| Open key in Regedit | Done. "Open registry key", for a path below one of the five registry roots. | `RegistryTools.OpenRegKeyInRegedit` |
| Take ownership | Missing. | `MainWindow.TakeOwnership` (Windows Forms project) |

## Tools menu

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Startup manager | Done. "Startup manager" in the "More" menu of the command bar and in the "More" part of the menu of the view bar opens a dialog over the window. It lists every startup entry that `StartupManager.GetAllStartupItems` finds: run keys and startup folders, scheduled tasks, browser helpers and services. Each row shows the name, the command, the location, the type and the state as the words "Enabled" or "Disabled" (a badge with text, not a color alone). A search box filters by name, command and location. A type box filters by kind (all, startup entry, scheduled task, browser helper, service). "Disable" or "Enable" changes the selected entry and the row shows the new state. For a scheduled task the state is read from the task scheduler again after the change, so a change that the scheduler ignores is found: the dialog says so and the row keeps its state. For a run key or a browser helper the state is the one that the entry holds after the change; the engine does not read the registry again. A task whose state cannot be read shows "Unknown" and not "Enabled". Each action runs off the window thread, and the actions are off while one runs. Delete checks that the entry is gone and reports a failure when it is not. After a failed change or delete the dialog reads the list again and keeps the message. "Delete" asks first in the dialog (the button text is "Delete", the focus starts on "Cancel", Escape cancels the question) and then removes the entry. "Open location" opens the registry key in Regedit, the task in the Task Scheduler or the folder of the entry, with `StartupManager.OpenStartupEntryLocations`; "Open folder" opens the folder of the program of the entry (only a folder that exists, started without a shell). An error of the system (access denied, the entry is gone) shows as a message in the status line of the dialog, with the reason, and the list keeps its content. The status line is a live region. F6 and Shift+F6 move between the search and type boxes, the list and the buttons. The window needs administrator rights for entries of the machine. Differences from the Windows Forms window: (1) A service is listed only. "Disable" and "Delete" are off for it, and a note says so, because a change of a Windows service changes how the computer starts and a delete cannot be undone. The Windows Forms window allows both. (2) One entry at a time. The Windows Forms window selects several. (3) Not in this window: "Run for all users", "Move to registry", "Create backup", "Run command", the export and the copy of the list. (4) The search box is new. | `StartupManager`, `StartupEntryBase` and its kinds (Normal, Task, Service, Browser) through `IStartupSystem` (`EngineStartupSystem`; `FakeStartupSystem` for the tests and `--sample-data`) |
| Clean up "Program Files" folders | Missing. The console has the same scan as `junk scan --orphans`. | `ProgramFilesOrphans`, `JunkExecutor` |
| Uninstall by window, directory, or file; Uninstall from directory | Done. See "Toolbar". "Uninstall by folder" takes one or more folders. | see "Toolbar" |
| Troubleshoot uninstallation problems, Start Disk Cleanup, Install .NET 3.5, Open "Programs and Features", Open "System Recovery" | Missing. Each starts a Windows tool. | `SafeLauncher` pattern with a fixed full path |
| Create a new restore point | Done. More opens a separate confirmation. The uninstall flow also saves the choice for future advanced runs. | `Klocman.IO.SysRestore` through `IRestorePoints` |
| Settings | Partial. See "Settings". | |

## Windows features and Store apps

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Store apps in the list | Done. Switch, chip, text badge. | `StoreAppFactory`, `StoreAppScan` |
| Store app removal: this user, all users, deprovision | Done in the uninstall flow. | `StoreApps.RemovalPlanner.Plan`, `StoreAppFactory.SetRemovalScope` |
| Store app scan options: all users, components | Missing. The engine defaults apply. | `UninstallToolsGlobalConfig.ScanStoreAppsAllUsers`, `ScanStoreAppComponents` |
| Windows features in the list, and their removal | Partial. The scan uses the engine defaults, which include Windows features. The window has no switch, no text badge and no test for them. | `WindowsFeatureFactory`, `UninstallToolsGlobalConfig.ScanWinFeatures` |
| Windows updates in the list | Partial. See "Filters". | `WindowsUpdateFactory` |

## Uninstall flow and advanced uninstall options

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Confirmation of the list before the run | Done. | `UninstallTargets.InitialStatus` |
| Simulate | Done (option of the flow, not saved). | `BulkUninstallConfiguration.Simulate` |
| Create a restore point | Done. Where Windows refuses the restore point, nothing starts. The Windows Forms window asks the user. | `Klocman.IO.SysRestore` |
| Check for running programs before the uninstall | Done. | `ProcessPathFilter`, `RunningProcessCheck` |
| Check for running programs before leftovers are deleted | Done. The filters are the selected files and folders, the rule of `CheckForRunningProcessesBeforeCleanup`. The check has no switch. | `ProcessPathFilter`, `FileSystemJunk.Path` |
| Stop the running programs | Done. The window lists the programs, asks, and stops only programs of its last check, each by process number, file and start time. A program in the Windows folder, a program that only loaded a file from the folder, the Steam client and the program itself are never stopped. The Windows Forms control also stops the child processes of a program. The Avalonia window does not: it stops only what it listed. | `Klocman.Extensions.ProcessExtensions.Kill` (the call of `ProcessWaiterControl`), `ProcessPathFilter` |
| Administrator rights | Done in another form. The Windows Forms program always starts with administrator rights (its manifest). The Avalonia program starts without them, opens the flow for a simulation only, and offers "Restart as administrator" with a question first. | no Windows Forms code exists for a restart; `ElevatedStarter` |
| Run commands before and after the uninstall | Done (option of the flow, not saved). | `ExternalCommands.ResolveFile` |
| Progress with a status for each application, skip, cancel | Done. Skip applies only while queued. Run next requests the next eligible slot. Cancel stops further starts. | `BulkUninstallTask`, `BulkUninstallEntry` |
| Concurrent uninstallers: on or off, maximum count, one loud at a time, collision protection | Done. Serial by default. Parallel runs allow 2 to 8 slots and an optional single interactive uninstaller. Collision checks always apply. | `BulkUninstallConfiguration`, `UninstallConcurrency*` settings |
| Intelligent uninstaller sorting | Done. Shared order for preview and execution. | `BulkUninstallTask.SortIntelligently` |
| Quiet: retry a failed uninstaller once, stop a stuck uninstaller | Done. Both on by default and saved separately. | `BulkUninstallConfiguration` |
| Quiet: automation of loud uninstallers, automation daemon | Missing. | `QuietAutomatization`, `QuietUseDaemon` settings; `UninstallerAutomatizer` project |
| Prevent shutdown during an uninstall | Missing. | `UninstallPreventShutdown` setting; Windows Forms code |
| Close the progress window automatically | Done. Optional after a successful real run without notes or automatic review. | none |
| Disable the protection of entries | Missing on purpose. Protection is always on. | `AdvancedDisableProtection` setting |
| Winget: prefer for portable applications, accept source agreements | Missing. The engine defaults apply. | `WingetPreferForPortable`, `WingetAcceptSourceAgreements` |

## Junk (leftover) scan options

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Leftover scan after an uninstall | Done. Only for a completed and verified uninstall (the rule of the console). | `JunkManager.FindJunk`, `UninstallVerifier.UninstalledEntries` |
| Items grouped by confidence, selection by confidence | Done. Advanced runs can start with Good and Very good, Very good alone or no selection. A long path wraps after a separator, keeps the row at its minimum height or grows it as far as needed, and is the tooltip and the accessible name in full. | `JunkExecutor.Scan`, `ConfidenceLevel` |
| Registry backup before the removal | Done. Always on, to `%LOCALAPPDATA%\BCU\leftover-backup`. The settings "ask", "always", "never" and the choice of the folder are missing. | `JunkExecutor.Run`; `BackupLeftovers`, `BackupLeftoversDirectory` settings |
| Show all items of bad confidence | Done in another form: Bad and Unknown items are always shown and are never deleted. | `MessagesShowAllBadJunk` |
| Open the item in Explorer or Regedit, copy its path, item details | Missing. | `SafeLauncher`, `RegistryTools.OpenRegKeyInRegedit`, `IJunkResult.Open` |
| Export the list of items | Missing. | `IJunkResult.GetDisplayName` |
| Leftover scan without an uninstall ("Clean up Program Files") | Missing. | `ProgramFilesOrphans` |

## Settings

The Windows Forms settings are in the settings sidebar and in the Settings window (tabs: General, Interface, Uninstallation, Application detection, Folders, External, Miscellaneous).

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Window size, position and state | Done. The size, the maximized state and the position (device pixels) are saved when the window closes. At start the window checks them against the screens: a place off every screen, or a size larger than the working area, gives the default size, centred. The minimum size holds. A file of an older version without a position keeps its other settings. The leftover, details and other dialogs are layers and panes of the main window, so they have no size of their own to save. The widths and the order of the list columns are saved too (the row for the columns). | `ISettingsStore`, `WindowPlacement` |
| Theme | Done. | none |
| Display density (no Windows Forms setting; the Windows Forms window has the DPI row under "Miscellaneous", which stays Missing) | Done in the Avalonia window only. A slider with three steps in the settings pane (Appearance): Compact, Standard (the default, the stock Fluent 2 values) and Comfortable. It changes the height of the controls, rows and bars, the gaps and the corner radius at once, with no restart. The text size does not change. It is kept in the settings file (`Density`), so a restart with administrator rights keeps it. Works with `--demo` and `--sample-data` (the demo keeps it in memory only). The console has no window, so it has no counterpart and needs none: parity of the command line is not affected. | `ISettingsStore`, `AppDensity` |
| Icon size of the list (no Windows Forms setting; request 685) | Done in the Avalonia window only. A combo box in the settings pane (Appearance): Small (24, the former size), Medium (32) and Large (40). It changes the size of the application icon in each row at once, with no restart, and is kept in the settings file (`IconSize`). The icon is read from Windows at the size times the display scale. A row is as high as its content needs: the minimum of 40 stays, and the row is taller only when the icon plus the outline (2) needs it (Large at the Standard or Compact density: 42, and Medium at Compact: 34). An application with no readable icon keeps the letter tile. Works with `--demo` and `--sample-data`. The console has no window and needs no counterpart. | `ISettingsStore`, `AppIconSize`, `ApplicationIcons`, `AppIconImage` |
| Text size (no Windows Forms setting; request 268) | Done in the Avalonia window only. A combo box in the settings pane (Appearance): Standard (the stock Fluent 2 type ramp, the default), Larger (about 115%) and Largest (about 130%). It scales the five sizes and the five line heights of the ramp at once, with no restart, and is kept in the settings file (`TextSize`). The rows and controls grow only as far as the text needs, and a label of the pane wraps instead of being cut. It has the accessible name Text size, works with the keyboard, and works in right-to-left languages. No choice of the font family: it would cut text in 23 languages. The color part is met by the themes of Windows and by its accent color. | `AppTextSize`, `TextSizeLevel`, `Themes/TextSize` |
| List filters and sort order | Done. | `ISettingsStore` |
| Language | Done with machine translation. 23 languages, the language of Windows or `--culture`, right to left for Arabic. No native speaker has reviewed the texts; native review is welcome. A back-translation audit of the 23 files is in the section "Language audit" below. A reused community text where the Windows Forms window had the same phrase. See `source/BCU.Avalonia/README.md`, "Languages". No setting in the window. | `Strings.<language>.resx` files, `Localisable.<language>.resx` |
| Messages: restore points, remove leftovers, loud uninstallers (ask, always, never) | Partial. Advanced runs remember restore points and automatic leftover review. Interactive uninstallers have no message preference. | `MessagesRestorePoints`, `MessagesRemoveJunk`, `MessagesAskRemoveLoudItems` |
| Uninstallation tab | Partial. Saved preferences in the advanced confirmation. See "Uninstall flow". | |
| Application detection: scan registry, drives, predefined; Steam, Oculus, Chocolatey, Scoop, winget, Store apps, Windows features, Windows updates | Missing. The engine defaults apply. | `UninstallToolsGlobalConfig` scan values, `Sources` of the console |
| Folders: custom program folders, excluded folders, automatic detection, removable drives | Missing. | `UninstallToolsGlobalConfig.CustomProgramFiles`, `AutoDetectCustomProgramFiles` |
| Caches: certificates, application information | Missing. The engine defaults apply. | `ApplicationUninstallerFactoryCache`, `CacheCertificates`, `CacheAppInfo` |
| External commands (saved) | Missing on purpose. A command is typed for one run and is never read from a file. | `ExternalCommands` |
| Miscellaneous: update check, statistics, ratings, search engine, colorblind mode, DPI | Missing. The update check, the statistics and the ratings contact a server and are not planned. | Windows Forms project code |
| Reset settings | Missing. | `ISettingsStore` |
| Setup wizard on the first start | Missing. | none |

### Language audit (back-translation)

No native speaker was available, so each satellite `Strings.<language>.resx` got an independent back-translation audit. For each language, every text that is not a reused community text and not identical to English was translated back to English from the translated text alone (without the English text), and then compared with `Strings.resx`. The groups about Uninstall, Remove, Delete, Leftovers, Protected, Skipped, Stop, Cancel, Keep, the confirmation texts, the simulation, the restore point and the certificate texts were checked first in each language. A key is ok (same meaning), minor (wording differs, meaning the same), wrong (the meaning differs: negation, object, a milder or stronger destructive verb, Cancel and Close, Delete and Remove, Protected and Skipped, unit, or a placeholder in the wrong role) or awkward (ungrammatical or unnatural). Each wrong and awkward text was fixed in the satellite file; placeholders, access keys, key names and product names were kept. The audit was done by language-model readers, one for each language, with the same method, on 2026-12-26. It is not a native review. It covers the keys that existed that day. The texts of the density setting, the startup manager, the icon size and the link columns came later and are not in the table. The language files keep the machine translation note.

| Language | Audited | ok | minor | wrong (fixed) | awkward (fixed) | Unsure keys for native review |
|---|---|---|---|---|---|---|
| ar | 557 | 545 | 10 | 0 | 2 | `Restart_Cancelled`, `Confirm_SimulateHint`, `Run_Cancel`, `Leftovers_SelectGood`, `Script_Done`, `Leftovers_Delete` |
| cs | 561 | 485 | 75 | 0 | 1 | `Details_Startup`, `Details_StartupCount`, `Filter_Invert`, `Filter_Clear` |
| de | 558 | 513 | 38 | 0 | 7 | `Chip_Verified / Certificate_Verified`, `Plan_WillRun / Confirm_Intro`, `Reason_OwnProgram`, `Leftovers_* (Programmreste / Zuverlässigkeit)`, `Toggle_ShowTweaks` |
| el | 558 | 526 | 27 | 0 | 5 | `Column_Installed`, `Filter_Invert`, `Toggle_ShowTweaks`, `Toggle_HideMicrosoft`, `Command_Reload`, `Certificate_NoCertificate`, `Results_Summary`, `Command_About` |
| es | 562 | 532 | 27 | 0 | 3 | `Toggle_ShowTweaks`, `Engine_FolderNoFullPath`, `Certificate_CheckFailed`, `Method_Loud` |
| fr | 556 | 523 | 33 | 0 | 0 | `Help_KeySelectNone`, `Details_ScrollName`, `Command_InvertSelection`, `Outcome_Skipped`, `LeftoverOutcome_AlreadyRemoved` |
| hu | 562 | 505 | 35 | 3 | 19 | `Filter_Include`, `Filter_Lead`, `Command_SelectNone`, `Leftovers_SelectNone`, `Confirm_Start`, `Confirm_SimulateHint`, `Msi_TitleInstall`, `Certificate_CheckFailed`, `Details_Startup`, `Toggle_ShowUnregistered` |
| id | 555 | 495 | 51 | 4 | 5 | `Details_Startup`, `Details_StartupCount`, `Leftovers_KeepAll`, `Restart_Cancelled`, `Filter_Clear`, `Confidence_Questionable` |
| it | 564 | 500 | 57 | 2 | 5 | `Certificate_NoCertificate`, `Chip_CheckFailed`, `Chip_StoreApps`, `Certificate_StoreApp`, `Confidence_VeryGood`, `Confidence_Bad`, `Leftovers_ConfirmLow`, `Command_ExportStoreScript`, `Filter_Clear`, `Details_InstallLocation` |
| ja | 557 | 517 | 31 | 7 | 2 | `Method_Loud`, `Outcome_StillRunning`, `Results_StillRunning`, `Command_UninstallQuietly`, `Details_UninstallSelected`, `Command_FindByWindow` |
| ko | 558 | 519 | 31 | 0 | 8 | `Plan_WillRun`, `Method_Loud`, `Filter_Include`, `Toggle_ShowTweaks`, `Confirm_ProcessHintStop`, `Stop_LoadsFileOnly`, `Leftovers_ConfirmLow`, `Certificate_CheckFailed` |
| nl | 557 | 517 | 33 | 5 | 2 | `Method_FolderDelete`, `Filter_Lead`, `Outcome_Protected`, `Plan_WillRun`, `Reason_OwnProgram`, `Filter_FileName` |
| pl | 563 | 523 | 36 | 1 | 3 | `Certificate_Verified`, `Certificate_Unverified`, `Chip_Verified`, `Chip_Unverified`, `Chip_Unregistered`, `Certificate_Unregistered`, `Toggle_ShowTweaks`, `Filter_Include` |
| pt-BR | 564 | 547 | 12 | 5 | 0 | `Certificate_Unverified`, `Chip_Unverified`, `Certificate_CheckFailed`, `Filter_Exclude` |
| pt | 564 | 528 | 30 | 5 | 1 | `Certificate_Verified`, `Certificate_Unverified`, `Certificate_CheckFailed`, `Leftovers_*`, `Theme_System`, `Confirm_Simulate` |
| ru | 569 | 498 | 68 | 1 | 2 | `Command_Uninstall`, `Details_UninstallSelected`, `Details_UninstallCount`, `DoubleClick_Uninstall`, `Command_MsiUninstall`, `Command_ManualUninstall`, `Certificate_Issuer`, `Certificate_NoCertificate`, `Open_RegistryKeyRefused`, `Command_ExportStoreScript` |
| sl | 564 | 538 | 21 | 2 | 3 | `Command_Uninstall`, `View_OptionsToolbar`, `Help_KeyRegions`, `Chip_CheckFailed`, `Toggle_ShowTweaks`, `Leftovers_PreviewOnly`, `Leftovers_Intro`, `Details_InstallLocation`, `Certificate_CheckFailed` |
| sv | 562 | 511 | 48 | 0 | 3 | `Leftovers_Delete`, `Results_List`, `Run_CancelRequested`, `Chip_CheckFailed`, `Restart_Cancelled`, `About_Authors`, `Plan_WillRun` |
| tr | 567 | 535 | 31 | 0 | 1 | `Stop_No`, `Restart_No`, `Toggle_ShowTweaks`, `Toggle_ShowSystemComponents`, `Outcome_Protected`, `Certificate_StoreApp` |
| uk | 564 | 458 | 94 | 1 | 11 | `Chip_CheckFailed`, `Theme_System`, `Confidence_VeryGood`, `Leftovers_ConfirmLow`, `Command_Uninstall`, `Chip_StoreApps`, `Chip_Unregistered`, `Method_Loud`, `Filter_FileName`, `Leftovers_PreviewOnly` |
| vi | 582 | 530 | 48 | 2 | 2 | `Certificate_NoCertificate`, `Leftovers_* / tàn dư`, `LeftoverOutcome_AlreadyRemoved`, `Reason_StoreNotForThisUser` |
| zh-Hans | 559 | 541 | 14 | 2 | 2 | `Method_Loud`, `Toggle_ShowTweaks`, `Filter_Include`, `LeftoverOutcome_AlreadyRemoved`, `LeftoverOutcome_NotReached` |
| zh-Hant | 567 | 550 | 13 | 2 | 2 | `Confidence_Bad`, `Confidence_Questionable`, `Method_Loud`, `Filter_Include`, `LeftoverOutcome_NotReached`, `LeftoverOutcome_AlreadyRemoved`, `Pane_ShowInList` |
| Total | 12930 | 11936 | 863 | 42 | 89 | |

Counts of ok and minor depend on how strictly a reader judges synonyms; the numbers of wrong and awkward keys are the useful ones. French needed no fix. A language with 0 wrong keys is not proven correct: the audit found no meaning error that a back-translation can show. Terms that a back-translation cannot settle are in the last column. In Dutch, Swedish, Slovene, Ukrainian and Russian one verb covers Delete, Remove and Uninstall, so the distinction of the glossary cannot be kept there. The list of the 40 most important texts of each language is in [avalonia-native-review.md](avalonia-native-review.md), a ten-minute check for a volunteer.
Second audit (2026-12-27): the same method covered the 61 keys that were added after the first audit (density, startup manager, icon size, link columns, switch words) in all 23 languages. Result: 1403 texts, 1349 ok, 54 awkward, 0 wrong, 0 broken; the 54 awkward texts are fixed. The list of keys, the counts per language and the checklist for native readers are in the last section of `doc/design/avalonia-native-review.md`. No native speaker has read these texts.


## Help menu

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Open help, About | Done. Help: see "Toolbar". About shows the program name, the version, the runtime, the licence and the authors. It has no link. | `doc/BCU_manual.html` (a part of the program output), assembly version |
| Check for updates, Submit feedback, Uninstall BCUninstaller, debug window | Missing. | Windows Forms project code |

## Command line arguments

| Program | Arguments |
|---|---|
| Windows Forms window (`BCUninstaller.exe`) | One argument: the path of a `.bcul` uninstall list, which the window loads as its filter (`StartupArgumentTools`). |
| Avalonia window (`BCU.Avalonia.exe`) | `--sample-data`: the fixed sample list and services that change nothing. `--demo`: a list of 80 made-up applications with the same services. `--culture=<name>`: the UI language of this start (for example `de`, `ja`, `ar`). No other argument. The restart with administrator rights passes `--culture` on when the window was started with it, and no other argument. |
| Console (`BCU-console.exe`) | The complete command line: `list`, `uninstall`, `junk scan`, `junk remove`, `export`. See `doc/console.md`. `list --format=csv` writes the list as CSV, and the `StartupEntries` field (the startup items of an application, read only) is in the `list` JSON and in `--fields`. The window shows the count of the same items as the "Startup" details row and exports CSV through "Export". The startup manager itself (list, disable, enable, remove entries) is in the window ("Tools menu"), not in the console. The console is the supported interface for scripts. |

| Windows Forms | Avalonia | Reuse |
|---|---|---|
| Load a `.bcul` list from the command line | Missing. | `UninstallList`, `StartupArgumentTools` (Windows Forms project) |

## Where the features are in the code

| Feature | Where |
|---|---|
| Check for running programs before leftovers are deleted | `IUninstallService.FindLeftoverProcessesAsync` |
| Stop of the listed programs, with a question first | `IUninstallService.StopProcessesAsync`, `ProcessStopper` |
| Restart with administrator rights, with a question first | `IUninstallService.CanRestartElevated`, `RestartElevated`, `ElevatedStarter` |
| Export of the list to JSON or CSV | `IApplicationTools.Export`, `ListCsv` |
| Copy details | `ApplicationRowViewModel.DetailsText` |
| Open install folder, open registry key | `IApplicationTools`, `SafeLauncher` |
| Sort by a column header, reverse order, sort by certificate and version | `ColumnHeaderViewModel`, `VersionTextComparer` |
| View box (quick filters), with the view of invalid uninstallers | `QuickFilter`, `ListCondition`, `MainWindowViewModel.ApplyQuickFilter` |
| Advanced filter and uninstall list files | `IListFilterService`, `UninstallListFilterService`, `IFilePicker`, `AdvancedFilterViewModel` |
| Choice, order and width of columns | `ListColumns`, `ListColumnRules.Layout`, `ColumnGrid`, `ColumnChooserViewModel` |
| Double click action, check boxes on or off, regions on or off | `ListDoubleClickAction`, `MainWindowViewModel.ActivateRow`, `AppSettings` |
| System component, integrity, protected, product code, quiet uninstall command and custom note as values | `ApplicationInfo`, `ApplicationRowViewModel` |
| Open web page | `IApplicationTools.OpenWebsite`, `SafeLauncher.CheckUrl` |
| Support link and update link: columns, sort, open and copy for web links only | `ApplicationLinks`, `IApplicationTools.CanOpenLink`, `OpenLink`, `MainWindowViewModel.LinksAndIcons` |
| Text size setting: the type ramp swapped as a resource dictionary, kept after the density | `AppTextSize`, `TextSizeLevel`, `MainWindow.ApplyTextSize` |
| Last used estimate: UserAssist and Prefetch, with fake stores for the tests | `LastUsedEstimator`, `ILastUsedSystem`, `EngineApplicationSource`, `ListColumn.LastUsed` |
| Icon size setting and the icon of an application at the size times the display scale | `AppIconSize`, `IconSizeLevel`, `ApplicationIcons`, `ShellIconLoader`, `AppIconImage` |
| Time limit of a regular expression of a filter, test of the filters on a background thread, size limit of a list file | `FilterCondition.RegexMatchTimeout`, `FilterMatchResult`, `MainWindowViewModel.SetAdvancedFilterAsync`, `UninstallListFilterService.MaximumFileLength` |
| Publish with the helper programs (`dotnet publish source\BCU.Avalonia -c Release -r win-x64 --self-contained`, also ARM64), and a status text that names a missing helper file | `BCU.Avalonia.csproj` (`PublishHelperPrograms`), `HelperPrograms`, `MainWindowViewModel.DescribeScanProblem`, `avalonia.yml` |
| Shutdown guard at the first close request, waits while an uninstall runs; fewer events for a UI Automation client; "Select <name>" for the check box of a row | `ShutdownGuard`, `MainWindow.IsWorkRunning`, `ProgressThrottle`, `ApplicationRowViewModel.SelectName` |
| Message bar for a failure and live status text while the status bar is hidden | `MainWindowViewModel.HasNotice`, `NoticeBar`, `StatusAnnouncer` |
| Keys F5, Ctrl+A, Ctrl+Shift+A, Ctrl+I and the same commands in the menu of a row (Ctrl+F gives the focus to the search box and has no command) | `MainWindow.AddListKeys`, `RowMenu` |
| Startup manager: list, disable, enable, delete and open the location of startup entries | `IStartupSystem`, `EngineStartupSystem`, `StartupManagerViewModel`, `StartupManagerView` |
| Position of the window saved and checked against the screens at start | `WindowPlacement`, `AppSettings.WindowLeft`, `WindowTop` |
| Density setting with three levels | `AppDensity`, `DensityLevel`, `DensitySlider` |
| Real window checks on a hosted runner (light, dark, four contrast themes, four display scales) and the ARM64 test run | `tools/ci/real-window-check.ps1`, `real-window-checks.yml`, `avalonia.yml`, `ci.yaml` |
| Each command of the command bar in the menu of a row, and a "More commands" submenu in the menu of the view bar | `RowMenu`, `ViewMoreCommandsMenuItem` |
| Without check boxes, a bar of the size map selects its row in the list | `MainWindowViewModel.SetSelectedRows`, `ChecksReplaced` |
| Modify; MsiExec install or configure, uninstall, quiet uninstall | `IApplicationActions.CheckModify`, `ModifyAsync`, `CheckMsi`, `RunMsiAsync`; `ToolDialogViewModel` |
| Properties with the certificate and the full property list | `IApplicationActions.GetPropertiesAsync` |
| Uninstall by window, folder or file | `IWindowPicker`, `IApplicationActions.FindApplicationsAsync` |
| Hunter | `IHunterNative`, `HunterTargetResolver`, `IApplicationActions.FindInstalledApplicationsAsync` |
| Batch uninstall script, PowerShell remove script for Store apps | `IApplicationActions.CheckScript`, `ExportScript` |
| Uninstall manually | `IUninstallService.FindItemsOfInstalledAsync`, `UninstallFlowViewModel.OpenManualAsync` |
| Help and About | `ToolDialogViewModel.OpenHelp`, `OpenAbout`, `IApplicationActions.OpenManual` |

Engine code that moved out of the Windows Forms project for these features, with no change of the Windows Forms window: `UninstallTools.ApplicationLookup`, `UninstallTools.Uninstaller.SingleEntryActions`, `UninstallTools.UninstallScriptExport`, `UninstallTools.AppPropertiesGatherer`, `UninstallTools.CertificateProperties`.

## Open observations of the interactive check

| Id | Observation | Status |
|---|---|---|
| O4 | In one interactive check of the demo window (2026-12-26), one UI Automation `InvokePattern.Invoke()` on `UninstallButton` did not return for 60 seconds. The dialog was open, the UI thread answered `WM_NULL` in 0.17 ms and the process had `Responding` = True. Seven repeats of the same and similar sequences returned in 4 to 6 ms. It did not reproduce, and the client of the check (a PowerShell UI Automation client) can be the cause. | Open. Not reproduced in 7 tries. Look again if it shows with a second client. |

## Cheapest missing features that only read

These need no change of the computer and no new engine code. They are the next candidates.

1. Copy of one value (name, product code, registry path, uninstall command).
2. Open the uninstaller folder and the source folder with `SafeLauncher`.
3. Sort by the other columns of the chooser (the two link columns sort already), and a drag of a column edge for its width.
4. Load a `.bcul` list from the command line (`IListFilterService.Load`).
5. Exclude and Include of the selected rows as commands (a filter for the advanced filter).
