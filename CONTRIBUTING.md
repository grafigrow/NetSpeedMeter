# Contributing to NetSpeedMeter

Thank you for your interest in contributing to **NetSpeedMeter**!

## Development Setup
1. Windows 10 or Windows 11 with built-in .NET Framework 4.x (`csc.exe` at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).
2. Clone the repository:
   ```powershell
   git clone https://github.com/grafigrow/NetSpeedMeter.git
   cd NetSpeedMeter
   ```
3. Build & test:
   ```powershell
   .\scripts\build.ps1 -SkipInstaller
   .\scripts\test.ps1
   ```
   (Install Inno Setup 6 via `winget install JRSoftware.InnoSetup` if you also want to build the `.exe` installer.)

## Guidelines
- Keep zero external runtime dependencies — the app must compile cleanly with `csc.exe` and run on stock Windows 10/11.
- Preserve Per-Monitor High-DPI scaling across all forms and custom `OnPaint` graphics.
- Run `.\scripts\test.ps1` before opening a Pull Request.
