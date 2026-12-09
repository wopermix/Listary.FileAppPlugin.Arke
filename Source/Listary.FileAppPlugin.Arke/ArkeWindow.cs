using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Listary.FileAppPlugin.Arke
{
    /// <summary>
    /// One Arke window. A "file tab" here is not necessarily a real tab control: it is a container
    /// that can show a folder. Arke's tabs each hold one or two panes (two in split view), and a
    /// pane is what shows a folder, so one ArkeTab is reported per pane.
    /// </summary>
    public class ArkeWindow : IFileWindow, IGetFileTabs
    {
        private readonly IFileAppPluginHost _host;
        private readonly string _arkePath;

        public ArkeWindow(IFileAppPluginHost host, IntPtr hWnd, string arkePath)
        {
            _host = host;
            Handle = hWnd;
            _arkePath = arkePath;
        }

        public IntPtr Handle { get; private set; }

        /// <summary>The tab that is active right now, which is the active pane of the active tab.</summary>
        public Task<IFileTab> GetCurrentTab()
        {
            return Task.FromResult<IFileTab>(new ArkeTab(_host, Handle, _arkePath, null));
        }

        /// <summary>Every pane of every tab of this window, so a split view offers both folders.</summary>
        public Task<IEnumerable<IFileTab>> GetTabs()
        {
            return Task.FromResult<IEnumerable<IFileTab>>(ArkeTab.EnumeratePanes(_host, Handle, _arkePath));
        }
    }
}
