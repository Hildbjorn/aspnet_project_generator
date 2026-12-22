# Публикует apg как single-file executable в dist/ — аналог dist/cdp.pyz
# из Django-версии. Готовые бинарники коммитятся, скрипт их пересобирает
# после правок в src/Apg или scaffold/ (перед релизом).
[CmdletBinding()]
param(
    # RID для публикации. По умолчанию — текущая платформа.
    [string[]]$Runtime = @(),

    # Самодостаточная сборка: .NET для запуска не нужен, размер ~70 МБ.
    [switch]$SelfContained
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$project = Join-Path $root 'src/Apg/Apg.csproj'

if (-not $Runtime) {
    $Runtime = @(
        if ($env:OS -eq 'Windows_NT') { 'win-x64' }
        elseif ($IsMacOS) { 'osx-arm64' }
        else { 'linux-x64' }
    )
}

# -Runtime win-x64,linux-x64 приходит одной строкой при запуске из pwsh -File.
$Runtime = @($Runtime | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })

New-Item -ItemType Directory -Force -Path $dist | Out-Null

$publishArgs = @(
    'publish', $project, '-c', 'Release',
    "-p:SelfContained=$($SelfContained.IsPresent.ToString().ToLowerInvariant())",
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:DebugType=None', '-p:DebugSymbols=false',
    '--nologo'
)

if ($SelfContained) {
    # Сжатие single-file доступно только для самодостаточной публикации.
    $publishArgs += '-p:EnableCompressionInSingleFile=true'
}

foreach ($rid in $Runtime) {
    $temp = Join-Path ([System.IO.Path]::GetTempPath()) ('apg-dist-' + [guid]::NewGuid().ToString('N'))
    try {
        dotnet @publishArgs -r $rid -o $temp
        if ($LASTEXITCODE -ne 0) {
            exit $LASTEXITCODE
        }

        $name = if ($rid.StartsWith('win-')) { 'apg.exe' } else { 'apg' }
        $source = Join-Path $temp $name
        if (-not (Test-Path $source)) {
            throw "После publish не найден $source."
        }

        Copy-Item $source (Join-Path $dist $name) -Force
        $size = [math]::Round((Get-Item (Join-Path $dist $name)).Length / 1MB, 1)
        Write-Host "$rid -> dist/$name ($size МБ)"
    } finally {
        Remove-Item -Recurse -Force $temp -ErrorAction SilentlyContinue
    }
}

Write-Host 'Готово. Запуск: dist/start.bat (Windows) или dist/start.sh (Linux/macOS).'
