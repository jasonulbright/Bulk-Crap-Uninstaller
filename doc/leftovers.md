# Leftovers

After an uninstall, an application often leaves files, folders, shortcuts and registry entries behind. BCU calls them leftovers (in the code, "junk"). This page explains how BCU decides what to offer, how sure it is, and what protects your data.

It matches the code on `master`. The commands that scan and remove leftovers from the command line are in [console.md](console.md), see [Command line](#command-line).

## Contents
- [What the scan looks for](#what-the-scan-looks-for)
- [Confidence](#confidence)
- [Install location trust](#install-location-trust)
- [Matching by whole path segments](#matching-by-whole-path-segments)
- [Result set guard](#result-set-guard)
- [Protected locations](#protected-locations)
- [Context menu commands](#context-menu-commands)
- [Scheduled tasks](#scheduled-tasks)
- [Applications that share files](#applications-that-share-files)
- [Squirrel applications](#squirrel-applications)
- [The leftover window](#the-leftover-window)
- [Data loss safeguards](#data-loss-safeguards)
- [Command line](#command-line)

## What the scan looks for
For every uninstalled application, a set of scanners searches the places where applications leave data. Each scanner returns items. An item is a folder, a file, a shortcut, a startup entry, a registry key or a registry value.

| Area | Examples |
|---|---|
| Drives | The install folder, data folders in Program Files, ProgramData and the user profile, the folder of the uninstaller, Prefetch files, Windows Error Reporting folders |
| Shortcuts and startup | Start menu and desktop shortcuts, startup entries, scheduled tasks in every folder of the Task Scheduler library |
| Registry | The application's own keys under `SOFTWARE`, uninstaller keys, installer folder lists, COM classes and AppID keys, file associations and open-with lists, context menu commands in the shared classes (`*`, `Directory`, `Drive`, `Folder`), registered applications, firewall rules, event logs, UserAssist, compatibility flags, audio policy, tracing and debug keys |
| Package managers | The Scoop `persist` folder (listed, but not checked), and the Chocolatey package record, see [package-managers.md](package-managers.md) |

The function "Clean up Program Files folders" uses a separate scanner. It looks for folders in the program folders that no installed application owns. It uses the same confidence levels. It skips folders that Windows owns, for example `WindowsApps`, `ModifiableWindowsApps`, `WindowsPowerShell`, `Windows Defender`, `Windows Mail`, `Windows NT`, `Common Files`, `Internet Explorer`, `Microsoft.NET`, `dotnet`, `Reference Assemblies`, `MSBuild`, `IIS` and `Uninstall Information`. A folder that holds something runnable gets a lower score and stays below `Good`. Runnable means programs, libraries and scripts, for example `.exe`, `.dll`, `.bat`, `.cmd`, `.ps1`, `.psm1`, `.vbs`, `.js`, `.jar`, `.py`, `.pyw`, `.pyz`, `.sh`, `.pl`, `.rb`, `.php`, `.lua` and `.tcl`. Data and settings files, for example `.ini`, `.json` and `.psd1`, do not count.

## Confidence
Every item has a list of reasons. Each reason adds or removes points. The sum decides the level:

| Sum of points | Level |
|---|---|
| 5 or more | VeryGood |
| 2 to 4 | Good |
| 0 to 1 | Questionable |
| below 0 | Bad |
| no reasons | Unknown |

Examples of reasons that add points: the item is an explicit connection of the application (for example it names the install folder), the product name matches perfectly, the company name matches, the folder name matches the install folder, the item is the uninstall key of the application. Examples that remove points: the company name did not match, the name is only a weak match, the folder is still used by something, the name is shared with another installed application, the item sits directly inside a known folder, the item belongs to a Store app.

Select an item in the leftover window to see its reasons and its score.

By default the window selects every item of `Good` or better. Never select `Bad` or `Questionable` items without looking at them.

## Install location trust
Many scanners connect an item to an application through the application's install location. Some applications write a wrong location, for example `C:\`, a shared folder or a folder that holds other applications. If BCU trusted such a location, it would offer other applications' files.

So BCU first classifies the install location of each application:

| Trust | Meaning | What scanners do |
|---|---|---|
| None | The location is blank, relative, a drive or share root, a system or shared folder (Windows, a Program Files root, a profile root, a known folder), a folder with a shared name (such as `Common Files`, `Temp`, `Microsoft`), or a folder that is the parent of the locations of two or more other applications. | Nothing is connected through the location. |
| Weak | The location looks plausible, but nothing shows that it belongs to this application alone. For example another application uses the same folder, or the folder is outside the program folders and has no proof. | The scanners that need a trusted location do nothing. The install folder itself can be offered. It gets an explicit connection only if the uninstaller of the application is inside it or its name matches the product. |
| Strong | The location is a folder of this application below a program folder (and contains an executable of the application or is named like it), or outside the program folders is deep enough, has no shared name, and holds the uninstaller or is named like the product. | The scanners that depend on the location (registry, firewall, COM, installer folders and others) run. |

Trust is computed once for each scan, with the knowledge of all other installed applications.

A location becomes Strong only with real evidence. The uninstaller of the application inside the folder is evidence. An executable that was found by scanning the folder itself is not evidence, because a scan of a shared folder finds executables too. Evidence never applies to a drive root, a folder directly below a drive root, a program or system folder, or a path that holds a shared folder name. Those folders can hold the uninstaller of one application and still be shared.

## Matching by whole path segments
A path matches another path only when the whole segments are equal. `C:\Program Files\Foo` matches `C:\Program Files\Foo\bin`. It does not match `C:\Program Files\FooBar`.

BCU applies this rule when it matches install locations in the registry scanners, when it matches a targeted folder to the listed applications, and when it matches running processes to folders before a deletion.

## Result set guard
A scanner that finds a very large number of registry keys for one application has probably used a rule that was too broad. BCU treats such a result as suspect:

- If one scanner returns more than 200 registry keys for one application, all of its keys lose the explicit connection and get a penalty of 4 points. They are then offered as low confidence items.
- A registry key with more than 100 subkeys is a container that many components share. It is not offered unless its name matches the product.
- A list of well known container keys is never offered, for example `SOFTWARE\Classes` and the `CLSID` key. The list covers the machine and the user hive, and the 32-bit view (`Wow6432Node`).

- If one scanner returns more than 20 scheduled tasks for one application, all of its tasks lose the explicit connection and get the same penalty.

The limits are configured values, not measurements.

## Protected locations
Whatever a scanner returns, BCU never offers:

- A drive root or share root, a folder that holds installed applications (Program Files, ProgramData, the profile roots), and any folder that contains one of them (the profile folder, `AppData`, the `Users` folder). This holds for every scanner.
- A folder that is a known folder of Windows (Desktop, Documents, Downloads, Program Files and so on).
- A drive root, a folder with the System attribute, and anything in the Windows folder or the Downloads folder.
- A folder whose name is on the list of shared or system names: `Microsoft`, `Microsoft Games`, `Temp`, `Programs`, `Common`, `Common Files`, `Clients`, `Downloads`, `Desktop`, `Internet Explorer`, `Windows`, `Windows NT`, `Windows Photo Viewer`, `Windows Mail`, `Windows Defender`, `Windows Media Player`, `Uninstall Information`, `Reference Assemblies`, `InstallShield Installation Information`, `Installer`, `winsxs`, `WindowsApps`, `DirectX`, `DirectXRedist`. One exception: after an InstallShield application is uninstalled, the folder `InstallShield Installation Information\{GUID}` below a program folder is offered when the uninstall string points into it, its name is the name of the uninstall key of the application, the uninstall key is gone, and no other application uses it. The container folder and the folders of other products are not offered.
- Anything inside the folder of BCU itself.
- The installed .NET runtime that BCU runs on. It is marked as protected in the application list.
- The folders of an application that has no registry key (for example a Steam, Store, Scoop, Chocolatey or portable entry) while that application is still installed. BCU cannot check such an entry against the registry, so it assumes the entry is present.

Two scanners match narrowly. The crash report scanner offers a report folder only when the report names an executable of the application by its whole file name, and the crashed program is inside the install location. The COM scanner searches only the classes key that a server was read from. The same GUID in another hive, for example the 32-bit and the 64-bit view, is a different registration.

## COM AppID keys
An AppID key holds the DCOM settings of one or more classes, and the classes of several programs can name the same AppID. Removing a shared AppID breaks the COM registration of a program that is still installed. The AppID scanner (`ComAppIdScanner`) therefore offers a key only when nothing outside the install location can use it:

- A key named `{GUID}` is offered when every class that names it has all its servers inside the install location. Classes of the machine and the user hive, in the 64-bit and the 32-bit view, all count. If no class names the key, it is offered when its `DllSurrogate`, the file of its `LocalService`, its `ServiceParameters` or its `RunAs` points into the install location.
- The key is kept when a class that names it has no server, has a server that is not a full path, has a server in a Windows folder or outside the install location (also when that file is missing), or has a server that is signed by Microsoft. It is kept when its surrogate or service belongs to another program, or when a key of any other name below `AppID` (a library name, for example) has an `AppID` value that names it. A class or a key may write the GUID without braces. It counts as the same AppID.
- A key named after a program (`AppID\program.exe`) is offered when a server inside the install location starts a program with that file name and no other server starts a program with that name. It is Good when the AppID it links to is a leftover too. Otherwise it is Questionable.
- Applications whose publisher is Microsoft are not searched. A location that holds, or sits inside, the folder of another installed application is not searched.
- On Windows 7 and later the `AppID` key of the 32-bit view of the machine hive is a link to the `AppID` key of the 64-bit view. BCU cannot tell a link from a key of its own for every hive, so it reads the `AppID` key of every classes key and offers a name once for each hive.
- If a part of the registry cannot be read (a class or a key gives an error), BCU cannot know which classes use an AppID. It then offers no AppID key, and it keeps every key at deletion. This includes a classes key that exists but cannot be opened. A key that does not exist is not an error.
- An application that is still installed, for example after a failed uninstall, keeps its AppID keys. The check is made at the scan and again at deletion.
- Before the key is deleted, BCU reads the registry again and applies the rules again. A class that was added after the scan keeps the key. A key that exists but cannot be found in the new read is kept. One read is shared by the keys of one batch for a short time, and a failure starts a new read.

An offered key has the confidence of the other COM keys (Good). The result set guard applies to it.

## Context menu commands
A program can add a command to the context menu of all files, folders or drives. The command is a verb key below `shell` of a class that Windows and other programs share: `*`, `AllFilesystemObjects`, `Directory`, `Directory\Background`, `Drive`, `Folder`, `DesktopBackground`, `LibraryFolder` and `LibraryFolder\Background`, in the classes key of the machine and of the user. BCU offers the verb key when every command of the verb starts a program inside the install location of the application. BCU never offers the shared class.

BCU skips a verb in these cases:
- The install location is not trusted, is a drive root or is inside the Windows directory.
- Windows defines the verb: `open`, `opennewwindow`, `opennewprocess`, `opennewtab`, `explore`, `find`, `edit`, `print`, `printto`, `properties`, `runas`, `runasuser`, `cmd` or `powershell`. A program can replace the command of such a verb, but the key is not its own.
- One of the commands starts another program. The verb is then shared. This includes each item of a cascading menu, at every level.
- The verb, or an item of its cascading menu, has no command line with a full path. Examples are a verb with only a `DelegateExecute` handler or only a DDE command. BCU cannot connect such a verb to the application.
- The program is inside the install location of another installed application.
- A cascading menu is nested deeper than four levels below the verb.

The items are in the group "File associations".

## Scheduled tasks
An application can register a task in the Task Scheduler, for example to look for updates. Many uninstallers leave the task. BCU reads the tasks of every folder of the Task Scheduler library and offers a task when every action of the task starts a program inside the install location of the uninstalled application, or inside the folder of its uninstaller. One more case is offered with a low level, see the table below. The path of the program must be a full path. BCU reads the path from the command of the action, not from its arguments.

BCU never offers a task in these cases:
- The application is still installed: its uninstall key exists. An application without an uninstall key (for example a Steam, Store, Scoop, Chocolatey or portable entry) counts as installed.
- The task is in the folder `\Microsoft\Windows` of the library or below it. BCU does not read these tasks.
- An action starts a shared program of Windows: a file inside the Windows directory, or a file named `cmd`, `powershell`, `pwsh`, `rundll32`, `regsvr32`, `wscript`, `cscript`, `mshta`, `msiexec`, `explorer`, `schtasks` or another program that runs a script, a library or a command line. This holds also when the arguments name a file of the application, and when a file with such a name is inside the install location.
- An action starts no program by a command line, for example a COM handler. A task that has no action, or whose definition cannot be read, is not offered either.
- The program or the working directory of an action is inside the folder of another installed application.
- An action starts a program outside the folders of the application, and its working directory is outside them too.
- The command holds a variable that is not defined.
- The command holds a variable that differs for each user (`%LocalAppData%`, `%AppData%`, `%UserProfile%`, `%Temp%` and others), and the task does not run as the user who runs BCU. Windows expands such a variable for the account that runs the task. For a task of SYSTEM, of a service account, of another user or of a group, the variable names a folder of that account, so the path is not a path of the application of the user who runs BCU. BCU expands the variable only when the user id of the task is that user. A task with no user id is not offered. This rule applies to the tasks of every folder of the library, also to a task in the root folder that BCU lists as a startup entry.
- The install location is not trusted (see [Install location trust](#install-location-trust)) or is inside the Windows directory. The folder of the uninstaller counts only below a program folder, when it is not a shared folder and no other application uses it.

The confidence is limited:

| Case | Level |
|---|---|
| Every action starts a program inside the trusted install location | `VeryGood` |
| An action starts a program in the folder of the uninstaller, outside the install location | `Good` |
| The working directory of an action is in a folder of the application, and its program is outside them. The command must hold the full path of the program. The program must not be a shared program of Windows (see above) and must not be in the folder of another installed application. Every other action must start a program of the application or meet the same conditions. | `Questionable`, not selected |

BCU removes the task through the Task Scheduler. Before the removal it reads the task again. If the task changed after the scan, BCU does not remove it and reports an error. With the backup turned on, BCU writes the definition of the task to an `.xml` file in the folder `ScheduledTasks` of the backup, next to the `.reg` files. To register the task again, run `schtasks /Create /TN "<task path>" /XML "<file>"`.

A task in the root folder of the library that BCU lists as a startup entry of the application is offered by the startup scanner, as before. The items are in the group "Startup".

## Applications that share files
Another installed copy of the same product, for example another version in a different folder, shares the folders and keys that are named after the product or its publisher. When BCU finds such a copy, it caps those items at `Questionable`. They are not selected by default. This protects the files of the version you keep.

Two entries with the same name in the same folder count as one installation. Many installers register a bundle entry and a package entry for the same files.

Items that match the name of a different installed application get a penalty as well.

## Squirrel applications
Squirrel.Windows installs an application for one user, without administrator rights, into its own folder directly below the local application data folder: `%LocalAppData%\<App>`. The folder holds `Update.exe`, a `packages` folder and one `app-<version>` folder for each installed version. The uninstall command in the registry is `"%LocalAppData%\<App>\Update.exe" --uninstall`.

BCU gives such an entry the uninstaller kind `Squirrel`. The entry is recognized by its uninstall command only: the command must start `Update.exe` in a folder directly below the local application data folder of the current user, with the switch `--uninstall` and nothing else except `-s` or `--silent`. For a quiet uninstall BCU uses the quiet command that the application registered. If there is none and the setting to generate quiet uninstallers is on, BCU uses `"<folder>\Update.exe" --uninstall -s`.

After the uninstall, BCU offers the folder `%LocalAppData%\<App>` as a leftover with the level `Good`. It is the folder that the uninstall command names, whether `Update.exe` is still in it or not. BCU offers it only when all of these are true:
- The uninstall key of the application is gone.
- The folder is directly below the local application data folder. The local application data folder itself, a folder above it, a folder next to the folder of the application and a folder below a vendor folder (`%LocalAppData%\<Vendor>\<App>`) are never offered by this rule.
- The folder does not have a shared name: `Microsoft`, `Programs`, `Packages`, `Temp`, `SquirrelTemp` and the other folders that Windows or many applications keep there.
- No other entry has its install location or its uninstaller in the folder.
- No folder directly inside it, other than `packages` and `app-<version>`, holds its own `Update.exe`. Such a folder is the folder of another application.
- The folder is not a junction or a symbolic link, and its path does not lead to another place when links are followed.

A registered quiet command that names a different folder than the uninstall command stops the rule.

Squirrel also writes the folder as the install location of the entry, so the install location scanner finds the same folder. For an entry of the kind `Squirrel` that scanner applies the conditions above too. When one of them fails, neither scanner offers the folder, and nothing is listed for a Squirrel application that is still installed. When they pass, the folder is listed once, by the Squirrel rule, with one explicit connection (4 points, `Good`). An install location inside the folder, for example `app-<version>`, is listed as its own item under the same conditions. An install location outside the folder is not offered.

The scanner that matches folders in the data folders by name skips the folder of a Squirrel entry and everything inside it, whether the conditions pass or not. So a name match cannot offer a folder that the Squirrel rule refuses, and it adds no points.

The item of the folder is limited to `Good`. If other scanners still find the same folder, BCU merges their reasons into the one item and then lowers the score to 4 points, the top of `Good`, with the reason "Limit for the folder of a Squirrel application". A score below that is not changed. The folder is therefore never `VeryGood`, and `/J=VeryGood` does not remove it.

## The leftover window
After an uninstall BCU offers to search for leftovers and shows the window.

- In the window, items of `Good` or better are checked. The drop-down "Select" checks everything up to a level you choose. Choosing `Bad` or `Questionable` asks for a confirmation.
- "Hide items with bad confidence" hides items with a negative score. It is on by default. If **every** item has a low confidence, the filter stays off, so that the window is not empty, and nothing is selected.
- Pressing Esc with rows selected asks before the window closes.
- The window shows the reasons for each item, and you can export the list.

## Data loss safeguards
- **Nothing is deleted without the user.** The window lists the items. You check the ones to remove.
- **Files go to the Recycle Bin.** You can restore them. BCU refuses a delete that would bypass the bin: an item that is too large for the bin, a drive that has no bin or has the bin turned off, a policy that turns the bin off, or a path of 260 characters or more. The shell would delete such an item for good without a warning. BCU leaves it in place. When leftovers could not be removed, one dialog lists up to 10 of them with the reason ("N leftover item(s) were not removed"). Remove those items by hand if that is what you want.
- **Registry backup.** Before registry keys are removed, BCU can export them to `.reg` files. The setting "Backup leftovers" is `Ask` by default. The file association scanner offers an open-with value only when its type can be backed up. Binary and none-type values are exported in hexadecimal form. Expand-string values are exported with their variables and their type. Value names are escaped in the `.reg` file. If a key backup exports nothing, the backup fails and BCU does not delete the key. Each key and each value gets its own file: the file name is the readable key path (and value name), cut to 100 characters, plus a short hash of the full path. BCU never overwrites a backup file that exists. It adds a number to the new file name instead.
- **Scheduled task backup.** The definition of a scheduled task is exported to an `.xml` file by the same backup. BCU never overwrites a backup file that exists.
- **Running programs.** Before files are removed, BCU checks that no program runs from the folders. A window lists the programs that run from them.
- **Confidence is conservative.** An item without evidence for the application stays at `Unknown`, `Bad` or `Questionable`.
- **Trust before connection.** Scanners connect through the install location only when it is trusted.
- **Result set guard and container keys** keep a broad rule from offering large parts of the registry.
- **One summary for scan errors.** When a scan of leftovers meets errors, the window shows one message. Equal errors are listed once. It does not show one message for every application and scanner.
- **Dry run.** From the command line, `uninstall /N /J=<Level>` lists what would be removed and removes nothing.

## Command line
BCU-console has two ways to work with leftovers. The details and the exit codes are in [console.md](console.md).

- `junk scan` lists leftovers with their confidence, score and reasons. It reads only. It scans installed applications, a `.bcul` list, one application that is not installed, or the orphan folders.
- `junk remove --orphans --level=Good|VeryGood` with `--yes` or `--dry-run` removes folders in the program folders that no installed application owns. It is the only selection that `junk remove` accepts. All others exit with 87. An orphan that the registry refers to, by a value that holds its path, is reported as `Protected` and kept.
- `uninstall ... /J=<Level>` removes the leftovers of an application only after its uninstall is verified: the status is `Completed`, nothing shows that it is still installed (its uninstall key, MSI product, uninstaller and main executable are gone), and at least one check proves it was removed. With no proof, nothing is cleaned.
- The graphical interface applies the same rule after a bulk uninstall. A completed uninstall without positive proof gets no leftover search, and one message lists the programs that could not be verified. An `Invalid` entry, and a `Skipped` one whose uninstall key is gone, are handled as before.
- The console uses the same protected locations as the window. Items below Program Files, ProgramData and `AppData` can be removed. Everything else, including drive roots and the folders of a user profile outside `AppData`, is reported as `Protected`.
