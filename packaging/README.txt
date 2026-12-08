Tabz Version 1.6
Portable bookmark launchpad for 64-bit Windows. No installer.

Unzip this folder anywhere and run Tabz.exe.

Your board is stored in tabz-data.json beside Tabz.exe, unless you pick another file in Settings. Icons are cached in the favicons folder next to that file.

The top bar runs left to right: the Tabz mark, sidebar toggle, collapse or expand all, space pills, search, view / edit / reorder / bulk, Flow, and the lock, then theme, styling, import and backup, and the round + button.

View opens a bookmark. Edit opens the editor and shows delete and add on group headers. Reorder drags groups, subgroups, and bookmarks. Bulk select shows a bar to move, highlight, or delete, with undo. The lock keeps the mode after one action. Unlocked, Tabz returns to view. Delete removes the selected bookmark, or the whole Select-mode selection, unless the cursor is in a text box. Right-click a bookmark or group and choose Colour to set or clear its colour.

Add Bookmark and Edit Bookmark put the link type first, then the address, then the title. The grey placeholder changes with the link type. Choosing a file or folder fills an empty title from the file or folder name, and leaves a title you typed alone. Save Bookmark, Create Bookmark, and the Settings Close button are outlined pills in your Windows accent colour, with grey text. Settings scrolls up and down only.

Search has a clear button. Esc, that button, or a click on empty board space dismisses it.

Styling covers system, light, and dark, font size, square or rounded corners, underlined group titles, column spacing, row spacing, and backgrounds (pastels, gradients, patterns, or an image). Row spacing is the vertical gap between bookmarks in columns and in Flow. Each settings section is its own card, and the reset icon in the card's top-right restores only that section.

The folder button imports browser HTML. A browser file asks whether to use the current space or a new space, then reports how many bookmarks were actually added. Tabz's own HTML opens on the space that received them. The same menu exports and imports a JSON backup, opens templates, and can clear the data.

Files and folders open directly. On the board, a file shows the Windows icon for its type (a picture, a document, a spreadsheet, a PDF, and so on) and a folder shows the Windows folder icon, including when the file is not on this machine. If Windows has no icon for it, Tabz draws the plain glyph instead. Websites still use favicons, and email shortcuts keep the envelope. The file picker can choose .url and .lnk shortcuts. Right-click the board, a bookmark, a group, or a space pill for the usual actions.

Dropbox backup copies tabz-data.json into the folder you choose and keeps a daily snapshot named like 2026.12.01 tabz-data.json for 30 days. If Dropbox is installed, Tabz looks in D:\Dropbox and then your user profile.

Shortcuts
  Ctrl+K          Search
  Esc             Clear search, or leave bulk select
  Ctrl+Z          Undo
  Ctrl+Y          Redo
  Ctrl+N          New bookmark
  Ctrl+Shift+N    New group
  Ctrl+,          Styling
  Alt+arrows      Reorder the focused item
  Delete          Remove the focused bookmark, subgroup, or group

Web links open in your default browser. Open all on a group launches each web link from Tabz, in order. Email shortcuts open as mailto links.

Main is permanent and cannot be deleted.

Flow
Right-click a group and tick Flow to wrap that group's bookmarks across the board. Right-click empty board space and tick Flow to wrap every group in the space. The Flow icon in the mode pill does the same for the current space. Untick either one to go back to columns. The choice is saved in tabz-data.json.

Upgrading
Close Tabz, including the tray icon, then replace Tabz.exe in the same folder. Keep tabz-data.json and the favicons folder beside it. Tabz reads the existing file. The first time a newer Tabz opens an older file it saves a copy next to it named like 2026.12.04 tabz-data before v1.1.json, then continues with your bookmarks.
