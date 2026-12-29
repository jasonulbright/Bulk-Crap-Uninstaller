# BCU.Avalonia

The Avalonia user interface of Bulk Crap Uninstaller. It is a work in progress on the `feature/avalonia-ui` branch. The Windows Forms application stays the supported user interface.

The design study is in `doc/design/avalonia-main-window/`. The design rules are in `DESIGN.md` in this folder. The comparison with the Windows Forms main window, feature by feature, with the counts of Done, Partial, Missing and Not planned, is in `doc/design/avalonia-parity.md`. What is verified, and what is not, is in "Verification status" below.

## What it does now

- Shows the installed applications in one window: search, quick filters by certificate state, views, "Show in list" switches, an advanced filter, a details pane. See "List view".
- Reads the list from the `UninstallTools` engine. It only reads.
- Has a light, a dark and a system theme, and a Mica or solid window background. Mica needs Windows 11. The window uses the solid background when the system has no Mica. While a Windows contrast theme is on, the window uses the system colors of that theme. A density slider (Compact, Standard, Comfortable) in the settings pane changes the height of the controls and rows, the gaps and the corner radius at once, with no restart. Standard is the default. The text size does not change. A box "Icon size" (Small 24, Medium 32, Large 40 pixels) sets the size of the application icon in each row. A box "Text size" (Standard, Larger about 115%, Largest about 130%) scales the type ramp of Fluent 2 at once, with no restart. Standard is the default and the stock ramp. The rows and the controls grow only as far as the text needs, and a label of the settings pane wraps instead of being cut. There is no choice of the font family: it would cut text in 23 languages, and the window keeps Segoe UI Variable. The colors follow the light, dark and contrast themes of Windows and its accent color.
- Sorts the list by name, publisher, certificate, version, install date, size, support link, update link or estimated last use. A column name sorts by its column. See "Sort".
- Exports the list to a JSON or CSV file, copies the details of an application, and opens its install folder, its registry key, its web page, its support link or its update link. See "List tools".
- Shows a size map in place of the list. See "Size map".
- Has 23 list columns to choose from. The list shows six by default. See "List view".
- Opens the Properties of an application, runs Modify and the MsiExec commands, finds an application by window, folder or file, lists the leftovers of an application that is still installed ("Uninstall manually"), writes a batch uninstall script and a PowerShell remove script for Store apps, opens the startup manager, and shows Help and About. See "Tools".
- Keeps the theme, the density, the icon size, the text size, the window background, the filters, the view, the columns, the sort order, the list options, the size map switch and the size and position of the window between runs. See "Saved settings".
- Uninstalls the checked applications and removes their leftovers, with a simulation, a restore point, a check for running programs with a stop on request, the removal scope of Store apps, and commands before and after the uninstall. See "Uninstall".
- Has an Easy mode for people who are not experts (upstream request 183): a plain list with name, publisher, install date and size, one search box and one Uninstall button. See "Easy mode".
- Has texts in 23 languages. All are machine translations. See "Languages".

The repository has no record of an uninstall of a real application with this window. The tests use a fake service, or the engine service with every access to the system replaced. Check the uninstall on a test machine before any use. See "Verification status".

## Structure

| Folder | Content |
|---|---|
| `Models` | `ApplicationInfo`, the data of one application as the window shows it. `AppSettings`, the saved settings. `UninstallOptions` and the other data of an uninstall. No reference to the engine. |
| `Services` | `IApplicationSource` and its two implementations. `EngineApplicationSource` calls the engine. `FakeApplicationSource` returns a fixed list for the designer, the tests and the sample data switch. `IUninstallService` and its two implementations: `EngineUninstallService` calls the engine, `FakeUninstallService` acts out an uninstall and changes nothing. `EngineSession` holds the applications of the last scan for both engine services. `EngineSeams` holds the parts of the uninstall service that reach the system outside the uninstall task: restore points, external commands, the process list, the stop of a program and the start with administrator rights. `IApplicationTools` and its two implementations: `EngineApplicationTools` writes the export and starts the file manager and Registry Editor, `FakeApplicationTools` records the requests and does nothing. `SafeLauncher` checks a folder and a registry path before anything starts. `ToolSeams` holds the file write and the starts. `IListFilterService` and its implementation `UninstallListFilterService`: it tests applications against the filters of an uninstall list with `UninstallTools.Lists.UninstallList`, and reads and writes `.bcul` files; without a session it tests the built-in data. `IFilePicker` asks for a file: `WindowFilePicker` (in `Views`) shows the dialog of the system, `FakeFilePicker` returns a path that a test sets. `ISettingsStore` and its two implementations: `JsonSettingsStore` reads and writes the settings file, `InMemorySettingsStore` keeps the settings for one run. `IApplicationActions` and its two implementations (`EngineApplicationActions`, `FakeApplicationActions`): Properties, Modify, MsiExec, the lookup of applications and the two script exports. `IWindowPicker` (`SystemWindowPicker`, `FakeWindowPicker`) lists the open windows. `IStartupSystem` and its two implementations (`EngineStartupSystem`, `FakeStartupSystem`) reach `StartupManager` of the engine. `ApplicationIcons` and `ShellIconLoader` read the icon of an application at the size times the display scale, and `ApplicationLinks` checks and shows the support and update links. |
| `ViewModels` | The logic of the window: filters, groups, selection, status texts, the uninstall flow (`UninstallFlowViewModel`), the startup manager (`StartupManagerViewModel`) and the command dialogs (`ToolDialogViewModel`). No Avalonia types. |
| `Views` | The XAML of the window and the code that applies the theme, the window material and the saved window size and position (`WindowPlacement`). `FractionPanel` gives a bar of the size map its length. `ColumnGrid` gives the column names and each row the columns of one layout. `ColumnChooserView`, `AdvancedFilterView` and `StartupManagerView` are the dialogs of the list and of the startup manager. `DensitySlider` is the slider of the density. `AppIconImage` shows the icon of an application. |
| `Themes` | The Fluent 2 theme files (`Fluent2/`), the density files (`Density/`), the icon size files (`IconSize/`), the text size files (`TextSize/`), `DesignTokens.axaml` and `AppStyles.axaml`. See "Design". |
| `Properties` | `Strings.resx`, all texts of the user interface, and the 23 files `Strings.<language>.resx`. |

