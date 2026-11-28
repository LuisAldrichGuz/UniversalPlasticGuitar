# Compila WiiGuitar LAGG con el compilador de .NET Framework que ya trae Windows.
# La primera vez descarga la libreria Nefarius.ViGEm.Client (MIT) desde nuget.org.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
Set-Location $PSScriptRoot

$version = '1.21.256'
$dll = Join-Path $PSScriptRoot 'lib\Nefarius.ViGEm.Client.dll'
if (-not (Test-Path $dll)) {
    "Descargando Nefarius.ViGEm.Client $version de nuget.org..."
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    New-Item -ItemType Directory -Force lib | Out-Null
    $zip = Join-Path $PSScriptRoot 'lib\vigem.zip'
    Invoke-WebRequest "https://www.nuget.org/api/v2/package/Nefarius.ViGEm.Client/$version" -OutFile $zip -UseBasicParsing
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $paquete = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $entrada = $paquete.Entries | Where-Object FullName -eq 'lib/netstandard2.0/Nefarius.ViGEm.Client.dll'
        if (-not $entrada) { throw 'El paquete no trae la libreria esperada' }
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entrada, $dll)
    } finally { $paquete.Dispose() }
    Remove-Item $zip
}

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$netstandard = (Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\netstandard" -Recurse -Filter netstandard.dll | Select-Object -First 1).FullName
New-Item -ItemType Directory -Force bin | Out-Null
$fuentes = (Get-ChildItem src\*.cs).FullName
& $csc /nologo /utf8output /codepage:65001 /optimize+ /target:winexe /platform:x64 `
    /out:bin\WiiGuitarLAGG.exe /win32icon:assets\icono.ico /resource:assets\logo-lag.png,logo `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    "/r:$netstandard" "/r:$dll" $fuentes
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Copy-Item $dll bin -Force
"Listo: bin\WiiGuitarLAGG.exe"
