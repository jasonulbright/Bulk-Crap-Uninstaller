# Roadmap

This page lists planned work for this fork. It is a plan, not a promise of dates. Finished work is in `CHANGELOG.md`.

## Planned

### Avalonia user interface

A second user interface on Avalonia, next to the Windows Forms one. The goal is a modern look, better scaling on high DPI screens, and a path to other platforms for the parts that do not depend on Windows.

- Branch: `feature/avalonia-ui` (long-lived, not merged into `master` until it reaches parity).
- Design study: `doc/design/avalonia-main-window/` on that branch.
- Approach: a thin user interface over the existing `UninstallTools` engine. The engine, the safety rules and the console stay as they are.
- First milestone: the main window with list, filters, selection, details and the uninstall and quiet uninstall actions.
- Status: the project skeleton is on the branch (`source/BCU.Avalonia` and `source/BCU.Avalonia.Tests`). The main window has the search box, the quick filters, the program list, the details pane, the theme switch and the Mica or solid background switch. It reads the list of applications from the engine.
- Status of the uninstall: the uninstall and quiet uninstall actions are wired to the engine through `IUninstallService`: confirmation with the method and the state of each application, progress with cancel, results, and a leftovers step. The code path is the one of the console. The tests use a fake service. The application was not run and no real uninstall was made with it, so this part needs a check on a test machine before any use. Not built yet: the removal scope of Store apps, restore points, the commands before and after an uninstall, the check for running processes before leftovers are deleted, and a simulation mode.

## Known gaps

- The Windows Forms window has not been checked at 150 and 200 percent display scaling.
- The installer script is compiled but has not been run on a test machine.
- New interface strings are machine translated and need review by native speakers.
- Uninstallers that have no quiet mode (for example InstallShield InstallScript) are skipped in unattended quiet runs. They run only with their own dialogs.
- The manual `doc/BCU_manual.odt` needs its table of contents page numbers recalculated.
