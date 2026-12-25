# BCU.Avalonia

The Avalonia user interface of Bulk Crap Uninstaller. It is a work in progress on the `feature/avalonia-ui` branch. The Windows Forms application stays the supported user interface.

The design is in `doc/design/avalonia-main-window/`.

## What it does now

- Shows the installed applications in one window: search, quick filters by certificate state, "Show in list" switches, a details pane.
- Reads the list from the `UninstallTools` engine. It only reads.
- Has a light, a dark and a system theme, and a Mica or solid window background. Mica needs Windows 11. The window uses the solid background when the system has no Mica.
- Uninstalls the checked applications and removes their leftovers. See "Uninstall".

The uninstall code was not run against real applications. The tests use a fake service. Check it on a test machine before any use.

## Structure

| Folder | Content |
|---|---|
| `Models` | `ApplicationInfo`, the data of one application as the window shows it. It has no reference to the engine. |
| `Services` | `IApplicationSource` and its two implementations. `EngineApplicationSource` calls the engine. `FakeApplicationSource` returns a fixed list for the designer, the tests and the sample data switch. `IUninstallService` and its two implementations: `EngineUninstallService` calls the engine, `FakeUninstallService` acts out an uninstall and changes nothing. `EngineSession` holds the applications of the last scan for both engine services. |
| `ViewModels` | The logic of the window: filters, groups, selection, status texts, and the uninstall flow (`UninstallFlowViewModel`). No Avalonia types. |
| `Views` | The XAML of the window and the code that applies the theme and the window material. |
| `Properties` | `Strings.resx`, all texts of the user interface. |

The user interface reaches the engine only through `IApplicationSource` and `IUninstallService`.

## Uninstall

The check box of a row marks the application. The command bar and the status bar show the number of marked applications. "Uninstall" and "Uninstall quietly" open the same flow over the window. The second one starts with the quiet choice on.

1. Confirmation. It lists each marked application with its method (Quiet, Loud, winget, Store removal, Folder delete) and its state. A protected application, an application with an invalid uninstaller and an application whose folder must not be deleted are shown as Skipped with the reason. They are never run. A switch selects quiet uninstallers where they exist. Nothing runs before the "Uninstall" button of this step.
2. Progress. One row for each application with its status. "Cancel uninstall" skips the waiting applications. A running uninstaller is not stopped: it gets 60 seconds to finish, then it is left running and reported as "Still running". The window does not close while an uninstall runs.
3. Results. Completed, Failed, Skipped, Protected, Invalid or Still running for each application, with the error text. A failed folder delete lists the files and folders that were not deleted, with the reason for each.
4. Leftovers. "Look for leftovers" runs the leftover scan of the engine for the applications whose uninstall is verified. The items are grouped by confidence. Each item shows its path, its kind, its application and its confidence as text. The items with the confidence Good and Very good are selected, as in the Windows Forms window. "Select Very good only" gives the selection of the console default (`/J` without a level). No command selects Questionable items: the user selects such an item one at a time, and then one more confirmation line must be checked before the delete button works. Bad and Unknown items are shown and are never deleted: the service refuses them also. A protected item cannot be selected.
5. Leftover results. Deleted, Failed, Protected, Already removed or Not reached for each item, and the folder of the registry backup.

The list of applications is read again when the flow closes after a run.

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

An uninstall needs administrator rights. The program starts without elevation, so the service refuses to start an uninstall and the status bar gives the reason.

### Not built yet

- The choice of the removal scope of a Store app (this user or all users, deprovision). A Store app is removed with the default scope of the engine.
- Restore points, and the commands before and after an uninstall.
- The check for running processes before leftovers are deleted.
- A simulation mode, the count of concurrent uninstallers and the other uninstall settings of the Windows Forms window. The engine defaults apply.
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

The tests need no display. The view model tests use the fake source and the fake uninstall service. The window tests load the XAML on the Avalonia headless platform. No test starts an uninstall, a leftover scan or a removal of `EngineUninstallService`.

The project has `IsPublishable` set to false, so `publish.bat` and the solution publish do not put it into a release.

## Sample data

`BCU.Avalonia.exe --sample-data` opens the window with the fixed list of `FakeApplicationSource`. No scan of the computer runs. An uninstall in this mode uses `FakeUninstallService`: the flow shows every step, and nothing on the computer changes.
