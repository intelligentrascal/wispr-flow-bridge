namespace FlowBridge;

/// <summary>
/// Entry point. Flow Bridge is a tray-only application: it runs a message loop
/// on an <see cref="TrayApplicationContext"/> and never creates a visible window.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
