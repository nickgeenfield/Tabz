# Tabz

Tabz 1.0.8 (Build 8) is a portable Windows bookmark launchpad. It keeps a calm multi-column board of groups, optional subgroups, and compact link pills, and it runs from a folder with no installer.

Everything lives in one readable `tabz-data.json` file next to `Tabz.exe` (or in a folder you choose). Favicons are cached in `favicons/` beside that file. The window, taskbar, tray, and top-bar mark use the bookmark icon.

The top bar, left to right: the Tabz mark, a sidebar toggle (board or sidebar), collapse/expand all, space names in one rounded tray with a `+` beside it, inline search, the view / edit / reorder / bulk modes with a lock, theme, styling, import and backup, and a round `+` for new bookmarks, groups, subgroups, and spaces. The selected space and the selected mode sit on a raised pill. Groups pack into masonry columns, so a tall group only lengthens its own column. Square corners and underlined group titles in Styling apply on both layouts and are saved with the board.

## Run

Unzip `Tabz-Build-8.zip` anywhere on Windows 10 or 11 (64-bit) and start `Tabz.exe`.

The first launch can start from a template (Everyday Essentials, Work, or News & Reading). Untick anything you do not want before it is added. The permanent **Main** space cannot be deleted.

## Shortcuts

- `Ctrl+K` focuses search. `Esc`, the `×` in the box, or a click on empty board space clears it.
- `Ctrl+Z` undoes a bookmark, group, subgroup, or bulk change. `Ctrl+Y` redoes it. Bulk actions show an undo toast at the top.
- `Ctrl+N` adds a bookmark. `Ctrl+Shift+N` adds a group. `Ctrl+,` opens settings.
- `Alt+Up` / `Alt+Down` reorder the focused space, group, subgroup, or bookmark.
- `Alt+Left` / `Alt+Right` do the same, and move a bookmark into the previous or next list.
- `Delete` removes the focused bookmark, subgroup, or group.
- Drag pills, group headers, and subgroup headers to rearrange them. Drop a bookmark on a space name to move it into that space. Drop a group on another space's name to move the group.

Web links open in the default browser. **Open all** on a group or subgroup launches each web link from Tabz itself, in order. Files and folders open through Windows, with Explorer and Copy path on the right-click menu. Email shortcuts store a recipient, subject, and body and open as `mailto:` links.

## Data and backup

Settings can point Tabz at another data file. A `tabz.path` file next to the executable remembers that choice.

Turn on Dropbox backup to mirror `tabz-data.json` into a folder (Tabz looks for `D:\Dropbox` and then `%USERPROFILE%\Dropbox`, and uses a `Tabz` subfolder when it finds one). Each save also writes a snapshot named `YYYY.MM.DD tabz-data.json` and keeps 30 days of those files.

Import Netscape bookmark HTML from Chrome, Edge, Firefox, Safari, Brave, or Opera. Folders on the Bookmarks bar, Favorites bar, and Other bookmarks become their own columns. Loose links on the bar stay in a Bookmarks bar column, and folders nested inside those columns become subgroups. Export the same format, or a full JSON backup. JSON import merges: it adds what is missing and keeps highlights and subgroup colours, without deleting what is already there.

Right-click empty board space to pick a pastel, gradient, or background image. Column spacing is in Settings. Drag a column header to reorder it, and in the sidebar drag a pill onto a group name to move it.

## Develop

Requires the .NET 8 SDK. The Windows app targets `net8.0-windows` and sets `EnableWindowsTargeting` so it can be built on Linux.

```bash
dotnet test Tabz.sln -c Release
dotnet publish src/Tabz.App/Tabz.App.csproj -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false
```

The publish folder contains `Tabz.exe`.
