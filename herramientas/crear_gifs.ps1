# Genera docs\enlazar.gif, docs\consolas.gif y docs\tocando.gif. Necesita la app compilada y ffmpeg en el PATH.
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $raiz 'bin\UniversalPlasticGuitar.exe'
if (-not (Test-Path $exe)) { throw 'Primero compila: compilar.ps1' }
if (-not (Get-Command ffmpeg -ErrorAction SilentlyContinue)) { throw 'No encuentro ffmpeg' }

$tmp = Join-Path ([IO.Path]::GetTempPath()) ('upg-gifs-' + [Guid]::NewGuid().ToString('N'))
try {
    $p = Start-Process $exe -ArgumentList '--gifs', "`"$tmp`"" -PassThru -Wait
    if ($p.ExitCode -ne 0) { throw "La app fallo al generar los cuadros ($($p.ExitCode))" }
    foreach ($g in @(@('enlazar', 560), @('consolas', 760), @('tocando', 720))) {
        $nombre = $g[0]; $ancho = $g[1]
        $filtro = "scale=${ancho}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=128:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle"
        & ffmpeg -hide_banner -loglevel error -y -framerate 15 -i "$tmp\$nombre\%04d.png" -vf $filtro -loop 0 "$raiz\docs\$nombre.gif"
        if ($LASTEXITCODE -ne 0) { throw "ffmpeg fallo con $nombre" }
        "docs\$nombre.gif  " + [math]::Round((Get-Item "$raiz\docs\$nombre.gif").Length / 1KB) + ' KB'
    }
} finally {
    if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
}
