# Avalonia main window mockup

Design study for a cross-platform user interface on Avalonia. It recreates the main window of BCU 6.3 with a Windows 11 Fluent look.

## Files

- `main-window.dc.html`: the mockup, one self-contained Design Component page (1440 x 900). It has a light and a dark theme, a Mica (Windows 11 window material) or solid background, live search, quick filter chips, row selection, a details pane and a size map.

## Data

The 76 rows come from `BCU-console list /F=json --quiet` on a Windows 11 test machine with the default view (no system components, no protected items). Names, publishers, versions, dates, sizes and uninstaller types are real. The JSON export has no certificate field, so the certificate state is taken from the colors in a screenshot of the 6.3 window, and it is approximate.

## Intent

- Same functions as the current window. Nothing is removed.
- Search moves to the title bar. The filter panel becomes toggles.
- Quick filter chips with counts replace the Quick filters menu.
- The certificate state is a text badge on each row, so color is never the only signal. Rows are fully enclosed rounded rectangles, as in Fluent list controls. No edge strips or open-sided bars.
- Rarely used columns (startup, 64-bit, uninstall command, about URL, install source) move to a details pane.
- The user interface stays a thin layer on the existing `UninstallTools` engine. The engine, the safety rules and the console do not change.

## Status

The project skeleton exists: `source/BCU.Avalonia` (the application) and `source/BCU.Avalonia.Tests` (its tests). See `source/BCU.Avalonia/README.md` and `doc/roadmap.md`.

Built from this mockup: the search box in the title bar, the quick filter chips, the program list with enclosed rounded rows and slim letter headers, the certificate badge, the "Show in list" switches, the details pane, the status bar, light and dark themes, Mica and solid backgrounds.

Built after the skeleton: the uninstall and quiet uninstall actions. They open a flow over the window: confirmation, progress, results and leftovers. Each row of the flow is an enclosed rounded rectangle, and each state and each confidence level is a text. See `source/BCU.Avalonia/README.md`.

Built after that: the size map, the Properties, Modify, MsiExec, Help and About commands, the startup manager, the view bar with the advanced filter, the column chooser, the density setting, the icon size setting, the support and update link columns, and texts in 23 languages. The comparison with the Windows Forms window is in `doc/design/avalonia-parity.md`.

Not built yet: the search options, the "After uninstall" settings, the Settings window of the Windows Forms application, and the other features that the parity page marks Missing.

Differences from the mockup:

- Two more certificate states. "No certificate" is for an uninstaller that has no certificate. "Could not check" is for a certificate that could not be read or verified. The mockup has four states because its data came from a screenshot. Each state has a quick filter chip, so the counts of the chips add up to "All". The "Could not check" chip shows only when it has applications.
- The list column is a card with an outline on all four sides. The title bar, the command bar and the status bar have no separator lines, so that no element has a border on one side only.
- A click on a row shows its details. The check box of the row marks it for the next action.
- The theme and background switches are in the left pane under "Appearance".
- The smallest text is 12 (mockup: 11). This is the smallest size that Fluent 2 permits. The corner radius of 6 and the control height of 36 are the values of the mockup. The window uses the stock values (radius 4, height 32) by default, and the mockup values are its Comfortable density level. See `source/BCU.Avalonia/DESIGN.md`.
- The mockup uses one fixed accent color. The window uses the accent color of Windows, as stock Fluent 2 does.
- The Publisher, Version and Installed columns hide in a narrow window, so the name stays readable. The quick filter chips wrap to more lines.
- The icons are glyphs of Segoe Fluent Icons. The title bar shows the application icon.
- The outline of a chip and the colors of the dots and the letter tiles are darker, so that they have the necessary contrast.

Both themes are approved: light with Mica (default) and dark with Mica. The dark view is the same file with the theme set to dark.
