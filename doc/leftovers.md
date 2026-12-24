# Leftovers

After an uninstall, an application often leaves files, folders, shortcuts and registry entries behind. BCU calls them leftovers (in the code, "junk"). This page explains how BCU decides what to offer, how sure it is, and what protects your data.

It matches the code on `master`. The commands that scan and remove leftovers from the command line are in review, see [console.md](console.md).

## Contents
- [What the scan looks for](#what-the-scan-looks-for)
- [Confidence](#confidence)
- [Install location trust](#install-location-trust)
- [Matching by whole path segments](#matching-by-whole-path-segments)
- [Result set guard](#result-set-guard)
- [Protected locations](#protected-locations)
- [Applications that share files](#applications-that-share-files)
- [The leftover window](#the-leftover-window)
- [Data loss safeguards](#data-loss-safeguards)

## What the scan looks for
For every uninstalled application, a set of scanners searches the places where applications leave data. Each scanner returns items. An item is a folder, a file, a shortcut, a startup entry, a registry key or a registry value.

| Area | Examples |
|---|---|
| Drives | The install folder, data folders in Program Files, ProgramData and the user profile, the folder of the uninstaller, Prefetch files, Windows Error Reporting folders |
| Shortcuts and startup | Start menu and desktop shortcuts, startup entries |
| Registry | The application's own keys under `SOFTWARE`, uninstaller keys, installer folder lists, COM classes, file associations and open-with lists, registered applications, firewall rules, event logs, UserAssist, compatibility flags, audio policy, tracing and debug keys |
| Package managers | The Scoop `persist` folder, and the Chocolatey package record, see [package-managers.md](package-managers.md) |

The function "Clean up Program Files folders" uses a separate scanner. It looks for folders in the program folders that no installed application owns. It uses the same confidence levels.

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

## Matching by whole path segments
A path matches another path only when the whole segments are equal. `C:\Program Files\Foo` matches `C:\Program Files\Foo\bin`. It does not match `C:\Program Files\FooBar`.

BCU applies this rule when it matches install locations in the registry scanners, when it matches a targeted folder to the listed applications, and when it matches running processes to folders before a deletion.

## Result set guard
A scanner that finds a very large number of registry keys for one application has probably used a rule that was too broad. BCU treats such a result as suspect:

- If one scanner returns more than 200 registry keys for one application, all of its keys lose the explicit connection and get a penalty of 4 points. They are then offered as low confidence items.
- A registry key with more than 100 subkeys is a container that many components share. It is not offered unless its name matches the product.
- A list of well known container keys is never offered, for example `SOFTWARE\Classes` and the `CLSID` key. The list covers the machine and the user hive, and the 32-bit view (`Wow6432Node`).

The two limits are configured values, not measurements.

## Protected locations
Whatever a scanner returns, BCU never offers:

- A folder that is a known folder of Windows (Desktop, Documents, Downloads, Program Files and so on).
- A drive root, a folder with the System attribute, and anything in the Windows folder or the Downloads folder.
- A folder whose name is on the list of shared or system names: `Microsoft`, `Microsoft Games`, `Temp`, `Programs`, `Common`, `Common Files`, `Clients`, `Downloads`, `Desktop`, `Internet Explorer`, `Windows`, `Windows NT`, `Windows Photo Viewer`, `Windows Mail`, `Windows Defender`, `Windows Media Player`, `Uninstall Information`, `Reference Assemblies`, `InstallShield Installation Information`, `Installer`, `winsxs`, `WindowsApps`, `DirectX`, `DirectXRedist`.
- Anything inside the folder of BCU itself.
- The installed .NET runtime that BCU runs on. It is marked as protected in the application list.

## Applications that share files
Another installed copy of the same product, for example another version in a different folder, shares the folders and keys that are named after the product or its publisher. When BCU finds such a copy, it caps those items at `Questionable`. They are not selected by default. This protects the files of the version you keep.

Two entries with the same name in the same folder count as one installation. Many installers register a bundle entry and a package entry for the same files.

Items that match the name of a different installed application get a penalty as well.

## The leftover window
After an uninstall BCU offers to search for leftovers and shows the window.

- In the window, items of `Good` or better are checked. The drop-down "Select" checks everything up to a level you choose. Choosing `Bad` or `Questionable` asks for a confirmation.
- "Hide items with bad confidence" hides items with a negative score. It is on by default. If **every** item has a low confidence, the filter stays off, so that the window is not empty, and nothing is selected.
- Pressing Esc with rows selected asks before the window closes.
- The window shows the reasons for each item, and you can export the list.

## Data loss safeguards
- **Nothing is deleted without the user.** The window lists the items. You check the ones to remove.
- **Files go to the Recycle Bin.** You can restore them.
- **Registry backup.** Before registry keys are removed, BCU can export them to `.reg` files. The setting "Backup leftovers" is `Ask` by default. The file association scanner offers an open-with value only when its type can be backed up. Binary and none-type values are exported in hexadecimal form.
- **Running programs.** Before files are removed, BCU checks that no program runs from the folders. A window lists the programs that run from them.
- **Confidence is conservative.** An item without evidence for the application stays at `Unknown`, `Bad` or `Questionable`.
- **Trust before connection.** Scanners connect through the install location only when it is trusted.
- **Result set guard and container keys** keep a broad rule from offering large parts of the registry.
- **Dry run.** From the command line, `uninstall /N /J=<Level>` lists what would be removed and removes nothing.
