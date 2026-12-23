$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$publishDir = Join-Path $root "publish"
$installerDir = Join-Path $root "installer"
$sevenZip = "C:\Program Files\7-Zip\7z.exe"
$sfxStub = "C:\Program Files\7-Zip\7z.sfx"

Write-Host "== Publish self-contained single-file =="
dotnet publish (Join-Path $root "DesktopIconManager.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -o $publishDir

$publishedExe = Join-Path $publishDir "DesktopIconManager.exe"
$appVersion = ((Get-Item $publishedExe).VersionInfo.ProductVersion -replace '\+.*$', '').Trim()

Write-Host "== Salin exe ke folder installer =="
Copy-Item $publishedExe (Join-Path $installerDir "DesktopIconManager.exe") -Force

Write-Host "== Buat ZIP installer =="
$zip = Join-Path $root "DesktopIconManager-Setup.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $installerDir "*") -DestinationPath $zip -Force

Write-Host "== Buat arsip 7z =="
$archive = Join-Path $root "installer.7z"
if (Test-Path $archive) { Remove-Item $archive -Force }
& $sevenZip a -t7z -mx=9 $archive (Join-Path $installerDir "*") | Out-Null

Write-Host "== Buat config SFX =="
$config = Join-Path $root "sfx-config.txt"
$configText = @"
;!@Install@!UTF-8!
Title="Desktop Icon Manager v$appVersion Setup"
BeginPrompt="Instal Desktop Icon Manager v$appVersion sekarang?"
RunProgram="Setup.bat"
;!@InstallEnd@!
"@
[System.IO.File]::WriteAllText($config, $configText, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "== Gabungkan SFX + config + arsip =="
$output = Join-Path $root "DesktopIconManager-Setup.exe"
if (Test-Path $output) { Remove-Item $output -Force }

$sfxBytes = [System.IO.File]::ReadAllBytes($sfxStub)
$configBytes = [System.IO.File]::ReadAllBytes($config)
$archiveBytes = [System.IO.File]::ReadAllBytes($archive)

$fs = [System.IO.File]::Create($output)
$fs.Write($sfxBytes, 0, $sfxBytes.Length)
$fs.Write($configBytes, 0, $configBytes.Length)
$fs.Write($archiveBytes, 0, $archiveBytes.Length)
$fs.Close()

Remove-Item $archive -Force
Remove-Item $config -Force

Write-Host ""
Write-Host "Selesai (v$appVersion):" -ForegroundColor Green
Write-Host "  EXE : $output"
Write-Host "  ZIP : $zip"
