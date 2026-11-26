# NetSpeedMeter

![NetSpeedMeter Banner](assets/social-banner.png)

**A lightweight, ultra-clean real-time internet speed monitor & daily bandwidth tracker for Windows 10 and Windows 11.**

[![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?style=flat-square&logo=windows)](https://github.com/grafigrow/NetSpeedMeter/releases)
[![.NET Framework 4.x](https://img.shields.io/badge/.NET%20Framework-4.x%20Built--in-512BD4?style=flat-square)](https://github.com/grafigrow/NetSpeedMeter)
[![License: MIT](https://img.shields.io/badge/License-MIT-34D399?style=flat-square)](LICENSE)
[![Release](https://img.shields.io/github/v/release/grafigrow/NetSpeedMeter?style=flat-square&color=00E5FF)](https://github.com/grafigrow/NetSpeedMeter/releases)
[![Downloads](https://img.shields.io/github/downloads/grafigrow/NetSpeedMeter/total?style=flat-square&color=22c55e&logo=github)](https://github.com/grafigrow/NetSpeedMeter/releases)

> **Zero bloat. Zero dependencies. ~55 KB binary.**  
> NetSpeedMeter sits right on your Windows 10/11 taskbar (or anywhere on screen) showing live Download & Upload speeds, tracking daily data usage, and generating automatic midnight summaries with CSV export.

![NetSpeedMeter Taskbar Preview](assets/taskbar_preview.png)

---

## Why NetSpeedMeter?

Windows 11 removed native taskbar network speed toolbars — and most third-party monitors are bloated Electron apps eating 150+ MB of RAM or cluttered with ads.

**NetSpeedMeter** is built in native C# (.NET Framework 4.x — pre-installed on every Windows 10 & 11 PC and laptop) and uses minimal CPU & memory while giving you everything you actually need:

- **Live Download & Upload Speeds** — Color-coded (`Cyan` download, `Amber` upload) with automatic `B/s`, `KB/s`, `MB/s`, `GB/s` formatting.
- **Taskbar Snap & Always-on-Top** — Automatically snaps cleanly next to the Windows 10/11 system tray and stays visible above the taskbar, even after `Win+D` or Explorer restarts.
- **Per-Monitor High-DPI Crispness** — Scales cleanly on 100%, 125%, 150%, 175%, and 200% laptop displays and multi-monitor setups.
- **Two Layout Styles** — Switch between **Two-Line Stacked (Compact)** and **Single-Line Horizontal** from the right-click menu.
- **Daily Data Usage History & CSV Export** — Double-click the widget (or tray icon) to inspect daily download/upload totals, peak speeds, and export reports to `.csv`.
- **Midnight Daily Summary Pop-up** — Clean dark-mode summary card at 12:00 AM (or next boot if your PC was off).
- **Fullscreen Auto-Hide** — Automatically hides during fullscreen games or movies so it never distracts you.
- **Smart Network Adapter Detection** — Auto-detects active Wi-Fi/Ethernet adapters (ignoring virtual/WSL/Hyper-V noise) or lets you pin a specific adapter (including VPNs).
- **Sleep/Wake Safe** — Guards against false speed spikes when resuming a laptop from sleep or hibernation.
- **Start with Windows & Lock Position** — Toggle anytime via right-click; no admin rights required.

---

## Download & Setup (Windows 10 / 11)

### Option 1: Windows Installer (Recommended)
1. Download **`NetSpeedMeter-v1.1.0-Setup.exe`** from the [Latest Release](https://github.com/grafigrow/NetSpeedMeter/releases/latest).
2. Double-click the installer (no Administrator privileges required).
3. Choose whether to create a Desktop icon and launch automatically with Windows.
4. Done! The speed widget will appear on your taskbar immediately.

> *Note on Windows SmartScreen:* Because NetSpeedMeter is an independent open-source app without a paid EV code-signing certificate, Windows SmartScreen may show *"Windows protected your PC"* on first run. Click **More info → Run anyway**, or verify the SHA-256 hash against `SHA256SUMS.txt` in the release assets (or build from source yourself in 1 second).

### Option 2: Portable ZIP (No Install Required)
1. Download **`NetSpeedMeter-v1.1.0-Portable-win.zip`** from the [Latest Release](https://github.com/grafigrow/NetSpeedMeter/releases/latest).
2. Extract anywhere (e.g. `D:\Tools\NetSpeedMeter` or a USB drive).
3. Run **`NetSpeedMeter.exe`**.

---

## Controls & Tips

| Action | Result |
| :--- | :--- |
| **Drag widget** | Move anywhere or snap back to the taskbar |
| **Right-click widget or tray icon** | Open settings (Layout, Opacity, Adapter, Startup, Auto-Hide, Reset) |
| **Double-click widget or tray icon** | Open **Daily Usage Report & History** |
| **Left-click tray icon** | Quickly show / hide the floating speed meter |
| **`NetSpeedMeter.exe --reset`** | Recover widget position back to the taskbar (also in Start Menu) |

User settings and daily usage logs are stored locally in:
```text
%LocalAppData%\NetSpeedMeter\
├── settings.json
├── current_day.json
└── history.json
```
Zero telemetry. Zero internet requests made by the app itself.

---

## Build From Source (Windows 10 / 11)

No Visual Studio or external SDK needed — NetSpeedMeter compiles with the built-in Windows .NET Framework C# compiler (`csc.exe`):

```powershell
git clone https://github.com/grafigrow/NetSpeedMeter.git
cd NetSpeedMeter
.\scripts\build.ps1
```

To also build the Windows Installer (`.exe`), install [Inno Setup 6](https://jrsoftware.org/isinfo.php):
```powershell
winget install JRSoftware.InnoSetup
.\scripts\build.ps1
```

To run the automated test suite:
```powershell
.\scripts\test.ps1
```

---

## Companion Tool

Want to monitor **CPU %, RAM % & Disk %** right next to your network speeds?  
Check out **[SysMeter](https://github.com/grafigrow/SysMeter)** — built with the same ~58 KB zero-dependency architecture by GrafiGrow.

---

## Contributing

Contributions, bug reports, and feature ideas are welcome! See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

Licensed under the [MIT License](LICENSE).
