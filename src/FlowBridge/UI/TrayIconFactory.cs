using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace FlowBridge.UI;

/// <summary>
/// Builds the tray icon programmatically so the repo ships no binary assets.
/// Motif: a "bridge" — two pillars (Wispr Flow on the left, the terminal on the
/// right) joined by a bar with a flow arrow, on a dark rounded tile.
/// </summary>
public static class TrayIconFactory
{
    /// <summary>Native pixel size of the generated icon; Windows scales it for the tray.</summary>
    public const int Size = 32;

    public static Icon Create()
    {
        using var bitmap = new Bitmap(Size, Size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            DrawIcon(g);
        }

        IntPtr hIcon = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(hIcon);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static void DrawIcon(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        // Dark tile with rounded corners.
        using var tileBrush = new SolidBrush(Color.FromArgb(255, 15, 23, 42));
        using var tilePath = RoundedRectangle(new Rectangle(0, 0, Size, Size), 7f);
        g.FillPath(tileBrush, tilePath);

        var accent = Color.FromArgb(255, 125, 211, 252);

        // Bridge pillars.
        using var pillarBrush = new SolidBrush(accent);
        using var leftPillar = RoundedRectangle(new RectangleF(Size * 0.14f, Size * 0.42f, Size * 0.20f, Size * 0.38f), Size * 0.06f);
        using var rightPillar = RoundedRectangle(new RectangleF(Size * 0.66f, Size * 0.42f, Size * 0.20f, Size * 0.38f), Size * 0.06f);
        g.FillPath(pillarBrush, leftPillar);
        g.FillPath(pillarBrush, rightPillar);

        // Bridge bar joining the pillars, with a flow arrow at the right end.
        using var barPen = new Pen(accent, Size * 0.11f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(barPen, Size * 0.12f, Size * 0.32f, Size * 0.74f, Size * 0.32f);

        var arrowTip = Size * 0.90f;
        var arrowTail = Size * 0.76f;
        var arrowY = Size * 0.32f;
        using var arrowBrush = new SolidBrush(accent);
        g.FillPolygon(arrowBrush, new[]
        {
            new PointF(arrowTip, arrowY),
            new PointF(arrowTail, arrowY - Size * 0.09f),
            new PointF(arrowTail, arrowY + Size * 0.09f),
        });
    }

    private static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float diameter = radius * 2f;
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180f, 90f);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270f, 90f);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
