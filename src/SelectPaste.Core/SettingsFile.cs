using System.Text.Json;

namespace SelectPaste.Core;

public sealed record SettingsLoad(SelectPasteSettings Settings, string? Error);

/// <summary>Reads and writes settings.json. Reading never throws.</summary>
public static class SettingsFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "select-paste", "settings.json");

    /// <summary>A file that can't be read gives the defaults with copying and pasting off, and the reason,
    /// so a broken file never makes the app act in ways you switched off.</summary>
    public static SettingsLoad Parse(string text)
    {
        try
        {
            var s = JsonSerializer.Deserialize<SelectPasteSettings>(text, Options);
            if (s is null) return new SettingsLoad(Off(), "settings.json is empty.");
            if (s.Version > SelectPasteSettings.CurrentVersion)
                return new SettingsLoad(Off(), $"settings.json was written by a newer version of select-paste (file version {s.Version}).");
            return new SettingsLoad(s.Clamped(), null);
        }
        catch (JsonException e)
        {
            var where = e.LineNumber is long l ? $" (line {l + 1})" : "";
            return new SettingsLoad(Off(), "settings.json is not valid JSON" + where + ".");
        }
    }

    public static SettingsLoad Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                var d = new SelectPasteSettings();
                Save(path, d);
                return new SettingsLoad(d, null);
            }
            return Parse(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new SettingsLoad(Off(), "settings.json could not be read: " + e.Message);
        }
    }

    public static string Serialize(SelectPasteSettings s) => JsonSerializer.Serialize(s.Clamped(), Options);

    public static void Save(string path, SelectPasteSettings s, bool keepBrokenCopy = false)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        if (keepBrokenCopy && File.Exists(path)) File.Copy(path, path + ".bad", overwrite: true);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, Serialize(s));
        File.Move(tmp, path, overwrite: true);
    }

    private static SelectPasteSettings Off() => new() { Enabled = false };
}
