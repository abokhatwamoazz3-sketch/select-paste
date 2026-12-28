using SelectPaste.Core;
using Xunit;

public class DecisionTests
{
    private static readonly SelectPasteSettings S = new SelectPasteSettings().Clamped();
    private static readonly AppPolicy P = new(S);

    [Fact]
    public void Selecting_in_a_normal_app_is_copied()
    {
        Assert.True(Decisions.ShouldCopy(Gesture.Drag, S, P, "notepad", paused: false, modifierHeld: false).Go);
        Assert.True(Decisions.ShouldCopy(Gesture.MultiClick, S, P, "Code.exe", false, false).Go);
    }

    [Theory]
    [InlineData("WindowsTerminal")]
    [InlineData("powershell")]
    [InlineData("KeePassXC.exe")]
    [InlineData("mstsc")]
    public void Terminals_password_managers_and_remote_desktops_are_never_copied_from(string app)
    {
        var d = Decisions.ShouldCopy(Gesture.Drag, S, P, app, false, false);
        Assert.False(d.Go);
        Assert.Contains("no-copy list", d.Reason);
    }

    [Fact]
    public void Browsers_copy_selections_but_keep_their_own_middle_click()
    {
        Assert.True(P.CanCopy("chrome"));
        Assert.False(P.CanPaste("chrome"));
        Assert.False(P.CanPaste("FIREFOX.EXE"));
        Assert.True(P.CanPaste("notepad"));
    }

    [Fact]
    public void An_unknown_app_is_never_touched()
    {
        Assert.False(P.CanCopy(null));
        Assert.False(P.CanPaste(""));
    }

    [Fact]
    public void Holding_a_modifier_skips_the_copy()
    {
        // Ctrl+Shift+C opens developer tools in browsers; Alt+drag is a column selection in editors.
        var d = Decisions.ShouldCopy(Gesture.Drag, S, P, "notepad", false, modifierHeld: true);
        Assert.False(d.Go);
    }

    [Fact]
    public void Paused_or_switched_off_copies_nothing()
    {
        Assert.False(Decisions.ShouldCopy(Gesture.Drag, S, P, "notepad", paused: true, false).Go);
        var off = new SelectPasteSettings { CopyOnSelect = false }.Clamped();
        Assert.False(Decisions.ShouldCopy(Gesture.Drag, off, new AppPolicy(off), "notepad", false, false).Go);
    }

    [Fact]
    public void Middle_click_pastes_over_a_text_field_when_something_was_selected()
    {
        Assert.True(Decisions.ShouldPaste(S, P, "notepad", false, false, overText: true, false, "hello").Go);
    }

    [Theory]
    [InlineData("notepad", false, true, false, "hello", "made by a program")]
    [InlineData("notepad", false, false, false, "", "nothing selected")]
    [InlineData("notepad", false, false, false, null, "nothing selected")]
    [InlineData("chrome", false, false, false, "hello", "keeps its own middle click")]
    [InlineData("notepad", true, false, false, "hello", "paste is off")]
    public void Middle_click_is_left_alone_otherwise(string app, bool paused, bool injected, bool modifier, string? buffer, string reason)
    {
        var d = Decisions.ShouldPaste(S, P, app, paused, injected, overText: true, modifier, buffer);
        Assert.False(d.Go);
        Assert.Contains(reason, d.Reason);
    }

    [Fact]
    public void Middle_click_outside_a_text_field_keeps_its_normal_job()
    {
        var d = Decisions.ShouldPaste(S, P, "notepad", false, false, overText: false, false, "hello");
        Assert.False(d.Go);
        Assert.Contains("text field", d.Reason);
    }

    [Fact]
    public void Paste_borrows_the_clipboard_when_it_can_be_put_back_and_types_short_text_otherwise()
    {
        var ok = ClipboardPlan.Decide(new[] { new ClipboardFormat(13, 20) });
        var bad = ClipboardPlan.Decide(new[] { new ClipboardFormat(0x80, 0) });
        Assert.Equal(PasteMethod.ClipboardSwap, Decisions.ChoosePasteMethod(ok, "hi"));
        Assert.Equal(PasteMethod.Type, Decisions.ChoosePasteMethod(bad, "hi"));
        Assert.Equal(PasteMethod.None, Decisions.ChoosePasteMethod(bad, new string('x', Decisions.TypeLimit + 1)));
    }

    [Theory]
    [InlineData("word", true)]
    [InlineData("  ", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_real_text_is_kept(string? text, bool expected) =>
        Assert.Equal(expected, Decisions.IsUsableSelection(text));

    [Fact]
    public void Huge_selections_are_not_kept() =>
        Assert.False(Decisions.IsUsableSelection(new string('a', Decisions.MaxSelectionChars + 1)));

    [Fact]
    public void Your_clipboard_is_put_back_only_if_nobody_copied_something_new_meanwhile()
    {
        Assert.True(Decisions.ShouldRestore(41, 41));
        Assert.False(Decisions.ShouldRestore(41, 42));
    }
}
