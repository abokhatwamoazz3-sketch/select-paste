namespace SelectPaste.Core;

/// <summary>Per-app answers: may a selection here be copied, may the middle button paste here?</summary>
public sealed class AppPolicy
{
    private readonly HashSet<string> _noCopy;
    private readonly HashSet<string> _noPaste;

    public AppPolicy(SelectPasteSettings s)
    {
        _noCopy = new HashSet<string>(s.NoCopyApps.Select(AppName.Normalize));
        _noPaste = new HashSet<string>(s.NoPasteApps.Select(AppName.Normalize));
    }

    /// <summary>An app that couldn't be identified is never touched.</summary>
    public bool CanCopy(string? app) => Known(app, out var a) && !_noCopy.Contains(a);
    public bool CanPaste(string? app) => Known(app, out var a) && !_noPaste.Contains(a);

    private static bool Known(string? app, out string a)
    {
        a = AppName.Normalize(app);
        return a.Length > 0 && a != "select-paste";
    }
}
