$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\OrbisExtract.App\OrbisExtract.App.Desktop\OrbisExtract.App.Desktop.csproj'
$out = Join-Path $root 'artifacts\windows'

# Ícone do instalador/exe (sem ImageMagick — gera direto o .ico)
$icoScript = Join-Path $PSScriptRoot 'create-windows-icon.ps1'
if (-not (Test-Path (Join-Path $root 'packaging\windows\orbisextract.ico'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $icoScript
}

dotnet publish $project -c Release -r win-x64 --self-contained true -p:DebugType=none -p:DebugSymbols=false -o $out
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish falhou.' }
# Símbolos de depuração (libSkiaSharp.pdb sozinho tem ~80 MB) não pertencem ao pacote final.
Get-ChildItem $out -Filter *.pdb -Recurse | Remove-Item -Force
Write-Host "Publicado em $out"
