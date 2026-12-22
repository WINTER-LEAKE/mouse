# WINTER Mouse

Setup that installs the exact mouse-cursor setup WINTER uses on Windows: the
**Night Diamond White** animated cursor pack, every cursor role mapped, plus the
same pointer settings. Installed per user, no admin, and kept after reboot.

## What the setup does

- Copies the 6 animated cursors into `%LOCALAPPDATA%\WINTER\Mouse\cursors\`.
- Writes all 17 cursor roles under `HKCU\Control Panel\Cursors` and registers the
  `Night Diamond White` scheme in `HKCU\Control Panel\Cursors\Schemes`.
- Applies the pack immediately with `SystemParametersInfo(SPI_SETCURSORS)`.
- Optionally applies the pointer settings WINTER uses: pointer speed `20` (fastest),
  Enhance pointer precision on (thresholds `6`/`10`, standard curves), mouse trails
  off, primary button. Can be skipped in the GUI or with `/no-pointer`.
- Saves a backup of the pre-install `HKCU\Control Panel\Cursors` and
  `HKCU\Control Panel\Mouse` keys the first time it runs, so uninstall puts the
  previous cursor and pointer settings back exactly.
- Adds **WINTER Mouse - Night Diamond White** to Windows "Installed apps" with a
  working uninstaller.

Everything it writes is per-user (`HKCU` + `%LOCALAPPDATA%`), so nothing needs
admin rights and the cursor stays applied after sign-out and reboot: Windows loads
the pointer paths directly from the registry and the files live in a permanent
per-user folder, not in Temp or Downloads.

### Cursor roles

| Role | File | Role | File |
| --- | --- | --- | --- |
| Arrow | `normal glow 1.ani` | IBeam | `normal glow 1.ani` |
| Help | `help.ani` | NWPen | `crosshair.ani` |
| AppStarting | `working in bg.ani` | No | `crosshair.ani` |
| Wait | `busy.ani` | Hand | `crosshair.ani` |
| Crosshair | `crosshair.ani` | Pin | `crosshair.ani` |
| SizeNS | `crosshair.ani` | Person | `crosshair.ani` |
| SizeWE | `crosshair.ani` | SizeAll | `move.ani` |
| SizeNWSE | `move.ani` | SizeNESW | `move.ani` |
| UpArrow | `move.ani` | | |

## Usage

Download `WINTER-Mouse-Setup.exe` from the release and run it:

- `INSTALL` — installs the cursor pack and (by default) the pointer settings.
- `UNINSTALL` (runs from the installed copy or `WINTER-Mouse-Setup.exe /uninstall`) —
  restores the backup and removes the installed files and uninstall entry.

Command-line flags for silent setups:

```
WINTER-Mouse-Setup.exe /silent              install cursors + pointer settings
WINTER-Mouse-Setup.exe /silent /no-pointer  install cursors only
WINTER-Mouse-Setup.exe /uninstall /silent   uninstall and restore backup
```

Exit code `0` means success, `1` means failure.

## Build

Needs only the C# compiler that ships with .NET Framework 4.x on Windows 10/11:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Output: `dist\WINTER-Mouse-Setup.exe` and `dist\WINTER-Mouse-Setup.exe.sha256.txt`.
The cursor files are embedded as managed resources and the icon becomes the EXE
icon. There are no NuGet packages or other dependencies.

## Files

- `src/MouseSetup.cs` — installer, GUI, registry, backup/restore, uninstaller
- `build.ps1` — single-command build (csc + embedded resources)
- `cursors/` — the 6 animated cursors (Night Diamond White, public domain art)
- `assets/mouse.ico` — application icon
- `LICENSE` — MIT for WINTER's code
- `CREDITS.md` — cursor art attribution

## Uninstall

Settings -> Apps -> Installed apps -> **WINTER Mouse - Night Diamond White** ->
Uninstall. Or run the installed `WINTER-Mouse-Setup.exe /uninstall`.
The original cursor and pointer settings come back from the backup in
`%LOCALAPPDATA%\WINTER\Mouse\backup\`.

## Credits

Night Diamond v3.0 — Amethyst Purple cursor set by **10240rtm** (rw-designer),
released to the public domain. The white recolor is part of the WINTER setup.
See `CREDITS.md`.
