$ErrorActionPreference = "Stop"

# Rust/cargo puede no estar en el PATH del usuario aunque esté instalado.
$cargoBin = Join-Path $env:USERPROFILE ".cargo\bin"
if ((Test-Path $cargoBin) -and ($env:PATH -notlike "*$cargoBin*")) {
    $env:PATH = "$cargoBin;$env:PATH"
}

$studioRoot = (Get-Item $PSScriptRoot).Parent.FullName
$repoRoot = (Get-Item $studioRoot).Parent.FullName
Set-Location $repoRoot

$distDir = Join-Path $repoRoot "dist"
New-Item -ItemType Directory -Force -Path $distDir | Out-Null

$csprojPath = Join-Path $studioRoot "src\VexaDeck.Server\VexaDeck.Server.csproj"
$legacyPwa = Join-Path $repoRoot "VexaDeck\legacy-pwa"

# La versión sale del csproj para que el zip, el instalador y el panel no se desincronicen.
$versionMatch = Select-String -Path $csprojPath -Pattern '<Version>([^<]+)</Version>'
if (-not $versionMatch) { throw "No se pudo leer <Version> del csproj." }
$appVersion = $versionMatch.Matches[0].Groups[1].Value

# dist/ solo conserva los binarios de la versión actual: los instaladores y
# zips viejos confunden al publicar y no deben subirse al release.
Get-ChildItem -Path $distDir -File | Where-Object {
    $_.Name -match '^(NexoDeck|OpenDeck)-' -or
    (($_.Name -match '^VexaDeck-' -and $_.Extension -in '.exe', '.zip', '.apk') -or
    $_.Name -eq 'SHA256SUMS.txt')
} | Remove-Item -Force

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host " Vexa Build & Package Script" -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Cyan

# 1. Build Web PWA Frontend (congelada en VexaDeck/legacy-pwa)
Write-Host "`n1. Building Web PWA Client (Vite)..." -ForegroundColor Yellow
# Vite usa emptyOutDir=false para no borrar admin.html; limpiamos los bundles
# viejos a mano para no empaquetar dos versiones de la PWA.
$assetsDir = Join-Path $studioRoot "src\VexaDeck.Server\wwwroot\assets"
if (Test-Path $assetsDir) { Remove-Item -Recurse -Force $assetsDir }
npm --prefix $legacyPwa run build
if ($LASTEXITCODE -ne 0) { throw "Web build failed." }

# El APK embebe web/dist-native dentro del WebView; se rebuild acá para que el
# instalador y la app Android no queden con bundles de versiones distintas.
npm --prefix $legacyPwa run build:native
if ($LASTEXITCODE -ne 0) { throw "Native web build failed." }

# Vexa Studio (React + Vite) se sirve desde wwwroot\studio. Se compila
# antes del publish para que el instalador y el portable lo incluyan.
Write-Host "`n1b. Building Vexa Studio..." -ForegroundColor Yellow
Push-Location (Join-Path $studioRoot "studio-web")
try {
    if (-not (Test-Path "node_modules")) { npm ci; if ($LASTEXITCODE -ne 0) { throw "Studio npm ci failed." } }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw "Studio build failed." }
} finally { Pop-Location }

# 2. Publish .NET Desktop Server
Write-Host "`n2. Publishing .NET Server (Release win-x64, self-contained)..." -ForegroundColor Yellow
dotnet publish $csprojPath -c Release -r win-x64 --self-contained true
if ($LASTEXITCODE -ne 0) { throw "Dotnet publish failed." }

$publishDir = Join-Path $studioRoot "src\VexaDeck.Server\bin\Release\net10.0-windows10.0.19041.0\win-x64\publish"

# 2b. Publish VexaDesk (componente opcional del instalador). VexaDesk es Tauri v2
# (carpeta VexaDesk/, basada en Bloom). El instalador toma el ejecutable de
# VexaDesk\bin\publish; se copia el binario Release de Tauri y se renombra.
Write-Host "`n2b. Publishing VexaDesk (Tauri release)..." -ForegroundColor Yellow
$deskRelease = Join-Path $repoRoot "VexaDesk\src-tauri\target\release\vexadesk.exe"
# Se recompila siempre VexaDesk: antes se reutilizaba un exe viejo y el
# instalador publicaba la interfaz anterior (por ejemplo, textos viejos).
Push-Location (Join-Path $repoRoot "VexaDesk")
try {
    if (-not (Get-Command bun -ErrorAction SilentlyContinue)) { throw "Bun no está instalado; no se puede compilar VexaDesk." }
    if (-not (Test-Path "node_modules")) {
        bun install --frozen-lockfile
        if ($LASTEXITCODE -ne 0) { throw "VexaDesk bun install failed." }
    }
    & bun x tauri build --no-bundle
    if ($LASTEXITCODE -ne 0) { throw "VexaDesk tauri build failed." }
} finally { Pop-Location }
if (Test-Path $deskRelease) {
    $deskPublish = Join-Path $repoRoot "VexaDesk\bin\publish"
    New-Item -ItemType Directory -Force -Path $deskPublish | Out-Null
    Copy-Item $deskRelease (Join-Path $deskPublish "VexaDesk.exe") -Force
    Copy-Item $deskRelease (Join-Path $distDir "VexaDesk.exe") -Force
} else {
    Write-Host "  Aviso: no se encontró VexaDesk.exe; el instalador se genera sin el componente opcional." -ForegroundColor DarkYellow
}

