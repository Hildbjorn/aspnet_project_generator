# Пересобирает scaffold.zip вручную и, если указан -Output, копирует его туда.
# Обычная сборка (и `dotnet pack`) делают то же самое через MSBuild-таргет PackScaffold;
# скрипт нужен только чтобы посмотреть или отдать zip без упаковки пакета.
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [string]$Output
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src/Apg/Apg.csproj'

dotnet build $project -c $Configuration --nologo
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$zip = Join-Path $root "src/Apg/obj/$Configuration/net10.0/scaffold.zip"
if (-not (Test-Path $zip)) {
    throw "scaffold.zip не найден: $zip. Проверьте таргет PackScaffold в src/Apg/Apg.csproj."
}

if ($Output) {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $Output) | Out-Null
    Copy-Item $zip $Output -Force
    Write-Host "scaffold.zip: $Output"
} else {
    Write-Host "scaffold.zip: $zip"
}
