# BCU.Avalonia

The Avalonia user interface of Bulk Crap Uninstaller. It is a work in progress on the `feature/avalonia-ui` branch. The Windows Forms application stays the supported user interface.

The design is in `doc/design/avalonia-main-window/`.

## What it does now

- Shows the installed applications in one window: search, quick filters by certificate state, "Show in list" switches, a details pane.
- Reads the list from the `UninstallTools` engine. It only reads.
- Has a light, a dark and a system theme, and a Mica or solid window background. Mica needs Windows 11. The window uses the solid background when the system has no Mica.
- Sorts the list by name, publisher, size or install date.
- Shows a size map in place of the list. See "Size map".
- Keeps the theme, the window background, the filters, the sort order, the size map switch and the window size between runs. See "Saved settings".
- Uninstalls the checked applications and removes their leftovers, with a simulation, a restore point, a check for running programs, the removal scope of Store apps, and commands before and after the uninstall. See "Uninstall".

The uninstall code was not run against real applications. The tests use a fake service, or the engine service with every access to the system replaced. Check it on a test machine before any use.

## Structure

| Folder | Content |
|---|---|
| `Models` | `ApplicationInfo`, the data of one application as the window shows it. `AppSettings`, the saved settings. `UninstallOptions` and the other data of an uninstall. No reference to the engine. |
| `Services` | `IApplicationSource` and its two implementations. `EngineApplicationSource` calls the engine. `FakeApplicationSource` returns a fixed list for the designer, the tests and the sample data switch. `IUninstallService` and its two implementations: `EngineUninstallService` calls the engine, `FakeUninstallService` acts out an uninstall and changes nothing. `EngineSession` holds the applications of the last scan for both engine services. `EngineSeams` holds the parts of the uninstall service that reach the system outside the uninstall task: restore points, external commands, the process list. `ISettingsStore` and its two implementations: `JsonSettingsStore` reads and writes the settings file, `InMemorySettingsStore` keeps the settings for one run. |
| `ViewModels` | The logic of the window: filters, groups, selection, status texts, and the uninstall flow (`UninstallFlowViewModel`). No Avalonia types. |
| `Views` | The XAML of the window and the code that applies the theme, the window material and the saved window size. `FractionPanel` gives a bar of the size map its length. |
| `Properties` | `Strings.resx`, all texts of the user interface. |

The user interface reaches the engine only through `IApplicationSource` and `IUninstallService`, and the settings file only through `ISettingsStore`.

## Saved settings

The file is `%LOCALAPPDATA%\BCU-Avalonia\settings.json`. It holds the theme, the window background, the quick filter, the "Show in list" switches, the sort order, the size map switch, the window size and the maximized state. Each change is saved at once. The window size is saved when the window closes.

- A file that is missing, damaged, not readable or larger than 64 KiB gives the defaults. A value that is out of range gives the default of that value.
- A save that fails does not stop the program. The settings then stay for this run only.
- The file holds no search text, no uninstall option and no command. A command runs with the rights of the program, so it is never read from a file.
- `--sample-data` uses `InMemorySettingsStore`: it reads and writes no file.
- The position of the window is not saved.

## Size map

The "Size map" switch in the "Show in list" pane shows one row for each application that passes the filters and has a size, the largest first. A row has a check box, the name, the size and the share of the shown size as text, and one bar. The length of the bar is the size in relation to the largest shown application.

- Each bar is one closed rounded rectangle with a border on all four sides. All bars have the same color, so no information is only in a color.
- An application with no size has no row. The line above the rows gives the number of such applications.
- A row is a list item: the arrow keys move between rows, and a selected row fills the details pane. The accessible name of a row is its name, its size and its share.
- The check box of a row is the check box of the same application in the list.

## Uninstall

The check box of a row marks the application. The command bar and the status bar show the number of marked applications. "Uninstall" and "Uninstall quietly" open the same flow over the window. The second one starts with the quiet choice on.

1. Confirmation. It lists each marked application with its method (Quiet, Loud, winget, Store removal, Folder delete) and its state. A protected application, an application with an invalid uninstaller and an application whose folder must not be deleted are shown as Skipped with the reason. They are never run. A switch selects quiet uninstallers where they exist. The options are also in this step (see "Options"). Nothing runs before the "Uninstall" button of this step.
2. Progress. One row for each application with its status. "Cancel uninstall" skips the waiting applications. A running uninstaller is not stopped: it gets 60 seconds to finish, then it is left running and reported as "Still running". The window does not close while an uninstall runs.
3. Results. Completed, Failed, Skipped, Protected, Invalid or Still running for each application, with the error text. A failed folder delete lists the files and folders that were not deleted, with the reason for each.
4. Leftovers. "Look for leftovers" runs the leftover scan of the engine for the applications whose uninstall is verified. The items are grouped by confidence. Each item shows its path, its kind, its application and its confidence as text. The items with the confidence Good and Very good are selected, as in the Windows Forms window. "Select Very good only" gives the selection of the console default (`/J` without a level). No command selects Questionable items: the user selects such an item one at a time, and then one more confirmation line must be checked before the delete button works. Bad and Unknown items are shown and are never deleted: the service refuses them also. A protected item cannot be selected.
5. Leftover results. Deleted, Failed, Protected, Already removed or Not reached for each item, and the folder of the registry backup.

