using FlowBridge.IconGenerator;
using IconGen = FlowBridge.IconGenerator.IconGenerator;
using Xunit;

namespace FlowBridge.Tests;

/// <summary>
/// Verifies the icon generator end to end: the produced <c>.ico</c> contains
/// every frame 16–256 px, each frame renders the bridge motif (opaque tile,
/// transparent corners, accent glyph), and — critically — regeneration is
/// byte-identical to the committed <c>assets/FlowBridge.ico</c>, so the repo
/// artifact is reproducible from source.
///
/// Note on determinism: rendering is plain GDI+ (unchanged native code across
/// supported Windows versions), so the byte-identity check is expected to hold
/// on CI. If a future Windows release changes GDI+ rasterization, regenerate
/// the asset and commit it.
/// </summary>
public class IconGeneratorTests
{
    private sealed record IcoEntry(int Size, int Offset, int Length);

    [Fact]
    public void Generate_WritesEveryFrame_From16Through256()
    {
        using var temp = new TempFile();

        IconGen.Generate(temp.Path);

        var entries = ReadEntries(File.ReadAllBytes(temp.Path));
        Assert.Equal(IconGen.Sizes, entries.Select(e => e.Size).ToArray());
    }

    [Fact]
    public void Generate_Frames_RenderTheBridgeMotif()
    {
        using var temp = new TempFile();
        IconGen.Generate(temp.Path);

        var bytes = File.ReadAllBytes(temp.Path);
        var entries = ReadEntries(bytes);

        // Sample the same relative landmarks as the tray icon tests: opaque
        // centre (dark tile), transparent corner, accent glyph on the bridge
        // bar, pillar, and arrow. Exact pixel offsets from the 32px geometry.
        Assert.True(IsOpaqueDarkTile(bytes, entry(bytes, entries, 32), 16, 16));
        Assert.Equal(0, AlphaAt(bytes, entry(bytes, entries, 32), 0, 0));
        Assert.True(IsAccent(bytes, entry(bytes, entries, 32), 9, 10), "bridge bar pixel");
        Assert.True(IsAccent(bytes, entry(bytes, entries, 32), 8, 19), "pillar pixel");
        Assert.True(IsAccent(bytes, entry(bytes, entries, 32), 27, 10), "arrow pixel");

        // The smallest frame must stay legible: tile, transparent corners, and
        // a visible bar.
        Assert.True(IsOpaqueDarkTile(bytes, entry(bytes, entries, 16), 8, 8));
        Assert.Equal(0, AlphaAt(bytes, entry(bytes, entries, 16), 0, 0));
        Assert.True(IsAccent(bytes, entry(bytes, entries, 16), 5, 5), "16px bar pixel");

        // The largest frame scales the same motif proportionally.
        Assert.True(IsOpaqueDarkTile(bytes, entry(bytes, entries, 256), 128, 128));
        Assert.Equal(0, AlphaAt(bytes, entry(bytes, entries, 256), 0, 0));
        Assert.True(IsAccent(bytes, entry(bytes, entries, 256), 76, 81), "256px bar pixel");
        Assert.True(IsAccent(bytes, entry(bytes, entries, 256), 217, 81), "256px arrow pixel");
    }

    [Fact]
    public void Generate_IsByteIdenticalToTheCommittedAsset()
    {
        var repoRoot = FindRepoRoot();
        var committed = Path.Combine(repoRoot, "assets", "FlowBridge.ico");
        Assert.True(File.Exists(committed), $"committed icon missing at {committed}");

        using var temp = new TempFile();
        IconGen.Generate(temp.Path);

        var expected = File.ReadAllBytes(committed);
        var actual = File.ReadAllBytes(temp.Path);
        Assert.True(
            expected.AsSpan().SequenceEqual(actual),
            $"regenerated icon differs from assets/FlowBridge.ico ({expected.Length} vs {actual.Length} bytes). " +
            "Regenerate and commit the updated asset: dotnet run --project tools/FlowBridge.IconGenerator");
    }

    // ─── ICO parsing (raw bytes — System.Drawing cannot extract the 256px frame) ───

    private static IcoEntry entry(byte[] ico, IReadOnlyList<IcoEntry> entries, int size) =>
        entries.Single(e => e.Size == size);

    private static List<IcoEntry> ReadEntries(byte[] ico)
    {
        Assert.True(ico.Length >= 6 && BitConverter.ToUInt16(ico, 0) == 0 && BitConverter.ToUInt16(ico, 2) == 1,
            "missing ICONDIR header");

        var count = BitConverter.ToUInt16(ico, 4);
        var entries = new List<IcoEntry>(count);
        for (var i = 0; i < count; i++)
        {
            var off = 6 + i * 16;
            var size = ico[off] == 0 ? 256 : ico[off];
            Assert.Equal(size, ico[off + 1] == 0 ? 256 : ico[off + 1]); // square
            Assert.Equal(32, BitConverter.ToUInt16(ico, off + 6)); // 32bpp
            entries.Add(new IcoEntry(
                size,
                BitConverter.ToInt32(ico, off + 12),
                BitConverter.ToInt32(ico, off + 8)));
        }

        return entries;
    }

    /// <summary>Reads the BGRA pixel at (x, y) of a BMP-format frame (rows bottom-up).</summary>
    private static byte[] PixelAt(byte[] ico, IcoEntry e, int x, int y)
    {
        Assert.True(x >= 0 && x < e.Size && y >= 0 && y < e.Size, $"sample ({x},{y}) outside {e.Size}px frame");
        var stride = e.Size * 4;
        var dataStart = e.Offset + 40; // BITMAPINFOHEADER
        var row = e.Size - 1 - y;
        var i = dataStart + row * stride + x * 4;
        return new[] { ico[i + 2], ico[i + 1], ico[i], ico[i + 3] }; // R, G, B, A
    }

    private static int AlphaAt(byte[] ico, IcoEntry e, int x, int y) => PixelAt(ico, e, x, y)[3];

    private static bool IsOpaqueDarkTile(byte[] ico, IcoEntry e, int x, int y)
    {
        var p = PixelAt(ico, e, x, y);
        return p[3] == 255 && p[0] < 60 && p[1] < 60 && p[2] < 60; // dark, not accent
    }

    private static bool IsAccent(byte[] ico, IcoEntry e, int x, int y)
    {
        var p = PixelAt(ico, e, x, y);
        return p[3] == 255 && p[0] > 100 && p[1] > 150; // light blue accent (R=125, G=211, B=252)
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 10 && dir is not null; i++, dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "WisprFlowBridge.sln")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException($"repo root not found above {AppContext.BaseDirectory}");
    }

    private sealed class TempFile : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"flowbridge-icon-{Guid.NewGuid():N}.ico");

        public void Dispose() => File.Delete(Path);
    }
}
