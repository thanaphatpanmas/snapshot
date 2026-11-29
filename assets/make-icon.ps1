# Regenerates assets\Snapshot.ico (the exe and installer icon) with the same corner-bracket design as the tray icon.
# Run once after changing the design; the .ico is committed so normal builds don't need this script.
Add-Type -AssemblyName System.Drawing

$sizes = 16, 20, 24, 32, 40, 48, 64, 256
$images = foreach ($size in $sizes) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = 'AntiAlias'
    $graphics.Clear([System.Drawing.Color]::Transparent)

    # Rounded dark tile so the icon reads on both light and dark taskbars.
    $radius = [Math]::Max(2, $size * 0.18)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, 2 * $radius, 2 * $radius, 180, 90)
    $path.AddArc($size - 2 * $radius - 1, 0, 2 * $radius, 2 * $radius, 270, 90)
    $path.AddArc($size - 2 * $radius - 1, $size - 2 * $radius - 1, 2 * $radius, 2 * $radius, 0, 90)
    $path.AddArc(0, $size - 2 * $radius - 1, 2 * $radius, 2 * $radius, 90, 90)
    $path.CloseFigure()
    $background = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(48, 48, 48))
    $graphics.FillPath($background, $path)

    $inset = $size * 0.2
    $arm = $size * 0.25
    $far = $size - $inset
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ([Math]::Max(1.5, $size / 11))
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
    $p = { param($x, $y) New-Object System.Drawing.PointF $x, $y }
    $graphics.DrawLines($pen, [System.Drawing.PointF[]]@((& $p $inset ($inset + $arm)), (& $p $inset $inset), (& $p ($inset + $arm) $inset)))
    $graphics.DrawLines($pen, [System.Drawing.PointF[]]@((& $p ($far - $arm) $inset), (& $p $far $inset), (& $p $far ($inset + $arm))))
    $graphics.DrawLines($pen, [System.Drawing.PointF[]]@((& $p $inset ($far - $arm)), (& $p $inset $far), (& $p ($inset + $arm) $far)))
    $graphics.DrawLines($pen, [System.Drawing.PointF[]]@((& $p ($far - $arm) $far), (& $p $far $far), (& $p $far ($far - $arm))))

    $graphics.Dispose()
    $stream = New-Object System.IO.MemoryStream
    if ($size -ge 256) {
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    } else {
        # Small sizes as 32-bit DIBs: every reader (including System.Drawing.Icon) understands them.
        $dib = New-Object System.IO.BinaryWriter $stream
        $maskStride = [int]([Math]::Ceiling($size / 32.0) * 4)
        $dib.Write([UInt32]40); $dib.Write([Int32]$size); $dib.Write([Int32]($size * 2))
        $dib.Write([UInt16]1); $dib.Write([UInt16]32); $dib.Write([UInt32]0)
        $dib.Write([UInt32]($size * $size * 4 + $maskStride * $size))
        $dib.Write([Int32]0); $dib.Write([Int32]0); $dib.Write([UInt32]0); $dib.Write([UInt32]0)
        for ($y = $size - 1; $y -ge 0; $y--) {
            for ($x = 0; $x -lt $size; $x++) {
                $c = $bitmap.GetPixel($x, $y)
                $dib.Write([byte]$c.B); $dib.Write([byte]$c.G); $dib.Write([byte]$c.R); $dib.Write([byte]$c.A)
            }
        }
        $dib.Write((New-Object byte[] ($maskStride * $size)))
        $dib.Flush()
    }
    $bitmap.Dispose()
    , $stream.ToArray()
}

# ICO container: header, one directory entry per size, then the image bytes (PNG for 256 px, DIB otherwise).
$output = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter $output
$writer.Write([UInt16]0); $writer.Write([UInt16]1); $writer.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dimension = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
    $writer.Write([byte]0); $writer.Write([byte]0)
    $writer.Write([UInt16]1); $writer.Write([UInt16]32)
    $writer.Write([UInt32]$images[$i].Length); $writer.Write([UInt32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write($image) }
$writer.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'Snapshot.ico'), $output.ToArray())
Write-Host "Wrote $(Join-Path $PSScriptRoot 'Snapshot.ico')"
