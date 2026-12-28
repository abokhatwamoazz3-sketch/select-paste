# select-paste

**Select text, then middle-click to paste it. Your normal Ctrl+C clipboard stays as it was.**

On Linux, any text you select is ready to paste with the middle mouse button, separately from Ctrl+C and Ctrl+V. So you can copy a link with Ctrl+C, select a name somewhere else, and paste both without one replacing the other. select-paste brings that to Windows as a small tray app.

It answers one of the oldest open requests for Windows power tools: [PowerToys #14](https://github.com/microsoft/PowerToys/issues/14).

## Download

Get `select-paste-windows.zip` from the [latest release](https://github.com/abokhatwamoazz3-sketch/select-paste/releases/latest), unzip it anywhere, and double-click `Start.bat`. Nothing to install: .NET is built into the .exe.

## How to use it

1. Start it. A text-cursor icon appears in the tray (next to the clock).
2. Select some text by dragging over it, or double-click a word. The tray icon gets a white dot: select-paste is holding it.
3. Point at a text field (where the mouse shows the text cursor) and press the middle button (the wheel). The text is pasted where you clicked.

Your Ctrl+C clipboard is not changed by any of this.

## How it works, and what it does to be safe

Windows has no second clipboard, so select-paste borrows the real one for a moment:

- **Keeping a selection.** When you let go after dragging over text, or double-click text, it waits a moment, saves everything on your clipboard, presses Ctrl+C for you, reads the text, and puts your clipboard back.
- **Pasting.** On a middle-click over a text field it clicks there (so the text cursor moves to that spot), saves your clipboard, puts the selection on it, presses Ctrl+V, and puts your clipboard back about half a second later.

The safety rules:

- **It only borrows the clipboard when it can put it back exactly.** Text, formatted text and HTML, pictures, Office vector pictures, copied files and app formats are saved byte for byte. If the clipboard holds something that can't be copied (a few old programs put raw handles on it), select-paste leaves it alone and tells you once. For a paste it then types the selection instead, if it's short.
- **A newer copy always wins.** If you press a key while a selection is being read (say, your own Ctrl+C), or anything else copies while a paste is running, your clipboard is not "put back" over the newer copy.
- **It only reacts to text.** A drag or double-click counts only if the mouse showed the text cursor when you pressed the button, so dragging windows, files, sliders or scroll bars never sets off a copy. Middle-click is only taken over when the mouse shows the text cursor; everywhere else it does its normal job.
- **Not where it gets in the way.** By default it never copies in terminals (Ctrl+C stops the running program there when nothing is selected), password managers and remote desktops, and middle-click keeps its own job in browsers (open link in a new tab, scroll), File Explorer, terminals and design apps. Both lists are in Settings.
- **Not while you hold a key.** If Shift, Ctrl, Alt or Win is down, nothing happens: Ctrl+Shift+C means something else in many apps.
- **Apps running as administrator** are left alone, because Windows doesn't let a normal app send keys to them.
- **The selection copy stays in memory.** It is never written to disk and is gone when you exit. **Forget the selection copy** in the tray menu clears it right away. No network connections, no log.
- **Clipboard history.** What select-paste itself puts on the clipboard is marked so Win+V history and the cloud clipboard skip it. The Ctrl+C that reads a selection is done by the app you selected in, though, so **a selection can still show up in Win+V history or a clipboard manager.** If that matters to you, add the app to the no-copy list or turn off selection copy while you work with private text.

## Settings

Double-click the tray icon. The tray menu also has quick switches for **Keep a copy of selected text** and **Middle-click pastes it**, and **Pause**.

Settings live in `%APPDATA%\select-paste\settings.json`:

```json
{
  "Version": 1,
  "Enabled": true,
  "CopyOnSelect": true,
  "MiddleClickPaste": true,
  "ClickToPlaceCursor": true,
  "DragThresholdPixels": 6,
  "CopyDelayMs": 60,
  "CopyWaitMs": 300,
  "RestoreDelayMs": 400,
  "NoCopyApps": [ "windowsterminal", "cmd", "powershell", "keepassxc", "mstsc", "..." ],
  "NoPasteApps": [ "chrome", "msedge", "firefox", "explorer", "photoshop", "..." ]
}
```

- **RestoreDelayMs**: how long the selection stays on the clipboard after Ctrl+V. If a middle-click paste sometimes inserts your normal clipboard instead, the app reads the clipboard slowly: raise this.
- **ClickToPlaceCursor**: `false` pastes at the text cursor where it already is, like Ctrl+V. Then the window under the mouse must already be the one in front.
- App names are as Task Manager > Details shows them, without `.exe`.

Numbers out of range are pulled back into range. A file that can't be read turns select-paste off (so it never does something you switched off) and says why; saving from Settings starts over and keeps the old file as `settings.json.bad`.

## Limits

- **It hasn't been tried on real Windows yet.** The decisions, the clipboard rules and the settings file are tested automatically (60 tests), and the app builds for Windows on every change, but this first version has not been run by a person on a real PC. Please report what you find.
- **It needs the app to answer Ctrl+C.** Apps that don't copy with Ctrl+C, or draw their own text cursor, won't have their selections kept.
- **Selecting with the keyboard** (Shift+arrows) is not noticed. Only mouse selections are.
- **Some apps read the clipboard late.** See RestoreDelayMs above.
- **Clipboard managers** may see each selection for a moment, as explained above.

## Build from source

You need Windows 10 or 11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/abokhatwamoazz3-sketch/select-paste
cd select-paste
dotnet run --project src/SelectPaste.App
```

Every push also builds the app on GitHub Actions; download it from the run's artifacts.

```bash
dotnet test     # gestures, decisions, clipboard rules and settings; runs on Windows, macOS and Linux
dotnet build    # the whole app; also builds on Linux thanks to EnableWindowsTargeting
```

See [CONTRIBUTING.md](CONTRIBUTING.md) and the [good first issues](docs/GOOD_FIRST_ISSUES.md).

## Removing it

1. Untick **Start with Windows** in the tray menu. This deletes the one value select-paste adds, `select-paste` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
2. Choose **Exit**. The hooks go with it.
3. Delete the program folder and `%APPDATA%\select-paste`.

## License

MIT
