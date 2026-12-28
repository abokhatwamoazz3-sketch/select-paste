using System.Diagnostics;

namespace SelectPaste.App;

/// <summary>Finds which program owns a window, quickly enough for a mouse hook. Cached per process for a few seconds.</summary>
internal sealed class AppLookup
{
    private readonly record struct Entry(string? Name, bool CanType, long Until);
    private readonly Dictionary<uint, Entry> _cache = new();
    private readonly bool _iAmElevated = IsElevated(Native.GetCurrentProcess());

    public (string? Name, bool CanType, IntPtr Root) Foreground() => ForWindow(Native.GetForegroundWindow());

    public (string? Name, bool CanType, IntPtr Root) AtPoint(int x, int y) =>
        ForWindow(Native.WindowFromPoint(new Native.POINT { x = x, y = y }));

    private (string? Name, bool CanType, IntPtr Root) ForWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return (null, false, IntPtr.Zero);
        var root = Native.GetAncestor(hwnd, Native.GA_ROOT);
        Native.GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == 0) return (null, false, root);
        var now = Environment.TickCount64;
        if (!_cache.TryGetValue(pid, out var e) || e.Until <= now)
        {
            string? name = null;
            try { using var p = Process.GetProcessById((int)pid); name = p.ProcessName; }
            catch (Exception) { /* the process ended or can't be read: leave it alone */ }
            e = new Entry(name, _iAmElevated || !IsElevatedPid(pid), now + 5000);
            if (_cache.Count > 64) _cache.Clear();
            _cache[pid] = e;
        }
        return (e.Name, e.CanType, root);
    }

    /// <summary>Windows blocks a normal app from typing into an app running as administrator.
    /// An app whose token can't even be read is treated the same way.</summary>
    private static bool IsElevatedPid(uint pid)
    {
        var h = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (h == IntPtr.Zero) return true;
        try { return IsElevated(h); }
        finally { Native.CloseHandle(h); }
    }

    private static bool IsElevated(IntPtr process)
    {
        if (!Native.OpenProcessToken(process, Native.TOKEN_QUERY, out var token)) return true;
        try { return Native.GetTokenInformation(token, Native.TokenElevation, out var elevated, sizeof(int), out _) && elevated != 0; }
        finally { Native.CloseHandle(token); }
    }
}
