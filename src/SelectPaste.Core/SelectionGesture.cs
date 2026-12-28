namespace SelectPaste.Core;

public enum Gesture
{
    None,
    /// <summary>Held the left button and moved: a drag-selection.</summary>
    Drag,
    /// <summary>Double- or triple-click: selects a word or a line.</summary>
    MultiClick,
}

/// <summary>
/// Watches left-button presses and releases and says when you probably just selected text.
/// Only presses that start over text (the I-beam cursor) count, so dragging a window,
/// a slider, a file or a scroll bar never triggers a copy.
/// </summary>
public sealed class GestureTracker
{
    private int _downX, _downY;
    private long _downTime;
    private bool _downOverText;
    private bool _down;
    private long _lastUpTime = long.MinValue / 2;
    private int _lastUpX, _lastUpY;
    private int _clicks;

    public int DragThresholdPixels { get; set; } = 6;
    /// <summary>Windows' double-click time (GetDoubleClickTime).</summary>
    public int DoubleClickMs { get; set; } = 500;
    /// <summary>Windows' double-click rectangle (SM_CXDOUBLECLK, SM_CYDOUBLECLK).</summary>
    public int DoubleClickWidth { get; set; } = 4;
    public int DoubleClickHeight { get; set; } = 4;

    /// <summary>Clicks made by programs (including this one) are ignored completely.</summary>
    public void OnLeftDown(int x, int y, long timeMs, bool overText, bool injected)
    {
        if (injected) return;
        var near = Math.Abs(x - _lastUpX) <= DoubleClickWidth / 2 + 1 && Math.Abs(y - _lastUpY) <= DoubleClickHeight / 2 + 1;
        _clicks = timeMs - _lastUpTime <= DoubleClickMs && near ? _clicks + 1 : 1;
        _downX = x; _downY = y; _downTime = timeMs;
        _downOverText = overText;
        _down = true;
    }

    public Gesture OnLeftUp(int x, int y, long timeMs, bool injected)
    {
        if (injected || !_down) return Gesture.None;
        _down = false;
        _lastUpTime = timeMs; _lastUpX = x; _lastUpY = y;
        if (!_downOverText) return Gesture.None;
        var dx = x - _downX; var dy = y - _downY;
        if (dx * dx + dy * dy >= DragThresholdPixels * DragThresholdPixels) { _clicks = 0; return Gesture.Drag; }
        return _clicks >= 2 ? Gesture.MultiClick : Gesture.None;
    }

    /// <summary>How long the button was held for the last press. Very long holds are still drags.</summary>
    public long HeldMs(long nowMs) => nowMs - _downTime;
}
