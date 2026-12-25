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

Design only. No Avalonia project exists yet. See `doc/roadmap.md`.

Both themes are approved: light with Mica (default) and dark with Mica. The dark view is the same file with the theme set to dark.
