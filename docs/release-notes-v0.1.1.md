Fixes installing from a standard (non-administrator) account.

### What was wrong

`Arke-Listary-Setup-0.1.0.exe` failed for users who double-clicked it normally. Listary is
usually installed in `C:\Program Files`, which a standard user cannot write to, so the plugin
files could not be copied. The earlier build had no check for this, so the failure came at the
end of the install rather than at the start.

### What changed

- The installer now tests whether the plugin folder is **actually writable** before changing
  anything.
- If it is not, it says so immediately and offers to restart itself with administrator rights
  (the normal Windows authorisation prompt). You can also right-click the executable and choose
  **Run as administrator** yourself.
- **Install** and **Uninstall** stay disabled until it has the rights it needs, so a partial
  install cannot happen.
- A per-user Listary install (under `%LOCALAPPDATA%`) is already writable, so no elevation is
  requested there.
- Listary is restarted through `explorer.exe`, so it comes back at your normal privilege level
  instead of inheriting administrator rights — an elevated Listary cannot accept drag-and-drop
  from ordinary Explorer windows.
- Silent mode (`/install`, `/uninstall`) never prompts for elevation and exits with code **3**
  instead, because an unexpected UAC dialog in a script is worse than a clear failure.

Also corrects the completion message, which claimed WPS Spreadsheet had been tested. Only
Notepad and WPS Writer have been.

### Install

1. Download `Arke-Listary-Setup-0.1.1.exe` and run it. Accept the administrator prompt if one
   appears.
2. Click **Install** (安装).
3. In Listary: **Options → Integration**, tick **Arke**, then OK.
4. Quit Listary completely (tray icon → Exit) and start it again.

Step 4 is required once; later updates keep the setting.

### Requirements

- Windows 10 or 11
- Listary 6 or later
- Arke 0.9 or later (the integration API this plugin uses arrived in 0.8.0)

### Notes

- `Arke-Listary-Plugin-0.1.0.zip` is the plugin folder itself, for a manual install. It is
  unchanged from 0.1.0; only the installer is new.
- The plugin talks to Arke only through Arke's documented JSON interface (v1); Arke needs no
  patches, and nothing is injected or hooked into it.

### Unofficial

Written by a user of both applications. Not affiliated with or endorsed by Bopsoft (Listary) or
Koimsurai (Arke). Please report problems with this plugin here, not in the upstream trackers.
