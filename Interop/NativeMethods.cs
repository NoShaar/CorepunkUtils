using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace CorepunkNavigator.Interop;

internal static class NativeMethods
{
    private const int ExtendedWindowStyleIndex = -20;
    private const long TransparentStyle = 0x00000020L;
    private const long ToolWindowStyle = 0x00000080L;
    private const long NoActivateStyle = 0x08000000L;

    public const int HotkeyMessage = 0x0312;
    public const uint ControlModifier = 0x0002;
    public const uint ShiftModifier = 0x0004;
    public const uint NoRepeatModifier = 0x4000;

    public static void SetOverlayInteraction(Window window, bool clickThrough)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == nint.Zero)
        {
            return;
        }

        var style = GetWindowLongPtr(handle, ExtendedWindowStyleIndex).ToInt64();
        style |= ToolWindowStyle;

        if (clickThrough)
        {
            style |= TransparentStyle | NoActivateStyle;
        }
        else
        {
            style &= ~TransparentStyle;
            style &= ~NoActivateStyle;
        }

        SetWindowLongPtr(handle, ExtendedWindowStyleIndex, new nint(style));
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(nint windowHandle, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(nint windowHandle, int id);

    private static nint GetWindowLongPtr(nint windowHandle, int index)
    {
        return nint.Size == 8
            ? GetWindowLongPtr64(windowHandle, index)
            : new nint(GetWindowLong32(windowHandle, index));
    }

    private static nint SetWindowLongPtr(nint windowHandle, int index, nint newValue)
    {
        return nint.Size == 8
            ? SetWindowLongPtr64(windowHandle, index, newValue)
            : new nint(SetWindowLong32(windowHandle, index, newValue.ToInt32()));
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(nint windowHandle, int index);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern nint GetWindowLongPtr64(nint windowHandle, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(nint windowHandle, int index, int newValue);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern nint SetWindowLongPtr64(nint windowHandle, int index, nint newValue);
}
