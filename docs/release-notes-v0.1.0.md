Makes the folders Arke has open available to Listary's Quick Switch, so a Save As / Open dialog can jump straight to the folder you were just browsing.

### Install

1. Download `Arke-Listary-Setup-0.1.0.exe` and run it.
2. Click **Install** (安装).
3. In Listary: **Options → Integration**, tick **Arke**, then OK.
4. Quit Listary completely (tray icon → Exit) and start it again.

Step 4 is required once; later updates keep the setting. Listary stores the enabled list in its own
settings with no public write interface, so no installer can tick it for you.

### Requirements

- Windows 10 or 11
- Listary 6 or later
- Arke 0.9 or later (the integration API this plugin uses arrived in 0.8.0)

### Notes

- Verified with Notepad and with WPS Writer Save As dialogs.
- `Arke-Listary-Plugin-0.1.0.zip` holds the plugin folder itself, for a manual install.
- The plugin talks to Arke only through Arke's documented JSON interface (v1); Arke needs no
  patches, and nothing is injected or hooked into it.

### Unofficial

Written by a user of both applications. Not affiliated with or endorsed by Bopsoft (Listary) or
Koimsurai (Arke). Please report problems with this plugin here, not in the upstream trackers.
