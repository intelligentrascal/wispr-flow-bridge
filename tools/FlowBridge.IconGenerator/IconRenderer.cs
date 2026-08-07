using System.Drawing;
using System.Drawing.Drawing2D;

namespace FlowBridge.IconGenerator;

/// <summary>
/// Renders the Flow Bridge "bridge" motif at any pixel size: a dark rounded
/// tile with two pillars (Wispr Flow on the left, the terminal on the right)
/// joined by a bar with a flow arrow at the right end.
///
/// All metrics are fractions of the target size so every frame of the
/// multi-resolution icon is proportionally identical; the 32px frame matches
/// the geometry the app originally drew at runtime (see #2/#9 history).
/// Rendering is deterministic GDI+ (same operations, same order) so the
/// committed <c>assets/FlowBridge.ico</c> is byte-reproducible from this tool.
/// </summary>
public static class IconRenderer
{
    /// <summary>Tile corner radius as a fraction of size (matches the original 7px at 32px).</summary>
    private const float TileRadiusFraction = 7f / 32f;

    public static Bitmap Render(int size)
    {
        if (size < 16)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "icons smaller than 16px are not supported");
        }

        var bitmap = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            DrawMotif(g, size);
        }

        return bitmap;
    }

    private static void DrawMotif(Graphics g, int size)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        // Dark tile with rounded corners.
        using var tileBrush = new SolidBrush(Color.FromArgb(255, 15, 23, 42));
        using var tilePath = RoundedRectangle(new Rectangle(0, 0, size, size), TileRadiusFraction * size);
        g.FillPath(tileBrush, tilePath);

        var accent = Color.FromArgb(255, 125, 211, 252);

        // Bridge pillars.
        using var pillarBrush = new SolidBrush(accent);
        using var leftPillar = RoundedRectangle(new RectangleF(size * 0.14f, size * 0.42f, size * 0.20f, size * 0.38f), size * 0.06f);
        using var rightPillar = RoundedRectangle(new RectangleF(size * 0.66f, size * 0.42f, size * 0.20f, size * 0.38f), size * 0.06f);
        g.FillPath(pillarBrush, leftPillar);
        g.FillPath(pillarBrush, rightPillar);

        // Bridge bar joining the pillars, with a flow arrow at the right end.
        using var barPen = new Pen(accent, size * 0.11f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(barPen, size * 0.12f, size * 0.32f, size * 0.74f, size * 0.32f);

        var arrowTip = size * 0.90f;
        var arrowTail = size * 0.76f;
        var arrowY = size * 0.32f;
        using var arrowBrush = new SolidBrush(accent);
        g.FillPolygon(arrowBrush, new[]
        {
            new PointF(arrowTip, arrowY),
            new PointF(arrowTail, arrowY - size * 0.09f),
            new PointF(arrowTail, arrowY + size * 0.09f),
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
}
