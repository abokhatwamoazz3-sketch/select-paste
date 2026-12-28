using System.ComponentModel;
using System.Runtime.InteropServices;
using SelectPaste.Core;

namespace SelectPaste.App;

/// <summary>
/// Watches the mouse (and, for one check, the keyboard) and runs the copy and paste steps.
/// The hooks only decide; the clipboard work runs a moment later on the message loop, with
/// awaited waits, so the hooks always answer Windows quickly.
/// Keys are never recorded: the keyboard hook keeps only the time of your last key press.
/// </summary>
internal sealed class Watcher : IDisposable
{
    private readonly Native.LowLevelProc _mouseProc, _keyProc;
    private readonly GestureTracker _gestures = new();
    private readonly AppLookup _apps = new();
    private readonly ClipboardAccess _clipboard = new();
    private readonly SynchronizationContext _ui;
    private readonly IntPtr _ibeam = Native.LoadCursor(IntPtr.Zero, (IntPtr)Native.IDC_IBEAM);
    private IntPtr _mouseHook, _keyHook;
    private bool _swallowMiddleUp;
    private bool _busy;
    private long _lastPhysicalKey;
    private SelectPasteSettings _settings = new();
    private AppPolicy _policy = new(new SelectPasteSettings());

    /// <summary>The selection copy. Kept in memory only, never written to disk.</summary>
    public string? Buffer { get; private set; }
    public bool Paused { get; set; }

    /// <summary>Raised with a plain explanation when a copy or paste was skipped to keep your clipboard safe.</summary>
    public event Action<string>? Notice;
    public event Action? BufferChanged;

    public Watcher()
    {
        _mouseProc = OnMouse; // kept in fields so the garbage collector never frees them while Windows calls them
        _keyProc = OnKey;
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        ApplySystemDoubleClick();
    }

    public SelectPasteSettings Settings
    {
        get => _settings;
        set
        {
            _settings = value.Clamped();
            _policy = new AppPolicy(_settings);
            _gestures.DragThresholdPixels = _settings.DragThresholdPixels;
        }
    }

    public void ClearBuffer() { Buffer = null; BufferChanged?.Invoke(); }

    public void Start()
    {
        var module = Native.GetModuleHandle(null);
        _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseProc, module, 0);
        if (_mouseHook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not watch the mouse.");
        _keyHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _keyProc, module, 0);
        if (_keyHook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not watch the keyboard.");
    }

    private void ApplySystemDoubleClick()
    {
        _gestures.DoubleClickMs = (int)Native.GetDoubleClickTime();
        _gestures.DoubleClickWidth = Native.GetSystemMetrics(Native.SM_CXDOUBLECLK);
        _gestures.DoubleClickHeight = Native.GetSystemMetrics(Native.SM_CYDOUBLECLK);
    }

    private bool CursorIsTextBeam()
    {
        var info = new Native.CURSORINFO { cbSize = Marshal.SizeOf<Native.CURSORINFO>() };
        return Native.GetCursorInfo(ref info) && info.hCursor == _ibeam;
    }