# El ejecutable visible pasó a llamarse VexaStudio.exe: borrar restos de builds
# viejos (VexaDeck.*) para que el portable y el instalador no lleven los dos.
Get-ChildItem -Path $publishDir -File -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -match '^VexaDeck\.(exe|dll|pdb|deps\.json|runtimeconfig(\..+)?\.json)$' } |
    Remove-Item -Force

# 3. Create Portable Zip
Write-Host "`n3. Creating Portable Package..." -ForegroundColor Yellow
$portableDir = Join-Path $repoRoot "dist\VexaDeck-portable"
if (Test-Path $portableDir) { Remove-Item -Recurse -Force $portableDir }
New-Item -ItemType Directory -Force -Path $portableDir | Out-Null

Copy-Item -Path "$publishDir\*" -Destination $portableDir -Recurse
# VexaDesk (Tauri) tambien va en la version portable (F2).
$deskPortable = Join-Path $repoRoot "VexaDesk\bin\publish\VexaDesk.exe"
if (Test-Path $deskPortable) { Copy-Item $deskPortable (Join-Path $portableDir "VexaDesk.exe") -Force }
New-Item -ItemType File -Force -Path (Join-Path $portableDir "portable.flag") | Out-Null

$portableZip = Join-Path $distDir "VexaDeck-$appVersion-portable.zip"
if (Test-Path $portableZip) { Remove-Item -Force $portableZip }
Compress-Archive -Path "$portableDir\*" -DestinationPath $portableZip -CompressionLevel Optimal
Remove-Item -Recurse -Force $portableDir
# Stable name for the landing page: one URL that always points to the latest build.
Copy-Item -Path $portableZip -Destination (Join-Path $distDir "VexaDeck-Portable.zip") -Force
Write-Host "  -> Portable ZIP created: $portableZip" -ForegroundColor Green

# 4. Compile Installer with Inno Setup
Write-Host "`n4. Compiling Installer with Inno Setup..." -ForegroundColor Yellow

$isccCandidates = @(
    "iscc",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
)

$isccPath = $null
foreach ($candidate in $isccCandidates) {
    if (Get-Command $candidate -ErrorAction SilentlyContinue) {
        $isccPath = $candidate
        break
    }
    if (Test-Path $candidate) {
        $isccPath = $candidate
        break
    }
}

if ($isccPath) {
    Write-Host "  -> Found Inno Setup Compiler at: $isccPath"
    $issFile = Join-Path $studioRoot "installer\Vexa.iss"
    & $isccPath "/DMyAppVersion=$appVersion" $issFile
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed." }
    Copy-Item -Path (Join-Path $distDir "VexaStudio-Setup-$appVersion.exe") -Destination (Join-Path $distDir "VexaStudio-Setup.exe") -Force
    Write-Host "  -> Installer generated successfully in: $distDir" -ForegroundColor Green
} else {
    Write-Warning "Inno Setup compiler (ISCC.exe) not found. Installer generation skipped."
}

# 4b. APK nativo (si ya se compiló con Gradle)
Write-Host "`n4b. Copying Android APK..." -ForegroundColor Yellow
$apkSource = Join-Path $repoRoot "VexaDeck\app\build\outputs\apk\release\app-release.apk"
if (Test-Path $apkSource) {
    Copy-Item $apkSource (Join-Path $distDir "VexaDeck-Android-$appVersion.apk") -Force
    Copy-Item $apkSource (Join-Path $distDir "VexaDeck-Android.apk") -Force
    Write-Host "  -> APK added to dist." -ForegroundColor Green
} else {
    Write-Warning "No release APK found. Run ./gradlew assembleRelease in VexaDeck/ and repeat."
}

# 5. Checksums for the release assets
Write-Host "`n5. Writing SHA256SUMS.txt..." -ForegroundColor Yellow
$checksumNames = @(
    "VexaDeck-$appVersion-portable.zip",
    "VexaDeck-Portable.zip",
    "VexaStudio-Setup-$appVersion.exe",
    "VexaStudio-Setup.exe",
    "VexaDeck-Android-$appVersion.apk",
    "VexaDeck-Android.apk",
    "VexaDesk.exe"
)
$checksumLines = @()
foreach ($name in $checksumNames) {
    $file = Join-Path $distDir $name
    if (-not (Test-Path $file)) { continue }
    $hash = (Get-FileHash -Path $file -Algorithm SHA256).Hash.ToLowerInvariant()
    $checksumLines += "$hash  $name"
}
if ($checksumLines.Count -eq 0) { throw "No se generaron artefactos para calcular el SHA-256." }
$checksumFile = Join-Path $distDir "SHA256SUMS.txt"
# LF para que `sha256sum -c` funcione en Linux y Git Bash.
[System.IO.File]::WriteAllText($checksumFile, (($checksumLines -join "`n") + "`n"), [System.Text.Encoding]::ASCII)
Write-Host "  -> Checksums written to: $checksumFile" -ForegroundColor Green

Write-Host "`n=============================================" -ForegroundColor Green
Write-Host " BUILD & PACKAGING COMPLETE!" -ForegroundColor Green
Write-Host " Artifacts in: $distDir" -ForegroundColor Green
Get-ChildItem $distDir | Select-Object Name, Length, LastWriteTime
Write-Host "=============================================" -ForegroundColor Green
