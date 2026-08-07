using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using FlowBridge.Core;

namespace FlowBridge.Win32;

/// <summary>
/// Real Win32 implementation of <see cref="IWindowInfo"/>: resolves the foreground
/// window to its owning process executable name plus window class and title.
///
/// Observation is defensive by contract — it never throws. A missing foreground
/// window (or a window that disappears mid-resolution) yields an all-null
/// <see cref="WindowInfo"/>, which the decision core treats as "no known terminal".
/// </summary>
public sealed class Win32WindowInfo : IWindowInfo
{
    public WindowInfo GetForegroundWindow()
    {
        var hwnd = Native.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
        {
            return default;
        }

        Native.GetWindowThreadProcessId(hwnd, out var processId);

        return new WindowInfo(
            ProcessName: GetExecutableName(processId),
            WindowClass: GetWindowClass(hwnd),
            Title: GetWindowTitle(hwnd));
    }

    /// <summary>
    /// Resolves a process id to its executable file name (e.g. "alacritty.exe").
    /// Uses QueryFullProcessImageName — it works across integrity levels with only
    /// PROCESS_QUERY_LIMITED_INFORMATION — and falls back to Process.ProcessName.
    /// </summary>
    private static string? GetExecutableName(uint processId)
    {
        var handle = Native.OpenProcess(Native.ProcessQueryLimitedInformation, bInheritHandle: false, processId);
        if (handle != IntPtr.Zero)
        {
            try
            {
                var buffer = new StringBuilder(Native.MaxPath);
                var bufferLength = (uint)buffer.Capacity;
                if (Native.QueryFullProcessImageName(handle, dwFlags: 0, buffer, ref bufferLength) && buffer.Length > 0)
                {
                    return Path.GetFileName(buffer.ToString());
                }
            }
            finally
            {
                Native.CloseHandle(handle);
            }
        }

        try
        {
            // Process.ProcessName omits the extension; restore ".exe" so the reported
            // identity matches the config convention ("alacritty.exe").
            return Process.GetProcessById((int)processId).ProcessName + ".exe";
        }
        catch (Exception ex) when (ex is ArgumentException or Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }

    private static string? GetWindowClass(IntPtr hwnd)
    {
        var buffer = new StringBuilder(Native.MaxClassName);
        return Native.GetClassName(hwnd, buffer, buffer.Capacity) > 0 ? buffer.ToString() : null;
    }

    private static string? GetWindowTitle(IntPtr hwnd)
    {
        var length = Native.GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return null;
        }

        var buffer = new StringBuilder(length + 1);
        return Native.GetWindowText(hwnd, buffer, buffer.Capacity) > 0 ? buffer.ToString() : null;
    }

    private static class Native
    {
        internal const int MaxPath = 260;
        internal const int MaxClassName = 256;
        internal const uint ProcessQueryLimitedInformation = 0x1000;

        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        internal static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        internal static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("kernel32.dll")]
        internal static extern IntPtr OpenProcess(uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool CloseHandle(IntPtr hObject);
    }
}
