using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Listary.FileAppPlugin.Arke
{
    /// <summary>
    /// Minimal Win32 helpers used to recognise Arke's windows.
    /// </summary>
    internal static class Win32Utils
    {
        public const int WM_COPYDATA = 0x004A;

        /// <summary>Arke's main window class. Popups use "ArkeWindow.Popup" and never match.</summary>
        public const string ARKE_WINDOW_CLASS = "ArkeWindow";

        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int GetClassNameW(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageNameW(
            IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        /// <summary>Returns the window class name, or an empty string when it cannot be read.</summary>
        public static string GetClassName(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
            {
                return string.Empty;
            }

            StringBuilder buffer = new StringBuilder(256);
            int length = GetClassNameW(hWnd, buffer, buffer.Capacity);
            return length > 0 ? buffer.ToString(0, length) : string.Empty;
        }

        /// <summary>
        /// Returns the full path of the executable that owns the window, or an empty string.
        /// PROCESS_QUERY_LIMITED_INFORMATION works across integrity levels, so an Arke window
        /// running elevated can still be identified.
        /// </summary>
        public static string GetProcessPathFromHwnd(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
            {
                return string.Empty;
            }

            uint pid;
            if (GetWindowThreadProcessId(hWnd, out pid) == 0 || pid == 0)
            {
                return string.Empty;
            }

            IntPtr process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (process == IntPtr.Zero)
            {
                return string.Empty;
            }

            try
            {
                StringBuilder buffer = new StringBuilder(1024);
                uint size = (uint)buffer.Capacity;
                if (QueryFullProcessImageNameW(process, 0, buffer, ref size))
                {
                    return buffer.ToString(0, (int)size);
                }
                return string.Empty;
            }
            finally
            {
                CloseHandle(process);
            }
        }
    }
}
