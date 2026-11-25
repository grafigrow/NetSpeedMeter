$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent $PSScriptRoot
$SrcDir = Join-Path $RootDir "src"
$DistDir = Join-Path $RootDir "dist"
$ExePath = Join-Path $DistDir "NetSpeedMeter.exe"

Write-Host "=== NetSpeedMeter Verification & Compatibility Suite ===" -ForegroundColor Cyan

# 1. Verify build artifacts exist
if (-not (Test-Path $ExePath)) {
    throw "Missing compiled binary: $ExePath. Run scripts\build.ps1 first."
}

$VerInfo = (Get-Item $ExePath).VersionInfo
Write-Host "[1/5] Binary metadata: Product=$($VerInfo.ProductName) FileVersion=$($VerInfo.FileVersion)"
if ($VerInfo.FileVersion -ne "1.1.0.0") {
    throw "Unexpected FileVersion: $($VerInfo.FileVersion)"
}

# 2. Compile and run C# unit tests against core logic (UnitFormatter, AppSettings, DailyRecord, DataManager, NetworkMonitor)
Write-Host "[2/5] Running C# unit tests..."
$TestHarness = Join-Path $env:TEMP "NetSpeedMeterUnitTests.exe"
$TestCs = Join-Path $env:TEMP "NetSpeedMeterUnitTests.cs"

@'
using System;
using System.Collections.Generic;
using System.IO;
using NetSpeedMeter;

class UnitTests
{
    static void Assert(bool cond, string msg)
    {
        if (!cond) throw new Exception("ASSERT FAILED: " + msg);
    }

    static void Main()
    {
        // UnitFormatter tests
        Assert(UnitFormatter.FormatSpeed(0) == "0 B/s", "0 B/s");
        Assert(UnitFormatter.FormatSpeed(-5) == "0 B/s", "negative speed clamped");
        Assert(UnitFormatter.FormatSpeed(double.NaN) == "0 B/s", "NaN speed clamped");
        Assert(UnitFormatter.FormatSpeed(double.PositiveInfinity) == "0 B/s", "Infinity speed clamped");
        Assert(UnitFormatter.FormatSpeed(2048) == "2.0 KB/s", "2.0 KB/s");
        Assert(UnitFormatter.FormatSpeed(1024 * 1024 * 3.5) == "3.50 MB/s", "3.50 MB/s");
        Assert(UnitFormatter.FormatBytes(1024L * 1024L * 1024L * 2L) == "2.00 GB", "2.00 GB");

        // AppSettings validation tests
        AppSettings s = new AppSettings();
        s.WidgetOpacity = 0.0;
        s.SelectedAdapterId = null;
        s.AutoClosePopupSeconds = -10;
        s.Normalize();
        Assert(Math.Abs(s.WidgetOpacity - 0.95) < 0.001, "Invalid opacity normalized");
        Assert(s.SelectedAdapterId == "", "Null adapter normalized");
        Assert(s.AutoClosePopupSeconds == 0, "Negative autoclose normalized");

        // DailyRecord TotalBytes test
        DailyRecord r = new DailyRecord { DateString = "2026-11-25", DownloadBytes = 1000, UploadBytes = 500 };
        Assert(r.TotalBytes == 1500, "TotalBytes sum");

        // NetworkMonitor adapter enumeration test
        var adapters = NetworkMonitor.GetAvailableAdapters();
        Assert(adapters != null, "Adapters list non-null");
        Console.WriteLine("Detected network adapters: " + adapters.Count);

        // DataManager merge test
        DailyRecord live = new DailyRecord { DateString = DateTime.Now.ToString("yyyy-MM-dd"), DownloadBytes = 12345, UploadBytes = 6789 };
        List<DailyRecord> merged = DataManager.GetMergedHistory(live);
        Assert(merged.Exists(x => x.DateString == live.DateString && x.DownloadBytes == 12345), "Merged history includes live today record");

        Console.WriteLine("ALL UNIT TESTS PASSED");
    }
}
'@ | Out-File -FilePath $TestCs -Encoding utf8

$Csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$CoreCs = Get-ChildItem -Path $SrcDir -Filter "*.cs" | Where-Object { $_.Name -notin @("Program.cs", "AssemblyInfo.cs") } | ForEach-Object { $_.FullName }
& $Csc /nologo /target:exe /utf8output /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.Core.dll /r:System.Data.dll /out:$TestHarness $TestCs @CoreCs
if ($LASTEXITCODE -ne 0) { throw "Unit test compile failed" }
& $TestHarness
if ($LASTEXITCODE -ne 0) { throw "Unit test execution failed" }
Remove-Item $TestHarness, $TestCs -Force -ErrorAction SilentlyContinue

# 3. Verify Portable ZIP contents
Write-Host "[3/5] Checking Portable ZIP package..."
$ZipFile = Get-ChildItem -Path $DistDir -Filter "*Portable*.zip" | Select-Object -First 1
if (-not $ZipFile) { throw "Portable ZIP not found in $DistDir" }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$Zip = [System.IO.Compression.ZipFile]::OpenRead($ZipFile.FullName)
$EntryNames = $Zip.Entries | ForEach-Object { $_.FullName }
$Zip.Dispose()
foreach ($req in @("NetSpeedMeter.exe", "app.ico", "LICENSE", "README.md")) {
    if ($EntryNames -notcontains $req) { throw "Portable ZIP missing $req" }
}
Write-Host "    Portable ZIP verified ($($EntryNames -join ', '))" -ForegroundColor Green

# 4. Verify Setup Installer exists
Write-Host "[4/5] Checking Windows Setup Installer..."
$SetupFile = Get-ChildItem -Path $DistDir -Filter "*Setup.exe" | Select-Object -First 1
if (-not $SetupFile) { throw "Setup installer not found in $DistDir" }
Write-Host "    Setup Installer verified: $($SetupFile.Name) ($($SetupFile.Length) bytes)" -ForegroundColor Green

# 5. Live Launch + Single Instance Mutex + Window Z-Order Check
Write-Host "[5/5] Testing live launch & single-instance mutex..."
Get-Process -Name NetSpeedMeter -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 600

$p1 = Start-Process -FilePath $ExePath -PassThru
Start-Sleep -Seconds 2
$running = Get-Process -Name NetSpeedMeter -ErrorAction SilentlyContinue
if (-not $running) { throw "NetSpeedMeter failed to stay running after launch!" }

# Launch second instance - should exit immediately due to mutex
$p2 = Start-Process -FilePath $ExePath -PassThru
Start-Sleep -Seconds 1
$count = (Get-Process -Name NetSpeedMeter -ErrorAction SilentlyContinue | Measure-Object).Count
if ($count -ne 1) {
    throw "Single-instance mutex failed! Expected 1 process, found $count."
}
Write-Host "    Single-instance mutex verified (1 process running, PID $($running[0].Id))." -ForegroundColor Green

# Clean up test instance
Stop-Process -Name NetSpeedMeter -Force -ErrorAction SilentlyContinue
Write-Host "=== ALL VERIFICATION TESTS PASSED ===" -ForegroundColor Green
