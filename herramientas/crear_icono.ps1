# Dibuja el icono de WiiGuitar LAGG y lo guarda como assets\icono.ico (varios tamanos)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$raiz = Split-Path $PSScriptRoot -Parent

function Color-Rgb($r, $g, $b, $a = 255) { [System.Drawing.Color]::FromArgb($a, $r, $g, $b) }

function New-Redondo([float]$x, [float]$y, [float]$w, [float]$h, [float]$radio) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $radio * 2
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); return , $p
}

function New-Dibujo([int]$lado) {
    $bmp = New-Object System.Drawing.Bitmap $lado, $lado
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($lado / 256.0, $lado / 256.0)

    # fondo
    $fondo = New-Redondo 4 4 248 248 56
    $rect = New-Object System.Drawing.RectangleF 0, 0, 256, 256
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, (Color-Rgb 44 34 62), (Color-Rgb 10 10 16), 60.0
    $g.FillPath($grad, $fondo)

    # guitarra en diagonal: se dibuja vertical y se gira
    $g.TranslateTransform(128, 128); $g.RotateTransform(45); $g.TranslateTransform(-128, -128)

    # clavijero y mastil
    $g.FillPath((New-Object System.Drawing.SolidBrush (Color-Rgb 236 224 196)), (New-Redondo 103 4 50 42 14))
    $g.FillRectangle((New-Object System.Drawing.SolidBrush (Color-Rgb 112 66 38)), 110, 38, 36, 110)

    # cuerpo
    $cuerpo = New-Object System.Drawing.Drawing2D.GraphicsPath
    $puntos = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF 112, 128), (New-Object System.Drawing.PointF 76, 120),
        (New-Object System.Drawing.PointF 62, 148), (New-Object System.Drawing.PointF 78, 168),
        (New-Object System.Drawing.PointF 54, 202), (New-Object System.Drawing.PointF 74, 240),
        (New-Object System.Drawing.PointF 128, 252), (New-Object System.Drawing.PointF 182, 240),
        (New-Object System.Drawing.PointF 202, 202), (New-Object System.Drawing.PointF 178, 168),
        (New-Object System.Drawing.PointF 188, 140), (New-Object System.Drawing.PointF 160, 132),
        (New-Object System.Drawing.PointF 144, 140))
    $cuerpo.AddClosedCurve($puntos, 0.5)
    $g.FillPath((New-Object System.Drawing.SolidBrush (Color-Rgb 232 48 66)), $cuerpo)
    $g.DrawPath((New-Object System.Drawing.Pen (Color-Rgb 244 234 210), 7), $cuerpo)

    # trastes de colores
    $colores = @((Color-Rgb 46 204 85), (Color-Rgb 240 52 52), (Color-Rgb 255 212 36), (Color-Rgb 40 132 255), (Color-Rgb 255 138 20))
    for ($i = 0; $i -lt 5; $i++) {
        $g.FillPath((New-Object System.Drawing.SolidBrush $colores[$i]), (New-Redondo 108 (48 + $i * 20) 40 15 6))
    }

    # barra de rasgueo y puente
    $g.FillPath((New-Object System.Drawing.SolidBrush (Color-Rgb 20 20 26)), (New-Redondo 96 176 64 26 11))
    $g.FillPath((New-Object System.Drawing.SolidBrush (Color-Rgb 232 234 242)), (New-Redondo 104 183 48 12 5))
    $g.FillPath((New-Object System.Drawing.SolidBrush (Color-Rgb 232 234 242)), (New-Redondo 108 218 40 11 4))
    $g.Dispose()
    return , $bmp
}

$tamanos = 16, 20, 24, 32, 40, 48, 64, 128, 256
$imagenes = foreach ($t in $tamanos) {
    $b = New-Dibujo $t
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    if ($t -eq 256) { $b.Save("$raiz\docs\icono.png", [System.Drawing.Imaging.ImageFormat]::Png) }
    $b.Dispose()
    , $ms.ToArray()
}

# formato ICO: cabecera, directorio y las imagenes PNG
$salida = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $salida
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$tamanos.Count)
$posicion = 6 + 16 * $tamanos.Count
for ($i = 0; $i -lt $tamanos.Count; $i++) {
    $lado = if ($tamanos[$i] -ge 256) { 0 } else { $tamanos[$i] }
    $w.Write([byte]$lado); $w.Write([byte]$lado); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$imagenes[$i].Length); $w.Write([uint32]$posicion)
    $posicion += $imagenes[$i].Length
}
foreach ($img in $imagenes) { $w.Write([byte[]]$img) }
$w.Flush()
[System.IO.File]::WriteAllBytes("$raiz\assets\icono.ico", $salida.ToArray())
"Icono creado: assets\icono.ico"
