# Changelog

User-visible changes to this fork of Bulk Crap Uninstaller. Numbers in parentheses are pull requests in this repository.

## Unreleased

Changes since v6.3. No release or version number has been assigned.

### Added

- Games of the Epic Games launcher are listed and can be removed, also with `/Q` (the source `epic`, the uninstaller type `EpicGames`, the program `EpicHelper.exe`). The launcher 0.139.0 has no quiet uninstall: the command in its uninstall key opens the launcher. BCU replaces it with `EpicHelper.exe remove`, which deletes the folder of the game and then its line in `installations.jsonl`, its manifest summary and its uninstall key. It refuses when the launcher has no record of the game, when the folder is not exactly the folder in the record, when the folder is a root, a system folder, a link, a folder that holds several applications, the data folder of the launcher or the folder of another game, and when a program runs from the folder. If a file cannot be deleted, the record stays. The reader of the `.item` files of the older launcher follows the field names of that format and was not run against a real file. See `doc/console.md` and `doc/design/feature-request-decisions.md`.

### Fixes

- The list shows the size of the folder of a game that GOG Galaxy installed (a folder with a `goggame-<product id>.info` file) when it is larger than the size in the uninstall key. The key of such a game holds a few megabytes for a game of more than a gigabyte.
- `list --format=json` and `list --fields` of BCU-console now give `IsProtected` true for a system component (an entry whose uninstall key has `SystemComponent` set to 1). Before, `list` gave `IsProtected` false for an entry that `uninstall` reported as protected in `Matched` and did not run, so a script that read the list did not know that the entry is protected. The two commands now use one rule. The XML output of `list` and the file of `export` are not changed. Found in a lab run.
- A dry run of `uninstall` with `/J` (`/N`) in BCU-console now lists the leftovers that are offered only for an application that is gone: a scheduled task in a subfolder of the Task Scheduler library, the folder of a Squirrel application and the setup information folder of InstallShield. Before, the dry run listed none of them, because the applications of a dry run are still installed, and the real run deleted them. Example: a task `\X\t1` that starts a program of the application was `Deleted` in the real run and was absent from the dry run. The leftover scan of a dry run is now told that the selected applications are not installed. The real run and the BCU window are not changed. Found in a lab run.
- BCU-console: a generic word is no longer taken as the name of an installed application that starts with that word. In a dry run the uninstall key of the application itself was `Protected` with the text `"app" could be the installed application "App Resolver"`, because the key names the file `app.ico`. The words that name a kind of file or component (`app`, `apps`, `program`, `data`, `update`, `setup` and the others of the list that the leftover scanners use, also with a version as in `app-1.2.3`) now name an installed application only when the application has exactly that name, compared without case, spaces and punctuation (`Launcher_3` is `Launcher 3`). A name such as `App Resolver` or `AppResolver` is still protected. Found in a lab run.
- A scheduled task that runs as another account is no longer deleted as a leftover of an application of the user who runs BCU. A task of SYSTEM in the root folder of the Task Scheduler library with the command `%LOCALAPPDATA%\<app>\app.exe` was attached to the application in the local application data of that user, and was deleted with it. Windows expands such a variable for the account that runs the task, and for SYSTEM that is the system profile. A variable that differs for each user is now expanded only when the user id of the task is the user who runs BCU. For SYSTEM, a service account, another user, a group and a task with no user id, the command matches no folder of the application. The task is checked again before the delete. Found in a lab run.
- A scheduled task in a subfolder of the Task Scheduler library whose command holds `%LOCALAPPDATA%` or another variable of the user is now offered as a leftover, when the task runs as the user who runs BCU. Before, only a task with a full path was offered there, and a task in the root folder. doc/leftovers.md describes the rule.
- `junk scan --app-name <name> --app-location <folder>` of BCU-console now lists the scheduled tasks whose actions all start a program in that folder, also when the folder is absent. Before, the scan listed no task: an application that is made from a name has no uninstall key, and such an application counted as installed.
- BCU-console does not run the uninstaller of a system component without `--include-protected`. A system component is an entry whose uninstall key has `SystemComponent` set to 1, for example the MSI packages that a .NET runtime bundle installs. Before, `uninstall --name "Microsoft .NET Host - 8.0.34 (x64)" --exact /Q /U` started `msiexec /X` for the package of an installed bundle. The entry now has the status `Protected`, as doc/console.md says. The BCU window is not changed.
- `--name` of BCU-console now falls back to the `DisplayName` value of the uninstall key when no application matches by the listed name. The scan replaces the registry name with a longer name from the program files of the application, so an application with the registry name `Brave` is listed as `Brave Browser`, and `uninstall --name Brave --exact` ended with exit code 1168 (no match). It selects the application now. A selection whose name matches the listed name of an application is not changed, and `--regex` compares only the listed name. The registry name is the new property `RegistryDisplayName` of the JSON and XML list output. The exit codes are not changed.
- Protect the folder of a shared updater (`Program Files (x86)\<Vendor>\Update`, also `Updater`, `<Vendor>Update` and `<Vendor>Updater`) while an application in a folder of the same vendor has an uninstall key. Example: `BraveSoftware\Update` with Brave installed. The updater has no uninstall key, so it is listed as an application with no uninstaller, which is removed by deleting the folder that the installed browser needs. The entry is now marked as protected, in BCU-console and in the BCU window. The BCU window hides protected entries by default. The entry stays in the list of BCU-console, and it is not protected when no registered application of the vendor is left.
- `list --duplicates` no longer reports different Store packages that share a display name as one product. Windows gives one display name to several of its packages, for example nine packages with the name "Windows Feature Experience Pack", and they were listed as one product with several versions. Two Store packages are now the same product only when their package family names are also equal. A group of Store packages states the family (`package family: <name>` in the text output, `PackageFamily` in JSON).
- Continue the delete of an application folder when a file or folder cannot be deleted, and report every item that is left with its path and the reason. This is the delete of an application that has no uninstaller (uninstaller type `SimpleDelete`, helper program `UniversalUninstaller.exe`). Before, the delete stopped at the first item that failed, for example a file that another program held open, left the folder half deleted and showed a stack trace under the title "Failed to delete some items". Now the other items are deleted, and the window of the helper lists the items that are left with the reason (access denied, in use by another program, not found, read-only or error). The uninstall is `Failed`, and the status column of the uninstall progress window and the console result name the items. In BCU-console every item is printed as `Not deleted (<Reason>): <path> - <text of Windows>`, the JSON result has the new list `FailedItems` (`Path`, `Reason`, `Error`) for each application, and the exit code is 2 or 3 as for every failed uninstaller. A link to a folder (a junction or a symbolic link) inside the application folder is now removed as a link; before, the content of its target was deleted. The wait for a folder to become empty has a limit, so the helper no longer waits without end. The new texts are English in every language set. doc/console.md describes the reasons.
- Refuse to delete a folder that holds more than one application. An application with no uninstaller is removed by deleting its whole folder (uninstaller type `SimpleDelete`), and a folder of portable applications that was listed as one application was deleted with every application in it. The entry is now `Skipped` with the reason and nothing is started when the folder is the root of a drive or of a share, is not a full path, is a folder of Windows or of the user (for example Program Files or the user profile), is a junction or another link, or holds the folders of other applications (two or more subfolders with their own executable, or one more application beside the `App` and `Data` folders of a portable application). Subfolders with the names of application parts, for example `bin`, `x64`, `Tools`, `Updater` or the application name with such a word (`Editor64`, `Editor.Updater`), are not counted. The path is resolved before the check (`.` and `..`, `/`, the `\\?\` prefix, dots and spaces at the end of a name, 8.3 short names, junctions on the way), so another spelling of a refused folder is refused too. This applies to the window, to BCU-console (`Will not run, Skipped: <name> (<reason>)`, also with `--include-protected`) and to a single uninstall. A folder that is refused must be deleted by hand. The folder scan also lists the applications of a folder of applications that is two levels below the scanned folder; before, they were not listed.
- The folder of a Squirrel application is now offered as a leftover after BCU-console uninstalls the application. `Update.exe --uninstall` removes the uninstall key and the application, but keeps `Update.exe` and writes the marker file `.dead` next to it. The check that an uninstall is verified found `Update.exe` in the install folder and refused all leftovers ("is still in its install folder"). When the uninstall key is gone and the marker is there, the files that Squirrel keeps (`Update.exe`, the marker, and `squirrel.exe` in a version folder) no longer count as installed files. Each other program in the folder still does. Found in a lab run with GitHub Desktop.
- Offer the setup information folder of an uninstalled InstallShield application as a leftover: `Program Files (x86)\InstallShield Installation Information\{GUID}`, when the uninstall string points into it and `{GUID}` is the name of the uninstall key. The leftover scan reported nothing, because it required the uninstaller file to exist (the uninstaller deletes itself and leaves other setup files) and because the name of the container folder is on the list of shared names. Only that folder is offered, with a confidence that the default selection and `/J=VeryGood` accept, and only when the uninstall key is gone and no other application uses the folder. The container, the folders of other products and `Common Files\InstallShield` are not offered. For an application that is still installed this folder is no longer listed at all.
- Stop an unattended console uninstall with `/Q` (`/U`, or redirected standard input) from waiting without end on an application that has no quiet uninstaller, for example an InstallShield InstallScript setup. The run fell back to the loud uninstaller, whose dialogs nobody could answer. Such an application is now listed as `Will not run, Skipped` with the reason, its uninstaller is not started, and it counts as not completed (exit code 2 or 3). A run without `/Q` and the graphical interface are not changed. The help and doc/console.md say so.
- An error on the thread that starts the uninstallers of a task no longer ends BCU or BCU-console. Examples are an error of a check before the start of an uninstaller, and an error of the code that shows the progress. Before, the exception left the thread, Windows ended the process, and the uninstallers that ran had no result. Now an application whose start check fails gets the result `Failed` with the error text, and the task goes on with the next application. When the task itself cannot go on, each application that did not start gets the result `Failed`, the running uninstallers finish, and the task ends in the normal way.
- Applications of the Oculus store now have their own rule for uninstalls that run at the same time: one Oculus application at a time, together with uninstallers of other types. `OculusHelper.exe` restarts the Oculus service after each removal, so two of them must not run together. Before, the type had no rule: a Debug build stopped on an assertion, and a Release build made the application wait for the uninstallers of the Windows Installer group and let two Oculus removals run together.
- BCU-console: a context menu command of an uninstalled application is no longer kept only because of the names of its registry keys. The key names that Windows defines for commands (`shell`, `shellex`, `command`, `ContextMenuHandlers`) and the classes `*`, `Directory`, `Drive` and `Folder` are not the names of an owner. Before, with PowerShell 7 installed, each such leftover had the status Protected ("shell" could be the installed application "PowerShell 7-x64"). The name of the command, its command line and the programs it starts are still compared with the installed applications. Found in a lab run.
- BCU-console: a name that starts with `Microsoft` is no longer taken as the name of every installed Microsoft application. `junk scan --app-name "Microsoft Visual Studio Code"` ended with exit code 87 when another application of the publisher Microsoft Corporation was installed, and the Start Menu shortcuts and the keys below `SOFTWARE\Microsoft` (for example `Tracing\<program>_RASAPI32`) of every uninstalled application were `Protected` for the same reason. The publisher Microsoft now names no application. The name of an installed Microsoft product is still refused. Every key and value below `SOFTWARE\Microsoft` is now always `Protected`, at any depth, except the entries of the lists in which Windows records data of other applications (`Tracing`, `App Paths`, `Uninstall`, `Run`, `Image File Execution Options` and the others that doc/console.md names).
- Give the Finish button the focus when the welcome wizard reaches its last page (the check compared the zero-based page number with the page count, so it never matched).
- Show the real number of pages in the counter of the welcome wizard (it read "1 / 6" on the first page and "2 / 7" to "6 / 7" after it). Let the rows of the summary on the last page of the uninstall wizard grow with wrapped captions, so "Files are still used by running processes" and the longer translated captions are shown whole; a test measures every language at 100, 150 and 200 percent scale. Update the selection and size items of the status bar when the selected entries leave the list (they kept "1 uninstallers selected" after the last entry was uninstalled), and write the total of an empty list as "0 uninstallers in total, 0 KB" instead of ending with a comma.
- A scheduled task in the root folder of the Task Scheduler library is offered as a startup leftover only when every action of the task is a startup entry of the uninstalled application and no action starts a shared program of Windows. Before, one matching action was sufficient, and the whole task was deleted: a task with the actions "application" and `cmd.exe /c ...` was removed with the application. The task is read again before its backup and its delete: when its actions changed after the scan, the task is kept and the item fails with the reason. This applies to the window and to BCU-console. Found in a lab run.
- Run an NSIS uninstaller that has no registered quiet command and no arguments with its own silent switch from a temporary copy (`/S _?=<folder>`, `_?=` last), instead of through the window automation. The process that is waited for is then the one that does the work and returns the real exit code. Before, a quiet console run (`/Q`) in a session without an interactive desktop ended as "Uninstaller timed out" and the program stayed installed. The window automation and its stuck detection setting (`/K`) no longer apply to these entries; the stall detection of the bulk uninstall still does. A registered quiet command that is only `/S` runs the same way, also on the retry. If the copy can not be made, the entry fails with a message and the plain `/S` command does not run, because it exits at once with code 0. An uninstaller that can not run from a copy (file name without `uninst`, folder named `Uninstall`, relative path) or that has arguments keeps the window automation.
- Accept the console format as the next argument (`/F json`, `--format json`) instead of failing with `Unsupported format ""`, and treat `--help` and `-h` as `help` (exit 0) instead of exit 87.
- Quiet uninstall of Chromium browsers and of Opera. An entry whose uninstall command is the installer of Chromium in the folder layout of Chrome, Brave or Chromium (`...\Application\<version>\Installer\setup.exe --uninstall`) gets the quiet command with `--force-uninstall`, and the exit code 19 of that installer (uninstall successful) is no longer reported as a failure. Microsoft Edge, its WebView2 runtime and other products are not changed. An entry whose uninstall command is `opera.exe /uninstall` gets a quiet command with `--uninstall --runimmediately --deleteuserprofile=0`: for Opera the `installer.exe` in the newest version folder next to `opera.exe` (no quiet command when there is none), for Opera Air `opera.exe` itself. The browser profile is kept in both cases. Before, `uninstall /Q /U` skipped these applications ("no quiet uninstaller"). Found in a lab run.
- An MSI uninstall that returns the exit code 0 and removes nothing is now `Failed`. Windows Installer returns 0 when a check of the package skips the removal, for example for an MSI package that an installed bundle still needs: `uninstall --name "Microsoft .NET Host - 8.0.34 (x64)" --exact /Q /U --include-protected` reported `Completed` with exit code 0, and the package stayed installed. After the run BCU reads the list of installed MSI products (the uninstall key of the entry when the list cannot be read). When the product is still installed, the status is `Failed`, the error says so and names the cause, and BCU-console exits with 2 or 3. This applies to the BCU window also. Found in a lab run.
- Name the running application when its quiet uninstaller is stopped as stalled. The quiet uninstallers of Opera and Opera Air do not end while the browser runs, and the result was `Uninstaller timed out` with no cause. The error now lists the programs from the install folder of the application that ran before the uninstaller started and still run, with the number of processes, and tells to close the application and run the uninstall again. BCU does not stop these processes: it stops only the uninstaller and what the uninstaller started. A process is found by the folder of its program file, not by its name. Found in a lab run.
- Behavior change for scripts: `junk remove --dry-run` exited with 0 always. It now exits with the code the real run would give: 0, 2, 3 or 5 (5 when every item is protected). The help and doc/console.md say so.
- Stop printing a stack trace to standard error for every junk command: the unavailable HomeGroup shell folder (Windows 11) is skipped quietly, and the "Attempt failed" message of skipped items goes to the trace output, which `--verbose` shows.
- Translate the summary of leftover items that could not be removed (heading and the "more" line) in the 22 language sets. They were English only. The new strings are machine translated.
- Limit the Store and winget scan notice in the status bar to a quarter of the window width (at least 120 pixels) and cut its text with an ellipsis, so the size and total items are no longer pushed out of the bar (the notice was 545 pixels wide in English and 718 in Russian). A test measures every language.
- Wrap the captions of the Store app and winget check boxes on the detection settings page instead of clipping them. The English caption of the winget source agreement option needed 428 pixels in a 397 pixel wide page, and 19 of 23 languages were clipped. A test measures every language.
- Use readable link colors on dark system colors: the hyperlinks of the About window, the first start wizard and the news window, and the Store and winget scan notice in the status bar no longer stay blue (contrast 1.9:1 on the dark control color).
- Offer the leftovers of a bulk uninstall in the graphical interface only after the uninstall is verified, with the same rule as the console `/J` option: the uninstall key, MSI product, or install folder, uninstaller or main executable is gone and nothing shows the program is still installed. An uninstaller that exits successfully after the user cancelled it no longer exposes the install folder, and the user is told once which programs could not be verified.
- Count the registry as using a folder when it appears in a service ImagePath, in the shell command of a file type or in an App Paths entry (default and Path values), so an orphan folder referenced there is protected. The console junk scan reads these places in the same cached pass.
- Keep a running total of the size sent to the Recycle Bin per drive during one junk removal run (graphical and console) and refuse an item that would push the total over the capacity of the bin, so the shell does not purge items deleted earlier in the same run.
- Pass the release tag name to the winget publish workflow through an environment variable instead of expanding it inside the script. A test rejects event expressions inside workflow script lines.
- Reset an enum setting that holds an undefined value (for example WindowColorMode 7 after a hand edit) to its default on load, so saving settings no longer throws. Recreate the settings document when the settings file has the wrong root element.
- Fix three Greek strings that used `{0)` instead of `{0}` and threw a FormatException (system restore point name, hours ago, invalid path). A test now validates the format items of every localised resource value.
- Treat an install location that is a junction or symbolic link as weak (#133).
- Fix the registry path of the Store app key in RegisteredApplications and two malformed UserAssist GUIDs (#132).
- Treat an install location as weak when another application has its install location or uninstaller inside of it (#131).
- Do not trust a generic, publisher or vendor folder name (Tools, Games, Mozilla, Adobe) as the folder of one application (#130).
- Assign startup entries to an application only through a trusted install location or a folder that is not shared, and offer a shared uninstaller folder or file only when no other application uses it (#122).
- Reject a drive root as install location and as Program Files folder (#3).
- Open registry keys for writing in ScriptHelper tweaks (#2).
- Fix parsing of winget uninstall strings (#1) and Chocolatey package lists (#11).
- Fix Scoop detection and uninstall issues (#6).
- Fix the install date of Steam entries (#17).
- Pick the newest winget App Installer folder by version number instead of by text.
- Reject a Store helper `--timeout-seconds` value above 2147483 instead of failing after the removal started.
- Run the Scoop script with -File so a path with a space works, and skip Scoop apps whose names are not plain words.
- Keep the scanned version, name, install location, icon and publisher when an older cached entry has longer values.
- Stop the UninstallerAutomatizer daemon from spinning after a client disconnects (#14).
- Add a timeout to helper program calls (#15).
- Use a longer stall limit for uninstallers that use CPU without I/O (#22).
- Protect the installed .NET runtime that BCU runs on (#20).
- Skip symbolic links and junctions when scanning for applications (#19).
- Do not fail a simulated uninstall from a directory when no process starts (#128).
- End the bulk uninstall worker when paused entries remain after an abort, and stop it when the task is disposed (#126).
- Delete the temporary copy of an NSIS uninstaller after a skipped run ends (#125).
- Clear the old error after a good retry, treat quiet NSIS exit codes 1 and 2 as failures, and keep a force-finished entry from being queued again (#124).
- Run MSI uninstallers that have no product code instead of marking them completed (#121).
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
- Skip the Steam temporary folder scan for entries without an app rating ID (#73).
- Clear the skip level when an uninstall is reset, and fail an uninstaller that did not start (#77).
- Count the exit codes 3010 and 1641 as success and show a restart note. Count the NSIS exit code 1627 as a failure (#80).
- Run the changed NSIS uninstaller from a unique temporary folder and delete it after the run (#93).
- Match the processes of an uninstall by whole install folder segments, and limit what the MSI terminate stops (#83).
- Write the pipe replies of the UninstallerAutomatizer daemon one at a time, and survive a broken pipe (#86).
- Stop Chocolatey and Scoop commands that do not finish, and report them (#89).
- Close only the regedit window that BCU opened, and no longer stop other regedit processes when exporting or importing registry files (#108).
- Write the Store app fields in the list export (#76).
- Name the configured search engine in the menu, and flag an invalid stored address in the settings (#85).
- Show System for a color mode setting that is out of range (#88).
- Let the Folders tab of the settings scroll (#82) and use a readable color for the Simulate option text (#90).
- Return a failure code from `OculusHelper /uninstall` when the removal fails, instead of 0 (#115).
- Replace `Debug.Assert` guards that Release builds skip with real checks: Oculus app names, NSIS uninstallers in a drive root, missing uninstall options and a failed Dism start (#107).
- Make the installer's normal mode pack the x64 and ARM64 folders that `publish.bat` builds, with the `WingetHelper` subfolder, and remove old helper folders before an upgrade. Make `publish.bat` build the AnyCPU folder in a checkout with LF line endings (#114).

### Command line

- BCU-console runs unattended: no dialogs, and no elevation for read-only commands (#28).
- Stable exit-code table and JSON output (#35).
- Query filters and selection by name, GUID, key or publisher (#40).
- Add `junk scan`, and `junk remove` limited to `--orphans` with `--level=Good|VeryGood` and `--yes` or `--dry-run` (#43). Other selectors exit with 87.
- Clean the leftovers after `uninstall /J` only for an application whose uninstall is verified. Back up registry items first and never delete protected locations (#43).
- Add the `winget` scan source and `--winget`, `--store-components` and `--exclude-dir`, so that the console can use the scan options of the window (#99).
- Do not run the uninstaller of a protected or invalid application, and add `--include-protected` (#100).
- Let running uninstallers finish for up to 60 seconds when the console is cancelled, and report the ones that still run with exit code 1223 (#101).
- Report a Chocolatey junk command that exits with an error as failed (#102).
- Count items that were already removed in the junk summary, and make the help for exit code 5 match the code (#103).
- Find every path in a registry value, also with forward slashes, when `junk remove --orphans` checks which folders the registry points to (#104).
- Report a Chocolatey or Scoop command that timed out or failed as a failed source: exit code 6 in the console and no leftover removal by `junk remove --orphans` and `uninstall /J`. Before, the scan continued without the packages of that source (#119).
- Name every helper program in the console help, state the elevation rules of `junk scan` and `junk remove --dry-run` once, and exit `junk scan` with 6 when a source of installed applications failed (#110).
- Add `list --duplicates`: list only the products that are in the list more than once (several installed versions, or two entries of the same version). Entries are the same product when the name without its version number, the publisher, the architecture and the kind (Store app or desktop) are equal. The output states these for each product. Valid for `list` only (#156).
- Add `list --format=csv` to BCU-console: the installed applications as comma separated values with a header line, with the columns of `--fields` or a default set (name, version, publisher, install date, size in KB, kind). It answers the requests for a printable list of programs. A text cell that starts with `=`, `+`, `-` or `@` (after white space), or with a tab or a line break, gets a leading apostrophe, so that a spreadsheet does not run it as a formula. `csv` is valid for `list` only
- Add the property `StartupEntries` to the application list of BCU-console (`list --format=json`, `list --fields StartupEntries` and `export /F=json`). It names the services, scheduled tasks, run keys and browser helpers that the scan assigned to each application, with type, name and command. It answers the request for service detection on the command line. The list is read only: it does not stop or delete anything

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
- Report a failed winget scan in the scan notice (#79).

### Leftover detection

- Recognize applications that were installed with Squirrel.Windows (upstream issue 949): an entry whose uninstall command is `"%LocalAppData%\<App>\Update.exe" --uninstall` gets the new uninstaller kind `Squirrel` (also for `--source Squirrel` in the console), and a quiet uninstall without a registered quiet command uses `Update.exe --uninstall -s` when quiet uninstallers are generated. After the uninstall the folder `%LocalAppData%\<App>` is offered as a leftover (`Good`) when the uninstall key is gone, no other entry uses the folder, it holds no other Squirrel application and it is not a junction or symbolic link. The install location scanner applies the same conditions to a Squirrel entry, so the folder is listed once and is not offered by another path when a condition fails. The scanner that matches data folders by name skips the folder of a Squirrel entry and everything inside it. The merged item of the folder is limited to `Good` (4 points), so `/J=VeryGood` does not remove it. The local application data folder itself, a folder next to the application, a shared folder (`Microsoft`, `Programs`, `Packages`, `Temp`, `SquirrelTemp`) and a folder below a vendor folder are never offered by this rule. See doc/leftovers.md.
- Classify how far an install location can be trusted, and connect junk scanners by install location only when it is trusted (#46, #48).
- Guard against implausible registry result sets and container keys (#49).
- Match data folders named like the install folder in the drive junk scanner (#27) and harden the install folder name rule against shared and publisher folders (#30).
- Compare the Windows directory case-insensitively (#9).
- List leftovers when all of them have low confidence (#64).
- Do not select leftovers shared with another installed version by default (#65).
- Find file association leftovers in the registry (#66).
- Never offer drive roots or the folders that hold applications as leftovers (#84).
- Skip folders that Windows owns in the Program Files orphan scan (#87).
- Require real evidence before an install location is trusted (#91).
- Protect the folders of applications that have no registry key (#92).
- Keep COM registrations per classes key and scan only their own key (#94).
- Match crash reports by whole executable name and read the tracing key read-only (#97).
- Report the errors of one leftover scan as a single summary (#95).
- Refuse to delete leftovers in a way that would bypass the Recycle Bin, and show one summary of what was not removed (#96).
- Escape registry value names in exports, and fail the key backup when nothing is exported (#81).
- Back up expand-string registry values with their variables and type (#98).
- Give the registry backup file of every key and value its own name, and never overwrite a backup file that exists. Two leftovers whose names differed only in `\`, `.` or `_` wrote the same file, so one of them was deleted without a backup (#118).
- List the Scoop persist folder without checking it (#78).
- Count Python, PowerShell module, shell, Perl, Ruby, PHP, Lua and Tcl scripts as runnable content in the Program Files orphan scan (#111).
- Report a registry uninstall key that could not be read as a failed source: exit code 6 in the console, also for `list`, `export` and `uninstall`, and a scan notice in the window. An unreadable uninstall key of a single application is a warning only (#113).
- Offer the scheduled tasks of an uninstalled application as leftovers, in every folder of the Task Scheduler library and not only in its root (upstream issue 1047, upstream pull request 1063). A task is offered when every action starts a program inside the trusted install location (`VeryGood`) or inside the folder of the uninstaller (`Good`). A task whose action only has its working directory in a folder of the application is offered as `Questionable` and is not selected, and only when the command holds the full path of a program that is not a shared program of Windows and not in the folder of another installed application. A task is never offered while the application is installed, below `\Microsoft\Windows`, when an action starts a shared program of Windows (`cmd`, `powershell`, `rundll32`, `wscript`, `msiexec`, `explorer`, `schtasks` and others, or any file in the Windows directory) even with a file of the application as an argument, when an action is not a command line, or when the program is in the folder of another installed application. The task is removed through the Task Scheduler, its definition is backed up to an `.xml` file with the registry backup, and a task that changed after the scan is not removed. More than 20 tasks for one application are treated as a suspect result. The console reports protected tasks as `Protected`. See doc/leftovers.md.
- Offer the context menu commands of an uninstalled application as leftovers: a verb below `shell` of a shared class (`*`, `Directory`, `Directory\Background`, `Drive`, `Folder` and others) when every command of the verb starts a program inside the trusted install location. Only the verb key is offered. A verb is skipped when Windows defines it (`open`, `runas`, `cmd` and others), when one of its commands, at any level of a cascading menu, starts another program or has no command line, or when the program is inside the install location of another application (#158).

### Dark mode

- Add a color mode setting (System, Light, Dark) that is applied at startup (#52).
- Make list colors readable in dark mode (#57).
- Replace fixed label and separator colors on dark backgrounds (#60).

### Translations

- Add machine translations of the strings added since v6.3 to all 22 language files. Native review is welcome (#117).
- Add an Indonesian translation (by barkahss), update the Japanese translation (by koacjp) and the Simplified Chinese translation (by wcxu21), and translate the main menus in Greek (by tiidall; they were shown in English). The texts come from pull requests 1030, 1044, 1046 and 1079 of the upstream repository. Strings added after v6.3 are shown in English in Indonesian until they are translated. Native review is welcome.

### Build

- Target .NET 10 and update CI, the publish script and the installer (#12).
- Target Windows SDK 10.0.19041 so that newer package APIs can be used (#41).
- Replace COM references with managed code and late binding, so the solution builds with `dotnet build` (#4).
- Build the C++ launcher with the installed toolset, and build x64 and ARM64 in CI (#25).
- Add tests for deletion safety paths (#24).
- Lower the installer LZMA dictionary to 64 MB (#10).
- Update the Visual Studio requirement and the repository links in the documentation (#67).
- Run the WinGet publish workflow only in the upstream repository, so that it never runs in the fork (#109).
- Update the user manual `doc/BCU_manual.html` for the changes since v6.3: requirements, Store apps, settings, leftovers, BCU-console, StoreAppHelper and WingetHelper (#112).
- Update the user manual `doc/BCU_manual.odt` to the same text as the HTML manual (#116).
