param([string]$Origem, [string]$Destino, [string]$Previa)
Add-Type -AssemblyName System.Drawing
$bytes = [IO.File]::ReadAllBytes($Origem)
$n = [BitConverter]::ToUInt16($bytes, 4)
$frames = @()
for ($i = 0; $i -lt $n; $i++) {
    $o = 6 + 16 * $i
    $len = [BitConverter]::ToUInt32($bytes, $o + 8); $off = [BitConverter]::ToUInt32($bytes, $o + 12)
    $ms = New-Object IO.MemoryStream(, $bytes[$off..($off + $len - 1)])
    $bmp = New-Object System.Drawing.Bitmap($ms)
    $lado = $bmp.Width
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
    $ambar = [System.Drawing.Color]::FromArgb(255, 176, 32)
    $contorno = [System.Drawing.Color]::FromArgb(14, 18, 40)
    $k = $lado / 256.0
    if ($lado -ge 48) {
        # Selo "DEV" no canto inferior direito
        $w = 150 * $k; $h = 66 * $k; $x = $lado - $w - 4 * $k; $y = $lado - $h - 4 * $k; $r = $h / 2
        $p = New-Object System.Drawing.Drawing2D.GraphicsPath
        $p.AddArc($x, $y, $h, $h, 90, 180); $p.AddArc($x + $w - $h, $y, $h, $h, 270, 180); $p.CloseFigure()
        $g.FillPath((New-Object System.Drawing.SolidBrush($ambar)), $p)
        $g.DrawPath((New-Object System.Drawing.Pen($contorno, [Math]::Max(1.5, 7 * $k))), $p)
        $fonte = New-Object System.Drawing.Font('Segoe UI Black', [single](40 * $k), [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
        $fmt = New-Object System.Drawing.StringFormat; $fmt.Alignment = 'Center'; $fmt.LineAlignment = 'Center'
        $g.DrawString('DEV', $fonte, (New-Object System.Drawing.SolidBrush($contorno)), (New-Object System.Drawing.RectangleF($x, ($y + 2 * $k), $w, $h)), $fmt)
    } else {
        # Pequeno demais para texto: ponto âmbar no canto
        $d = [Math]::Round($lado * 0.46); $x = $lado - $d; $y = $lado - $d
        $g.FillEllipse((New-Object System.Drawing.SolidBrush($contorno)), $x, $y, $d, $d)
        $b = [Math]::Max(1, [Math]::Round($lado / 16))
        $g.FillEllipse((New-Object System.Drawing.SolidBrush($ambar)), $x + $b, $y + $b, $d - 2 * $b, $d - 2 * $b)
    }
    $g.Dispose()
    $out = New-Object IO.MemoryStream
    $bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
    if ($lado -eq 256 -and $Previa) { $bmp.Save($Previa, [System.Drawing.Imaging.ImageFormat]::Png) }
    $frames += , @{ Lado = $lado; Png = $out.ToArray() }
}
# Monta o .ico com os mesmos tamanhos, cada um em PNG
$ico = New-Object IO.MemoryStream
$wr = New-Object IO.BinaryWriter($ico)
$wr.Write([UInt16]0); $wr.Write([UInt16]1); $wr.Write([UInt16]$frames.Count)
$pos = 6 + 16 * $frames.Count
foreach ($f in $frames) {
    $l = if ($f.Lado -ge 256) { 0 } else { $f.Lado }
    $wr.Write([byte]$l); $wr.Write([byte]$l); $wr.Write([byte]0); $wr.Write([byte]0)
    $wr.Write([UInt16]1); $wr.Write([UInt16]32); $wr.Write([UInt32]$f.Png.Length); $wr.Write([UInt32]$pos)
    $pos += $f.Png.Length
}
foreach ($f in $frames) { $wr.Write($f.Png) }
$wr.Flush()
[IO.File]::WriteAllBytes($Destino, $ico.ToArray())
