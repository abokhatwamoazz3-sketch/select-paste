namespace SelectPaste.Core;

/// <summary>The command stored under HKCU\Software\Microsoft\Windows\CurrentVersion\Run.</summary>
public static class StartupEntry
{
    public static string BuildCommand(string exePath) => "\"" + exePath + "\"";

    /// <summary>True when a Run value points at this exe, quoted or not, with or without arguments.</summary>
    public static bool PointsAt(string? command, string exePath)
    {
        if (string.IsNullOrWhiteSpace(command)) return false;
        var c = command.Trim();
        string path;
        if (c.StartsWith('"'))
        {
            var end = c.IndexOf('"', 1);
            path = end > 0 ? c[1..end] : c.Trim('"');
        }
        else
        {
            var lower = c.ToLowerInvariant();
            var exe = lower.IndexOf(".exe", StringComparison.Ordinal);
            path = exe > 0 ? c[..(exe + 4)] : c;
        }
        return string.Equals(path.Replace('/', '\\'), exePath.Replace('/', '\\'), StringComparison.OrdinalIgnoreCase);
    }
}
