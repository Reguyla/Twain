using System;
using System.Runtime.InteropServices;

namespace Twain.UI.Notifications;

/// <summary>
/// Provides platform-specific system notifications.
/// </summary>
internal static class SystemNotificationService
{
    private const uint DefaultNotificationSound = 0x00000000;

    private const uint FlashAll = 0x00000003;
    private const uint FlashCount = 5;

    /// <summary>
    /// Plays the operating system's standard notification sound
    /// when supported by the current platform.
    /// </summary>
    public static void PlayNotificationSound()
    {
        if (OperatingSystem.IsWindows())
        {
            _ = MessageBeep(DefaultNotificationSound);
        }
    }

    /// <summary>
    /// Requests attention for the specified window without
    /// activating it or stealing keyboard focus.
    /// </summary>
    public static void RequestWindowAttention(IntPtr windowHandle)
    {
        if (!OperatingSystem.IsWindows() ||
            windowHandle == IntPtr.Zero)
        {
            return;
        }

        FlashWindowInfo info = new()
        {
            Size = (uint)Marshal.SizeOf<FlashWindowInfo>(),
            WindowHandle = windowHandle,
            Flags = FlashAll,
            Count = FlashCount,
            Timeout = 0
        };

        _ = FlashWindowEx(ref info);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FlashWindowInfo
    {
        public uint Size;
        public IntPtr WindowHandle;
        public uint Flags;
        public uint Count;
        public uint Timeout;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MessageBeep(uint uType);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FlashWindowEx(
        ref FlashWindowInfo info);
}