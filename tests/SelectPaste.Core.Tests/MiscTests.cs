using SelectPaste.Core;
using Xunit;

public class MiscTests
{
    [Fact]
    public void Line_breaks_become_one_Enter_each()
    {
        var k = TextStrokes.From("a\r\nb\nc\rd");
        Assert.Equal(7, k.Count);
        Assert.Equal(3, k.Count(x => x.IsEnter));
        Assert.Equal("abcd", new string(k.Where(x => !x.IsEnter).Select(x => x.Character).ToArray()));
    }

    [Fact]
    public void Tabs_are_typed_and_other_control_characters_are_dropped()
    {
        var k = TextStrokes.From("a\tb\u0007c");
        Assert.Equal("a\tbc", new string(k.Select(x => x.Character).ToArray()));
    }

    [Fact]
    public void Characters_outside_the_basic_plane_are_typed_as_their_two_halves()
    {
        var k = TextStrokes.From("ok \U0001F600");
        Assert.Equal(5, k.Count);
    }

    [Fact]
    public void Out_of_range_numbers_are_pulled_back()
    {
        var s = new SelectPasteSettings { DragThresholdPixels = 0, CopyWaitMs = 99999, RestoreDelayMs = 1 }.Clamped();
        Assert.Equal(2, s.DragThresholdPixels);
        Assert.Equal(3000, s.CopyWaitMs);
        Assert.Equal(100, s.RestoreDelayMs);
    }

    [Fact]
    public void App_lists_are_tidied()
    {
        var s = new SelectPasteSettings { NoPasteApps = new() { @"C:\Apps\MyEditor.EXE", "myeditor", " ", "Foo" } }.Clamped();
        Assert.Equal(new[] { "myeditor", "foo" }, s.NoPasteApps);
    }

    [Fact]
    public void A_broken_settings_file_switches_everything_off_and_says_why()
    {
        var r = SettingsFile.Parse("{ \"CopyOnSelect\": tru");
        Assert.NotNull(r.Error);
        Assert.False(r.Settings.Enabled);
    }

    [Fact]
    public void A_settings_file_from_a_newer_version_is_not_guessed_at()
    {
        var r = SettingsFile.Parse("{ \"Version\": 9 }");
        Assert.Contains("newer version", r.Error);
        Assert.False(r.Settings.Enabled);
    }

    [Fact]
    public void A_partial_file_keeps_the_defaults_for_what_it_leaves_out()
    {
        var r = SettingsFile.Parse("{ // only one change\n \"MiddleClickPaste\": false, }");
        Assert.Null(r.Error);
        Assert.False(r.Settings.MiddleClickPaste);
        Assert.True(r.Settings.CopyOnSelect);
        Assert.Contains("windowsterminal", r.Settings.NoCopyApps);
    }

    [Fact]
    public void Settings_round_trip_through_a_file()
    {
        var dir = Path.Combine(Path.GetTempPath(), "sp-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "settings.json");
            var first = SettingsFile.Load(path);
            Assert.Null(first.Error);
            Assert.True(File.Exists(path));
            var changed = first.Settings.Clamped();
            changed.NoPasteApps.Add("contoso-notes");
            SettingsFile.Save(path, changed);
            var back = SettingsFile.Load(path);
            Assert.Contains("contoso-notes", back.Settings.NoPasteApps);
            Assert.Equal(SettingsFile.Serialize(changed), SettingsFile.Serialize(back.Settings));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void Saving_over_a_broken_file_keeps_a_copy_of_it()
    {
        var dir = Path.Combine(Path.GetTempPath(), "sp-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "settings.json");
            File.WriteAllText(path, "{ nope");
            Assert.NotNull(SettingsFile.Load(path).Error);
            SettingsFile.Save(path, new SelectPasteSettings(), keepBrokenCopy: true);
            Assert.Equal("{ nope", File.ReadAllText(path + ".bad"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData("\"C:\\Apps\\select-paste.exe\"", true)]
    [InlineData("C:\\Apps\\select-paste.exe", true)]
    [InlineData("\"D:\\select-paste.exe\"", false)]
    public void Startup_entry_recognises_this_exe(string command, bool expected) =>
        Assert.Equal(expected, StartupEntry.PointsAt(command, @"C:\Apps\select-paste.exe"));
}
