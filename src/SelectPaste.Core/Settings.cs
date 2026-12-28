namespace SelectPaste.Core;

/// <summary>What %APPDATA%\select-paste\settings.json holds.</summary>
public sealed class SelectPasteSettings
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public bool Enabled { get; set; } = true;
    /// <summary>Keep a copy of text you select (by dragging or double-clicking) for the middle button.</summary>
    public bool CopyOnSelect { get; set; } = true;
    /// <summary>The middle button pastes the selection copy into the text field under the mouse.</summary>
    public bool MiddleClickPaste { get; set; } = true;
    /// <summary>Click where the middle button was pressed before pasting, so the text lands there, as on Linux.</summary>
    public bool ClickToPlaceCursor { get; set; } = true;
    /// <summary>How far the mouse must move while held down to count as a drag-selection.</summary>
    public int DragThresholdPixels { get; set; } = 6;
    /// <summary>Wait after you let go of the button before asking the app for the selection.</summary>
    public int CopyDelayMs { get; set; } = 60;
    /// <summary>How long to wait for the app to answer Ctrl+C.</summary>
    public int CopyWaitMs { get; set; } = 300;
    /// <summary>How long the selection stays on the clipboard after Ctrl+V before your own clipboard is put back.
    /// Raise it if a paste sometimes inserts your normal clipboard instead.</summary>
    public int RestoreDelayMs { get; set; } = 400;

    /// <summary>Apps where selecting text is never copied: terminals (Ctrl+C stops the running program
    /// when nothing is selected), password managers, remote desktops.</summary>
    public List<string> NoCopyApps { get; set; } = DefaultNoCopyApps();
    /// <summary>Apps where the middle button keeps its own job: browsers (open link in new tab, scroll),
    /// file managers, terminals, design tools.</summary>
    public List<string> NoPasteApps { get; set; } = DefaultNoPasteApps();

    public static List<string> DefaultNoCopyApps() => new()
    {
        "windowsterminal", "conhost", "cmd", "powershell", "pwsh", "openconsole", "wezterm-gui", "alacritty",
        "mintty", "putty", "kitty", "conemu64", "conemu", "terminus", "tabby", "hyper",
        "keepass", "keepassxc", "1password", "bitwarden", "dashlane", "enpass",
        "mstsc", "vmconnect", "vncviewer", "anydesk", "teamviewer", "rustdesk",
    };

    public static List<string> DefaultNoPasteApps() => new()
    {
        "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "iexplore", "waterfox", "librewolf", "arc", "thorium",
        "explorer", "windowsterminal", "conhost", "cmd", "powershell", "pwsh", "openconsole", "wezterm-gui",
        "alacritty", "mintty", "putty", "kitty", "conemu64", "conemu",
        "photoshop", "illustrator", "blender", "figma", "acad", "sketchup", "mstsc", "vmconnect",
    };

    /// <summary>Pulls hand-edited numbers back into a range that works and tidies the app lists.</summary>
    public SelectPasteSettings Clamped()
    {
        return new SelectPasteSettings
        {
            Version = CurrentVersion,
            Enabled = Enabled,
            CopyOnSelect = CopyOnSelect,
            MiddleClickPaste = MiddleClickPaste,
            ClickToPlaceCursor = ClickToPlaceCursor,
            DragThresholdPixels = Math.Clamp(DragThresholdPixels, 2, 100),
            CopyDelayMs = Math.Clamp(CopyDelayMs, 0, 1000),
            CopyWaitMs = Math.Clamp(CopyWaitMs, 50, 3000),
            RestoreDelayMs = Math.Clamp(RestoreDelayMs, 100, 5000),
            NoCopyApps = Tidy(NoCopyApps),
            NoPasteApps = Tidy(NoPasteApps),
        };
    }

    private static List<string> Tidy(List<string>? apps) =>
        (apps ?? new List<string>()).Select(AppName.Normalize).Where(a => a.Length > 0).Distinct().ToList();
}
