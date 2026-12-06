# Compila Universal Plastic Guitar con el compilador de .NET Framework que ya trae Windows.
# La primera vez descarga la libreria Nefarius.ViGEm.Client (MIT) desde nuget.org y los instaladores
# oficiales de los drivers desde GitHub. Con -Paquete arma ademas el zip y el instalador de un clic.
# Con -Certificado <huella> firma los .exe con un certificado de firma de codigo del almacen del usuario.
param([switch]$Paquete, [string]$Certificado)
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
    $nupkg = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $entrada = $nupkg.Entries | Where-Object FullName -eq 'lib/netstandard2.0/Nefarius.ViGEm.Client.dll'
        if (-not $entrada) { throw 'El paquete no trae la libreria esperada' }
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entrada, $dll)
    } finally { $nupkg.Dispose() }
    Remove-Item $zip
}

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$netstandard = (Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\netstandard" -Recurse -Filter netstandard.dll | Select-Object -First 1).FullName
New-Item -ItemType Directory -Force bin | Out-Null
$fuentes = (Get-ChildItem src\*.cs).FullName
$logos = Get-ChildItem assets\logos\*.png | ForEach-Object { "/resource:$($_.FullName),logo_$($_.BaseName)" }
& $csc /nologo /utf8output /codepage:65001 /optimize+ /target:winexe /platform:x64 `
    /out:bin\UniversalPlasticGuitar.exe /win32icon:assets\icono.ico /resource:assets\logo-lag.png,logo $logos `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    "/r:$netstandard" "/r:$dll" $fuentes
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Copy-Item $dll bin -Force

# Instaladores oficiales: se aceptan solo si su huella SHA-256 es exactamente esta (la misma que revisa la app)
$drivers = @(
    @{ Archivo = 'ViGEmBus_1.22.0_x64_x86_arm64.exe'
       Url = 'https://github.com/nefarius/ViGEmBus/releases/download/v1.22.0/ViGEmBus_1.22.0_x64_x86_arm64.exe'
       Huella = '89220a7865076b342892f98865f3499fb7c4cfd673159e89d352c360fd014c6a' },
    @{ Archivo = 'RB4InstrumentMapperInstaller-x64.exe'
       Url = 'https://github.com/TheNathannator/RB4InstrumentMapper/releases/download/v5.3.0/RB4InstrumentMapperInstaller-x64.exe'
       Huella = 'a3c63041494b765f7dd968da0a813ca9bdae328128854cca9438e1f4bd1769c4' }
)
New-Item -ItemType Directory -Force drivers, bin\drivers | Out-Null
foreach ($d in $drivers) {
    $ruta = Join-Path $PSScriptRoot "drivers\$($d.Archivo)"
    if (-not (Test-Path $ruta)) {
        "Descargando $($d.Archivo)..."
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest $d.Url -OutFile $ruta -UseBasicParsing
    }
    if ((Get-FileHash $ruta -Algorithm SHA256).Hash -ne $d.Huella) { throw "La huella de $($d.Archivo) no coincide: borralo y revisa su origen." }
    Copy-Item $ruta bin\drivers -Force
}
"Listo: bin\UniversalPlasticGuitar.exe"

function Firmar([string]$archivo) {
    if (-not $Certificado) { return }
    $cert = Get-Item "Cert:\CurrentUser\My\$Certificado"
    $r = Set-AuthenticodeSignature -FilePath $archivo -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'
    if ($r.Status -ne 'Valid') { throw "No se pudo firmar $archivo : $($r.StatusMessage)" }
    "Firmado: $archivo"
}
Firmar (Join-Path $PSScriptRoot 'bin\UniversalPlasticGuitar.exe')

if ($Paquete) {
    $version = [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $PSScriptRoot 'bin\UniversalPlasticGuitar.exe')).FileVersion -replace '\.0\.0$'
    $carpeta = Join-Path $PSScriptRoot 'dist\UniversalPlasticGuitar'
    if (Test-Path $carpeta) { Remove-Item $carpeta -Recurse -Force }
    New-Item -ItemType Directory -Force $carpeta, "$carpeta\drivers" | Out-Null
    Copy-Item bin\UniversalPlasticGuitar.exe, bin\Nefarius.ViGEm.Client.dll, LICENSE, AVISOS-TERCEROS.md, LICENCIA-APACHE-2.0.txt $carpeta
    Copy-Item bin\drivers\*.exe "$carpeta\drivers"
    $salida = Join-Path $PSScriptRoot "dist\UniversalPlasticGuitar-$version.zip"
    Compress-Archive "$carpeta\*" $salida -Force
    "Paquete: $salida"

    # instalador de un clic: lleva el mismo zip dentro
    $instalador = Join-Path $PSScriptRoot "dist\UniversalPlasticGuitar-$version-Instalar.exe"
    & $csc /nologo /utf8output /codepage:65001 /optimize+ /target:winexe /platform:x64 "/out:$instalador" `
        /win32icon:assets\icono.ico /resource:assets\logo-lag.png,logo "/resource:$salida,paquete" `
        /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll `
        instalador\Instalador.cs
    if ($LASTEXITCODE -ne 0) { throw 'No compilo el instalador' }
    Firmar $instalador
    "Instalador: $instalador"
}
