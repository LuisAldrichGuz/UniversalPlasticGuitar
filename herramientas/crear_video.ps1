# Genera docs\demo.mp4 y docs\demo-en.mp4 (video corto de enlazar y tocar). Necesita la app compilada y ffmpeg.
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $raiz 'bin\UniversalPlasticGuitar.exe'
if (-not (Test-Path $exe)) { throw 'Primero compila: compilar.ps1' }
if (-not (Get-Command ffmpeg -ErrorAction SilentlyContinue)) { throw 'No encuentro ffmpeg' }

foreach ($v in @(@('es', 'demo.mp4'), @('en', 'demo-en.mp4'))) {
    $idioma = $v[0]; $nombre = $v[1]
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ('upg-video-' + [Guid]::NewGuid().ToString('N'))
    try {
        $p = Start-Process $exe -ArgumentList '--video', "`"$tmp`"", $idioma -PassThru -Wait
        if ($p.ExitCode -ne 0) { throw "La app fallo al generar los cuadros ($($p.ExitCode))" }
        & ffmpeg -hide_banner -loglevel error -y -framerate 30 -i "$tmp\%04d.png" -c:v libx264 -preset slow -crf 23 `
            -pix_fmt yuv420p -movflags +faststart "$raiz\docs\$nombre"
        if ($LASTEXITCODE -ne 0) { throw "ffmpeg fallo con $nombre" }
        "docs\$nombre  " + [math]::Round((Get-Item "$raiz\docs\$nombre").Length / 1KB) + ' KB'
    } finally {
        if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
    }
}