The user interface reaches the engine only through `IApplicationSource`, `IUninstallService`, `IApplicationTools`, `IApplicationActions`, `IWindowPicker`, `IStartupSystem`, `IListFilterService` and `IFilePicker`, and the settings file only through `ISettingsStore`.

## Saved settings

The file is `%LOCALAPPDATA%\BCU-Avalonia\settings.json`. It holds the theme, the density, the icon size, the text size, the window background, the quick filter, the "Show in list" switches, the condition of the view, the shown columns with their order and widths, the double click action, the switches for the check boxes, the command bar, the settings pane and the status bar, the sort order and its direction, the size map switch, Easy mode and the answer to its first-run offer, the window size, the window position and the maximized state. Each change is saved at once. The window size and position are saved when the window closes.

- A file that is missing, damaged, not readable or larger than 64 KiB gives the defaults. A value that is out of range gives the default of that value.
- A save that fails does not stop the program. The settings then stay for this run only.
- The file holds no search text, no advanced filter, no uninstall option and no command. The columns are names of columns and numbers, not a text. A command runs with the rights of the program, so it is never read from a file.
- `--sample-data` uses `InMemorySettingsStore`: it reads and writes no file.
- The saved position and size are checked against the screens when the window opens: a position that is off every screen, or a size larger than the working area, gives the default size, centred. A file without a position (an older version) or with a damaged position keeps all other settings.

## Sort

The "Sort by" box of the "List view" pane and the column names above the list set the same value.

- The name of a default column and the name of a link column (when the column shows) is a button. The first use sorts by the column. A second use turns the order around. The button shows a mark, and its accessible name says the state as text ("Size, sorted, highest first").
- Name, publisher, certificate, version, support link and update link start with the lowest value. Size, install date and last used (estimated) start with the highest value. "Reverse order" turns the order around.
- An application with no size, no install date, no version, no support link, no update link or no estimate of the last use is last in both directions.
- Version compares the parts of the text as numbers where both are numbers, so 2.10 is after 2.5.
- Groups by first letter are shown for the order by name only.

## List tools

These commands only read. They are in the command bar, in the details pane and in the menu of the list (right click, or the menu key).

| Command | What it does |
|---|---|
| Export | Writes the checked applications to a file. When none is checked, it writes the applications that the list shows. The save dialog of the system gives the file. A file name that ends in `.csv` gives CSV, any other name gives JSON. |
| Copy details | Copies the values of the details pane as text, one line for each value. |
| Open install folder | Shows the install folder in File Explorer. |
| Open registry key | Shows the uninstall registry key in Registry Editor. |
| Open web page | Opens the web address of the application (the About URL of its registry entry) in the default browser. |
| Open or copy the support link, open or copy the update link | In the menu of a row. Each command works only for an `http` or `https` link. The links come from the registry values `HelpLink` and `URLUpdateInfo`. A link of any other kind is shown in its column and in the details, and its commands are off. No link opens by itself. |

Export:

- The JSON text is the text of `ApplicationEntrySerializer.SerializeApplicationEntriesToJson`, the writer of the console command `export <file> /F=json`. The file is UTF-8 without a byte order mark.
- The CSV file has the same fields in the same order (`ApplicationEntrySerializer.ToJsonModel`), one line for each application, UTF-8 with a byte order mark, lines that end with CR LF.
- A CSV cell that starts with `=`, `+`, `-`, `@`, a tab or a carriage return gets an apostrophe in front, so a spreadsheet program does not read a name from the registry as a formula. A number stays a number.
- The export takes each application from the last scan by its id. An application that is not in the last scan is not written, and the status line gives the count.

Open:

