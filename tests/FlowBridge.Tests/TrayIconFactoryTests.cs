using System.Drawing.Imaging;
using FlowBridge.UI;
using Xunit;

namespace FlowBridge.Tests;

public class TrayIconFactoryTests
{
    [Fact]
    public void Create_ReturnsNonNullIcon()
    {
        using var icon = TrayIconFactory.Create();
        Assert.NotNull(icon);
    }

    [Fact]
    public void Create_ReturnsSquareIconOfExpectedSize()
    {
        using var icon = TrayIconFactory.Create();
        Assert.Equal(TrayIconFactory.Size, icon.Width);
        Assert.Equal(TrayIconFactory.Size, icon.Height);
    }

    [Fact]
    public void Create_RendersOpaqueTileWithTransparentCorners()
    {
        // Sanity check that the icon actually draws something: the centre pixel
        // must be the dark tile (not transparent), and the corner must be
        // transparent (rounded tile, no black-box alpha artifact).
        using var icon = TrayIconFactory.Create();
        using var bitmap = icon.ToBitmap();

        var centre = bitmap.GetPixel(TrayIconFactory.Size / 2, TrayIconFactory.Size / 2);
        Assert.True(centre.A == 255, $"centre pixel should be opaque, got A={centre.A}");

        var corner = bitmap.GetPixel(0, 0);
        Assert.True(corner.A == 0, $"corner pixel should be transparent, got A={corner.A}");
    }

    [Fact]
    public void Create_IconSurvivesItsSourceCleanup()
    {
        // The factory clones the native handle and destroys the original; the
        // returned icon must remain fully usable (and renderable) afterwards.
        using var icon = TrayIconFactory.Create();
        using var bitmap = icon.ToBitmap();
        Assert.Equal(TrayIconFactory.Size, bitmap.Width);
        Assert.Equal(TrayIconFactory.Size, bitmap.Height);
    }

    [Fact]
    public void Create_DrawsBridgeGlyphInAccentColor()
    {
        // Sample the bar line at mid-height: it should be the light accent
        // colour (bridge), not the dark tile background.
        using var icon = TrayIconFactory.Create();
        using var bitmap = icon.ToBitmap();

        var barPixel = bitmap.GetPixel(9, 10); // bar runs at y ≈ 32*0.32 = 10
        Assert.True(barPixel.A == 255 && barPixel.GetBrightness() > 0.5f,
            $"expected a light accent pixel on the bridge bar, got {barPixel}");

        var pillarPixel = bitmap.GetPixel(8, 19); // left pillar spans x 4..10, y 13..25
        Assert.True(pillarPixel.A == 255 && pillarPixel.GetBrightness() > 0.5f,
            $"expected a light accent pixel on a pillar, got {pillarPixel}");
    }
}
