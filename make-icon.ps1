Add-Type -AssemblyName System.Drawing

function New-IconBitmap([int]$size) {
  $bmp = New-Object System.Drawing.Bitmap($size, $size)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.Clear([System.Drawing.Color]::Transparent)

  $scale = $size / 256.0
  $pad = [int](8 * $scale)
  $r = [int](40 * $scale)
  $bg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 30, 30, 40))
  $path = New-Object System.Drawing.Drawing2D.GraphicsPath
  $path.AddArc($pad, $pad, $r, $r, 180, 90)
  $path.AddArc($size - $pad - $r, $pad, $r, $r, 270, 90)
  $path.AddArc($size - $pad - $r, $size - $pad - $r, $r, $r, 0, 90)
  $path.AddArc($pad, $size - $pad - $r, $r, $r, 90, 90)
  $path.CloseFigure()
  $g.FillPath($bg, $path)

  $colors = @(
    [System.Drawing.Color]::FromArgb(255, 66, 133, 244),
    [System.Drawing.Color]::FromArgb(255, 52, 168, 83),
    [System.Drawing.Color]::FromArgb(255, 251, 188, 5),
    [System.Drawing.Color]::FromArgb(255, 234, 67, 53)
  )
  $cell = [int](84 * $scale)
  $gap = [int](16 * $scale)
  $startX = [int](32 * $scale)
  $startY = [int](32 * $scale)
  for ($i = 0; $i -lt 4; $i++) {
    $col = $i % 2
    $row = [math]::Floor($i / 2)
    $x = $startX + $col * ($cell + $gap)
    $y = $startY + $row * ($cell + $gap)
    $brush = New-Object System.Drawing.SolidBrush($colors[$i])
    $g.FillRectangle($brush, $x, $y, $cell, $cell)
    $brush.Dispose()
  }
  $g.Dispose()
  return $bmp
}

$sizes = @(16, 32, 48, 64, 128, 256)
$pngs = @()
foreach ($s in $sizes) {
  $bmp = New-IconBitmap $s
  $ms = New-Object System.IO.MemoryStream
  $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
  $pngs += , $ms.ToArray()
  $ms.Dispose()
  $bmp.Dispose()
}

$icoPath = Join-Path $PSScriptRoot "app.ico"
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
  $s = $sizes[$i]
  $w = if ($s -ge 256) { 0 } else { $s }
  $h = if ($s -ge 256) { 0 } else { $s }
  $bw.Write([Byte]$w)
  $bw.Write([Byte]$h)
  $bw.Write([Byte]0)
  $bw.Write([Byte]0)
  $bw.Write([UInt16]1)
  $bw.Write([UInt16]32)
  $bw.Write([UInt32]$pngs[$i].Length)
  $bw.Write([UInt32]$offset)
  $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Close()
$fs.Close()
Write-Output ("Created " + $icoPath)
