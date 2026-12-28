namespace SelectPaste.Core;

/// <summary>Apps are matched by their program file name, without folder or ".exe", ignoring case.</summary>
public static class AppName
{
    /// <summary>"C:\Program Files\Mozilla Firefox\firefox.exe", "Firefox.EXE" and "firefox" all become "firefox".</summary>
    public static string Normalize(string? name)
    {
        var n = (name ?? "").Trim().Trim('"');
        var slash = Math.Max(n.LastIndexOf('\\'), n.LastIndexOf('/'));
        if (slash >= 0) n = n[(slash + 1)..];
        if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n[..^4];
        return n.Trim().ToLowerInvariant();
    }
}
