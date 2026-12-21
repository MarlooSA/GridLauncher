# Grid Launcher setup for Windows x64

Run `./installer/Build.ps1` from PowerShell on Windows with the .NET 8 SDK. The script downloads a pinned, checksum-verified Inno Setup compiler into a temporary directory. To use your own Inno Setup 7.1.1 compiler with Arabic language support, pass `-Compiler 'C:\path\to\ISCC.exe'`. The output defaults to `dist`. The build reads the version from `src/GridLauncher.csproj`.

The workflow produces separate portable and installer artifacts. Both use the self-contained x64 configuration. Setup stores native libraries beside the executable. The executable in the installed folder needs those libraries. Distribute the setup executable as a single file.

## Install and update

1. Quit Grid Launcher from the notification area.
2. Open the setup file and choose English or Arabic.
3. Pick an empty, writable directory. The default is `%LOCALAPPDATA%\Programs\Grid Launcher`. Setup installs for the current Windows account.
4. Choose whether to create a desktop shortcut. Setup creates Start menu shortcuts for the app and uninstaller.
5. To update, run setup again in the existing folder. To move, uninstall first and then choose the new location.

An existing GridLauncher startup command with the standard `--startup` argument follows the installed copy. Setup does not enable startup for new users or delete previous portable downloads.

## Uninstall

Use Windows **Settings → Apps → Installed apps → Grid Launcher → Uninstall** or the Start menu uninstall shortcut. Setup removes its files and shortcuts, and removes the startup command only if it still points to this copy. Profiles, preferences and activity remain in `%LOCALAPPDATA%\GridLauncher`.

The build does not sign executables. Check the file and verify the publisher before distributing.
