# Settings added since 6.3

This page lists the settings that were added after version 6.3. Older settings are described in the manual, [BCU_manual.html](BCU_manual.html).

Settings are saved in `BCUninstaller.settings` in the BCU folder (or in the folder of the launcher, when BCU is started through it) and are applied when you change them, except where noted. "Help > Reset settings" sets all of them back to their defaults.

BCU-console does not read these settings. It has its own options for three of them, and uses the defaults of the window when an option is absent:

| Setting | Console option |
|---|---|
| Excluded folders for the drive scan | `--exclude-dir <path>`, can be given more than once |
| Store app components | `--store-components` |
| Winget scan | `--sources winget` or `--winget` |

See [console.md](console.md#scan-options). The console does not use the other settings. It removes a Store app for the current user only, it does not accept winget source agreements and it does not prefer winget.

| Setting | Where | Default |
|---|---|---|
| [Color mode](#color-mode) | Settings, tab Interface, group Misc | Same as Windows |
| [Excluded folders for the drive scan](#excluded-folders-for-the-drive-scan) | Settings, tab Folders, group Program installation folders | Empty |
| [Web search address](#web-search-address) | Settings, tab Miscellaneous | Empty (Google) |
| [Close the progress window when done](#close-the-progress-window-when-done) | Uninstall progress window | Off |
| [Store apps of all users](#store-apps) | Settings, tab Detection, group Application stores to scan | On |
| [Store app components](#store-apps) | Settings, tab Detection, group Application stores to scan | Off |
| [Winget scan](#winget) | Settings, tab Detection, group Winget | Off |
| [Accept winget source agreements](#winget) | Settings, tab Detection, group Winget | Off |
| [Prefer winget for portable packages](#winget) | Settings, tab Detection, group Uninstalling with winget | Off |

## Color mode
- Choices: **Same as Windows**, **Light**, **Dark**.
- Default: Same as Windows.
- The choice is applied when BCU starts. After you change it, BCU asks if it should restart.
- A stored value that is not one of the three modes, for example from a hand-edited settings file, is shown as **Same as Windows**. BCU uses that mode for it. Showing it does not change the stored value and does not ask for a restart.

## Excluded folders for the drive scan
- A text box below the list of program folders. Enter one folder in each line, for example `D:\Music`.
- Default: empty.
- The scan of drives for applications skips these folders and everything below them. It does not read them at all, so it is faster and it does not list what is inside.
- Use full paths. A relative path is ignored. Quotes around a path and blank lines are removed.
- It applies to the scan for applications in the program folders and in the folders that BCU searches on the drives. It does not change what the leftover scan searches.

## Web search address
- The address that the online search function opens for the selected application.
- Default: empty, which means Google (`https://www.google.com/search?q=`).
- The online search items in the menus show the name of the engine: the host name of the address without a leading `www.`, or Google when the address is empty or not valid.
- `%s` in the address is replaced by the name of the application. If the address has no `%s`, the name is added at the end. The name is URL encoded.
- Only `http` and `https` addresses are accepted. Any other text is refused, a hint appears, and the address that was stored before stays in use. This is because the address is opened through the shell. A stored address that is not valid, for example one that was edited by hand, gets the same hint when the window opens. The stored text is not changed.

## Close the progress window when done
- A check box at the bottom of the uninstall progress window: "Close this window when done".
- Default: off.
- When it is on, the window closes by itself after the task finishes. It stays open if you aborted the task, if any uninstaller failed, or if the option to put the computer to sleep when done is on.
- When the window stays open, it flashes and plays a sound as before.

## Store apps
Both settings are below the "Windows Store Apps" check box and are available when that scan is on. See [package-managers.md](package-managers.md).

- **Store apps of all users (needs administrator rights)**. Default: on. When off, only the apps of the account that runs BCU are listed. Without administrator rights the scan lists the current user only and a notice appears in the status bar.
- **Store app components (framework, resource and optional packages)**. Default: off. When on, these packages are listed too. Components that other apps need are shown as protected.

## Winget
See [package-managers.md](package-managers.md) for what each one does.

- **Winget (shows the winget ID, source and newest version of installed applications)**. Default: off. Asks the Windows Package Manager which installed applications it knows. Reading the sources needs an internet connection. Nothing is installed, updated or removed. The columns are hidden by default. Right-click the list header to show them.
- **Accept winget source agreements when uninstalling with winget**. Default: off. When on, BCU passes `--accept-source-agreements` to winget, which accepts the terms of the winget sources in your name.
- **Prefer winget to uninstall portable packages**. Default: off. Needs the winget scan. When on, an application that winget knows as a portable package is uninstalled with winget, also when the application has an uninstaller of its own. If winget refuses, BCU uses the uninstaller of the application. If there is none, the uninstall is reported as failed.

## Not a setting: Store app deprovisioning
The choice to stop Windows from installing a Store app for new users is not saved. It is a check box in the Store app removal dialog, off every time.