The list of applications is read again when the flow closes after a run. It is not read again after a simulation.

### Options

The options are in the confirmation step. They return to their defaults each time the flow opens. They are not saved.

| Option | Default | What it does |
|---|---|---|
| Simulate | Off | Runs the simulation of the engine, the same as the console switch `/N` (`BulkUninstallConfiguration.Simulate`). No uninstaller starts, no restore point is made and no command runs. The results name what a real run does. The leftovers step is a preview: it scans for the applications of the simulation, selects nothing and deletes nothing, and the service refuses a removal. A simulation needs no administrator rights. |
| Create a restore point | Off | Uses `Klocman.IO.SysRestore`, the code that the Windows Forms window uses. The restore point starts before the commands and the uninstall, and ends after the commands that follow the uninstall. When system restore is not available or Windows refuses the restore point, nothing starts: each application is reported as Skipped with the reason. The Windows Forms window asks the user in this case. That code sets the Windows value `SystemRestorePointCreationFrequency` to 3 minutes, the value of the Windows Forms window. |
| Check for running programs | On | Before the start, lists the programs that run from the install folder or the uninstaller folder of an application that the plan runs, and the programs that loaded a file from these folders. The filter rules are `ProcessPathFilter` of the engine. The window lists the programs and does not start until the user closes them and starts again, or checks the confirmation line. The window never stops a program. |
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

An uninstall needs administrator rights. The program starts without elevation, so the flow then opens for a simulation only: the simulation switch is on and locked, and the confirmation step gives the reason. The service also refuses a real run without the rights.

### Not built yet

- The check for running programs before leftovers are deleted. The check runs before the uninstall only.
- Stopping the running programs from the window. The user closes them.
- A restart of the program with administrator rights from the window.
- The count of concurrent uninstallers and the other uninstall settings of the Windows Forms window. The engine defaults apply.
- Saved uninstall options and saved commands.
- A tree map with nested rectangles, and sizes of single folders. The size map uses the size that the engine gives for each application.
- Translations. The new texts are in `Strings.resx` in English only.
- Texts of the engine (errors, refusal reasons, reasons that an uninstall is not verified) are shown as the engine gives them. Some name switches of the console.

## Texts

Every text that the user sees is in `Properties/Strings.resx`.

- In XAML: `Text="{x:Static p:Strings.Command_Reload}"`.
- In code: `Strings.Command_Reload`, with `string.Format` for a text that has a value in it.
- A translation is a file `Strings.<language>.resx` next to `Strings.resx`, as in the other projects.

`Strings.Designer.cs` is the generated class of `Strings.resx`. Visual Studio writes it again when the resource file changes. After a change by hand, add the same property to `Strings.Designer.cs`. Two tests compare the class with the resource file.

## Build and test

The project is in `source/BulkCrapUninstaller.sln` and builds with it.

```
dotnet build source\BulkCrapUninstaller.sln -c Release -p:Platform=x64
dotnet test source\BCU.Avalonia.Tests\BCU.Avalonia.Tests.csproj -c Release
```

The tests need no display. The view model tests use the fake source, the fake uninstall service and the settings store in memory. The window tests load the XAML on the Avalonia headless platform. The settings file tests write only below `%TEMP%\bcu-fixtures\avalonia-settings` and remove the folder afterwards.

The tests of `EngineUninstallService` use entries that the tests make, with uninstall commands of files that do not exist. They replace the restore points, the commands and the process list through `EngineSeams`. A test starts an uninstall task in two ways only: as a simulation of the engine, which starts no process, or with `StopStarting` set before the start, so that the engine skips every waiting entry. No test starts an uninstaller, makes a restore point, runs a command or removes a leftover.

The workflow `.github/workflows/avalonia.yml` builds both projects for x64 and runs the tests on each push to `feature/avalonia-ui` and on each pull request to it. It publishes nothing.

The project has `IsPublishable` set to false, so `publish.bat` and the solution publish do not put it into a release.

## Sample data

`BCU.Avalonia.exe --sample-data` opens the window with the fixed list of `FakeApplicationSource`. No scan of the computer runs. An uninstall in this mode uses `FakeUninstallService`: the flow shows every step, and nothing on the computer changes.
