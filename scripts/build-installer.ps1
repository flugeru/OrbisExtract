#Requires -Version 5.1
# Monta o instalador do Windows com o Inno Setup: gera as imagens do assistente a partir do logo,
# compila packaging\windows\orbisextract.iss e deixa o resultado em artifacts\installer.
# Precisa do app publicado em artifacts\windows (use -SkipPublish quando ele já existe).
# O instalador próprio em Rust continua no repositório (installer\, scripts\build-installer-rust.ps1).
[CmdletBinding()]
param([switch] $SkipPublish)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$packaging = Join-Path $root 'packaging\windows'
$app = Join-Path $root 'artifacts\windows'
$outDir = Join-Path $root 'artifacts\installer'

if (-not $SkipPublish) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'publish-windows.ps1')
    if ($LASTEXITCODE -ne 0) { throw 'Publicação do app falhou.' }
}
if (-not (Test-Path (Join-Path $app 'OrbisExtract.App.Desktop.exe'))) { throw "App publicado não encontrado em $app." }

$version = (Select-String -Path (Join-Path $root 'installer\Cargo.toml') -Pattern '^version = "(.+)"').Matches[0].Groups[1].Value

& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $packaging 'generate-wizard-image.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Geração das imagens do assistente falhou.' }

$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    choco install innosetup -y --no-progress
    $iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
}
New-Item -ItemType Directory -Force $outDir | Out-Null
& $iscc /Q "/DAppVersion=$version" (Join-Path $packaging 'orbisextract.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC falhou (código $LASTEXITCODE)." }

$setup = Join-Path $outDir "OrbisExtract-Setup-$version-x64.exe"
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLower()
Set-Content -Path (Join-Path $outDir 'SHA256SUMS.txt') -Value "$hash  $(Split-Path $setup -Leaf)" -Encoding ascii
Write-Host ("Instalador: {0} ({1:N1} MB)" -f $setup, ((Get-Item $setup).Length / 1MB))
