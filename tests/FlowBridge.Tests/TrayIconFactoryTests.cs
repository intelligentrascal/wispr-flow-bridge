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
    public void Create_RendersIconWithContent()
    {
        // The icon must contain visible content (the bridge glyph) and not
        // be entirely transparent or a solid color.
        using var icon = TrayIconFactory.Create();
        using var bitmap = icon.ToBitmap();

        var opaqueCount = 0;
        for (var x = 0; x < bitmap.Width; x++)
        {
            for (var y = 0; y < bitmap.Height; y++)
            {
                if (bitmap.GetPixel(x, y).A > 10) opaqueCount++;
            }
        }

        var ratio = (double)opaqueCount / (bitmap.Width * bitmap.Height);
        Assert.True(ratio > 0.05,
            $"icon appears empty: only {ratio:P0} opaque pixels");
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
}
