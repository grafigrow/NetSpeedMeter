# Changelog

All notable changes to **NetSpeedMeter** will be documented in this file.

## [1.1.0] - 2026-11-26
### Added
- Official Windows 10/11 Setup Wizard (`NetSpeedMeter-v1.1.0-Setup.exe`) via Inno Setup 6 (per-user install, no UAC prompt required, Windows Settings Apps & Features uninstaller, Start Menu & Desktop shortcuts, startup task).
- Portable ZIP package (`NetSpeedMeter-v1.1.0-Portable-win.zip`).
- Per-Monitor High-DPI scaling across the widget, Daily History window, and Midnight Summary pop-up (`100%`–`200%+` laptop displays).
- `WM_DPICHANGED` handling for dragging between laptop screens and external monitors.
- `--reset` CLI flag (and Start Menu shortcut) to restore the widget cleanly onto the taskbar.
- **About NetSpeedMeter** dialog with version & GitHub link.
- Automated build (`scripts/build.ps1`), test suite (`scripts/test.ps1`), and GitHub Actions release pipeline.

### Fixed
- Guarded against bogus speed spikes when a laptop resumes from sleep or hibernation.
- Fixed CSV export so today's live usage is always included.
- Added embedded executable icon fallback so standalone portable runs keep the custom tray/window icon even without `app.ico` nearby.
- Atomic UTF-8 JSON writes in `DataManager` to prevent settings/history corruption on sudden power loss.
- Dynamic `FlowLayoutPanel` stat badges in `HistoryForm` so large bandwidth totals never overlap.
- Updated `StartupHelper` to repair broken startup paths automatically if the executable moved.

## [1.0.0] - 2026-11-01
- Initial release with floating taskbar widget, real-time download/upload speed meter, daily bandwidth history, midnight summary pop-up, adapter selector, and fullscreen auto-hide.
