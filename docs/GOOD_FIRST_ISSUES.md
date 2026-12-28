# Good first issues

Small, self-contained pieces of work. Each one can be done and tested on its own.

1. **Shift+click selections.** Shift+click extends a selection in most editors, but `GestureTracker` ignores it. Add it as a third gesture, with tests, and decide how it fits with the "a modifier is held" rule.
2. **Paste with a hotkey.** A global hotkey (for keyboards-only or laptops without a middle button) that pastes the selection copy at the text cursor.
3. **Show the selection copy.** A tray menu item that shows the first 100 characters of what's held, in a small window that closes by itself.
4. **Per-app paste method.** Some apps read the clipboard slowly. Let the no-paste list take an optional setting per app (`slowapp:type` to always type, or `slowapp:900` for a longer restore delay), parsed in `Settings.cs`, with tests.
5. **Custom text cursors.** A few apps draw their own text cursor, so selections there aren't noticed. Find which ones, and add an option to treat any cursor as text in a list of apps.
6. **Pause while a game is in full screen.** Detect a full-screen app in front and pause until it's gone.
7. **Translate the settings window.** Move the strings into a resource file so they can be translated.
