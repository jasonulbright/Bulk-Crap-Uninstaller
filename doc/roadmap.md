# Roadmap

This page lists planned work for this fork. It is a plan, not a promise of dates. Finished work is in `CHANGELOG.md`.

## Planned

### Avalonia user interface

A second user interface on Avalonia, next to the Windows Forms one. The goal is a modern look, better scaling on high DPI screens, and a path to other platforms for the parts that do not depend on Windows.

- Branch: `feature/avalonia-ui` (long-lived, not merged into `master` until it reaches parity).
- Design study: `doc/design/avalonia-main-window/` on that branch.
- Approach: a thin user interface over the existing `UninstallTools` engine. The engine, the safety rules and the console stay as they are.
- First milestone: the main window with list, filters, selection, details and the uninstall and quiet uninstall actions.
- Status: the project skeleton is on the branch (`source/BCU.Avalonia` and `source/BCU.Avalonia.Tests`). The main window has the search box, the quick filters, the program list, the details pane, the theme switch and the Mica or solid background switch. It reads the list of applications from the engine. The uninstall and quiet uninstall actions are not implemented: their buttons are disabled.

## Known gaps

- The Windows Forms window has not been checked at 150 and 200 percent display scaling.
- The installer script is compiled but has not been run on a test machine.
- New interface strings are machine translated and need review by native speakers.
- Uninstallers that have no quiet mode (for example InstallShield InstallScript) are skipped in unattended quiet runs. They run only with their own dialogs.
- The manual `doc/BCU_manual.odt` needs its table of contents page numbers recalculated.
