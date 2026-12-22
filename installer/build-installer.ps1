param(
  [string]$Configuration = 'Release',
  [string]$Runtime = 'win-x64',
  [switch]$SkipPublish
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csproj = Join-Path $root '..\src\ByStemo.Scope.UI\ByStemo.Scope.UI.csproj'
$publishDir = Join-Path $root '..\src\ByStemo.Scope.UI\bin\publish'
$iss = Join-Path $root 'ByStemo.Scope.iss'
$output = Join-Path $root 'Output'

if (-not $SkipPublish) {
  Write-Host 'Publishing self-contained single-file app...'
  dotnet publish $csproj -c $Configuration -r $Runtime --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $publishDir
  if ($LASTEXITCODE -ne 0) { throw 'Publish fallito.' }
}

$iscc = @(
  'C:\Program Files\Inno Setup 6\ISCC.exe',
  'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
  (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1

if (-not $iscc) {
  throw 'Inno Setup non trovato. Installa JRSoftware.InnoSetup con winget e rilancia.'
}

New-Item -ItemType Directory -Force -Path $output | Out-Null
Write-Host 'Compiling installer...'
& $iscc $iss
if ($LASTEXITCODE -ne 0) { throw 'Compilazione Inno Setup fallita.' }

$setup = Get-ChildItem -LiteralPath $output -Filter '*Setup-*.exe' -ErrorAction SilentlyContinue |
  Sort-Object LastWriteTime -Descending |
  Select-Object -First 1

if (-not $setup) { throw 'Installer non trovato.' }
Write-Host "Installer creato: $($setup.FullName)"
Write-Host "Dimensione: $([math]::Round($setup.Length / 1MB, 1)) MB"

