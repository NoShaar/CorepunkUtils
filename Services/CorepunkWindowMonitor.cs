using System;
using System.Runtime.InteropServices;
using System.Text;

namespace CorepunkNavigator.Services;

public static class CorepunkWindowMonitor
{
    private delegate bool EnumWindowsProc(nint windowHandle, nint parameter);

    public static nint FindCorepunkWindow()
    {
        nint match = nint.Zero;

        EnumWindows((windowHandle, _) =>
        {
            if (!IsWindowVisible(windowHandle))
            {
                return true;
            }

            GetWindowThreadProcessId(windowHandle, out var processId);
            if (processId == (uint)Environment.ProcessId)
            {
                return true;
            }

            var titleLength = GetWindowTextLength(windowHandle);
            if (titleLength <= 0)
            {
                return true;
            }

            var title = new StringBuilder(titleLength + 1);
            GetWindowText(windowHandle, title, title.Capacity);

            if (title.ToString().Trim().Equals("Corepunk", StringComparison.OrdinalIgnoreCase))
            {
                match = windowHandle;
                return false;
            }

            return true;
        }, nint.Zero);

        return match;
    }

    public static bool IsWindowForeground(nint windowHandle)
    {
        if (windowHandle == nint.Zero || IsIconic(windowHandle))
        {
            return false;
        }

        var foregroundWindow = GetForegroundWindow();
        if (foregroundWindow == nint.Zero)
        {
            return false;
        }

        GetWindowThreadProcessId(windowHandle, out var monitoredProcessId);
        GetWindowThreadProcessId(foregroundWindow, out var foregroundProcessId);

        return monitoredProcessId != 0 && monitoredProcessId == foregroundProcessId;
    }

    public static bool TryFocusCorepunkWindow()
    {
        var windowHandle = FindCorepunkWindow();
        return windowHandle != nint.Zero &&
               !IsIconic(windowHandle) &&
               SetForegroundWindow(windowHandle);
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, nint parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint windowHandle);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint windowHandle, StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(nint windowHandle);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint windowHandle, out uint processId);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint windowHandle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint windowHandle);
}
