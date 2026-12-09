using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Listary.FileAppPlugin.Arke
{
    /// <summary>
    /// A container that shows one folder: an Arke pane.
    ///
    /// When <see cref="_paneIndex"/> is null the tab follows whichever pane is active, which is
    /// what <see cref="IFileWindow.GetCurrentTab"/> needs. A tab with an index stays on that pane,
    /// which is what <see cref="IGetFileTabs.GetTabs"/> needs to offer both sides of a split view.
    /// </summary>
    public class ArkeTab : IFileTab, IGetFolder, IOpenFolder, IOpenFolderAndSelectFile
    {
        private readonly IFileAppPluginHost _host;
        private readonly IntPtr _hwnd;
        private readonly string _arkePath;
        private readonly int? _paneIndex;

        public ArkeTab(IFileAppPluginHost host, IntPtr hwnd, string arkePath, int? paneIndex)
        {
            _host = host;
            _hwnd = hwnd;
            _arkePath = arkePath;
            _paneIndex = paneIndex;
        }

        /// <summary>One tab per pane of every tab of the window.</summary>
        public static IEnumerable<IFileTab> EnumeratePanes(IFileAppPluginHost host, IntPtr hwnd, string arkePath)
        {
            List<IFileTab> tabs = new List<IFileTab>();

            ArkeState state = ReadState(host, hwnd, arkePath);
            ArkeWindowState window = state == null ? null : state.FindWindow(hwnd);
            if (window == null || window.tabs == null)
            {
                return tabs;
            }

            int index = 0;
            for (int t = 0; t < window.tabs.Count; t++)
            {
                ArkeTabState tab = window.tabs[t];
                if (tab == null || tab.panes == null)
                {
                    continue;
                }

                for (int p = 0; p < tab.panes.Count; p++)
                {
                    tabs.Add(new ArkeTab(host, hwnd, arkePath, index));
                    index++;
                }
            }

            return tabs;
        }

        /// <summary>
        /// The folder this tab shows, or an empty string when it shows no folder (Home, a search,
        /// the Recycle Bin, Settings, an SFTP or WebDAV location).
        /// </summary>
        public Task<string> GetCurrentFolder()
        {
            ArkeState state = ReadState(_host, _hwnd, _arkePath);
            ArkePaneState pane = FindPane(state);

            if (pane == null || !ArkeProtocol.IsFolder(pane.location))
            {
                ArkePlugin.Trace("GetCurrentFolder -> (no folder)");
                return Task.FromResult(string.Empty);
            }

            ArkePlugin.Trace("GetCurrentFolder -> " + pane.location.path);
            return Task.FromResult(pane.location.path);
        }

        /// <summary>
        /// Shows a folder in Arke. Listary calls this when a folder is chosen for Arke.
        /// </summary>
        public Task<bool> OpenFolder(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return Task.FromResult(false);
            }

            ArkeClient client = new ArkeClient(_host, _arkePath);
            string reply = client.Ask(_hwnd, ArkeProtocol.OpenRequest(path, false));
            ArkeState state = ArkeProtocol.Parse(reply);

            // "ok" only means the request was accepted; opening happens right after the reply.
            return Task.FromResult(state != null && state.ok);
        }

        /// <summary>
        /// Shows a folder and selects a file in it. Arke opens a file's folder with the file
        /// selected when it is given a file's path, so the same request serves both.
        /// </summary>
        public Task<bool> OpenFolderAndSelectFile(string path)
        {
            return OpenFolder(path);
        }

        private static ArkeState ReadState(IFileAppPluginHost host, IntPtr hwnd, string arkePath)
        {
            ArkeClient client = new ArkeClient(host, arkePath);
            string reply = client.Ask(hwnd, ArkeProtocol.STATE_REQUEST);
            return ArkeProtocol.Parse(reply);
        }

        /// <summary>
        /// The pane this tab stands for. An indexed tab counts panes across the whole window, the
        /// way <see cref="EnumeratePanes"/> numbered them; an unindexed tab takes the active pane
        /// of the active tab.
        /// </summary>
        private ArkePaneState FindPane(ArkeState state)
        {
            if (state == null)
            {
                return null;
            }

            ArkeWindowState window = state.FindWindow(_hwnd);
            if (window == null || window.tabs == null)
            {
                return null;
            }

            if (_paneIndex.HasValue)
            {
                int wanted = _paneIndex.Value;
                int index = 0;

                for (int t = 0; t < window.tabs.Count; t++)
                {
                    ArkeTabState tab = window.tabs[t];
                    if (tab == null || tab.panes == null)
                    {
                        continue;
                    }

                    for (int p = 0; p < tab.panes.Count; p++)
                    {
                        if (index == wanted)
                        {
                            return tab.panes[p];
                        }
                        index++;
                    }
                }

                return null;
            }

            // The active pane of the active tab; each level has exactly one active: true.
            ArkeTabState activeTab = null;
            for (int t = 0; t < window.tabs.Count; t++)
            {
                ArkeTabState tab = window.tabs[t];
                if (tab != null && tab.active)
                {
                    activeTab = tab;
                    break;
                }
            }

            if (activeTab == null && window.tabs.Count > 0)
            {
                activeTab = window.tabs[0];
            }

            if (activeTab == null || activeTab.panes == null)
            {
                return null;
            }

            for (int p = 0; p < activeTab.panes.Count; p++)
            {
                ArkePaneState pane = activeTab.panes[p];
                if (pane != null && pane.active)
                {
                    return pane;
                }
            }

            return activeTab.panes.Count > 0 ? activeTab.panes[0] : null;
        }
    }
}
