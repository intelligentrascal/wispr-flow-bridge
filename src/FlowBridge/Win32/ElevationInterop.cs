using System.Runtime.InteropServices;

namespace FlowBridge.Win32;

/// <summary>
/// P/Invoke declarations for integrity-level (elevation) checks.
/// All callers go through <see cref="IElevationInfo"/> / <see cref="Win32ElevationInfo"/>.
/// </summary>
internal static class ElevationInterop
{
    /// <summary>TOKEN_INFORMATION_CLASS.TokenElevation — whether the token is elevated.</summary>
    internal const int TokenElevation = 20;

    internal const uint TokenQuery = 0x0008;
    internal const uint ProcessQueryLimitedInformation = 0x1000;

    [DllImport("user32.dll")]
    internal static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    internal static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, uint processId);

    [DllImport("advapi32.dll", SetLastError = true)]
    internal static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true)]
    internal static extern bool GetTokenInformation(IntPtr tokenHandle, int tokenInformationClass, out TokenElevationInfo tokenInformation, uint tokenInformationLength, out uint returnLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern bool CloseHandle(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential)]
    internal struct TokenElevationInfo
    {
        public uint TokenIsElevated;
    }
}
