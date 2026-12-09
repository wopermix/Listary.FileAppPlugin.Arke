using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Listary.FileAppPlugin.Arke
{
    /// <summary>
    /// The plugin entry point. It makes Listary treat Arke as a file manager, which is what puts
    /// the folders Arke shows into Quick Switch and the "Currently Opened Folders" menu.
    /// </summary>
    public class ArkePlugin : IFileAppPlugin
    {
        private IFileAppPluginHost _host;
        private string _arkePath;

        /// <summary>
        /// A trace file next to the plugin, so that "the plugin does nothing" can be told apart
        /// from "the plugin is not loaded at all". Written from every entry point Listary calls.
        /// </summary>
        internal static void Trace(string message)
        {
            try
            {
                string dir = Path.GetDirectoryName(
                    System.Reflection.Assembly.GetExecutingAssembly().Location);
                File.AppendAllText(
                    Path.Combine(dir, "arke-plugin.log"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + "  " + message + Environment.NewLine);
            }
            catch (Exception)
            {
                // Tracing must never break the plugin.
            }
        }

        /// <summary>
        /// True: the folders Arke has open are shared with other applications. This single flag is
        /// what makes Arke a source for Quick Switch and shows its folders in the Currently Opened
        /// Folders menu.
        /// </summary>
        public bool IsOpenedFolderProvider
        {
            get { return true; }
        }

        /// <summary>
        /// False: a file manager is not a jump target. (File dialogs set this to true.)
        /// </summary>
        public bool IsQuickSwitchTarget
        {
            get { return false; }
        }

        /// <summary>False: Arke's windows are its own.</summary>
        public bool IsSharedAcrossApplications
        {
            get { return false; }
        }

        /// <summary>A file manager takes the floating search bar.</summary>
        public SearchBarType SearchBarType
        {
            get { return SearchBarType.Floating; }
        }

        public Task<bool> Initialize(IFileAppPluginHost host)
        {
            _host = host;
            Trace("Initialize called");
            Log("Arke plugin initialised");
            return Task.FromResult(true);
        }

        /// <summary>
        /// Binds an Arke window. Listary offers every window it does not know; returning null for
        /// anything that is not an Arke main window keeps it from binding popups, tooltips or
        /// windows of other applications.
        /// </summary>
        public IFileWindow BindFileWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
            {
                return null;
            }

            // Menus, tooltips and other popups use "ArkeWindow.Popup", so an exact match on
            // "ArkeWindow" never picks one up.
            string className = Win32Utils.GetClassName(hWnd);
            if (!string.Equals(className, Win32Utils.ARKE_WINDOW_CLASS, StringComparison.Ordinal))
            {
                return null;
            }

            Trace("BindFileWindow " + hWnd.ToString("X") + " class=" + className);

            // Remember where arke.exe lives, for the command-line fallback.
            if (string.IsNullOrEmpty(_arkePath))
            {
                string processPath = Win32Utils.GetProcessPathFromHwnd(hWnd);
                if (!string.IsNullOrEmpty(processPath))
                {
                    _arkePath = processPath;
                    Trace("arke.exe at " + processPath);
                    Log("Found arke.exe at " + processPath);
                }
            }

            return new ArkeWindow(_host, hWnd, _arkePath);
        }

        private void Log(string message)
        {
            try
            {
                if (_host != null && _host.Logger != null)
                {
                    _host.Logger.LogInformation(message);
                }
            }
            catch (Exception)
            {
                // Logging must never stop a window from binding.
            }
        }
    }
}
