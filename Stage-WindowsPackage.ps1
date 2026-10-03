# Developer tool: executing this script builds, tests and exports the game.
param(
    [Parameter(Mandatory)][ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+-private\.[0-9]+$')][string]$Version,
    [Parameter(Mandatory)][string]$GodotPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$projectRoot = $PSScriptRoot
$outputRoot = Join-Path $projectRoot 'dist'
$packagePath = Join-Path $outputRoot "TankArena-$Version-windows-x64"
if (Test-Path -LiteralPath $packagePath) { throw 'This version already has an output folder. Use a new private build number.' }
if (-not (Test-Path -LiteralPath $GodotPath -PathType Leaf)) { throw 'Pass the matching Godot .NET console executable.' }
if (-not (Test-Path -LiteralPath (Join-Path $projectRoot 'TankArena.sln') -PathType Leaf)) { throw 'Godot .NET export requires TankArena.sln.' }
$GodotPath = (Resolve-Path -LiteralPath $GodotPath).Path

Push-Location -LiteralPath $projectRoot
try {
    $expectedSdk = (Get-Content -LiteralPath 'global.json' -Raw | ConvertFrom-Json).sdk.version
    $sdkVersion = (& dotnet --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $sdkVersion -ne $expectedSdk) { throw "Expected .NET SDK $expectedSdk; found $sdkVersion." }
    $engineVersion = (& $GodotPath --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $engineVersion -notmatch '^4\.7\.2\.stable\.mono\.') { throw "Expected Godot .NET 4.7.2; found $engineVersion." }
    $revision = (& git rev-parse HEAD | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw 'Cannot record source revision.' }
    $sourceStatus = @(& git status --porcelain --untracked-files=normal)
    if ($LASTEXITCODE -ne 0) { throw 'Cannot determine source state.' }

    & dotnet restore .\TankArena.csproj
    if ($LASTEXITCODE -ne 0) { throw 'Restore failed.' }
    & dotnet build .\TankArena.csproj --no-restore --configuration Release --warnaserror
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    & dotnet run --project .\tests\TankArena.Gameplay.Tests\TankArena.Gameplay.Tests.csproj --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'Gameplay tests failed.' }

    # Keep failed staging output for diagnosis; never delete or replace a previous package.
    New-Item -ItemType Directory -Path $packagePath | Out-Null
    $logFolder = Join-Path $projectRoot ('.godot\package-stage-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $logFolder | Out-Null
    # Godot can return zero after an export error. Require clean diagnostics as well.
    $importLog = Join-Path $logFolder 'import.log'
    & $GodotPath --headless --path $projectRoot --editor --import *> $importLog
    if ($LASTEXITCODE -ne 0 -or (Get-Content -LiteralPath $importLog -Raw) -match '(?m)^(SCRIPT ERROR|ERROR|WARNING):') {
        throw "Godot import failed. Log: $importLog"
    }
    $exportLog = Join-Path $logFolder 'export.log'
    & $GodotPath --headless --path $projectRoot --export-release 'Windows Private' (Join-Path $packagePath 'TankArena.exe') *> $exportLog
    if ($LASTEXITCODE -ne 0 -or (Get-Content -LiteralPath $exportLog -Raw) -match '(?m)^(SCRIPT ERROR|ERROR|WARNING):') {
        throw "Windows export failed. Log: $exportLog"
    }
    Write-Host "Godot import and export diagnostics pass. Logs: $logFolder"

    Copy-Item -LiteralPath (Join-Path $projectRoot 'packaging\PLAYER_README.txt') -Destination (Join-Path $packagePath 'READ_ME.txt')
    & (Join-Path $projectRoot 'packaging\Stage-PlayerPrivacy.ps1') -PackagePath $packagePath
    & (Join-Path $projectRoot 'packaging\Stage-ThirdPartyNotices.ps1') -PackagePath $packagePath
    $files = @(Get-ChildItem -LiteralPath $packagePath -Recurse -File -Force | Sort-Object FullName | ForEach-Object {
        [ordered]@{
            path = $_.FullName.Substring($packagePath.Length + 1).Replace('\', '/')
            bytes = $_.Length
            sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    })
    [ordered]@{
        schemaVersion = 1
        version = $Version
        sourceRevision = $revision
        sourceDirty = ($sourceStatus.Count -ne 0)
        createdUtc = [DateTime]::UtcNow.ToString('o')
        godot = $engineVersion
        dotnetSdk = $sdkVersion
        target = 'windows-x64'
        distributionReview = 'pending'
        noticeInventory = 'godot-4.7.2-dotnet-10.0.12-windows-x64'
        privacyReview = 'prototype-2026-10-03'
        files = $files
    } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $packagePath 'build-manifest.json') -Encoding UTF8
    & (Join-Path $projectRoot 'tests\Test-WindowsPackage.ps1') -PackagePath $packagePath
    Write-Host "Local package staged: $packagePath"
    Write-Host 'Startup, graphical flow, clean-machine and bundled-notice review remain separate checks; see docs/WINDOWS_PACKAGING.md.'
} finally {
    Pop-Location
}
