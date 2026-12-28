namespace SelectPaste.Core;

public readonly record struct Decision(bool Go, string Reason)
{
    public static Decision Yes => new(true, "");
    public static Decision No(string reason) => new(false, reason);
}

public enum PasteMethod
{
    /// <summary>Put the selection on the clipboard, press Ctrl+V, then put your clipboard back.</summary>
    ClipboardSwap,
    /// <summary>Type the text as keystrokes. Used when the clipboard holds something that can't be put back.</summary>
    Type,
    /// <summary>Neither is safe: leave the click alone.</summary>
    None,
}

/// <summary>The yes/no questions asked for every selection and every middle click.</summary>
public static class Decisions
{
    /// <summary>Longest text typed key by key when the clipboard can't be borrowed. Typing more is slow and sets off auto-complete.</summary>
    public const int TypeLimit = 1000;
    /// <summary>Largest selection kept. Bigger ones are ignored, so a select-all in a huge file isn't held in memory.</summary>
    public const int MaxSelectionChars = 1_000_000;

    public static Decision ShouldCopy(Gesture gesture, SelectPasteSettings s, AppPolicy policy, string? app, bool paused, bool modifierHeld)
    {
        if (gesture == Gesture.None) return Decision.No("no selection gesture");
        if (paused || !s.Enabled || !s.CopyOnSelect) return Decision.No("selection copy is off");
        // Ctrl+C with Shift or Alt also held is a different shortcut (Ctrl+Shift+C opens developer tools in browsers).
        if (modifierHeld) return Decision.No("a key like Shift or Ctrl is held");
        if (!policy.CanCopy(app)) return Decision.No($"{AppName.Normalize(app)} is on the no-copy list");
        return Decision.Yes;
    }

    /// <summary>Whether the middle click is taken over for a paste. If not, the app gets the click as usual.</summary>
    public static Decision ShouldPaste(SelectPasteSettings s, AppPolicy policy, string? app, bool paused, bool injected,
        bool overText, bool modifierHeld, string? buffer)
    {
        if (injected) return Decision.No("made by a program");
        if (paused || !s.Enabled || !s.MiddleClickPaste) return Decision.No("middle-click paste is off");
        if (string.IsNullOrEmpty(buffer)) return Decision.No("nothing selected yet");
        if (!overText) return Decision.No("not over a text field");
        if (modifierHeld) return Decision.No("a key like Shift or Ctrl is held");
        if (!policy.CanPaste(app)) return Decision.No($"{AppName.Normalize(app)} keeps its own middle click");
        return Decision.Yes;
    }

    public static PasteMethod ChoosePasteMethod(ClipboardPlan plan, string text) =>
        plan.CanRestore ? PasteMethod.ClipboardSwap
        : text.Length <= TypeLimit ? PasteMethod.Type
        : PasteMethod.None;

    /// <summary>Text worth keeping: not empty, not only spaces, not enormous.</summary>
    public static bool IsUsableSelection(string? text) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= MaxSelectionChars;

    /// <summary>Your clipboard is put back only if nobody else changed it since we did.
    /// If you (or an app) copied something new in between, that newer copy is kept.</summary>
    public static bool ShouldRestore(uint sequenceAfterOurChange, uint sequenceNow) => sequenceAfterOurChange == sequenceNow;
}
