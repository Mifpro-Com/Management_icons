param(
    [string]$InstallDir = "$env:LOCALAPPDATA\Programs\DesktopIconManager"
)

$ErrorActionPreference = "Stop"

$source = Join-Path $PSScriptRoot "DesktopIconManager.exe"
if (-not (Test-Path $source)) {
    Write-Host "DesktopIconManager.exe tidak ditemukan di folder installer." -ForegroundColor Red
    exit 1
}

# Hentikan instance yang sedang berjalan.
Get-Process DesktopIconManager -ErrorAction SilentlyContinue | Stop-Process -Force

New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
$exe = Join-Path $InstallDir "DesktopIconManager.exe"
Copy-Item $source $exe -Force

$appVersion = ((Get-Item $exe).VersionInfo.ProductVersion -replace '\+.*$', '').Trim()
if ([string]::IsNullOrWhiteSpace($appVersion)) {
    $appVersion = "1.0.0"
}

# Salin uninstaller ke folder instalasi.
$uninstallSource = Join-Path $PSScriptRoot "uninstall.ps1"
if (Test-Path $uninstallSource) {
    Copy-Item $uninstallSource (Join-Path $InstallDir "uninstall.ps1") -Force
}

# Buat shortcut Start Menu dan Desktop.
$ws = New-Object -ComObject WScript.Shell

$startMenu = [Environment]::GetFolderPath("Programs")
$startShortcut = Join-Path $startMenu "Desktop Icon Manager.lnk"
$sc = $ws.CreateShortcut($startShortcut)
$sc.TargetPath = $exe
$sc.WorkingDirectory = $InstallDir
$sc.IconLocation = $exe
$sc.Description = "Desktop Icon Manager"
$sc.Save()

$desktop = [Environment]::GetFolderPath("Desktop")
$desktopShortcut = Join-Path $desktop "Desktop Icon Manager.lnk"
$sc2 = $ws.CreateShortcut($desktopShortcut)
$sc2.TargetPath = $exe
$sc2.WorkingDirectory = $InstallDir
$sc2.IconLocation = $exe
$sc2.Description = "Desktop Icon Manager"
$sc2.Save()

# Daftarkan uninstall di "Apps & features".
$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\DesktopIconManager"
New-Item -Path $uninstallKey -Force | Out-Null
Set-ItemProperty -Path $uninstallKey -Name "DisplayName" -Value "Desktop Icon Manager"
Set-ItemProperty -Path $uninstallKey -Name "DisplayVersion" -Value $appVersion
Set-ItemProperty -Path $uninstallKey -Name "Publisher" -Value "Desktop Icon Manager"
Set-ItemProperty -Path $uninstallKey -Name "DisplayIcon" -Value $exe
Set-ItemProperty -Path $uninstallKey -Name "InstallLocation" -Value $InstallDir
Set-ItemProperty -Path $uninstallKey -Name "UninstallString" -Value "powershell -NoProfile -ExecutionPolicy Bypass -File `"$InstallDir\uninstall.ps1`""
Set-ItemProperty -Path $uninstallKey -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $uninstallKey -Name "NoRepair" -Value 1 -Type DWord

Write-Host ""
Write-Host "Desktop Icon Manager v$appVersion berhasil diinstal." -ForegroundColor Green
Write-Host "Lokasi: $InstallDir"
Write-Host "Shortcut dibuat di Start Menu dan Desktop."
Write-Host ""

# Jalankan aplikasi setelah instalasi.
Start-Process $exe