- The folder and the registry path come from the entry of the last scan, not from the text of the row.
- A folder is opened only when it is a full path on a drive letter and it exists. A network path (`\\server\share`), a device path (`\\?\`), a relative path, a shell name and a text with a quote or a control character are refused. The Windows Forms window opens a network path. `explorer.exe` is started by its full path in the Windows folder, without the shell, with the folder as its one argument in quotes.
- A registry path is opened only when it is below one of the five registry roots (`HKEY_LOCAL_MACHINE` and the others) and has at most 1024 characters. `RegistryTools.OpenRegKeyInRegedit` of the engine opens it, the code of the Windows Forms window. That code writes the path to the `LastKey` value of Registry Editor for the current user and starts `regedit.exe`. Registry Editor needs administrator rights, so the command reports an error when the program runs without them.
- A web address is opened, and a support link or an update link is opened or copied, only when it is an absolute `http` or `https` address of at most 2048 characters with a host, with no user name or password, and with no white space, control character or quote character (`SafeLauncher.CheckUrl`). A file path, a `file:` address and each other scheme are refused. The checked address is given to the shell, which starts the default browser. The Windows Forms window gives the shell the value as it is.
- `--sample-data` uses `FakeApplicationTools`: no file is written and no program starts. The status line says so for an export.

## List view

The view bar is in the list card, below the certificate chips. It has the "View" box, the "Advanced filter" button and the "List options" menu.

View:

- A view is a quick filter of the Windows Forms window: Default, Only basic applications, Only system components, Everything, Only started automatically, Only web browsers. "Only invalid uninstallers" is the "View invalid" command of the Windows Forms window.
- A view sets the "Show in list" switches. The last views also add a condition, which stays while the user changes a switch. Without a condition, a change of a switch gives the view "Custom".
- "Default" is the default of the switches of this window. It shows Microsoft applications. The default filter of the Windows Forms window hides them.

Advanced filter:

- The dialog edits the filters of an uninstall list (`UninstallTools.Lists.UninstallList`): a filter includes or excludes, and has conditions with a property, a comparison, a value and "Not". The engine tests the applications, so the result is that of the Windows Forms window and of the console.
- While an advanced filter is on, it takes the place of the view and of the "Show in list" switches. A bar in the list card says so and has "Edit" and "Clear filter". The search box and the certificate chips still apply.
- "Open list" and "Save list" of the dialog, and "Open uninstall list" of the menu, read and write a `.bcul` file in the format of the engine. A file that is no uninstall list changes nothing, and the reason is shown. A file above 1 MB is not read.
- The read of a list file and the test of the applications run on a background thread, so the window takes input during a long test. A newer filter stops the test of an older filter. The list keeps its content until the result is there.
- A regular expression has a time limit of 250 ms for each value, and runs without backtracking where the pattern permits it. A test that reaches the limit counts as no match. After two such tests the condition is not tested again in that run. The bar, the status text and the dialog then name the filter.
- The advanced filter is not kept between runs. The `Enabled` value of a filter or a condition has no control; a value from a file is kept.

Columns:

- "Columns" of the menu opens a dialog with each column: show or hide, move up or down, and the width (48 to 800, in steps of 4). The name always shows and takes the free width. "Default columns" puts the six default columns back.
- The list has 23 columns: the six default columns and uninstaller, architecture, startup, install location, install source, uninstall command, quiet uninstall command, registry key, website, system component, integrity, protected, product code, custom note, support link, update link and last used (estimated). The six default columns, the two link columns (200 wide, hidden by default) and the estimated last use (176 wide, hidden by default) sort the list.
- The column "Last used (estimated)" shows a date that the window estimates, because Windows has no reliable record of the last use of a program. The cell is empty when no source has a date, and the tooltip of a cell names the source and says that the date can be wrong or missing. The sources, in this order: the UserAssist list of the current user matched by the full path of the program file; then, only when no path matched, the file name in the UserAssist list or in the Prefetch folder (the folder needs administrator rights and is skipped without a message when it can not be read; a generic name such as setup or update is never matched by name). The last access time of a file and the last write time of the program folder are never used: they do not say when the program was used. Only starts by the current user from the Windows shell count, not starts by other users, by services or from the command line, and the tooltip says so. The window estimates only when the column is shown or the list is sorted by it. An application that the 10 second limit did not reach says "Not checked: time limit reached" in its tooltip, and the status text says how many. All reads are read only and limited, run in the background with the scan, and a failure is traced and ignored. The console has the field `LastUsedEstimate`.
- A window that is too narrow hides columns from the end of the order. The name, the certificate and the size stay.
- The custom note is read from the notes of the Windows Forms application (`CustomNotesManager`). This window does not write a note.

Options:

- "Double click on a row" (settings pane): show the details, uninstall, or do nothing. Enter on a row does the same. "Show the details" moves the focus to the details pane. "Uninstall" opens the confirmation of the uninstall flow and starts nothing; a row that is not checked becomes the only checked row first. The other two actions keep the marks.
- "Check boxes" (menu): without check boxes the selected rows are the marked applications. Ctrl and Shift select more than one row. A row that a filter hides loses its mark.
- "Command bar", "Settings pane", "Status bar" (menu): each shows or hides its region. Without the command bar, its commands have the keys F5 (Reload), Ctrl+A (Select all), Ctrl+Shift+A (Select none) and Ctrl+I (Invert selection), and are in the menu of a row. The three keys that change the marks do nothing while a text box has the focus. Without the status bar, a failure shows in a message bar at the bottom of the window, and a screen reader still gets each status text.

## Size map

The "Size map" switch in the "Show in list" pane shows one row for each application that passes the filters and has a size, the largest first. A row has a check box, the name, the size and the share of the shown size as text, and one bar. The length of the bar is the size in relation to the largest shown application.

- Each bar is a rounded bar with the accent fill and no outline of its own (stock Windows 11). All bars have the same color, so no information is only in a color.
- An application with no size has no row. The line above the rows gives the number of such applications.
- A row is a list item: the arrow keys move between rows, and a selected row fills the details pane. The accessible name of a row is its name, its size and its share.
- The check box of a row is the check box of the same application in the list.

## Tools

These commands are in the "More commands" menu of the command bar and in the menu of a row. The commands that need no row are also in the "More commands" submenu of the menu of the view bar. Each dialog is a layer over the main window. A command that changes the computer shows what it will run, asks first, and is refused by the service also when a rule forbids it. `doc/design/avalonia-parity.md` gives the differences from the Windows Forms window.

| Command | What it does |
|---|---|
| Properties (Alt+Enter) | A dialog with four pages: overview (the full property list), uninstaller file, certificate and registry. "Copy" copies the rows of a page. |
| Modify | Shows the modify command line and asks first. It needs administrator rights, and a protected application is refused. |
| MsiExec: install or configure, uninstall, quiet uninstall | Shows the command line and asks first. The same rules as Modify. |
| Uninstall by window, by folder, by file | Finds applications from an open window, from one or more folders or from a file, and gives them to the confirmation step of the uninstall flow. A drive and a system folder are not searched. "Stop the search" and Escape end a search. |
| Hunter | A small window that stays on top of all other windows (upstream request 514). Open it with "Hunter" in the "More" menu of the command bar or in the "More commands" menu of the view bar. Drag its crosshair onto a program window, or drop a shortcut, a program file or a folder on it. The application that belongs to it is selected in the list. If no installed application matches, the window says so. The button "Uninstall" starts the normal uninstall flow with its confirmation. The button "Choose a window from a list" does the same with the keyboard only. A window of BCU and a window of the Windows shell (desktop, task bar, file manager) are ignored with a message. The program of the target is never stopped or changed. The window remembers its place. See `DESIGN.md`, section 14. |
| Uninstall manually | The leftover steps of the uninstall flow, for the checked applications that are still installed. No uninstaller runs. No item is selected at the start. The removal needs a confirmation that names the applications as still installed. Without administrator rights the list is a preview. |
| Batch uninstall script, PowerShell remove script for Store apps | Write a script file. The program never runs the file. |
| Startup manager | A dialog with every startup entry that `StartupManager.GetAllStartupItems` finds: run keys, startup folders, scheduled tasks, browser helpers and services. The state is the word "Enabled", "Disabled" or "Unknown". "Disable" and "Enable" change one selected entry. "Delete" asks first. "Open location" and "Open folder" show where the entry is. A service is listed only: "Disable" and "Delete" are off for it. Entries of the machine need administrator rights. |
| Help (F1), About | Help lists the keys and the commands and opens the manual. About shows the program name, the version, the runtime, the licence and the authors. |

## Easy mode

Easy mode is a second state of the same window. It ships in the Avalonia window only. The switch is the button "Easy mode" in the command bar and the check item "Easy mode" in the menu of the view options (the three dots of the view bar). Both change one value. The change is live and `settings.json` keeps it (`EasyMode`).

- The list shows name, publisher, install date and size. System components, protected items and tweaks are not listed. The settings pane, the quick filters, the view bar, the advanced filter, the size map, the details pane and the menu of a row are hidden. The command bar has Reload, Easy mode and Uninstall.
- The search text, the selected row and the checks of the listed programs stay when the mode changes. The settings of the full window are not changed.
- On the first start (no settings file) an info bar offers Easy mode. The offer stays until the user answers.
- The confirmation is one plain question and one check box, "Also remove leftover files" (on at the start). It does not offer the quiet switch, the simulation or the options. A finished run then scans for leftovers by itself and lists only the verified items, checked. The Remove button is still the confirmation.
- A run with a failed program stays on the results step, so the failure is read first. After a clean run the leftover step has one line about it ("Removed: N. Not removed: M.").
- The keys of the commands that Easy mode hides (Ctrl+A, Ctrl+Shift+A, Ctrl+I, Alt+Enter, F1) do nothing in Easy mode. F5 works, because the Reload button shows.
- The engine calls and all guards (result-set guard, protected items, check for running programs, confirmation, removal floor) are the same code as in the full window.

## Uninstall

The check box of a row marks the application. The command bar and the status bar show the number of marked applications. "Uninstall" and "Uninstall quietly" open the same flow over the window. The second one starts with the quiet choice on.

1. Confirmation. It lists each marked application with its method (Quiet, Loud, winget, Store removal, Folder delete) and its state. A protected application, an application with an invalid uninstaller and an application whose folder must not be deleted are shown as Skipped with the reason. They are never run. A switch selects quiet uninstallers where they exist. The options are also in this step (see "Options"). Nothing runs before the "Uninstall" button of this step.
2. Progress. One row for each application with its status. Skip removes a waiting application from the queue. Run next requests the next available slot subject to collision checks. "Cancel uninstall" skips the waiting applications. A running uninstaller is not stopped: it gets 60 seconds to finish, then it is left running and reported as "Still running". The window does not close while an uninstall runs.
3. Results. Completed, Failed, Skipped, Protected, Invalid or Still running for each application, with the error text. A failed folder delete lists the files and folders that were not deleted, with the reason for each.
4. Leftovers. "Look for leftovers" runs the leftover scan of the engine for the applications whose uninstall is verified. The items are grouped by confidence. Each item shows its path, its kind, its application and its confidence as text. By default the items with the confidence Good and Very good are selected. "Select Very good only" gives the selection of the console default (`/J` without a level). No command selects Questionable items: the user selects such an item one at a time, and then one more confirmation line must be checked before the delete button works. Bad and Unknown items are shown and are never deleted: the service refuses them also. A protected item cannot be selected.
5. Leftover results. Deleted, Failed, Protected, Already removed or Not reached for each item, and the folder of the registry backup.

The list of applications is read again when the flow closes after a run. It is not read again after a simulation.

### Options

The advanced confirmation saves the restore point choice, queue settings, quiet retry and timeout choices, automatic leftover review, initial leftover selection and automatic close. Easy mode keeps its own defaults. Simulation, process checking, Store scope and commands apply to one run.

- Runs are serial by default. Concurrent runs allow 2 to 8 uninstallers. One interactive uninstaller at a time is the default. Collision checks always apply. Intelligent sorting shows the proposed order before the run.
- A failed quiet uninstall gets one retry by default. Stopping a stalled quiet uninstaller is also on by default.
- Automatic review opens the leftover list after a successful real run. It never removes anything. Choose Good and Very good, Very good only or no initial selection. Automatic close applies only to successful real runs without notes and with automatic review off.
- More also offers a separate restore point command. It asks for confirmation and requires administrator rights.

| Option | Default | What it does |
|---|---|---|
| Simulate | Off | Runs the simulation of the engine, the same as the console switch `/N` (`BulkUninstallConfiguration.Simulate`). No uninstaller starts, no restore point is made and no command runs. The results name what a real run does. The leftovers step is a preview: it scans for the applications of the simulation, selects nothing and deletes nothing, and the service refuses a removal. A simulation needs no administrator rights. |
| Create a restore point | Off | Uses `Klocman.IO.SysRestore`, the code that the Windows Forms window uses. The restore point starts before the commands and the uninstall, and ends after the commands that follow the uninstall. When system restore is not available or Windows refuses the restore point, nothing starts: each application is reported as Skipped with the reason. The Windows Forms window asks the user in this case. That code sets the Windows value `SystemRestorePointCreationFrequency` to 3 minutes, the value of the Windows Forms window. |
| Check for running programs | On | Before the start, lists the programs that run from the install folder or the uninstaller folder of an application that the plan runs, and the programs that loaded a file from these folders. The filter rules are `ProcessPathFilter` of the engine. The window lists the programs and does not start until the user closes them and starts again, lets the window stop them (see "Running programs"), or checks the confirmation line. |
| Store removal scope | This user | Shown when a Store app is selected. "This user" or "All users", and with "All users" the choice to deprovision. `StoreApps.RemovalPlanner.Plan` decides for each Store app with the package records of the scan. An app that the planner refuses for the scope is shown as Skipped with the reason and is not run. `StoreAppFactory.SetRemovalScope` writes the scope into the command of the app when the run starts. |
| Commands | Off | One command for each line, before and after the uninstall. The program of a command is found with `ExternalCommands.ResolveFile`, the rule of the Windows Forms window: a full path, or a name in the system folders or a full path entry of PATH. The current folder is never searched. A command that fails gets a note and the run continues, as in the Windows Forms window. A cancel while a command before the uninstall runs starts no uninstaller. The commands after the uninstall do not run after a cancel or when an uninstaller still runs. A command is never stopped. |

`ExternalCommands.ResolveFile` is the resolver of the Windows Forms window, moved into `UninstallTools` without a change so that both user interfaces use it.

The results step lists notes: the restore point, each command, and what a simulation did not do.

### The engine code path

`EngineUninstallService` uses the code of the console program (`source/BCU-console`, a project reference) and of `UninstallTools`:

| Step | Code |
|---|---|
| State of each application before the run | `UninstallTargets.InitialStatus` with protection on: invalid uninstaller, the runtime and the folder that the program runs on, protected entries, `SimpleDeleteGuard` for a folder delete. A run of the window is attended, so `UninstallTargets.IsQuietOnly` is false and an application without a quiet uninstaller runs loud. |
| Run | `UninstallManager.CreateBulkUninstallTask` with `BulkUninstallConfiguration` (protection on, no simulation, stuck quiet uninstallers stopped, one retry of a failed quiet uninstaller). The states are worked out again from the engine entries when the run starts. |
| Wait and cancel | `UninstallWait.Run` with `UninstallWait.DefaultGrace`. |
| Failed items of a folder delete | `BulkUninstallEntry.FailedItems`. |
| Applications whose leftovers are offered | `UninstallVerifier.UninstalledEntries`: only a completed and verified uninstall. This is the rule of the console. It is stricter than the rule of the Windows Forms window. |
| Leftover scan | `JunkManager.FindJunk` with the complete list of installed applications, then `JunkExecutor.Scan` to mark the protected items. No leftovers are offered when a source of installed applications failed (`JunkExecutor.IncompleteScanProblem`). |
| Leftover removal | `JunkExecutor.Run` on the selected items at or above the confidence Questionable, with the guards for installed applications and system folders, a backup of registry items to `%LOCALAPPDATA%\BCU\leftover-backup`, and files to the Recycle Bin. |

### Running programs

The check runs at two places:

- Before the uninstall, when "Check for running programs" is on: the programs in the install folder or the uninstaller folder of an application that the plan runs.
- Before leftovers are deleted, always: the programs in the selected leftover files and folders. This is the rule of the Windows Forms window (`CheckForRunningProcessesBeforeCleanup`). A preview after a simulation runs no check.

A warning lists each program with its name, its process number and its file. A program that is never stopped has a note in its line. "Stop these programs" is offered only when the list has a program that can be stopped, and the question counts only those. The user then has three choices: close the programs and start again, check the confirmation line and continue, or use "Stop these programs".

"Stop these programs":

1. The window asks first. The question gives the count, and the list of programs stays above it. Nothing stops before the answer "Stop the programs".
2. The service stops only a program that its last check listed. It compares the process number, the file and the start time with the list, so a text from another place cannot name a program.
3. Before the stop, the program is opened by its process number and compared again: the same file and the same start time. Windows gives the number of a program that ended to a new program. A number that now belongs to another program is not stopped. No program is found by its name.
4. Never stopped: the program itself, a program in the Windows folder (this includes `System32`, `SysWOW64` and `explorer.exe`), a program that only loaded a file from the folder (for example File Explorer with a shell extension), a program whose start time is not known, and the Steam client (the rule of the Windows Forms window, which needs the client to remove a Steam application).
5. The stop is `Process.Kill` through `Klocman.Extensions.ProcessExtensions.Kill`, the call of the Windows Forms control `ProcessWaiterControl`. It does not stop the child processes. The program gets 5 seconds to end.
6. The check runs again. A program that still runs stays in the list with the reason. The uninstall or the removal does not start by itself: the user starts it.

A stop is not offered for a simulation or a preview. The service refuses a stop without administrator rights.

The Windows Forms control stops all listed programs with their child processes after one click, without a second question. The Avalonia window asks first and stops only what it listed.

### Administrator rights

An uninstall needs administrator rights. The program starts without elevation, so the flow then opens for a simulation only: the simulation switch is on and locked, and the confirmation step gives the reason. The service also refuses a real run without the rights.

"Restart as administrator" is in the confirmation step in this case:

1. The window asks first. The question says that the check marks of the list are not kept.
2. After "Restart now" the settings are saved. Then the program file is started again with the Windows verb `runas`, which shows the prompt of Windows for administrator rights where the system has one. No argument is passed on.
3. When the new program started, this window closes. When the start fails or the user answers "No" at the prompt of Windows, the window stays and shows the reason.

The restart is offered only when the process file is the program itself (`BCU.Avalonia.exe`). It is not offered when a host such as `dotnet.exe` runs the program.

The Windows Forms program has no such code: its manifest asks for administrator rights at each start. `ElevatedStarter` in `EngineSeams.cs` is new code.

### Not built yet

- Quiet automation, shutdown prevention and winget preferences.
- Saved uninstall options and saved commands.
- A tree map with nested rectangles, and sizes of single folders. The size map uses the size that the engine gives for each application.
- Reviewed translations. The texts exist in 23 languages, but all of them are machine translations or reused community text. See "Languages".
- Texts of the engine (errors, refusal reasons, reasons that an uninstall is not verified) are shown as the engine gives them. Some name switches of the console.
- The other features of the Windows Forms main window that the parity page marks Partial, Missing or Not planned. `doc/design/avalonia-parity.md` lists them.

## Texts

Every text that the user sees is in `Properties/Strings.resx`.

- In XAML: `Text="{x:Static p:Strings.Command_Reload}"`.
- In code: `Strings.Command_Reload`, with `string.Format` for a text that has a value in it.
- A translation is a file `Strings.<language>.resx` next to `Strings.resx`, as in the other projects. See "Languages".

`Strings.Designer.cs` is the generated class of `Strings.resx`. Visual Studio writes it again when the resource file changes. After a change by hand, add the same property to `Strings.Designer.cs`. Two tests compare the class with the resource file.

## Languages

The window has texts in the 23 languages of the Windows Forms window: ar, cs, de, el, es, fr, hu, id, it, ja, ko, nl, pl, pt-BR, pt, ru, sl, sv, tr, uk, vi, zh-Hans and zh-Hant. English is the neutral text in `Strings.resx`. Each language is a file `Properties/Strings.<language>.resx` with all keys of `Strings.resx` (685 on 2026-12-27).

**These texts are machine translations. No native speaker has reviewed them. Native review is welcome.** The top of each `Strings.<language>.resx` says the same, and lists the keys that use community text.

A back-translation audit by language-model readers ran on 2026-12-26 (`doc/design/avalonia-parity.md`, "Language audit"). It is not a native review. It covers the texts that existed that day. A second audit of the same kind covers the 61 texts that came later (the startup manager, the density setting, the icon size, the link columns and the switch words): it found 54 awkward texts and no wrong text, and fixed them. `doc/design/avalonia-native-review.md` lists the most important texts for a native reader and, in its last section, the texts of the startup manager.

- Language of the window. .NET reads the UI language of Windows. A regional language falls back to its parent (`de-AT` to `de`, `zh-CN` to `zh-Hans`, `zh-TW` to `zh-Hant`, `pt-PT` to `pt`). A language with no file shows the English text. The switch `--culture=<name>` (or `--culture <name>`) sets another UI language for one start, for example `BCU.Avalonia.exe --demo --culture=ja`. It sets the UI language only: numbers and dates keep the regional format. `zh` means `zh-Hans`; use `zh-Hant` for Traditional Chinese. A name that is not a culture, or a language with no texts (for example `xx`), is ignored, and when the switch is given more than once the last valid name counts. The restart with administrator rights passes the switch on (`--culture=<name>`) when the window was started with it, and no argument otherwise. `Services/UiLanguage.cs` reads the switch before the first window is built, because a window reads its texts when it is built.
- Right to left. `MainWindow` sets `FlowDirection` from `CultureInfo.TextInfo.IsRightToLeft` (Arabic). The command bar, the three regions, the list and the dialogs mirror, because the dialogs are layers of the main window. The product names, the placeholders and the key names stay in Latin letters.
- What was reused. Where the Windows Forms window had the same phrase (a match by the English text, with the access key and a final colon or ellipsis ignored, and the same placeholders), the community text of `source/BulkCrapUninstaller/Properties/Localisable.<language>.resx` is used: 884 of 15755 texts (685 keys in each of the 23 languages; zh-Hans 44, uk 44, ja 44, fr 44, ar 44 and so on; 21 to 44 keys for each language). There are 14 keys in all languages (the names `Name` and `Value`, `Default`, `Ready`, `Uninstalling`, `Not available`, the certificate properties `Signature algorithm` and `Subject name`, and the status text with the count of uninstallers), 22 more in 18 to 22 of the 23 languages (`Version`, `Cancel`, `Unknown`, `Light`, `Dark`, `Open uninstall list`, `Save uninstall list`, `Removing leftovers`, and the names of certificate properties such as `Thumbprint`), and a few in some languages (`Issuer`, `Verified`, `Unverified`, `Good`). The keys of a language are in the comment at the top of its file. A reused text got a capital first letter where the English text has one, and `Method_Winget` stays `winget`. Some community texts were not reused and are machine translated instead: they were wrong for the Avalonia window (vi `Version` was "Certificate version"; es, pt and pt-BR `Issuer` was "Publisher"; ru `Issuer` was "Sender"), were left in English (zh-Hant `Issuer`, nl `Raw data`), had English words in brackets (vi), or did not fit the narrow certificate column (el `Unverified`).
- Length. The filter pane has a fixed width. A label of a switch has one line and an ellipsis with a tooltip, so a translation of a label keeps to the width: about 24 Latin letters at 14 pixels. The state badge of the certificate column is about 86 pixels wide at 12 pixels. The translators shortened a text where the language needs more room (for example `Certificate_CheckFailed`, `Certificate_NoCertificate`, `Toggle_HideMicrosoft`), and several badge texts are abbreviations (`Error de verif.`, `Без сертиф.`, `Εφαρμ. Store`). Sentences of the dialogs wrap and may be longer than the English text. The longest ones compared with the English text are Dutch `Properties_PageFile` (about 2.4 times), Dutch and Italian `Flow_ResultsTitle`, Portuguese and German `Export_NoFile`, and Dutch `Status_NoneSelected` (about 1.7 to 1.9 times). The checks of the next point cover the main window and the confirmation dialog. The other dialogs were not measured in other languages.
- Tests. `StringsTests` checks that the Designer class and the resource file have the same keys, that each language has each key (the list of keys that a language may inherit is empty), that no text is empty, that the placeholders (`{0}`, `{1}`, with their format) are the same as in the English text, that the product names (Bulk Crap Uninstaller, Microsoft, Windows, Mica, winget, PowerShell) and the key names (Esc) stay, that a line break is kept, and that the labels and badges stay short. `MainWindowHeadlessTests` (`LocalizationHeadlessTests.cs`) opens the window in ar, ja, de and ru and checks the texts and the flow direction, the mirrored regions, and that each region stays inside the window. The check that no text is cut (all 23 languages, at 1440 x 900 and 1040 x 560, with the confirmation dialog, the badges and the column names) needs the real font: set `BCU_DESIGN_SHOTS` to a folder, as `DESIGN.md` says. Without the variable it is reported as skipped. `Capture_localized_screens` writes screenshots of the window and of the confirmation dialog in ar, ja, de and ru (`BCU_LOCALE_SHOTS` names other languages). The captures are not committed.
- How a native speaker helps. The process is the one of the Windows Forms window (`CONTRIBUTING.md`, "How to help translate"): open the folder `source/BCU.Avalonia/Properties` in the ResxTranslator, change the column of your language, and send the changed `Strings.<language>.resx` as a pull request (or open an issue with the corrections). Do not change a placeholder such as `{0}`, a product name or a key name. Keep a label short. Remove the machine translation note from the top of a file only when a native speaker has reviewed the whole file. A new key is added to `Strings.resx` and to `Strings.Designer.cs`, and `StringsTests` then fails for each language that does not have it: add an English text to the satellite file as a first value, or a translation.

## Build and test

The project is in `source/BulkCrapUninstaller.sln` and builds with it.

```
dotnet build source\BulkCrapUninstaller.sln -c Release -p:Platform=x64
dotnet test source\BCU.Avalonia.Tests\BCU.Avalonia.Tests.csproj -c Release
```

The tests need no display. The view model tests use the fake source, the fake uninstall service and the settings store in memory. The window tests load the XAML on the Avalonia headless platform. The settings file tests write only below `%TEMP%\bcu-fixtures\avalonia-settings` and remove the folder afterwards. The uninstall list tests write only below `%TEMP%\bcu-fixtures\avalonia-list-view` and remove the folder afterwards. No test shows a file dialog or starts a browser: `FakeFilePicker` gives the path, and the start of the browser is replaced through `ToolSeams`.

The tests of `EngineUninstallService` use entries that the tests make, with uninstall commands of files that do not exist. They replace the restore points, the commands, the process list, the stop of a program and the start with administrator rights through `EngineSeams`. A test starts an uninstall task in two ways only: as a simulation of the engine, which starts no process, or with `StopStarting` set before the start, so that the engine skips every waiting entry. No test starts an uninstaller, makes a restore point, runs a command or removes a leftover.

No test stops a program. The tests of `ProcessStopper` pass their own stop action, which only records the call, and use the test process itself as the listed program. No test starts a program with administrator rights, the file manager or Registry Editor: the tests check the start data and replace the start through `EngineSeams` and `ToolSeams`. The export tests write only below `%TEMP%\bcu-fixtures\avalonia4` and remove the folder afterwards.

Three workflows in `.github/workflows` check the branch. `avalonia.yml` runs on each push to `feature/avalonia-ui` and on each pull request to it. `ci.yaml` runs on each pull request and on each push to `master`. `real-window-checks.yml` is described below.

- `avalonia.yml`, job `build-and-test` (`windows-latest`): builds both projects for x64 and runs the tests. It also publishes the application for x64 and ARM64 to a folder of the runner and fails when a helper file is missing from either folder. It uploads nothing: this is not a release.
- `avalonia.yml`, job `test-arm64` (`windows-11-arm`, a hosted Windows ARM64 runner, free for public repositories): builds and runs the same tests with `-p:Platform=ARM64` (the headless platform and the Skia assets work on ARM64, no x64 only dependency), publishes for `win-arm64`, checks that the helper programs are ARM64 files, and runs `BCU-console help`, `--version` and the read only `list`.
- `ci.yaml`, jobs `build` (`windows-2022`) and `test-arm64` (`windows-11-arm`): the job `build` builds the whole solution for Any CPU, x64 and ARM64 and runs the tests of `BulkCrapUninstallerTests`. The job `test-arm64` runs the same tests on ARM64, builds the console and its helper programs for ARM64, checks that they are ARM64 files and runs `BCU-console help`, `--version` and `list`.
- `real-window-checks.yml`: starts the published application with `--demo` on a hosted runner and measures the open window in each Windows state. It runs on a pull request or a push to `feature/avalonia-ui` that changes `source/BCU.Avalonia`, `tools/ci/real-window-check.ps1` or the workflow, and by hand from the default branch. See "Verification status".

On 2026-12-27 the x64 job and the ARM64 job each ran 1044 Avalonia tests: 1033 passed, 11 skipped, 0 failed. Each of the 11 skipped tests needs `BCU_DESIGN_SHOTS` (see `DESIGN.md`, section 7). With the text size setting and the last used column, a local run had 1077 Avalonia tests: 1066 passed, 11 skipped, 0 failed, and 2870 tests of `BulkCrapUninstallerTests`: 2867 passed, 3 skipped, 0 failed.

## Publish

```
dotnet publish source\BCU.Avalonia -c Release -r win-x64 --self-contained -o bin\publish-avalonia\win-x64
dotnet publish source\BCU.Avalonia -c Release -r win-arm64 --self-contained -o bin\publish-avalonia\win-arm64
```

Do not give `-p:Platform`. The command publishes the program, `BCU-console.exe` and the helper programs that the engine starts into the one folder. The engine looks for them next to the program, so a folder without them lists fewer applications. They are `ScriptHelper.exe`, `StoreAppHelper.exe`, `SteamHelper.exe`, `OculusHelper.exe`, `EpicHelper.exe`, `WinUpdateHelper.exe`, `UninstallerAutomatizer.exe`, `UniversalUninstaller.exe` and `WingetHelper\WingetHelper.exe` (WingetHelper has its own folder because it needs a different Windows SDK projection). The project references them with `ReferenceOutputAssembly="false"`, and the target `PublishHelperPrograms` publishes each of them to the same folder with the same runtime and the same self-contained setting, as `publish.bat` does for the Windows Forms release. `-p:PublishHelpers=false` skips that target.

`publish.bat` and the solution publish still do not put the project into a release: `publish.bat` finds the programs of a release by the text of the `OutputType` element, and this project takes it from a property.

When a helper file is missing, the status bar of the window names the files, for example `Ready. Some sources could not be read: ScriptFactory. Helper files are missing next to the program: ScriptHelper.exe. ...`. `HelperPrograms.RequiredFiles` is the list; a test keeps it equal to the project references, to the programs that the engine starts and to the check of the workflow.

## Sample data

`BCU.Avalonia.exe --sample-data` opens the window with the fixed list of `FakeApplicationSource`. No scan of the computer runs. An uninstall in this mode uses `FakeUninstallService`: the flow shows every step, and nothing on the computer changes.

`BCU.Avalonia.exe --demo` opens the window with 80 made-up applications (`FakeApplicationSource.CreateDemoData`). The list has every certificate state, protected items, system components, tweaks, Windows Store apps, unregistered applications and applications with an uninstaller that is not valid. The title of the window ends with "demo data". The services are the same as for `--sample-data`: no scan runs, no file is written, no program starts and nothing on the computer changes. Use this mode for screenshots and for design checks. The switch `--culture=<name>` combines with both modes (see "Languages").

## Verification status

State on 2026-12-27. `DESIGN.md`, sections 7, 9 and 11, has the measured values.

Verified:

| Check | Where it runs | What it covers |
|---|---|---|
| Headless tests (`BCU.Avalonia.Tests`) | `avalonia.yml`, on each push and pull request: x64 on `windows-latest` and ARM64 on `windows-11-arm` | View models, services with fakes, settings files, the engine services with every access to the system replaced, the layout of the window, keys, focus, UI Automation names and values on the Avalonia headless platform, contrast calculated from the palette, and the 23 language files. 1044 tests: 1033 passed, 11 skipped, 0 failed, on both runners. Each skipped test needs `BCU_DESIGN_SHOTS` and the real font. |
| Real window on a hosted runner, x64 | `real-window-checks.yml`, leg `x64` (`windows-latest`) | The published application with `--demo` in a real Windows session. The script sets Windows to light, to dark, and to the four contrast themes (High Contrast Black, High Contrast White, High Contrast #1, High Contrast #2). It sets the display scale to 100, 125, 150 and 200 percent. It measures real pixels (text contrast, glyph colors, selected row, check box outline, focus outline), the UI Automation tree (names, control sizes, Tab order) and that the window follows a change of the Windows state while it runs. |
| ARM64 test run | `avalonia.yml` and `ci.yaml`, job `test-arm64` (`windows-11-arm`) | The same tests as x64, the publish for `win-arm64`, the machine type of each program, and `BCU-console help`, `--version` and `list`. The tests of `BulkCrapUninstallerTests` also run there. |
| The solid fallback of the window (Mica) | `real-window-checks.yml`, x64 | The band at the edge of the window is exactly COLOR_WINDOW on two different wallpapers in the four contrast themes, and the solid color (#F3F3F3 within 1 level in Light, #202020 in Dark) with transparency effects off, running and after a fresh start, and with the switch Mica background off. |
| Scale matrix with the real font | A local run with `BCU_DESIGN_SHOTS`, 2026-12-26 | The four `Display_scale_matrix_*` tests: text, contrast and focus outline in the pixels, at four scales, three density levels and two window sizes, in light, dark and two contrast themes. The workflow runs skip them. |

Partly verified:

| Check | What is missing |
|---|---|
| Real window on a hosted runner, ARM64 (`windows-11-arm`) | A first-run screen of Windows ("Microsoft account", window class `Shell_OOBEProxy`) covers the application. The script records the pixel checks as not testable. The checks of UI Automation run: window DPI, sizes, the 12 buttons of the command bar and the details pane, the minimum size. |

Not verified:

| What | Why |
|---|---|
| What Narrator says | The tests and the script read the UI Automation names, values and states. No check runs a screen reader, and a test cannot read speech. |
| The Mica material (the blur of the wallpaper) | Not testable on the hosted runners: x64 is Windows Server 2025 build 26100 with the Hyper-V video adapter and no GPU, and the band at the edge of the window is #F2F2F2 (Light) and #202020 (Dark) on a red and on a blue wallpaper, so it does not follow the wallpaper. With the switch Mica background off the band is the exact solid #F3F3F3, so the window takes the Mica path with the switch on and the system supplies a flat color. ARM64 is covered by the first-run screen. See `DESIGN.md`, section 9, "Mica". |
| More than one monitor | The hosted runner has one virtual display. No check moves the window between monitors with different scales, or changes the scale while the window runs (`WM_DPICHANGED`). |
| The color of a link in a contrast theme (`COLOR_HOTLIGHT`) | The main window shows no link, so the script has nothing to measure. The map to `COLOR_HOTLIGHT` is in `Fluent2HighContrast` and in a unit test. |
| A native review of the translations | No native speaker has read the 23 languages. The texts are machine translations. The audit of 2026-12-26 was done by language-model readers and does not cover the texts added after that day. |
| A physical monitor | The hosted runner has a virtual display. The font drawing of a real panel, the scales 175 percent and above 200 percent, and the window size at 200 percent on a screen that is smaller than the minimum size are not tested. |
| An uninstall of a real application | The tests replace every access to the system. The repository has no record of a real uninstall, restore point, command or leftover removal with this window. |

## Design

`DESIGN.md` in this folder is the design specification of the window: the rules, the theme files and the checks. The Fluent 2 skill in `doc/design/skill/` holds the tokens and the style of each control; `Themes/Fluent2/` is its output for this application (light, dark and the contrast themes of Windows). `Themes/DesignTokens.axaml` holds the tokens of this application only. `Views/MainWindow.axaml` and the two dialog views have no fixed spacing, size, radius, font size or color, and `DesignTokenTests` fails when one is added.
