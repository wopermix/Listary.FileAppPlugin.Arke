# Listary.FileAppPlugin.Arke

A [Listary](https://www.listary.com/) file application plugin for
[**Arke**](https://github.com/Koimsurai/Arke), the fast Rust file manager for Windows.

> **Unofficial.** This plugin is written and maintained by a Listary and Arke *user*, not by either
> project's author. It is not affiliated with, endorsed by, or supported by Bopsoft (Listary) or
> Koimsurai (Arke). Please report problems with **this plugin** here; do not take them to the
> upstream issue trackers. See [License](#license) for details.

It makes the folders Arke has open available to Listary's **Quick Switch**, so a Save As / Open
dialog can jump straight to the folder you were just browsing — the same way Listary already works
with File Explorer, Total Commander and Directory Opus.

<p align="center">
  <img src="docs/screenshot.png" alt="A Save As dialog with the Listary quick switch bar offering the folder open in Arke" width="680">
</p>

<p align="center">
  <sub>A WPS "Save As" dialog: the quick switch bar offers <code>coding (Arke)</code> — the folder Arke had open. <kbd>Ctrl</kbd>+<kbd>G</kbd> jumps there.</sub>
</p>

## Why

Arke and Listary are complementary — one is a fast file manager, the other is a fast way to reach
files from inside other applications — and their users overlap heavily. Arke is not in Listary's
built-in integration list, so before this plugin the two could not see each other: you could browse
to a folder in Arke and then still click your way there again in every Save As dialog.

Listary's [integration list](https://help.listary.com/options-integration) covers File Explorer,
Files, Total Commander, Directory Opus, FreeCommander, XYplorer, xplorer2, OneCommander, Explzh,
Bandizip, WinRAR, AutoCAD and WPS. This plugin adds Arke to that list through Listary's own
[FileAppPlugin SDK](https://github.com/listary/Listary.FileAppPlugin) — no patching of either
application.

## Requirements

- Windows 10 or 11
- [Listary](https://www.listary.com/) 6 or later
- [Arke](https://github.com/Koimsurai/Arke) 0.9 or later
- .NET Framework 4.8 (included in Windows 10 1903 and later)

## Install

1. Quit Listary completely (tray icon → **Exit**, not just closing the window).
2. Create the folder `FileAppPlugins\Arke\` inside Listary's install folder
   (usually `C:\Program Files\Listary\FileAppPlugins\Arke\`).
3. Copy these five files into it:

   | File | Where it comes from |
   | --- | --- |
   | `Listary.FileAppPlugin.Arke.dll` | your build output |
   | `ListaryPluginManifest.json` | `Source\Listary.FileAppPlugin.Arke\` |
   | `Icon.png` | `Source\Listary.FileAppPlugin.Arke\` |
   | `Listary.FileAppPlugin.dll` | Listary's own `FileAppPlugins\Files\`, or the NuGet package |
   | `Microsoft.Extensions.Logging.Abstractions.dll` | Listary's install folder, or the NuGet package |

   `build.ps1` does all of this for you and writes the manifest with the BOM Listary expects
   (see [Building](#building)). Or use the single-file installer below, which needs no manual
   copying at all.
4. Start Listary.
5. In Listary: **Options → Integration**, tick **Arke**, then OK.
6. Quit Listary completely and start it again. The plugin is only bound after a restart.

### Single-file installer (recommended)

`Arke-Listary-Setup-0.1.1.exe` from the
[releases page](https://github.com/wopermix/Listary.FileAppPlugin.Arke/releases) carries the plugin
inside itself — nothing to extract, nothing to copy. Run it, click **Install (安装)**.

It stops Listary, writes the plugin files, and starts Listary again by itself. For a scripted or
batch deployment:

```powershell
Arke-Listary-Setup-0.1.1.exe /install     # silent install
Arke-Listary-Setup-0.1.1.exe /uninstall   # silent uninstall
```

#### Administrator rights

**Listary is normally installed in `C:\Program Files`, which a standard user cannot write to.** When
the installer is started without elevation it detects this up front — it tests whether the plugin
folder is actually writable rather than assuming — and tells you so before anything is changed:

- It offers to restart itself with administrator rights (the usual Windows authorisation prompt).
- Or you can right-click the executable and choose **Run as administrator** yourself.

The buttons stay disabled until it has the rights it needs, so a half-finished install cannot
happen.

Two details worth knowing:

- **A per-user Listary install needs no elevation.** If Listary lives under `%LOCALAPPDATA%`, the
  folder is already writable and the installer proceeds without asking for anything.
- **Listary is restarted at your normal privilege level.** The installer launches it through
  `explorer.exe`, which is the shell and therefore not elevated. Starting it directly would have
  made Listary inherit administrator rights, and an elevated Listary cannot accept drag-and-drop
  from ordinary Explorer windows.

In silent mode the installer never prompts for elevation — an unexpected UAC dialog in a script is
worse than a clear failure — and exits with code **3** instead.

## Use

1. Open a folder in Arke.
2. In any application, open a Save As or Open dialog.
3. Listary's quick switch bar lists the folder as `foldername (Arke)`. Click it, or press
   <kbd>Ctrl</kbd>+<kbd>G</kbd>.

Verified with Notepad and with WPS Writer. Dialogs that are not the standard Windows
one (WPS, Bandizip, WinRAR, …) are recognised by Listary's own per-application plugins; those
plugins and this one are independent and work together, which is why a WPS dialog works too.

## How it works

The plugin implements four Listary interfaces and reads Arke through Arke's own JSON integration
API ([docs/integration.md](https://github.com/Koimsurai/Arke/blob/main/docs/integration.md)):

```
Listary ──IGetFolder──▶ plugin ──WM_COPYDATA / arke.exe --api──▶ Arke
        ◀───path──────         ◀──{"kind":"folder","path":"…"}──
```

| Interface | Role |
| --- | --- |
| `IFileAppPlugin` | `IsOpenedFolderProvider = true` — this is what makes Arke a Quick Switch source |
| `IFileWindow` | One per `ArkeWindow` |
| `IGetFileTabs` | One tab per pane, so both sides of a split view are offered |
| `IFileTab`, `IGetFolder`, `IOpenFolder` | Reads the folder, and jumps Arke to one |

Details worth knowing:

- **Two channels.** Requests go through `IFileAppPluginHost.SendCopyData`, which the host sends at a
  high integrity level — that is what lets it reach an Arke window running as administrator. If no
  reply arrives, the plugin falls back to `arke.exe --api -`, reading the request from stdin to
  avoid command-line quoting problems.
- **Only real folders are reported.** Panes showing Home, a search, the Recycle Bin, Settings, or an
  SFTP/WebDAV location return an empty path, so Listary never offers a location it cannot use.
- **Nothing about Arke's own state is modified.** The plugin only uses the documented JSON interface;
  Arke needs no patches, and the interface is versioned (v1) and additive-only.

## Building

Requires the .NET SDK or Visual Studio 2019+.

```powershell
cd Source
dotnet build -c Release
```

The output lands in `Source\Listary.FileAppPlugin.Arke\bin\Release\net48\`.

### One build setting matters

The assembly must be **ILONLY** — that is, built with `<PlatformTarget>AnyCPU</PlatformTarget>`.
An assembly marked `32BITREQUIRED` (what `/platform:x86` produces) has COR flags `0x3` instead of
`0x1`, and Listary then silently skips it: the plugin never appears under Options → Integration and
nothing is logged. Every official plugin is ILONLY. This is the single most likely thing to go wrong
if you fork this.

## Troubleshooting

The plugin appends to `arke-plugin.log` in its own folder, one line per call from Listary:

```
Initialize called
BindFileWindow 511AE6 class=ArkeWindow
arke.exe at C:\Program Files\Arke\arke.exe
GetCurrentFolder -> D:\SomeFolder
```

| Log | Meaning |
| --- | --- |
| no file | Listary did not load the plugin — check the ILONLY flag and that the folder is `FileAppPlugins\Arke\` |
| only `Initialize` | loaded but not enabled — tick it under Options → Integration, then restart Listary |
| `BindFileWindow`, no `GetCurrentFolder` | Listary never asked for the folder |
| `GetCurrentFolder -> …` but the bar is empty | the plugin is fine; the issue is on Listary's side |

To debug without Listary, run its DevTools with this folder as the working directory:

```powershell
Start-Process "C:\Program Files\Listary\Listary.FileAppPlugin.DevTools.exe" `
  -WorkingDirectory "C:\Program Files\Listary\FileAppPlugins\Arke"
```

## Limitations

- **Windows only.** Both applications are Windows-only.
- **Not a Quick Switch target.** A file manager consumes jumps, it does not receive them; only file
  dialogs implement that half.
- **Enabling is manual.** Listary keeps the enabled list in its own settings with no public write
  interface, so no installer can tick it for you.
- **Installing into `C:\Program Files` needs administrator rights.** That is Windows, not this
  plugin; the installer detects it and says so. A per-user Listary install needs no elevation.
- **Undocumented behaviour is not relied on.** The plugin uses only what Arke's
  `docs/integration.md` publishes (JSON v1 and the `ArkeWindow` class name). It does not read Arke's
  config, settings or index files, and does not patch, hook or inject into Arke.

## A note on upstream projects

This plugin exists to serve users of two projects it does not own, so it tries to be a good guest:

- **It asks nothing of the upstream authors.** No changes to Arke or Listary are required, requested
  or implied. If Arke's JSON interface changes, the fix belongs here, in this repository.
- **It does not fragment the ecosystem.** The plugin adds nothing to Arke's UI, does not register
  itself as a fork, and does not vendor or redistribute either application.
- **Bugs are not upstream bugs.** Problems caused by this plugin should be filed here. If a report
  turns out to be an upstream issue, it is passed on with a reproduction rather than as a complaint.
- **Arke's roadmap is Arke's.** The author has said he is not taking pull requests until around 1.0;
  that is respected — no PR is sent. If native integration ever interests him, this plugin is
  evidence that the demand exists, and is MIT-licensed so anything in it can be reused.

Maintainers of either project are welcome to open an issue here with any concern — including
requests to change how the plugin names itself, loads, or presents itself — and it will be acted on.

## License

MIT — see [LICENSE](LICENSE).

This is an independent project. It is not affiliated with or endorsed by Listary or Arke.
"Listary" is a trademark of Bopsoft; "Arke" is a project by Koimsurai.
The plugin communicates with Arke only through Arke's documented JSON interface, so it is a separate
work rather than a derivative of Arke (which is AGPL-3.0).
