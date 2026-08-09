using System.Drawing;

namespace FlowBridge.IconGenerator;

/// <summary>
/// Loads pre-rendered bridge-icon PNGs from <c>assets/icon-frames/</c> and
/// returns them as <see cref="Bitmap"/> instances for the ICO writer.
///
/// The PNGs are rendered offline from the upstream SVG (<c>mdi:bridge</c> via
/// Iconify / better-icons) at each target size using Inkscape, then committed
/// to the repo. This decouples the icon design (SVG) from the build toolchain
/// (no Inkscape required at build time) and guarantees pixel-perfect renders
/// at every size.
/// </summary>
public static class IconRenderer
{
    /// <summary>Directory containing the pre-rendered PNGs, relative to the repo root.</summary>
    public static readonly string FramesDir = Path.Combine("assets", "icon-frames");

    /// <summary>File-name template: bridge-{size}.png.</summary>
    private const string FileNameTemplate = "bridge-{0}.png";

    public static Bitmap Render(int size)
    {
        var path = FindFrame(size);
        return new Bitmap(path);
    }

    /// <summary>Returns the absolute path to the pre-rendered frame for the given size.</summary>
    private static string FindFrame(int size)
    {
        // Walk up from CWD to the repo root (contains .sln), then resolve.
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        for (var i = 0; i < 10 && dir is not null; i++, dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, FramesDir, string.Format(FileNameTemplate, size));
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(
            $"Pre-rendered frame not found for {size}px. " +
            $"Expected at <repo>/{FramesDir}/{string.Format(FileNameTemplate, size)}.");
    }
}
