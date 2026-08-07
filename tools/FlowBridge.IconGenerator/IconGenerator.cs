using System.Drawing;

namespace FlowBridge.IconGenerator;

/// <summary>
/// Top-level icon generation: renders every frame of the multi-resolution icon
/// and writes them to a single <c>.ico</c> file. Kept free of console IO so the
/// same code path is exercised by the test suite.
/// </summary>
public static class IconGenerator
{
    /// <summary>Sizes of every frame in the icon, 16 → 256 px (tray through Explorer/taskbar).</summary>
    public static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };

    /// <summary>Path to the generated icon, relative to the repository root.</summary>
    public static readonly string DefaultRelativeOutput = "assets" + System.IO.Path.DirectorySeparatorChar + "FlowBridge.ico";

    /// <summary>Renders all frames and writes the multi-resolution icon to <paramref name="outputPath"/>.</summary>
    public static void Generate(string outputPath)
    {
        var directory = System.IO.Path.GetDirectoryName(Path.GetFullPath(outputPath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var frames = new List<Bitmap>(Sizes.Length);
        try
        {
            foreach (var size in Sizes)
            {
                frames.Add(IconRenderer.Render(size));
            }

            using var stream = File.Create(outputPath);
            IconFileWriter.Write(frames, stream);
        }
        finally
        {
            foreach (var frame in frames)
            {
                frame.Dispose();
            }
        }
    }
}
