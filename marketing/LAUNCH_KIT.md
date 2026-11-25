# NetSpeedMeter — Launch & Marketing Playbook

Use these ready-to-publish assets to promote **NetSpeedMeter** across communities where Windows PC & laptop users actively look for lightweight taskbar utilities.

---

## Live Links
- **GitHub Repository:** https://github.com/grafigrow/NetSpeedMeter
- **Direct Download Page (GitHub Pages):** https://grafigrow.github.io/NetSpeedMeter/
- **Latest Release (Setup `.exe` + Portable `.zip`):** https://github.com/grafigrow/NetSpeedMeter/releases/latest

---

## 1. Reddit Launch Posts

### r/Windows11 & r/windows
**Title:**
> I built a ~58 KB open-source taskbar Internet Speed Meter for Windows 10 & 11 (since Windows 11 removed taskbar network monitors)

**Body:**
> I missed having a clean, lightweight real-time download/upload speed meter right on the taskbar—and most alternatives were bloated Electron apps or full of ads.
>
> So I built **NetSpeedMeter** in pure C# (.NET Framework 4.x, built into Windows 10/11).
>
> **What it does:**
> - Live Download (cyan) & Upload (amber) speeds snapped cleanly to your taskbar
> - Two layouts: Two-Line Compact or Single-Line Horizontal
> - Per-Monitor High-DPI scaling (looks sharp on 125%/150%/200% laptops)
> - Double-click for Daily Data Usage History + one-click CSV export
> - Midnight summary pop-up + Fullscreen Auto-Hide for gaming/videos
> - Zero telemetry, zero external dependencies, MIT licensed
>
> **Download (Setup .exe or Portable ZIP):** https://grafigrow.github.io/NetSpeedMeter/  
> **Source Code:** https://github.com/grafigrow/NetSpeedMeter
>
> Would love feedback from anyone testing on multi-monitor or laptop setups!

### r/opensource & r/software
**Title:**
> NetSpeedMeter v1.1.0 — A 58 KB open-source Windows 10/11 taskbar speed & daily bandwidth tracker

**Body:**
> Just released **NetSpeedMeter v1.1.0** (MIT License) for Windows 10 & 11.
> - Native WinForms + Win32 P/Invoke (compiles with Windows' built-in `csc.exe`)
> - Taskbar snap + Win+D protection + sleep/wake spike guard
> - Daily bandwidth log stored locally in `%LocalAppData%\NetSpeedMeter` with CSV export
> - Available as a Per-User Windows Installer (`Setup.exe`) or Portable ZIP.
>
> GitHub: https://github.com/grafigrow/NetSpeedMeter

---

## 2. Product Hunt Launch Copy

- **Name:** NetSpeedMeter
- **Tagline (≤60 chars):** `Tiny 58 KB real-time internet speed meter for Windows taskbar`
- **Description:**
  > Windows 11 removed taskbar bandwidth monitors. NetSpeedMeter brings back a crisp, dark-mode Download/Upload speed widget right next to your system tray—with daily usage reports, CSV export, fullscreen auto-hide, and zero bloat. Open source (MIT).
- **Maker First Comment:**
  > Hey Product Hunt! 👋 I built NetSpeedMeter because I wanted to see real-time download/upload speeds and daily data usage on my Windows 11 taskbar without running a 150 MB Electron app. It's ~58 KB, open-source under MIT, supports High-DPI laptops, and requires zero admin rights to install. Try the Setup `.exe` or Portable `.zip` on the site—happy to answer any questions!

---

## 3. X (Twitter) Launch Thread

**Tweet 1:**
> Windows 11 removed taskbar network speed meters.
>
> So I built **NetSpeedMeter** — a free, open-source, 58 KB app that puts live Download & Upload speeds back on your Windows 10/11 taskbar.
>
> • Zero bloat or ads
> • Daily usage history + CSV export
> • Fullscreen game auto-hide
>
> Download (.exe / Portable): https://grafigrow.github.io/NetSpeedMeter/

**Tweet 2:**
> Why ~58 KB?
> It uses Windows' built-in .NET Framework & Win32 APIs directly—no Electron, no Chromium, no background telemetry.
>
> Source code + automated GitHub Actions builds (MIT):
> https://github.com/grafigrow/NetSpeedMeter

---

## 4. LinkedIn Post
> Built and open-sourced **NetSpeedMeter v1.1.0** — a lightweight (~58 KB) Windows 10 & 11 taskbar internet speed monitor and daily bandwidth tracker.
>
> Key engineering details:
> - Native C# / Win32 P/Invoke with Per-Monitor V2 High-DPI scaling for 125%–200% laptops
> - Taskbar Z-order & Explorer-restart resilience
> - Sleep/wake delta guarding + atomic JSON persistence + CSV export
> - Automated Inno Setup installer & CI release pipeline on GitHub Actions
>
> Free download & source code: https://github.com/grafigrow/NetSpeedMeter

---

## 5. 30-Second YouTube Shorts / TikTok / Reels Script
- **0:00–0:04 (Hook):** "Wish Windows 11 still showed your internet speed on the taskbar like this?" *(Zoom into taskbar widget)*
- **0:04–0:14 (Demo):** "This is NetSpeedMeter—it's completely free, open-source, and only 58 kilobytes. Right-click to switch layouts, change opacity, or auto-hide during games."
- **0:14–0:24 (Value):** "Double-click anytime to see exactly how many gigabytes you downloaded today and export to Excel."
- **0:24–0:30 (CTA):** "Link in bio / pinned comment to download the Windows installer or portable zip on GitHub!"

---

## 6. High-Leverage Free Directories (Where Windows Users Discover Tools)
Submit your GitHub & Landing Page link to these high-traffic free software directories:
1. **Microsoft WinGet (`microsoft/winget-pkgs`)** — Validated manifests are already ready in `winget/g/GrafiGrow/NetSpeedMeter/1.1.0/`! Once submitted, anyone can install with `winget install GrafiGrow.NetSpeedMeter`.
   - Fork `https://github.com/microsoft/winget-pkgs`, copy `winget/g/GrafiGrow/NetSpeedMeter/1.1.0/` into `manifests/g/GrafiGrow/NetSpeedMeter/1.1.0/`, and open a Pull Request.
2. **GitHub Social Preview Image** — In your GitHub repo (`Settings → General → Social preview`), upload `assets/social-banner.png` (1280×640) so links shared on Reddit, X, Discord, and LinkedIn show a rich banner card.
3. **AlternativeTo** (`alternativeto.net`) — List as a free open-source alternative to *NetSpeedMonitor* and *TrafficMonitor*.
4. **MajorGeeks / Softpedia / SnapFiles** — Submit the Setup `.exe` + Portable `.zip` release URLs.
5. **Awesome Windows Lists on GitHub** — Open PRs to curated `awesome-windows` lists.
