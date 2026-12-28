using SelectPaste.Core;

namespace SelectPaste.App;

/// <summary>Settings, built in code with no designer files.</summary>
internal sealed class SettingsForm : Form
{
    private readonly CheckBox _enabled = new() { Text = "select-paste is on", AutoSize = true };
    private readonly CheckBox _copy = new() { Text = "Keep a copy of text I select (drag or double-click)", AutoSize = true };
    private readonly CheckBox _paste = new() { Text = "Middle-click in a text field pastes that copy", AutoSize = true };
    private readonly CheckBox _place = new() { Text = "Click where I middle-click first, so the text lands there", AutoSize = true };
    private readonly NumericUpDown _drag = new() { Minimum = 2, Maximum = 100, Width = 80 };
    private readonly NumericUpDown _restore = new() { Minimum = 100, Maximum = 5000, Increment = 100, Width = 80 };
    private readonly TextBox _noCopy = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Width = 250, Height = 140 };
    private readonly TextBox _noPaste = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Width = 250, Height = 140 };

    public SelectPasteSettings Result { get; private set; }

    public SettingsForm(SelectPasteSettings current)
    {
        Result = current;
        Text = "select-paste settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(12);

        _enabled.Checked = current.Enabled;
        _copy.Checked = current.CopyOnSelect;
        _paste.Checked = current.MiddleClickPaste;
        _place.Checked = current.ClickToPlaceCursor;
        _drag.Value = current.DragThresholdPixels;
        _restore.Value = current.RestoreDelayMs;
        _noCopy.Text = string.Join(Environment.NewLine, current.NoCopyApps);
        _noPaste.Text = string.Join(Environment.NewLine, current.NoPasteApps);

        var table = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        void Span(Control c) { table.Controls.Add(c); table.SetColumnSpan(c, 2); }
        void Row(string label, Control c)
        {
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 3) });
            table.Controls.Add(c);
        }
        Span(_enabled);
        Span(_copy);
        Span(_paste);
        Span(_place);
        Row("A drag-selection starts after (pixels)", _drag);
        Row("Give back my clipboard after (ms)", _restore);
        table.Controls.Add(new Label { Text = "Never copy selections in (one program name per line):", AutoSize = true, MaximumSize = new Size(250, 0) });
        table.Controls.Add(new Label { Text = "Middle click keeps its normal job in:", AutoSize = true, MaximumSize = new Size(250, 0) });
        table.Controls.Add(_noCopy);
        table.Controls.Add(_noPaste);
        var reset = new Button { Text = "Reset both lists", AutoSize = true };
        reset.Click += (_, _) =>
        {
            _noCopy.Text = string.Join(Environment.NewLine, SelectPasteSettings.DefaultNoCopyApps());
            _noPaste.Text = string.Join(Environment.NewLine, SelectPasteSettings.DefaultNoPasteApps());
        };
        Span(reset);
        Span(new Label
        {
            Text = "Program names are as Task Manager > Details shows them, without .exe. Terminals are on the no-copy list because Ctrl+C stops the running program there when nothing is selected.",
            AutoSize = true, MaximumSize = new Size(520, 0), ForeColor = SystemColors.GrayText,
        });

        var ok = new Button { Text = "Save", AutoSize = true };
        ok.Click += (_, _) => { Result = Collect(); DialogResult = DialogResult.OK; Close(); };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        var bottom = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        bottom.Controls.Add(cancel);
        bottom.Controls.Add(ok);
        Span(bottom);
        CancelButton = cancel;
        Controls.Add(table);
    }

    private SelectPasteSettings Collect()
    {
        static List<string> Lines(TextBox t) =>
            t.Text.Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var r = Result.Clamped();
        r.Enabled = _enabled.Checked;
        r.CopyOnSelect = _copy.Checked;
        r.MiddleClickPaste = _paste.Checked;
        r.ClickToPlaceCursor = _place.Checked;
        r.DragThresholdPixels = (int)_drag.Value;
        r.RestoreDelayMs = (int)_restore.Value;
        r.NoCopyApps = Lines(_noCopy);
        r.NoPasteApps = Lines(_noPaste);
        return r.Clamped();
    }
}
