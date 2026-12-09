using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Extensions.Logging;

namespace Listary.FileAppPlugin.Arke
{
    /// <summary>
    /// A hidden message-only window that receives Arke's WM_COPYDATA reply.
    ///
    /// Arke answers a request by sending WM_COPYDATA back to the window the request named as
    /// wParam, while it still handles the request. That is why the reply window has to live on the
    /// thread that calls SendCopyData: the reply arrives as a sent message on that same thread.
    /// </summary>
    internal sealed class ArkeReplyWindow : IDisposable
    {
        private const int WM_COPYDATA = 0x004A;
        private static readonly IntPtr HWND_MESSAGE = new IntPtr(-3);

        private readonly WndProc _wndProc;
        private readonly string _className;
        private IntPtr _hwnd;
        private string _reply;
        private bool _disposed;

        private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct COPYDATASTRUCT
        {
            public IntPtr dwData;
            public int cbData;
            public IntPtr lpData;
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateWindowExW(
            int dwExStyle, string lpClassName, string lpWindowName, int dwStyle,
            int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu,
            IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        public ArkeReplyWindow()
        {
            // A unique class name per instance keeps concurrent callers apart; the window is
            // message-only, so it never shows up in the window list or the taskbar.
            _className = "ArkeListaryReply_" + Guid.NewGuid().ToString("N");
            _wndProc = WindowProc;

            WNDCLASSEX wc = new WNDCLASSEX();
            wc.cbSize = Marshal.SizeOf(typeof(WNDCLASSEX));
            wc.lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc);
            wc.hInstance = GetModuleHandleW(null);
            wc.lpszClassName = _className;
            RegisterClassExW(ref wc);

            _hwnd = CreateWindowExW(0, _className, string.Empty, 0, 0, 0, 0, 0,
                HWND_MESSAGE, IntPtr.Zero, wc.hInstance, IntPtr.Zero);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WNDCLASSEX
        {
            public int cbSize;
            public int style;
            public IntPtr lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszMenuName;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszClassName;
            public IntPtr hIconSm;
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern ushort RegisterClassExW(ref WNDCLASSEX lpwcx);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandleW(string lpModuleName);

        public IntPtr Handle
        {
            get { return _hwnd; }
        }

        /// <summary>The reply of the last request, or null when none arrived.</summary>
        public string Reply
        {
            get { return _reply; }
        }

        public void ClearReply()
        {
            _reply = null;
        }

        private IntPtr WindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            if (msg == WM_COPYDATA)
            {
                try
                {
                    COPYDATASTRUCT data = (COPYDATASTRUCT)Marshal.PtrToStructure(lParam, typeof(COPYDATASTRUCT));
                    if ((uint)data.dwData.ToInt64() == ArkeProtocol.ARKE_COPYDATA_ID
                        && data.lpData != IntPtr.Zero && data.cbData > 0)
                    {
                        byte[] buffer = new byte[data.cbData];
                        Marshal.Copy(data.lpData, buffer, 0, data.cbData);
                        // Arke sends the reply without a terminating NUL.
                        int length = data.cbData;
                        while (length > 0 && buffer[length - 1] == 0)
                        {
                            length--;
                        }
                        _reply = Encoding.UTF8.GetString(buffer, 0, length);
                        return new IntPtr(1);
                    }
                }
                catch (Exception)
                {
                    // Fall through to the default handler; the caller falls back to the command line.
                }
            }

            return DefWindowProcW(hWnd, msg, wParam, lParam);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            if (_hwnd != IntPtr.Zero)
            {
                DestroyWindow(_hwnd);
                _hwnd = IntPtr.Zero;
            }
        }
    }

    /// <summary>
    /// Talks to a running Arke. Two channels carry the same JSON (docs/integration.md):
    /// WM_COPYDATA for speed, and "arke.exe --api -" as a fallback.
    /// </summary>
    internal sealed class ArkeClient
    {
        private const int COPYDATA_TIMEOUT_MS = 3000;
        private const int CLI_TIMEOUT_MS = 5000;

        private readonly IFileAppPluginHost _host;
        private readonly string _arkePath;

        public ArkeClient(IFileAppPluginHost host, string arkePath)
        {
            _host = host;
            _arkePath = arkePath;
        }

        /// <summary>
        /// Asks Arke something and returns its reply, or null.
        ///
        /// WM_COPYDATA is used first, through the host so that it also reaches an Arke window that
        /// runs as administrator. When that yields nothing (Arke busy, a reply that never came, an
        /// integrity-level mismatch) the command line is used instead.
        /// </summary>
        public string Ask(IntPtr arkeWindow, string request)
        {
            string reply = AskViaCopyData(arkeWindow, request);
            if (!string.IsNullOrEmpty(reply))
            {
                return reply;
            }

            return AskViaCommandLine(request);
        }

        private string AskViaCopyData(IntPtr arkeWindow, string request)
        {
            if (arkeWindow == IntPtr.Zero || _host == null)
            {
                return null;
            }

            ArkeReplyWindow replyWindow = null;
            try
            {
                replyWindow = new ArkeReplyWindow();
                if (replyWindow.Handle == IntPtr.Zero)
                {
                    return null;
                }

                byte[] data = Encoding.UTF8.GetBytes(request);

                // The host sends with a high integrity level, which is what lets this reach an
                // elevated Arke window. Sending it ourselves would fail in that case.
                _host.SendCopyData(
                    arkeWindow,
                    replyWindow.Handle,
                    new IntPtr(ArkeProtocol.ARKE_COPYDATA_ID),
                    data,
                    (uint)data.Length,
                    (uint)COPYDATA_TIMEOUT_MS);

                return replyWindow.Reply;
            }
            catch (Exception ex)
            {
                LogDebug("WM_COPYDATA to Arke failed: " + ex.Message);
                return null;
            }
            finally
            {
                if (replyWindow != null)
                {
                    replyWindow.Dispose();
                }
            }
        }

        private string AskViaCommandLine(string request)
        {
            if (string.IsNullOrEmpty(_arkePath))
            {
                return null;
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo(_arkePath, "--api -");
                startInfo.UseShellExecute = false;
                startInfo.CreateNoWindow = true;
                startInfo.RedirectStandardInput = true;
                startInfo.RedirectStandardOutput = true;
                startInfo.RedirectStandardError = true;
                startInfo.StandardOutputEncoding = Encoding.UTF8;
                startInfo.StandardErrorEncoding = Encoding.UTF8;

                using (Process process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        return null;
                    }

                    // "--api -" reads the request from standard input, which avoids the quoting
                    // problems of passing JSON on a command line.
                    byte[] data = Encoding.UTF8.GetBytes(request);
                    process.StandardInput.BaseStream.Write(data, 0, data.Length);
                    process.StandardInput.BaseStream.Flush();
                    process.StandardInput.Close();

                    string output = process.StandardOutput.ReadToEnd();

                    if (!process.WaitForExit(CLI_TIMEOUT_MS))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch (Exception)
                        {
                            // Already gone.
                        }
                        return null;
                    }

                    if (process.ExitCode != 0)
                    {
                        return null;
                    }

                    return output == null ? null : output.Trim();
                }
            }
            catch (Exception ex)
            {
                LogDebug("arke.exe --api failed: " + ex.Message);
                return null;
            }
        }

        private void LogDebug(string message)
        {
            try
            {
                if (_host != null && _host.Logger != null)
                {
                    _host.Logger.LogDebug(message);
                }
            }
            catch (Exception)
            {
                // Logging must never break a folder query.
            }
        }
    }
}
