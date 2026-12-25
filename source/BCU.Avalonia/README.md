# BCU.Avalonia

The Avalonia user interface of Bulk Crap Uninstaller. It is a work in progress on the `feature/avalonia-ui` branch. The Windows Forms application stays the supported user interface.

The design is in `doc/design/avalonia-main-window/`.

## What it does now

- Shows the installed applications in one window: search, quick filters by certificate state, "Show in list" switches, a details pane.
- Reads the list from the `UninstallTools` engine. It only reads.
- Has a light, a dark and a system theme, and a Mica or solid window background. Mica needs Windows 11. The window uses the solid background when the system has no Mica.

The uninstall and quiet uninstall actions are not implemented. Their buttons are disabled.

## Structure

| Folder | Content |
|---|---|
| `Models` | `ApplicationInfo`, the data of one application as the window shows it. It has no reference to the engine. |
| `Services` | `IApplicationSource` and its two implementations. `EngineApplicationSource` calls the engine. `FakeApplicationSource` returns a fixed list for the designer, the tests and the sample data switch. |
| `ViewModels` | The logic of the window: filters, groups, selection, status texts. No Avalonia types. |
| `Views` | The XAML of the window and the code that applies the theme and the window material. |
| `Properties` | `Strings.resx`, all texts of the user interface. |

The user interface reaches the engine only through `IApplicationSource`.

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

The tests need no display. The view model tests use the fake source. The window tests load the XAML on the Avalonia headless platform.

The project has `IsPublishable` set to false, so `publish.bat` and the solution publish do not put it into a release.

## Sample data

`BCU.Avalonia.exe --sample-data` opens the window with the fixed list of `FakeApplicationSource`. No scan of the computer runs.
