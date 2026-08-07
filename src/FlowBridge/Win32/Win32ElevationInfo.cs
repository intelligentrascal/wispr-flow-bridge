using System.Runtime.InteropServices;

namespace FlowBridge.Win32;

/// <summary>
/// Real Win32 implementation of <see cref="IElevationInfo"/>: resolves whether
/// Flow Bridge and the foreground window's process run at an elevated integrity
/// level, via <c>OpenProcessToken</c> + <c>GetTokenInformation(TokenElevation)</c>.
///
/// Observation is defensive by contract — it never throws. An unresolvable
/// process (exited mid-check, access denied) yields null, which the tray warning
/// logic treats as "unknown, don't warn".
/// </summary>
public sealed class Win32ElevationInfo : IElevationInfo
{
    /// <inheritdoc />
    public bool IsSelfElevated() => IsProcessElevated((uint)Environment.ProcessId) ?? false;

    /// <inheritdoc />
    public bool? IsForegroundElevated()
    {
        var hwnd = ElevationInterop.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
        {
            return null;
        }

        ElevationInterop.GetWindowThreadProcessId(hwnd, out var processId);
        return processId == 0 ? null : IsProcessElevated(processId);
    }

    private static bool? IsProcessElevated(uint processId)
    {
        var handle = ElevationInterop.OpenProcess(ElevationInterop.ProcessQueryLimitedInformation, inheritHandle: false, processId);
        if (handle == IntPtr.Zero)
        {
            return null; // no permission to inspect the process
        }

        try
        {
            if (!ElevationInterop.OpenProcessToken(handle, ElevationInterop.TokenQuery, out var token))
            {
                return null;
            }

            try
            {
                var elevation = new ElevationInterop.TokenElevationInfo();
                var size = (uint)Marshal.SizeOf(elevation);
                return ElevationInterop.GetTokenInformation(token, ElevationInterop.TokenElevation, out elevation, size, out _)
                    ? elevation.TokenIsElevated != 0
                    : null;
            }
            finally
            {
                ElevationInterop.CloseHandle(token);
            }
        }
        finally
        {
            ElevationInterop.CloseHandle(handle);
        }
    }
}
