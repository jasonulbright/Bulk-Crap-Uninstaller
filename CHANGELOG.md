# Changelog

User-visible changes to this fork of Bulk Crap Uninstaller. Numbers in parentheses are pull requests in this repository.

## Unreleased

Changes since v6.3. No release or version number has been assigned.

### Fixes

- Reject a drive root as install location and as Program Files folder (#3).
- Open registry keys for writing in ScriptHelper tweaks (#2).
- Fix parsing of winget uninstall strings (#1) and Chocolatey package lists (#11).
- Fix Scoop detection and uninstall issues (#6).
- Fix the install date of Steam entries (#17).
- Stop the UninstallerAutomatizer daemon from spinning after a client disconnects (#14).
- Add a timeout to helper program calls (#15).
- Use a longer stall limit for uninstallers that use CPU without I/O (#22).
- Protect the installed .NET runtime that BCU runs on (#20).
- Skip symbolic links and junctions when scanning for applications (#19).
- Do not match generic names such as "Update" to product names (#13).
- Match running processes, targeted folders and install locations by whole path segments (#26, #47, #53).
- Find external commands in system and absolute path directories (#59).
- Select only the checked rows that the application list shows (#56).
- Ask for confirmation before Esc closes the leftover window with rows selected (#18).
- Open the location of a startup entry only for a path that exists (#62).
- Do not take the publisher from the unchanged version info of a runtime (#68).
- Run the unchanged NSIS command on the retry, not on the first run (#71).
- Do not treat a missing folder as a system directory (#72).
- Scale list icons and first-start wizard pages for the window DPI (#7).
- Add greater than and less than comparisons to list filters (#50).
- Find the virtual list size field of ListView on .NET (#51).
- Give the main toolbar an accessible name and role (#16) and put the auto-close check box last in the tab order of its panel (#70).
- Add settings for the address of the online search (#61), a list of folders that the drive scan skips (#55), and an option to close the uninstall progress window when the task is done (#58).

### Command line

- BCU-console runs unattended: no dialogs, and no elevation for read-only commands (#28).
- Stable exit-code table and JSON output (#35).
- Query filters and selection by name, GUID, key or publisher (#40).
- Add `junk scan`, and `junk remove` limited to `--orphans` and to the cleanup after `uninstall /J`, which now removes the leftovers only of applications whose uninstall is verified, backs up registry items first and never deletes protected locations (#43).
- Add the `winget` scan source and `--winget`, `--store-components` and `--exclude-dir`, so that the console can use the scan options of the window (#99).
- Do not run the uninstaller of a protected or invalid application, and add `--include-protected` (#100).
- Let running uninstallers finish for up to 60 seconds when the console is cancelled, and report the ones that still run (#101).
- Report a Chocolatey junk command that exits with an error as failed (#102).
- Count items that were already removed in the junk summary, and make the help for exit code 5 match the code (#103).
- Find every path in a registry value, also with forward slashes, when `junk remove --orphans` checks which folders the registry points to (#104).

### Store apps

- Add a JSON line protocol to the Store app helper and a Store package model (#29, #31).
- List Store apps of all users when elevated (#37).
- Use the package install date and version, and list packages without a folder (#34).
- Plan removal safely and ask for the removal scope (#39).
- Opt-in deprovisioning and an option to list Store package components (#42).
- Show Store app details in the list, add scan options and a scan notice (#69).

### winget

- Start winget by its resolved path and report when it is missing (#32).
- Mark entries that were uninstalled through winget and record their product code (#33).
- Run winget with a timeout, process tree kill and exit code mapping (#36).
- Build winget uninstall commands from the product code and report winget exit codes (#38).
- Add a winget helper that reads the installed packages through the Windows Package Manager COM API and match them to uninstaller entries (#45).
- Show winget ID, source and available version, and add winget settings (#54).
- Fall back to the application's own uninstaller when winget refuses, and add an opt-in to prefer winget (#63).

### Leftover detection

- Classify how far an install location can be trusted, and connect junk scanners by install location only when it is trusted (#46, #48).
- Guard against implausible registry result sets and container keys (#49).
- Match data folders named like the install folder in the drive junk scanner (#27) and harden the install folder name rule against shared and publisher folders (#30).
- Compare the Windows directory case-insensitively (#9).
- List leftovers when all of them have low confidence (#64).
- Do not select leftovers shared with another installed version by default (#65).
- Find file association leftovers in the registry (#66).

### Dark mode

- Add a color mode setting (System, Light, Dark) that is applied at startup (#52).
- Make list colors readable in dark mode (#57).
- Replace fixed label and separator colors on dark backgrounds (#60).

### Build

- Target .NET 10 and update CI, the publish script and the installer (#12).
- Target Windows SDK 10.0.19041 so that newer package APIs can be used (#41).
- Replace COM references with managed code and late binding, so the solution builds with `dotnet build` (#4).
- Build the C++ launcher with the installed toolset, and build x64 and ARM64 in CI (#25).
- Add tests for deletion safety paths (#24).
- Lower the installer LZMA dictionary to 64 MB (#10).
- Update the Visual Studio requirement and the repository links in the documentation (#67).
