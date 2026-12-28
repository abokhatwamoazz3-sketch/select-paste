using SelectPaste.Core;
using Xunit;

public class ClipboardPlanTests
{
    private static ClipboardFormat F(uint id, long size = 100) => new(id, size);
    private const uint Html = 0xC0F0; // a registered format, as "HTML Format" would be

    [Fact]
    public void Text_formats_are_saved_byte_for_byte()
    {
        var p = ClipboardPlan.Decide(new[] { F(13), F(16), F(1), F(7), F(Html) });
        Assert.True(p.CanRestore);
        Assert.Equal(5, p.ToSave.Count);
        Assert.All(p.ToSave, s => Assert.Equal(FormatStorage.Memory, s.Storage));
    }

    [Fact]
    public void An_empty_clipboard_can_be_put_back_empty()
    {
        var p = ClipboardPlan.Decide(Array.Empty<ClipboardFormat>());
        Assert.True(p.CanRestore);
        Assert.Empty(p.ToSave);
    }

    [Fact]
    public void A_picture_is_saved_as_its_DIB_and_Windows_rebuilds_the_bitmap()
    {
        var p = ClipboardPlan.Decide(new[] { F(ClipboardPlan.CF_BITMAP, 0), F(ClipboardPlan.CF_DIB, 5000), F(ClipboardPlan.CF_DIBV5, 5100) });
        Assert.True(p.CanRestore);
        Assert.DoesNotContain(p.ToSave, s => s.Id == ClipboardPlan.CF_BITMAP);
        Assert.Contains(p.ToSave, s => s.Id == ClipboardPlan.CF_DIB);
    }

    [Fact]
    public void A_bare_bitmap_handle_cannot_be_put_back_so_the_clipboard_is_left_alone()
    {
        var p = ClipboardPlan.Decide(new[] { F(ClipboardPlan.CF_BITMAP, 0) });
        Assert.False(p.CanRestore);
        Assert.Contains("can't be put back", p.Reason);
    }

    [Fact]
    public void Office_vector_pictures_are_saved_and_the_old_metafile_is_rebuilt()
    {
        var p = ClipboardPlan.Decide(new[] { F(ClipboardPlan.CF_ENHMETAFILE, 3000), F(ClipboardPlan.CF_METAFILEPICT, 16), F(13) });
        Assert.True(p.CanRestore);
        Assert.Contains((ClipboardPlan.CF_ENHMETAFILE, FormatStorage.EnhancedMetafile), p.ToSave);
        Assert.DoesNotContain(p.ToSave, s => s.Id == ClipboardPlan.CF_METAFILEPICT);
    }

    [Fact]
    public void An_old_metafile_alone_cannot_be_saved() =>
        Assert.False(ClipboardPlan.Decide(new[] { F(ClipboardPlan.CF_METAFILEPICT, 16) }).CanRestore);

    [Theory]
    [InlineData(0x80u)]  // owner display
    [InlineData(0x82u)]  // CF_DSPBITMAP
    [InlineData(0x200u)] // private
    [InlineData(0x3FFu)] // GDI object
    public void Formats_that_are_only_handles_stop_the_borrow(uint id) =>
        Assert.False(ClipboardPlan.Decide(new[] { F(13), F(id) }).CanRestore);

    [Fact]
    public void A_format_that_could_not_be_read_stops_the_borrow()
    {
        var p = ClipboardPlan.Decide(new[] { F(13), F(Html, -1) });
        Assert.False(p.CanRestore);
        Assert.Contains("couldn't be read", p.Reason);
    }

    [Fact]
    public void A_very_large_clipboard_is_left_alone()
    {
        var p = ClipboardPlan.Decide(new[] { F(ClipboardPlan.CF_DIB, 40L * 1024 * 1024), F(ClipboardPlan.CF_DIBV5, 40L * 1024 * 1024) });
        Assert.False(p.CanRestore);
        Assert.Contains("64 MB", p.Reason);
    }

    [Fact]
    public void A_copied_file_list_is_saved()
    {
        const uint CF_HDROP = 15;
        var p = ClipboardPlan.Decide(new[] { F(CF_HDROP, 300), F(0xC100, 4) });
        Assert.True(p.CanRestore);
        Assert.Equal(2, p.ToSave.Count);
    }
}
