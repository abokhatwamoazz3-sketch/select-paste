# Contributing to select-paste

The goal: **middle-click pastes what you last selected, and nothing you didn't ask for ever changes.** Your normal clipboard coming back exactly as it was matters more than any single paste working.

## How the code is laid out

```
src/SelectPaste.Core/     every decision, with no Windows calls; builds and tests anywhere
  SelectionGesture.cs     drag and double-click detection from button presses and releases
  Decisions.cs            copy or not, paste or not, which way to paste, whether to give the clipboard back
  ClipboardPlan.cs        whether everything on the clipboard can be saved and put back exactly
  AppPolicy.cs            the no-copy and no-paste app lists
  Settings.cs             settings, defaults and their allowed ranges
  SettingsFile.cs         loading (never throws) and saving
  TextStrokes.cs          text -> keystrokes, for the typing fallback
  StartupEntry.cs         the "Start with Windows" command
src/SelectPaste.App/      the Windows part
  Watcher.cs              the mouse and keyboard hooks, and the copy and paste steps
  ClipboardAccess.cs      reading, saving and restoring the clipboard
  InputSender.cs          SendInput: Ctrl+C, Ctrl+V, the placing click, typing
  AppLookup.cs            which program owns a window, and whether keys can reach it
  Native.cs               every Win32 call in one file
tests/SelectPaste.Core.Tests/
```

If a change can live in Core, put it there and test it. The App project should stay a thin layer.

## Rules for changes

1. **Hooks must answer fast.** Do no clipboard, file or UI work inside a hook; post it to the message loop.
2. **When in doubt, change nothing.** An unknown app, a clipboard that can't be saved, a key held down, a busy clipboard: skip the copy or let the click through.
3. **Never lose what's on the clipboard.** If a new format type appears, `ClipboardPlan` must say whether it can be saved; unknown handle types stop the borrow.

## Running the tests

```bash
dotnet test
```

Use made-up program names in tests (`contoso-notes`) or well-known ones, never anyone's real data.

## Style

- Keep user-facing text plain: say what happened and what to do.
- No new NuGet packages in the app. The tests use xUnit only.
- No network access, telemetry or logging to disk. The selection copy stays in memory.
