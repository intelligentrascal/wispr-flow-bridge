namespace FlowBridge.IconGenerator;

/// <summary>
/// Regenerates the committed application icon <c>assets/FlowBridge.ico</c>.
///
/// Run from the repository root:
///   dotnet run --project tools/FlowBridge.IconGenerator [--out <path>]
///
/// The default output path is <c>assets/FlowBridge.ico</c> relative to the
/// current directory (the repo root, per CONTRIBUTING.md). Output is
/// deterministic: regenerating on an unmodified repo must not change the
/// committed file — the test suite enforces this.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        var outputPath = IconGenerator.DefaultRelativeOutput;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--out" && i + 1 < args.Length)
            {
                outputPath = args[++i];
            }
            else
            {
                Console.Error.WriteLine($"Unknown argument: {args[i]}");
                Console.Error.WriteLine("Usage: dotnet run --project tools/FlowBridge.IconGenerator [--out <path>]");
                return 2;
            }
        }

        IconGenerator.Generate(outputPath);
        Console.WriteLine($"Wrote {IconGenerator.Sizes.Length} frames ({IconGenerator.Sizes[0]}–{IconGenerator.Sizes[^1]} px) to {Path.GetFullPath(outputPath)}");
        return 0;
    }
}
