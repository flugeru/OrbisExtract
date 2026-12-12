#Requires -Version 5.1
# Monta o instalador do Windows (Rust, autodesenhado): publica o app, compila o desinstalador,
# empacota tudo em tar.xz e anexa o pacote ao final do instalador, como fazem Inno Setup e NSIS. Precisa de Rust (MSVC) e do SDK do
# Windows (rc.exe).
[CmdletBinding()]
param([switch] $SkipPublish)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$crate = Join-Path $root 'installer'
$work = Join-Path $root 'artifacts\installer-build'
$stage = Join-Path $work 'stage'
$outDir = Join-Path $root 'artifacts\installer'
$app = Join-Path $root 'artifacts\windows'

function Invoke-Checked([string] $What, [scriptblock] $Command) {
    $ErrorActionPreference = 'Continue'
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$What falhou (código $LASTEXITCODE)." }
}

if (-not $SkipPublish) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'publish-windows.ps1')
    if ($LASTEXITCODE -ne 0) { throw 'Publicação do app falhou.' }
}
if (-not (Test-Path (Join-Path $app 'OrbisExtract.App.Desktop.exe'))) { throw "App publicado não encontrado em $app." }

$version = (Select-String -Path (Join-Path $crate 'Cargo.toml') -Pattern '^version = "(.+)"').Matches[0].Groups[1].Value

Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $stage, $outDir | Out-Null

# Arquivos que só servem para diagnóstico do .NET ficam fora do pacote.
Get-ChildItem $app -Recurse -File |
    Where-Object { $_.Name -notmatch '\.pdb$|^mscordbi\.dll$|^mscordaccore.*\.dll$|^Microsoft\.DiaSymReader\.Native.*\.dll$' } |
    ForEach-Object {
        $target = Join-Path $stage $_.FullName.Substring($app.Length + 1)
        New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
        Copy-Item $_.FullName $target
    }

$earlier = $env:RUSTFLAGS
# O runtime C é embutido: o instalador abre num PC sem o Visual C++ Redistributable.
$env:RUSTFLAGS = '-C target-feature=+crt-static'
try {
    $manifest = Join-Path $crate 'Cargo.toml'
    Invoke-Checked 'cargo build (desinstalador)' {
        cargo build --profile installer --manifest-path $manifest --target-dir (Join-Path $work 'uninstaller')
    }
    Copy-Item (Join-Path $work 'uninstaller\installer\orbisextract-installer.exe') (Join-Path $stage 'uninstall.exe')

    $payload = Join-Path $work 'payload.tar.xz'
    $size = & cargo run --quiet --release --manifest-path $manifest --target-dir (Join-Path $work 'pack') --example pack -- $stage $payload
    if ($LASTEXITCODE -ne 0) { throw 'Empacotamento falhou.' }

    $env:ORBIS_SETUP = '1'
    Invoke-Checked 'cargo build (instalador)' {
        cargo build --profile installer --manifest-path $manifest --target-dir (Join-Path $work 'setup')
    }
}
finally {
    $env:RUSTFLAGS = $earlier
    Remove-Item Env:ORBIS_SETUP -ErrorAction SilentlyContinue
}

$setup = Join-Path $outDir "OrbisExtract-Setup-$version-x64.exe"
Copy-Item (Join-Path $work 'setup\installer\orbisextract-installer.exe') $setup -Force

# O pacote vai depois do executável: [tar.xz]["ORBISPK1"][tamanho compactado u64][tamanho descompactado u64].
$packed = [IO.File]::ReadAllBytes($payload)
$trailer = [byte[]]([Text.Encoding]::ASCII.GetBytes('ORBISPK1') + [BitConverter]::GetBytes([uint64]$packed.LongLength) + [BitConverter]::GetBytes([uint64]("$size".Trim())))
$stream = [IO.File]::Open($setup, [IO.FileMode]::Append, [IO.FileAccess]::Write)
try { $stream.Write($packed, 0, $packed.Length); $stream.Write($trailer, 0, $trailer.Length) }
finally { $stream.Dispose() }
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLower()
Set-Content -Path (Join-Path $outDir 'SHA256SUMS.txt') -Value "$hash  $(Split-Path $setup -Leaf)" -Encoding ascii
Write-Host ("Instalador: {0} ({1:N1} MB)" -f $setup, ((Get-Item $setup).Length / 1MB))
