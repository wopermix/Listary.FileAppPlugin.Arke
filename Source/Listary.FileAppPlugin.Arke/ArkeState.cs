using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;

namespace Listary.FileAppPlugin.Arke
{
    /// <summary>
    /// The parts of Arke's integration API (docs/integration.md, JSON format version 1) that this
    /// plugin needs.
    ///
    /// Arke guarantees the JSON format and the command ids: later versions only add fields,
    /// location kinds, commands and error codes, never change or remove them. Unknown fields are
    /// therefore ignored here, and unknown location kinds are treated as "no folder".
    /// </summary>
    internal sealed class ArkeState
    {
        public int v { get; set; }
        public List<ArkeWindowState> windows { get; set; }

        /// <summary>The reply of "open" and "run": {"v":1,"ok":true}.</summary>
        public bool ok { get; set; }

        /// <summary>
        /// Finds the window whose handle is <paramref name="hwnd"/>. Arke lists windows front to
        /// back, so the first one is the window used last.
        /// </summary>
        public ArkeWindowState FindWindow(IntPtr hwnd)
        {
            if (windows == null || windows.Count == 0)
            {
                return null;
            }

            string wanted = "0x" + hwnd.ToInt64().ToString("X", CultureInfo.InvariantCulture);

            for (int i = 0; i < windows.Count; i++)
            {
                ArkeWindowState window = windows[i];
                if (window != null && string.Equals(window.hwnd, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return window;
                }
            }

            // Arke formats handles as "0x1A2B3C"; if the formatting ever differs, fall back to the
            // frontmost window rather than reporting nothing.
            return windows[0];
        }
    }

    internal sealed class ArkeWindowState
    {
        public string hwnd { get; set; }
        public bool active { get; set; }
        public List<ArkeTabState> tabs { get; set; }
    }

    internal sealed class ArkeTabState
    {
        public bool active { get; set; }
        public List<ArkePaneState> panes { get; set; }
    }

    internal sealed class ArkePaneState
    {
        public bool active { get; set; }
        public ArkeLocation location { get; set; }
        public List<string> selection { get; set; }
    }

    internal sealed class ArkeLocation
    {
        /// <summary>folder | remote | search | home | recycle_bin | other (more may be added).</summary>
        public string kind { get; set; }
        public string path { get; set; }
        public string url { get; set; }
        public string query { get; set; }
    }

    internal static class ArkeProtocol
    {
        /// <summary>Arke's WM_COPYDATA tag: "ARKE" as a little-endian DWORD.</summary>
        public const uint ARKE_COPYDATA_ID = 0x454B5241;

        private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer();

        /// <summary>
        /// A state request that leaves the selected items out: with thousands of items selected the
        /// full reply runs to megabytes, and this plugin only needs the folders.
        /// </summary>
        public const string STATE_REQUEST = "{\"v\":1,\"cmd\":\"state\",\"selection\":false}";

        /// <summary>Parses a reply, or returns null when it is not Arke's JSON.</summary>
        public static ArkeState Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                return Serializer.Deserialize<ArkeState>(json);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Builds an "open" request for a folder or a file.</summary>
        public static string OpenRequest(string path, bool newTab)
        {
            Dictionary<string, object> request = new Dictionary<string, object>();
            request["v"] = 1;
            request["cmd"] = "open";
            request["path"] = path;
            request["new_tab"] = newTab;
            return Serializer.Serialize(request);
        }

        /// <summary>
        /// True when the location is a folder Arke can hand to Listary. Every other kind (Home, a
        /// search, the Recycle Bin, Settings, an SFTP or WebDAV location) is "no folder".
        /// </summary>
        public static bool IsFolder(ArkeLocation location)
        {
            return location != null
                && string.Equals(location.kind, "folder", StringComparison.Ordinal)
                && !string.IsNullOrEmpty(location.path);
        }
    }
}
