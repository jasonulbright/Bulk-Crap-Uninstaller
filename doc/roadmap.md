# Roadmap

This page lists planned work for this fork. It is a plan, not a promise of dates. Finished work is in `CHANGELOG.md`.

## Planned

### Avalonia user interface

A second user interface on Avalonia, next to the Windows Forms one. The goal is a modern look, better scaling on high DPI screens, and a path to other platforms for the parts that do not depend on Windows.

- Branch: `feature/avalonia-ui` (long-lived, not merged into `master` until it reaches parity).
- Design study: `doc/design/avalonia-main-window/` on that branch.
- Approach: a thin user interface over the existing `UninstallTools` engine. The engine, the safety rules and the console stay as they are.
- First milestone: the main window with list, filters, selection, details and the uninstall and quiet uninstall actions.
- Status of the window: the window is built on the branch (`source/BCU.Avalonia` and `source/BCU.Avalonia.Tests`). It has the search box, the quick filters, the views, the advanced filter with uninstall list files, the program list with 22 optional columns, the details pane, the size map, the startup manager, and the command dialogs (Properties, Modify, MsiExec, uninstall by window, folder or file, manual uninstall, scripts, Help and About). It has a light, a dark and a system theme, the Windows contrast themes, Mica or a solid background, three density levels, three icon sizes, and texts in 23 languages. It reads the list of applications from the engine. `source/BCU.Avalonia/README.md` describes each part. `doc/design/avalonia-parity.md` compares the window with the Windows Forms window, feature by feature, and gives the counts of Done, Partial, Missing and Not planned.
- Status of the uninstall: the uninstall and quiet uninstall actions are wired to the engine through `IUninstallService`: confirmation with the method and the state of each application, progress with cancel, results, and a leftovers step. The code path is the one of the console. The confirmation step has these options: a simulation (the simulation of the engine, as the console switch `/N`), a restore point, a check for running programs before the start, the removal scope of Store apps (decided by the removal planner of the engine), and commands before and after the uninstall. The check for running programs also runs before leftovers are deleted, and the window can stop the programs that it listed. The repository has no record of an uninstall, a restore point or a command that this window made on a real application, so this part needs a check on a test machine before any use. Not built yet: the other uninstall settings of the Windows Forms window (concurrent uninstallers, intelligent sorting, quiet automation, prevention of shutdown).
- Status of the settings and the size map: the theme, the window background, the density, the icon size, the filters, the view, the columns, the sort order, the list options and the window size and position are saved in a JSON file below the local application data folder of the user. The list can be sorted by name, publisher, certificate, version, install date, size, support link or update link. A size map shows the applications as sorted bars with text labels. The settings of the Windows Forms window that are not built are listed in the "Settings" part of the parity page.
- Continuous integration: three workflows run on the branch and on pull requests to it.
  - `.github/workflows/avalonia.yml` builds the two Avalonia projects for x64 on `windows-latest`, runs the headless tests, publishes the application for x64 and ARM64 and checks that the helper programs are in both folders. Its job `test-arm64` builds and runs the same tests on a hosted Windows ARM64 runner (`windows-11-arm`), publishes for ARM64, checks that the programs are ARM64 files and runs `BCU-console help`, `--version` and `list`.
  - `.github/workflows/ci.yaml` builds the solution for Any CPU, x64 and ARM64 and runs the tests of `BulkCrapUninstallerTests` on `windows-2022`. Its job `test-arm64` runs the same tests on `windows-11-arm`, builds the console and its helper programs for ARM64, and runs `BCU-console help`, `--version` and `list`. This workflow also runs on `master`.
  - `.github/workflows/real-window-checks.yml` publishes the application, starts it with `--demo` on a hosted runner (x64 on `windows-latest`, ARM64 on `windows-11-arm`), puts Windows into light, dark and the four contrast themes, and sets the display scale to 100, 125, 150 and 200 percent. It measures the pixels and the UI Automation tree of the open window. On the ARM64 runner the pixel checks are not testable, because a first-run screen of Windows covers the application. `source/BCU.Avalonia/README.md`, "Verification status", lists what these checks cover and what they do not.

## Feature requests

The decision for each deferred feature request of the upstream backlog is in [design/feature-request-decisions.md](design/feature-request-decisions.md).

## Known gaps

- The Windows Forms window has not been checked at 150 and 200 percent display scaling.
- The installer script is compiled but has not been run on a test machine.
- New interface strings are machine translated and need review by native speakers. This applies to the Windows Forms window and to the 23 languages of the Avalonia window.
- Uninstallers that have no quiet mode (for example InstallShield InstallScript) are skipped in unattended quiet runs. They run only with their own dialogs.
- The manual `doc/BCU_manual.odt` needs its table of contents page numbers recalculated.
