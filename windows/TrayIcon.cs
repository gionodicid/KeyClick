using System.Drawing.Drawing2D;

namespace KeyClick;

/// Draws the tray keyboard icon in code (filled = sounds on, outline = off), so the app ships no image files.
internal static class TrayIcon
{
    public static Icon Create(bool enabled, Size size)
    {
        using var bitmap = new Bitmap(size.Width, size.Height);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            float s = size.Width;
            var body = new RectangleF(s * 0.06f, s * 0.24f, s * 0.88f, s * 0.52f);
            using var path = RoundedRect(body, s * 0.12f);
            Color color = enabled ? Color.FromArgb(0, 120, 212) : Color.FromArgb(140, 140, 140);
            if (enabled)
            {
                using var fill = new SolidBrush(color);
                g.FillPath(fill, path);
                using var keys = new SolidBrush(Color.White);
                DrawKeys(g, keys, body, s);
            }
            else
            {
                using var pen = new Pen(color, MathF.Max(1, s * 0.08f));
                g.DrawPath(pen, path);
                using var keys = new SolidBrush(color);
                DrawKeys(g, keys, body, s);
            }
        }
        IntPtr handle = bitmap.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(handle);
            return (Icon)temp.Clone();
        }
        finally { Native.DestroyIcon(handle); }
    }

    private static void DrawKeys(Graphics g, Brush brush, RectangleF body, float s)
    {
        float keyWidth = s * 0.14f, keyHeight = s * 0.1f, gap = s * 0.06f;
        float x = body.X + (body.Width - (keyWidth * 3 + gap * 2)) / 2;
        float y = body.Y + (body.Height - keyHeight) / 2;
        for (int i = 0; i < 3; i++)
            g.FillRectangle(brush, x + i * (keyWidth + gap), y, keyWidth, keyHeight);
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
