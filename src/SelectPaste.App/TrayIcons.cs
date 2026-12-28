using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace SelectPaste.App;

/// <summary>Draws the tray icon (a text cursor over a highlight) at run time, so the repo needs no image files.</summary>
internal static class TrayIcons
{
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr handle);

    public static Icon Make(Color highlight, bool holdingText)
    {
        var size = SystemInformation.SmallIconSize.Width;
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(highlight);
            g.FillRectangle(brush, 1, size * 0.3f, size - 2, size * 0.4f);
            using var pen = new Pen(Color.Black, Math.Max(1, size / 10f));
            var cx = size / 2f;
            g.DrawLine(pen, cx, 1, cx, size - 2);
            g.DrawLine(pen, cx - size * 0.2f, 1, cx + size * 0.2f, 1);
            g.DrawLine(pen, cx - size * 0.2f, size - 2, cx + size * 0.2f, size - 2);
            if (holdingText)
            {
                using var dot = new SolidBrush(Color.White);
                g.FillEllipse(dot, size * 0.68f, size * 0.36f, size * 0.24f, size * 0.24f);
            }
        }
        var handle = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }
}
