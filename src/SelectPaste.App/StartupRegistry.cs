using SelectPaste.Core;
using Microsoft.Win32;

namespace SelectPaste.App;

/// <summary>"Start with Windows": one value under HKCU\...\Run, for this user only.</summary>
internal static class StartupRegistry
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "select-paste";

    public static bool IsEnabled(string exePath)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return StartupEntry.PointsAt(key?.GetValue(ValueName) as string, exePath);
    }

    public static void Enable(string exePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.SetValue(ValueName, StartupEntry.BuildCommand(exePath));
    }

    public static void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
