using SelectPaste.Core;

namespace SelectPaste.App;

/// <summary>The tray icon and its menu. Owns the hooks and stops them on exit.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private readonly string _settingsPath = SettingsFile.DefaultPath();
    private readonly string _exePath = Environment.ProcessPath ?? Application.ExecutablePath;
    private readonly Watcher _watcher = new();
    private readonly NotifyIcon _tray = new();
    private readonly Icon _onIcon = TrayIcons.Make(Color.FromArgb(120, 190, 255), false);
    private readonly Icon _holdingIcon = TrayIcons.Make(Color.FromArgb(120, 190, 255), true);
    private readonly Icon _offIcon = TrayIcons.Make(Color.LightGray, false);
    private readonly ToolStripMenuItem _pauseItem = new("Pause");
    private readonly ToolStripMenuItem _copyItem = new("Keep a copy of selected text");
    private readonly ToolStripMenuItem _pasteItem = new("Middle-click pastes it");
    private readonly ToolStripMenuItem _startupItem = new("Start with Windows");
    private bool _fileBroken;
    private string? _lastNotice;
    private long _lastNoticeAt;

    public TrayContext()
    {
        _watcher.Notice += ShowNotice;
        _watcher.BufferChanged += Refresh;

        _pauseItem.Click += (_, _) => { _watcher.Paused = !_watcher.Paused; Refresh(); };
        _copyItem.Click += (_, _) => Change(s => s.CopyOnSelect = !s.CopyOnSelect);
        _pasteItem.Click += (_, _) => Change(s => s.MiddleClickPaste = !s.MiddleClickPaste);
        _startupItem.Click += (_, _) => ToggleStartup();
        var menu = new ContextMenuStrip();
        menu.Items.Add(_pauseItem);
        menu.Items.Add(_copyItem);
        menu.Items.Add(_pasteItem);
        menu.Items.Add("Forget the selection copy", null, (_, _) => _watcher.ClearBuffer());
        menu.Items.Add("Settings...", null, (_, _) => ShowSettings());
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        menu.Opening += (_, _) =>
        {
            _startupItem.Checked = StartupRegistry.IsEnabled(_exePath);
            _copyItem.Checked = _watcher.Settings.CopyOnSelect;
            _pasteItem.Checked = _watcher.Settings.MiddleClickPaste;
        };
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowSettings();

        var load = SettingsFile.Load(_settingsPath);
        _fileBroken = load.Error is not null;
        _watcher.Settings = load.Settings;

        try { _watcher.Start(); }
        catch (Exception e)
        {
            MessageBox.Show("select-paste could not start: " + e.Message, "select-paste", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _watcher.Dispose();
            throw;
        }
        _tray.Visible = true;
        Refresh();
        if (load.Error is not null)
            _tray.ShowBalloonTip(8000, "select-paste is off", load.Error + " Open Settings and press Save to start over (the old file is kept as settings.json.bad).", ToolTipIcon.Warning);
    }

    private void Change(Action<SelectPasteSettings> edit)
    {
        var s = _watcher.Settings.Clamped();
        edit(s);
        Save(s);
    }

    private void Save(SelectPasteSettings s)
    {
        try { SettingsFile.Save(_settingsPath, s, keepBrokenCopy: _fileBroken); }
        catch (Exception e) { MessageBox.Show("Could not save the settings: " + e.Message, "select-paste"); return; }
        _fileBroken = false;
        _watcher.Settings = s;
        Refresh();
    }

    private void ShowSettings()
    {
        using var form = new SettingsForm(_fileBroken ? new SelectPasteSettings() : _watcher.Settings);
        if (form.ShowDialog() == DialogResult.OK) Save(form.Result);
    }

    private void ToggleStartup()
    {
        try
        {
            if (StartupRegistry.IsEnabled(_exePath)) StartupRegistry.Disable();
            else StartupRegistry.Enable(_exePath);
        }
        catch (Exception e) { MessageBox.Show("Could not change the startup setting: " + e.Message, "select-paste"); }
    }

    /// <summary>The same notice is shown at most once every ten minutes, so a picture on the clipboard doesn't nag at every selection.</summary>
    private void ShowNotice(string text)
    {
        var now = Environment.TickCount64;
        if (text == _lastNotice && now - _lastNoticeAt < 10 * 60 * 1000) return;
        _lastNotice = text;
        _lastNoticeAt = now;
        _tray.ShowBalloonTip(5000, "select-paste", text, ToolTipIcon.Info);
    }

    private void Refresh()
    {
        var s = _watcher.Settings;
        var on = s.Enabled && !_watcher.Paused && (s.CopyOnSelect || s.MiddleClickPaste);
        var holding = _watcher.Buffer is { Length: > 0 };
        _tray.Icon = !on ? _offIcon : holding ? _holdingIcon : _onIcon;
        _pauseItem.Text = _watcher.Paused ? "Resume" : "Pause";
        var state = _fileBroken ? "off (settings file problem)" : !s.Enabled ? "off" : _watcher.Paused ? "paused" : "on";
        var tip = $"select-paste: {state}" + (holding ? $", holding {_watcher.Buffer!.Length} characters" : "");
        _tray.Text = tip.Length > 63 ? tip[..63] : tip; // tray tooltips stop at 63 characters
    }

    protected override void ExitThreadCore()
    {
        _watcher.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _onIcon.Dispose();
        _holdingIcon.Dispose();
        _offIcon.Dispose();
        base.ExitThreadCore();
    }
}
