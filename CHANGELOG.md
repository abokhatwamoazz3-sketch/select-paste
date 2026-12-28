# Changelog

## 0.1.0 (first release)

- Text you select by dragging or double-clicking is kept in a separate selection copy, as on Linux.
- Middle-click in a text field pastes that copy, at the spot you clicked. Your normal Ctrl+C clipboard is put back right after.
- Your clipboard is only borrowed when everything on it (text, HTML, pictures, Office vector pictures, file lists) can be put back exactly; otherwise it is left alone.
- If you or another app copy something while a selection is being read or pasted, the newer copy is kept.
- What select-paste itself puts on the clipboard is marked to stay out of Win+V history and the cloud clipboard.
- Off by default where it would get in the way: no copying in terminals, password managers and remote desktops; middle-click keeps its own job in browsers, File Explorer, terminals and design apps. Both lists can be edited.
- Pause, toggles and a settings window in the tray. Start with Windows.
