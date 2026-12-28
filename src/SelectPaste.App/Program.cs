namespace SelectPaste.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // One copy per user session: two copies would both act on the same selection.
        using var mutex = new Mutex(true, @"Local\select-paste-single-instance", out var first);
        if (!first)
        {
            MessageBox.Show("select-paste is already running. Look for its icon in the tray.", "select-paste");
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        TrayContext context;
        try { context = new TrayContext(); }
        catch (Exception) { return; } // the reason was already shown to the user
        Application.Run(context);
    }
}
