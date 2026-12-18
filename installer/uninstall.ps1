$ErrorActionPreference = "SilentlyContinue"

$InstallDir = Split-Path -Parent $MyInvocation.MyCommand.Path

# Hentikan aplikasi.
Get-Process DesktopIconManager -ErrorAction SilentlyContinue | Stop-Process -Force

# Hapus shortcut.
$startMenu = [Environment]::GetFolderPath("Programs")
Remove-Item (Join-Path $startMenu "Desktop Icon Manager.lnk") -Force

$desktop = [Environment]::GetFolderPath("Desktop")
Remove-Item (Join-Path $desktop "Desktop Icon Manager.lnk") -Force

# Hapus entri uninstall.
Remove-Item "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\DesktopIconManager" -Recurse -Force

# Hapus folder instalasi (ditunda karena script ini berada di dalamnya).
$cmd = "timeout /t 2 >nul & rmdir /s /q `"$InstallDir`""
Start-Process cmd.exe -ArgumentList "/c $cmd" -WindowStyle Hidden

Write-Host "Desktop Icon Manager telah dihapus." -ForegroundColor Green
