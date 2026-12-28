using System.Runtime.InteropServices;
using SelectPaste.Core;

namespace SelectPaste.App;

/// <summary>Everything this app has saved from the clipboard so it can be put back exactly.</summary>
internal sealed class ClipboardSnapshot
{
    public required ClipboardPlan Plan { get; init; }
    public List<(uint Id, FormatStorage Storage, byte[] Data)> Items { get; } = new();
}

/// <summary>
/// The clipboard, through the Win32 API. Opening it can fail for a moment while another app has it open,
/// so every open is retried a few times without blocking the message loop.
/// Whatever this app puts on the clipboard is marked so Windows clipboard history (Win+V),
/// cloud clipboard and clipboard managers that honour the marks leave it out.
/// </summary>
internal sealed class ClipboardAccess : IDisposable
{
    private const uint CF_UNICODETEXT = 13, CF_ENHMETAFILE = 14;
    private readonly NativeWindow _owner = new();
    private readonly uint _excludeMonitor = Native.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
    private readonly uint _noHistory = Native.RegisterClipboardFormat("CanIncludeInClipboardHistory");
    private readonly uint _noCloud = Native.RegisterClipboardFormat("CanUploadToCloudClipboard");

    public ClipboardAccess() => _owner.CreateHandle(new CreateParams());

    public static uint Sequence => Native.GetClipboardSequenceNumber();

    private async Task<bool> OpenAsync()
    {
        for (var i = 0; i < 12; i++)
        {
            if (Native.OpenClipboard(_owner.Handle)) return true;
            await Task.Delay(15);
        }
        return false;
    }

    /// <summary>Reads everything on the clipboard. Returns a snapshot whose plan says whether it can be put back.</summary>
    public async Task<ClipboardSnapshot?> SnapshotAsync()
    {
        if (!await OpenAsync()) return null;
        try
        {
            var ids = new List<uint>();
            for (var f = Native.EnumClipboardFormats(0); f != 0; f = Native.EnumClipboardFormats(f)) ids.Add(f);
            var present = ids.ToHashSet();
            var formats = new List<ClipboardFormat>();
            var data = new Dictionary<uint, byte[]>();
            long total = 0;
            foreach (var id in ids)
            {
                var storage = ClipboardPlan.StorageOf(id, present);
                long size = 0;
                if (storage == FormatStorage.Memory)
                {
                    var h = Native.GetClipboardData(id);
                    var declared = h == IntPtr.Zero ? -1 : (long)(ulong)Native.GlobalSize(h);
                    if (declared > 0 && total + declared > ClipboardPlan.DefaultMaxBytes)
                    {
                        size = declared; // too big: the plan will say so without the bytes being copied
                    }
                    else
                    {
                        var bytes = ReadGlobal(h);
                        size = bytes?.LongLength ?? -1;
                        if (bytes is not null) { data[id] = bytes; total += bytes.LongLength; }
                    }
                }
                else if (storage == FormatStorage.EnhancedMetafile)
                {
                    var h = Native.GetClipboardData(id);
                    var n = h == IntPtr.Zero ? 0u : Native.GetEnhMetaFileBits(h, 0, null);
                    if (n > 0)
                    {
                        var bytes = new byte[n];
                        Native.GetEnhMetaFileBits(h, n, bytes);
                        data[id] = bytes;
                        size = n;
                        total += n;
                    }
                    else size = -1;
                }
                formats.Add(new ClipboardFormat(id, size));
                if (storage == FormatStorage.Unsaveable) break; // the plan will say no; don't read more
            }
            var plan = ClipboardPlan.Decide(formats);
            var snap = new ClipboardSnapshot { Plan = plan };
            if (plan.CanRestore)
                foreach (var (id, storage) in plan.ToSave) snap.Items.Add((id, storage, data[id]));
            return snap;
        }
        finally { Native.CloseClipboard(); }
    }

    /// <summary>Puts a snapshot back. Returns false if the clipboard couldn't be opened.</summary>
    public async Task<bool> RestoreAsync(ClipboardSnapshot snapshot)
    {
        if (!snapshot.Plan.CanRestore || !await OpenAsync()) return false;
        try
        {
            Native.EmptyClipboard();
            foreach (var (id, storage, bytes) in snapshot.Items)
            {
                if (storage == FormatStorage.EnhancedMetafile)
                {
                    var emf = Native.SetEnhMetaFileBits((uint)bytes.Length, bytes);
                    if (emf != IntPtr.Zero && Native.SetClipboardData(id, emf) == IntPtr.Zero) Native.DeleteEnhMetaFile(emf);
                }
                else SetGlobal(id, bytes);
            }
            MarkPrivate();
            return true;
        }
        finally { Native.CloseClipboard(); }
    }

    public async Task<bool> SetTextAsync(string text)
    {
        if (!await OpenAsync()) return false;
        try
        {
            Native.EmptyClipboard();
            var bytes = new byte[(text.Length + 1) * 2];
            System.Text.Encoding.Unicode.GetBytes(text, 0, text.Length, bytes, 0);
            var ok = SetGlobal(CF_UNICODETEXT, bytes);
            MarkPrivate();
            return ok;
        }
        finally { Native.CloseClipboard(); }
    }

    public async Task<string?> GetTextAsync()
    {
        if (!await OpenAsync()) return null;
        try
        {
            var bytes = ReadGlobal(Native.GetClipboardData(CF_UNICODETEXT));
            if (bytes is null) return null;
            var s = System.Text.Encoding.Unicode.GetString(bytes);
            var nul = s.IndexOf('\0');
            return nul >= 0 ? s[..nul] : s;
        }
        finally { Native.CloseClipboard(); }
    }

    private void MarkPrivate()
    {
        SetGlobal(_excludeMonitor, new byte[4]);
        SetGlobal(_noHistory, BitConverter.GetBytes(0));
        SetGlobal(_noCloud, BitConverter.GetBytes(0));
    }

    private static byte[]? ReadGlobal(IntPtr h)
    {
        if (h == IntPtr.Zero) return null;
        var size = (long)(ulong)Native.GlobalSize(h);
        if (size <= 0 || size > ClipboardPlan.DefaultMaxBytes) return null;
        var p = Native.GlobalLock(h);
        if (p == IntPtr.Zero) return null;
        try
        {
            var bytes = new byte[size];
            Marshal.Copy(p, bytes, 0, (int)size);
            return bytes;
        }
        finally { Native.GlobalUnlock(h); }
    }

    private static bool SetGlobal(uint id, byte[] bytes)
    {
        var h = Native.GlobalAlloc(Native.GMEM_MOVEABLE, (UIntPtr)Math.Max(1, bytes.Length));
        if (h == IntPtr.Zero) return false;
        var p = Native.GlobalLock(h);
        if (p == IntPtr.Zero) { Native.GlobalFree(h); return false; }
        Marshal.Copy(bytes, 0, p, bytes.Length);
        Native.GlobalUnlock(h);
        if (Native.SetClipboardData(id, h) != IntPtr.Zero) return true; // the clipboard owns the memory now
        Native.GlobalFree(h);
        return false;
    }

    public void Dispose() => _owner.DestroyHandle();
}
