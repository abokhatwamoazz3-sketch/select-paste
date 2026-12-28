namespace SelectPaste.Core;

/// <summary>How a clipboard format's data can be saved and put back.</summary>
public enum FormatStorage
{
    /// <summary>A block of memory: copied byte for byte. Text, HTML, RTF, pictures as DIB, file lists, app formats.</summary>
    Memory,
    /// <summary>An enhanced metafile (vector picture from Office and others): saved as its bytes.</summary>
    EnhancedMetafile,
    /// <summary>Windows makes this one again by itself from another format that is saved, so it is skipped.</summary>
    Synthesized,
    /// <summary>A handle that can't be copied (bitmap or palette with no DIB beside it, owner-drawn, private GDI data).</summary>
    Unsaveable,
}

public readonly record struct ClipboardFormat(uint Id, long SizeBytes);

/// <summary>
/// Before the clipboard is borrowed for a moment, this decides whether everything on it can be put back exactly.
/// If not, the clipboard is left alone: losing a copied picture or file list would be worse than a missed selection.
/// </summary>
public sealed class ClipboardPlan
{
    public const uint CF_TEXT = 1, CF_BITMAP = 2, CF_METAFILEPICT = 3, CF_OEMTEXT = 7, CF_DIB = 8, CF_PALETTE = 9,
        CF_UNICODETEXT = 13, CF_ENHMETAFILE = 14, CF_LOCALE = 16, CF_DIBV5 = 17, CF_OWNERDISPLAY = 0x80;

    /// <summary>The default limit on what is held in memory while borrowing the clipboard.</summary>
    public const long DefaultMaxBytes = 64L * 1024 * 1024;

    public bool CanRestore { get; }
    public string Reason { get; }
    /// <summary>The formats to save, in the order they were on the clipboard, with how each is stored.</summary>
    public IReadOnlyList<(uint Id, FormatStorage Storage)> ToSave { get; }

    private ClipboardPlan(bool ok, string reason, IReadOnlyList<(uint, FormatStorage)> save)
    {
        CanRestore = ok; Reason = reason; ToSave = save;
    }

    public static FormatStorage StorageOf(uint id, IReadOnlyCollection<uint> present)
    {
        bool Has(uint f) => present.Contains(f);
        switch (id)
        {
            case CF_BITMAP:
            case CF_PALETTE:
                return Has(CF_DIB) || Has(CF_DIBV5) ? FormatStorage.Synthesized : FormatStorage.Unsaveable;
            case CF_METAFILEPICT:
                return Has(CF_ENHMETAFILE) ? FormatStorage.Synthesized : FormatStorage.Unsaveable;
            case CF_ENHMETAFILE:
                return FormatStorage.EnhancedMetafile;
        }
        if (id >= CF_OWNERDISPLAY && id <= 0x8F) return FormatStorage.Unsaveable;   // owner display and CF_DSP* formats
        if (id >= 0x200 && id <= 0x3FF) return FormatStorage.Unsaveable;            // CF_PRIVATEFIRST..CF_GDIOBJLAST
        return FormatStorage.Memory;                                                // standard memory formats and registered formats
    }

    public static ClipboardPlan Decide(IReadOnlyList<ClipboardFormat> formats, long maxBytes = DefaultMaxBytes)
    {
        var present = formats.Select(f => f.Id).ToHashSet();
        var save = new List<(uint, FormatStorage)>();
        long total = 0;
        foreach (var f in formats)
        {
            var storage = StorageOf(f.Id, present);
            switch (storage)
            {
                case FormatStorage.Unsaveable:
                    return new ClipboardPlan(false, $"your clipboard holds data (format {f.Id}) that can't be put back exactly", Array.Empty<(uint, FormatStorage)>());
                case FormatStorage.Synthesized:
                    continue;
            }
            if (f.SizeBytes < 0)
                return new ClipboardPlan(false, $"part of your clipboard (format {f.Id}) couldn't be read", Array.Empty<(uint, FormatStorage)>());
            total += f.SizeBytes;
            if (total > maxBytes)
                return new ClipboardPlan(false, "your clipboard holds more than " + (maxBytes / (1024 * 1024)) + " MB", Array.Empty<(uint, FormatStorage)>());
            save.Add((f.Id, storage));
        }
        return new ClipboardPlan(true, "", save);
    }
}
