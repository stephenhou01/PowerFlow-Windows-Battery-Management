<p align="center"><img src="assets/powerflow.png" width="72" alt="PowerFlow"></p>

<h1 align="center">PowerFlow for Windows 1.8</h1>

Press **F10** in the panel for CPU time shares, GPU engine use and battery draw. Compare equal periods with an app running and closed. You control the app. Repeat in reverse order to check consistency. Results stay on this PC. F8 opens sleep logs and F9 opens tasks with a Chinese starter list.

[PowerFlow 1.8.0 · Setup](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow-Setup.exe) · [SHA-256](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/SHA256SUMS.txt)

<p align="center"><strong>Windows battery management and charging power in the system tray</strong></p>
<p align="center">
<a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow.exe"><strong>Download EXE</strong></a> · <a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow-Portable.zip">Portable ZIP</a> · <a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/releases/latest">Release notes</a>
</p>
<p align="center">
<a href="README.md">简体中文</a> · English · <a href="README.fr.md">Français</a> · <a href="README.es.md">Español</a> · <a href="README.ja.md">日本語</a>
</p>

PowerFlow is an offline Windows battery monitor for laptops. See how many watts reach your battery, check its health and cycle count, and estimate how much charge you can gain in 10 minutes. Click the tray icon to compare charging speed over time or check for battery drain while plugged in.

<p align="center">
<img src="assets/en.png" width="43%" alt="Battery charging monitor in light mode with an adjustable percentage and charging power graph">
<img src="assets/en-dark.png" width="43%" alt="Dark mode time-based battery charging calculator">
</p>
<p align="center"><sub>Illustrations use labeled sample data. PowerFlow reads local battery sensors at runtime.</sub></p>

## Get started

1. Download and run PowerFlow.exe. Look for a number in the system tray, including the hidden icons menu.
2. Hover for watts and time to full. Click to see the battery panel. Right-click for the floating widget, notifications, themes or exit.
3. Under **Charge time**, select **Gain** to estimate how long it takes to add 1–100 percentage points, or **Time** to estimate the gain in 1–180 minutes. Drag the slider or use the arrow keys.

Press **F4** and choose **Language**, or right-click the tray icon. PowerFlow follows the Windows display language by default and falls back to English for other languages. Manual choices take effect immediately and persist across restarts.

The slider uses the recent charging rate. A separate forecast can learn how this battery slows down near full charge. The app compares full-charge capacity with design capacity for battery health and shows cycle count and temperature when the driver supplies them.

## How to check charging power on Windows

The main panel shows the battery’s net charge or discharge rate in watts (W). The charger’s rated wattage, the USB-C Power Delivery contract and actual laptop input power can all differ. The **Power flow** panel can use a supported input meter or a reading you enter from an external USB-C meter to estimate laptop consumption including conversion losses. Battery power alone cannot establish charger output.

## Battery health, capacity loss and app activity

Press F6 to see battery capacity, health and cycle changes. F7 shows whole-device discharge grouped by foreground app and a separate CPU activity ranking. Neither measures individual app energy directly. App tracking is enabled by default when running on battery and can be paused or cleared. Only daily app names and aggregates are saved locally. The database is unencrypted.

## Compatibility and privacy

- Windows 10 or 11, .NET Framework 4.8 and a supported laptop battery driver. The x86 release was tested on Windows 10 x64. Some sensors depend on the manufacturer.
- No account, network connection or extra driver is required. The release is unsigned. SHA-256 checksums are included in the release.
- PowerFlow retains daily capacity records, 30 days of per-application summaries and 90 days of power samples under `%LOCALAPPDATA%\PowerFlow`. Extract the portable ZIP into a writable directory and keep `portable.txt` to store data in the adjacent `Data` folder.
- Startup and notifications are opt-in. Choosing an estimate target does not change firmware charging limits.

## Build and test

Run these commands in Windows PowerShell 5.1 at the repository root. The scripts use the .NET Framework compiler and Windows SQLite. No NuGet restore is required.

```powershell
.\build.ps1
.\tests\Run.ps1
.\package.ps1
```

The executable goes into `bin`, and packages go into `dist`. See the [developer guide in Chinese](docs/development.zh-CN.md) for details. For [compatibility reports](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/issues), include the Windows version, laptop family and missing fields. Please omit device identifiers and personal history.