    private IntPtr OnKey(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam.ToInt32() is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN)
        {
            var k = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
            if ((k.flags & Native.LLKHF_INJECTED) == 0) _lastPhysicalKey = Environment.TickCount64;
        }
        return Native.CallNextHookEx(_keyHook, nCode, wParam, lParam);
    }

    private IntPtr OnMouse(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0) return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        var msg = wParam.ToInt32();
        if (msg is not (Native.WM_LBUTTONDOWN or Native.WM_LBUTTONUP or Native.WM_MBUTTONDOWN or Native.WM_MBUTTONUP))
            return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        try
        {
            var m = Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam);
            var injected = (m.flags & Native.LLMHF_INJECTED) != 0;
            var now = Environment.TickCount64;
            switch (msg)
            {
                case Native.WM_LBUTTONDOWN:
                    _gestures.OnLeftDown(m.pt.x, m.pt.y, now, CursorIsTextBeam(), injected);
                    break;
                case Native.WM_LBUTTONUP:
                    var g = _gestures.OnLeftUp(m.pt.x, m.pt.y, now, injected);
                    if (g != Gesture.None && !_busy)
                    {
                        var app = _apps.Foreground();
                        var d = Decisions.ShouldCopy(g, _settings, _policy, app.Name, Paused, Native.AnyModifierDown());
                        if (d.Go && app.CanType) _ui.Post(_ => _ = CopySelectionAsync(app.Root), null);
                    }
                    break;
                case Native.WM_MBUTTONDOWN:
                    _swallowMiddleUp = false;
                    if (_busy || injected) break;
                    var target = _apps.AtPoint(m.pt.x, m.pt.y);
                    var p = Decisions.ShouldPaste(_settings, _policy, target.Name, Paused, injected, CursorIsTextBeam(), Native.AnyModifierDown(), Buffer);
                    // Without the placing click, the keys go to the window in front, so it has to be the one under the mouse.
                    var reachable = target.CanType && (_settings.ClickToPlaceCursor || target.Root == Native.GetAncestor(Native.GetForegroundWindow(), Native.GA_ROOT));
                    if (p.Go && reachable)
                    {
                        _swallowMiddleUp = true;
                        var text = Buffer!;
                        _ui.Post(_ => _ = PasteAsync(text), null);
                        return (IntPtr)1;
                    }
                    break;
                case Native.WM_MBUTTONUP:
                    if (_swallowMiddleUp && !injected) { _swallowMiddleUp = false; return (IntPtr)1; }
                    break;
            }
        }
        catch (Exception) { /* never let a bug eat a click */ }
        return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    /// <summary>Asks the app for the selection with Ctrl+C, keeps it, and puts your clipboard back.</summary>
    private async Task CopySelectionAsync(IntPtr window)
    {
        if (_busy) return;
        _busy = true;
        var started = Environment.TickCount64;
        try
        {
            await Task.Delay(_settings.CopyDelayMs);
            if (Native.AnyModifierDown() || Native.IsDown(Native.VK_LBUTTON)) return;
            if (Native.GetAncestor(Native.GetForegroundWindow(), Native.GA_ROOT) != window) return; // you moved on
            var snapshot = await _clipboard.SnapshotAsync();
            if (snapshot is null) return; // another app is holding the clipboard; try again next selection
            if (!snapshot.Plan.CanRestore) { Notice?.Invoke("Selection not copied: " + snapshot.Plan.Reason + ", and it's kept safe."); return; }

            var before = ClipboardAccess.Sequence;
            if (!InputSender.CtrlPlus('C')) return;
            var deadline = Environment.TickCount64 + _settings.CopyWaitMs;
            while (ClipboardAccess.Sequence == before && Environment.TickCount64 < deadline) await Task.Delay(15);
            if (ClipboardAccess.Sequence == before) return; // nothing was selected after all: the clipboard is untouched

            await Task.Delay(30); // let the app finish writing all its formats
            var afterCopy = ClipboardAccess.Sequence;
            var text = await _clipboard.GetTextAsync();
            // If you pressed a key meanwhile (say your own Ctrl+C) or something else copied, leave the clipboard as it is now.
            if (_lastPhysicalKey < started && Decisions.ShouldRestore(afterCopy, ClipboardAccess.Sequence))
                await _clipboard.RestoreAsync(snapshot);
            if (Decisions.IsUsableSelection(text)) { Buffer = text; BufferChanged?.Invoke(); }
        }
        finally { _busy = false; }
    }

    /// <summary>Puts the selection copy into the text field under the mouse.</summary>
    private async Task PasteAsync(string text)
    {
        if (_busy) return;
        _busy = true;
        try
        {
            if (_settings.ClickToPlaceCursor)
            {
                InputSender.LeftClickHere();
                await Task.Delay(40);
            }
            var snapshot = await _clipboard.SnapshotAsync();
            var method = snapshot is null ? (text.Length <= Decisions.TypeLimit ? PasteMethod.Type : PasteMethod.None)
                : Decisions.ChoosePasteMethod(snapshot.Plan, text);
            switch (method)
            {
                case PasteMethod.ClipboardSwap:
                    if (!await _clipboard.SetTextAsync(text)) return;
                    var ours = ClipboardAccess.Sequence;
                    InputSender.CtrlPlus('V');
                    await Task.Delay(_settings.RestoreDelayMs);
                    if (Decisions.ShouldRestore(ours, ClipboardAccess.Sequence)) await _clipboard.RestoreAsync(snapshot!);
                    break;
                case PasteMethod.Type:
                    InputSender.Type(text);
                    break;
                default:
                    Notice?.Invoke("Paste skipped: the selection is too long to type, and your clipboard holds something that can't be put back exactly.");
                    break;
            }
        }
        finally { _busy = false; }
    }

    public void Dispose()
    {
        if (_mouseHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
        if (_keyHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_keyHook); _keyHook = IntPtr.Zero; }
        _clipboard.Dispose();
    }
}
