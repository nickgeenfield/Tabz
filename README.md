# Tabz 1.6

Portable bookmark launchpad for Windows. .NET 8 WinForms. No installer.

**Author:** Nick Greenfield  
**Version:** 1.6  
**Licence:** GPL-3.0-or-later

## What it does

1. Keeps bookmarks on a calm board of **spaces**. **Main** is permanent. Other spaces can be added, renamed, and removed.
2. Each space holds **bookmark groups** (and optional subgroups). Groups pack into columns. A tall group only lengthens its own column.
3. **Flow** wraps a group's bookmarks across the width of the board. Turn it on for one group, or for the whole space, from the right-click menu or the Flow icon in the mode pill.
4. Four modes sit in that pill: **View** opens a bookmark, **Edit** changes it, **Drag & Drop** rearranges it, and **Select** marks several at once. **Lock** keeps the current mode after an action. **Delete** removes the selected bookmark, or every selected bookmark in Select mode, and can be undone. It does nothing while you are typing in a text box.
5. Right-click a bookmark or a group and choose **Colour** to set a colour blob, or **No colour**. The same blobs stay in Rename.
6. Website bookmarks can show **favicons**, or plain glyphs. A file shows the Windows icon for its type, and a folder shows the Windows folder icon. Email shortcuts keep their envelope.
7. **Dropbox backup** can mirror `tabz-data.json` and keep 30 days of dated snapshots.
8. **Settings** uses one card per section (appearance, bookmarks, groups, window, backup, data). Each card has a reset icon that restores only that section. Light and dark themes are both supported. The panel scrolls vertically.
9. **Add Bookmark** asks for the link type first, then the address, then the title. Placeholder text is dimmed, and it changes with the link type. A file or folder with an empty title takes its name from the path. **Save Bookmark**, **Create Bookmark**, and the Settings **Close** button are outlined pills in the Windows accent colour, with grey text.

## Install

1. Download `Tabz.exe` (or unzip `Tabz-v1.6.zip`, which contains `Tabz.exe` and a short `README.txt`).
2. Put `Tabz.exe` in any folder and run it. There is no installer.
3. The board is stored in `tabz-data.json` beside `Tabz.exe`. Favicons are cached in `favicons/` next to that file.

`Tabz-v1.6.zip` is 66,302,592 bytes. SHA-256 `a7e892b6a6c78cb5de253b0fb25e370071686be1149f03e8a05bba872fb68435`.

## Upgrade

1. Close Tabz, including the tray icon.
2. Replace `Tabz.exe` in the same folder. Leave `tabz-data.json` and `favicons/` where they are.
3. Tabz reads the existing file. Before it rewrites the file for a format change, it saves a dated copy beside it, named like `2026.12.04 tabz-data before v1.1.json`.

## Build from source

Requires the .NET 8 SDK. The Windows app targets `net8.0-windows` and sets `EnableWindowsTargeting`, so the solution also builds on Linux. The WinForms window itself runs on Windows.

```
dotnet test Tabz.sln -c Release
dotnet publish src/Tabz.App/Tabz.App.csproj -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false
```

The single-file `Tabz.exe` is written under `src/Tabz.App/bin/Release/net8.0-windows/win-x64/publish/`. That folder, and `bin/` and `obj/` generally, are gitignored.

## Known limits

* **Windows 10 or 11, 64-bit.** There is no macOS or Linux build of the window.
* **SmartScreen** may warn the first time you run an unsigned `Tabz.exe`.

## Licence

GPL-3.0-or-later. Author: Nick Greenfield.
