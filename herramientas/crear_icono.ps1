# Dibuja el icono de Universal Plastic Guitar y lo guarda como assets\icono.ico (varios tamanos)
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
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.InterpolationMode = 'HighQualityBicubic'
    $g.ScaleTransform($lado / 256.0, $lado / 256.0)

    # fondo transparente: solo el logo LAG, con un contorno oscuro para que tambien se vea sobre blanco
    $logo = [System.Drawing.Image]::FromFile("$raiz\assets\logo-lag.png")
    $negro = New-Object System.Drawing.Imaging.ColorMatrix
    $negro.Matrix00 = 0; $negro.Matrix11 = 0; $negro.Matrix22 = 0
    $atributos = New-Object System.Drawing.Imaging.ImageAttributes
    $atributos.SetColorMatrix($negro)

    $conTrastes = $lado -ge 40
    $x = if ($conTrastes) { 28 } else { 6 }
    $y = if ($conTrastes) { 6 } else { 6 }
    $t = if ($conTrastes) { 202 } else { 244 }
    $borde = if ($conTrastes) { 5 } else { 8 }
    foreach ($d in (0..23 | ForEach-Object { $a = $_ * [Math]::PI / 12; , @([Math]::Cos($a), [Math]::Sin($a)) })) {
        $g.TranslateTransform([float]($d[0] * $borde), [float]($d[1] * $borde))
        $g.DrawImage($logo, (New-Object System.Drawing.Rectangle $x, $y, $t, $t), 0, 0, $logo.Width, $logo.Height, [System.Drawing.GraphicsUnit]::Pixel, $atributos)
        $g.TranslateTransform([float](-$d[0] * $borde), [float](-$d[1] * $borde))
    }
    # las letras son huecos del logo: se rellenan de negro para que se lean sobre cualquier fondo
    $g.FillRectangle((New-Object System.Drawing.SolidBrush (Color-Rgb 11 9 10)), [float]($x + $t * 0.06), [float]($y + $t * 0.44), [float]($t * 0.86), [float]($t * 0.39))
    $g.DrawImage($logo, (New-Object System.Drawing.Rectangle $x, $y, $t, $t))

    if ($conTrastes) {
        # los cinco trastes
        $colores = @((Color-Rgb 46 204 85), (Color-Rgb 240 45 52), (Color-Rgb 255 212 36), (Color-Rgb 40 132 255), (Color-Rgb 255 138 20))
        for ($i = 0; $i -lt 5; $i++) {
            $px = 24 + $i * 41
            $puntos = [System.Drawing.PointF[]]@(
                (New-Object System.Drawing.PointF $px, 216), (New-Object System.Drawing.PointF ($px + 32), 216),
                (New-Object System.Drawing.PointF ($px + 42), 248), (New-Object System.Drawing.PointF ($px + 10), 248))
            $pluma = New-Object System.Drawing.Pen (Color-Rgb 11 9 10), 9
            $pluma.LineJoin = 'Round'
            $g.DrawPolygon($pluma, $puntos)
            $g.FillPolygon((New-Object System.Drawing.SolidBrush $colores[$i]), $puntos)
        }
    }
    $logo.Dispose()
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
