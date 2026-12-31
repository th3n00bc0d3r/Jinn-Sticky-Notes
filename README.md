# Jinn Sticky Notes

Minimal sticky notes that live on the Windows desktop. Part of **Jinn Widgets**.

- Notes sit on the desktop, behind your windows. They are not in the taskbar or Alt+Tab, only an icon by the clock.
- Works across several screens. Each note remembers its screen and returns to it when that screen is plugged in again.
- Checklists, eight colours, and a pin to keep a note above other windows.
- Everything is saved as you type, on this PC only.

## Use

| To | Do this |
|---|---|
| Bring all notes to the front, or put them back | Click the icon by the clock |
| New, hide, restore deleted, start with Windows, quit | Right-click the icon |
| Move or resize a note | Drag its top, or an edge |
| Add a note | **+** or Ctrl+N |
| Make a checklist | Tick button or Ctrl+T. Enter adds an item |
| Change text size | Ctrl + mouse wheel |

Notes are in `%APPDATA%\Jinn Widgets\Sticky Notes\notes.json`, with the previous save next to it as `notes.json.bak`. The last 30 deleted notes can be restored. Uninstalling leaves the folder in place.

## Build

Run `build.ps1`. It needs the .NET 10 SDK and Inno Setup 6. `src/make-icon.py` redraws the icon.

For testing, set `JINN_STICKY_DATA` to a folder to run a separate copy with its own notes.
