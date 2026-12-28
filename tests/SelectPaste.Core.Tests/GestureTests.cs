using SelectPaste.Core;
using Xunit;

public class GestureTests
{
    private static GestureTracker T() => new() { DragThresholdPixels = 6, DoubleClickMs = 500, DoubleClickWidth = 4, DoubleClickHeight = 4 };

    [Fact]
    public void A_drag_over_text_is_a_selection()
    {
        var t = T();
        t.OnLeftDown(100, 100, 0, overText: true, injected: false);
        Assert.Equal(Gesture.Drag, t.OnLeftUp(180, 102, 400, false));
    }

    [Fact]
    public void A_small_wobble_during_a_click_is_not_a_drag()
    {
        var t = T();
        t.OnLeftDown(100, 100, 0, true, false);
        Assert.Equal(Gesture.None, t.OnLeftUp(103, 102, 90, false));
    }

    [Fact]
    public void Exactly_the_threshold_counts_as_a_drag()
    {
        var t = T();
        t.OnLeftDown(0, 0, 0, true, false);
        Assert.Equal(Gesture.Drag, t.OnLeftUp(6, 0, 50, false));
    }

    [Fact]
    public void A_drag_that_did_not_start_over_text_is_ignored()
    {
        // Dragging a window, a scroll bar, a slider or a file.
        var t = T();
        t.OnLeftDown(100, 100, 0, overText: false, injected: false);
        Assert.Equal(Gesture.None, t.OnLeftUp(400, 300, 500, false));
    }

    [Fact]
    public void A_double_click_over_text_selects_a_word()
    {
        var t = T();
        t.OnLeftDown(50, 50, 0, true, false);
        Assert.Equal(Gesture.None, t.OnLeftUp(50, 50, 80, false));
        t.OnLeftDown(51, 50, 200, true, false);
        Assert.Equal(Gesture.MultiClick, t.OnLeftUp(51, 50, 260, false));
    }

    [Fact]
    public void A_triple_click_is_still_a_selection()
    {
        var t = T();
        for (var i = 0; i < 2; i++) { t.OnLeftDown(50, 50, i * 200, true, false); t.OnLeftUp(50, 50, i * 200 + 60, false); }
        t.OnLeftDown(50, 50, 400, true, false);
        Assert.Equal(Gesture.MultiClick, t.OnLeftUp(50, 50, 460, false));
    }

    [Fact]
    public void Two_slow_clicks_are_not_a_double_click()
    {
        var t = T();
        t.OnLeftDown(50, 50, 0, true, false);
        t.OnLeftUp(50, 50, 60, false);
        t.OnLeftDown(50, 50, 900, true, false);
        Assert.Equal(Gesture.None, t.OnLeftUp(50, 50, 960, false));
    }

    [Fact]
    public void Two_quick_clicks_far_apart_are_not_a_double_click()
    {
        var t = T();
        t.OnLeftDown(50, 50, 0, true, false);
        t.OnLeftUp(50, 50, 60, false);
        t.OnLeftDown(300, 50, 150, true, false);
        Assert.Equal(Gesture.None, t.OnLeftUp(300, 50, 200, false));
    }

    [Fact]
    public void Clicks_made_by_programs_are_ignored_and_do_not_break_a_real_double_click()
    {
        var t = T();
        t.OnLeftDown(50, 50, 0, true, false);
        t.OnLeftUp(50, 50, 60, false);
        t.OnLeftDown(50, 50, 100, true, injected: true);
        Assert.Equal(Gesture.None, t.OnLeftUp(50, 50, 120, injected: true));
        t.OnLeftDown(50, 50, 200, true, false);
        Assert.Equal(Gesture.MultiClick, t.OnLeftUp(50, 50, 260, false));
    }

    [Fact]
    public void A_release_without_a_press_is_ignored()
    {
        var t = T();
        Assert.Equal(Gesture.None, t.OnLeftUp(10, 10, 10, false));
    }

    [Fact]
    public void The_click_after_a_drag_starts_a_new_count()
    {
        var t = T();
        t.OnLeftDown(0, 0, 0, true, false);
        Assert.Equal(Gesture.Drag, t.OnLeftUp(50, 0, 200, false));
        t.OnLeftDown(50, 0, 300, true, false);
        Assert.Equal(Gesture.None, t.OnLeftUp(50, 0, 340, false));
    }
}
