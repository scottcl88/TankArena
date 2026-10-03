param([Parameter(Mandatory)][string]$PackagePath, [switch]$VerifyOnly)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$PackagePath = (Resolve-Path -LiteralPath $PackagePath).Path.TrimEnd('\')
$catalog = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'dependency-inventory.json') -Raw | ConvertFrom-Json
if ($catalog.schemaVersion -ne 1) { throw 'Unsupported dependency inventory.' }
$configs = @(Get-ChildItem -LiteralPath $PackagePath -Recurse -File -Filter TankArena.runtimeconfig.json)
if ($configs.Count -ne 1) { throw 'Expected one runtime configuration for notice review.' }
$runtime = Get-Content -LiteralPath $configs[0].FullName -Raw | ConvertFrom-Json
$frameworks = @($runtime.runtimeOptions.includedFrameworks)
if ($frameworks.Count -ne 1 -or $frameworks[0].name -ne 'Microsoft.NETCore.App' -or $frameworks[0].version -ne $catalog.dotnetRuntime) {
    throw 'Bundled runtime changed; review its licenses and refresh the inventory.'
}
$binaries = @(Get-ChildItem -LiteralPath $PackagePath -Recurse -File | Where-Object { $_.Extension -in @('.exe', '.dll') })
$actual = @($binaries | ForEach-Object { $_.FullName.Substring($PackagePath.Length + 1).Replace('\', '/') })
$approved = @($catalog.binaries | ForEach-Object { $_.path }) + @('data_TankArena_windows_x86_64/TankArena.dll')
if ($actual.Count -ne $approved.Count -or @(Compare-Object $actual $approved -CaseSensitive).Count -ne 0) {
    throw 'Bundled binary inventory changed; review new/removed dependencies before staging.'
}
foreach ($entry in $catalog.binaries) {
    if ((Get-FileHash -LiteralPath (Join-Path $PackagePath $entry.path) -Algorithm SHA256).Hash -ine $entry.sha256) {
        throw "Bundled dependency changed; review license/provenance: $($entry.path)"
    }
}
# Validate every reviewed source before copying any notice. This never downloads text.
foreach ($notice in $catalog.notices) {
    $source = Join-Path $PSScriptRoot ('notices/' + $notice.path)
    if ((Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ine $notice.sha256) {
        throw "Reviewed notice changed: $($notice.path)"
    }
}
if (-not $VerifyOnly) {
    $destination = Join-Path $PackagePath 'licenses'
    if (Test-Path -LiteralPath $destination) { throw 'Notice folder already exists; refusing to overwrite it.' }
    New-Item -ItemType Directory -Path $destination | Out-Null
    foreach ($notice in $catalog.notices) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot ('notices/' + $notice.path)) -Destination (Join-Path $destination $notice.path)
    }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'THIRD_PARTY_NOTICES.txt') -Destination (Join-Path $PackagePath 'THIRD_PARTY_NOTICES.txt')
}
foreach ($notice in $catalog.notices) {
    $destination = Join-Path $PackagePath ('licenses/' + $notice.path)
    if (-not (Test-Path -LiteralPath $destination -PathType Leaf) -or
        (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -ine $notice.sha256) {
        throw "Package notice missing or changed: $($notice.path)"
    }
}
$summary = Join-Path $PackagePath 'THIRD_PARTY_NOTICES.txt'
if (-not (Test-Path -LiteralPath $summary -PathType Leaf) -or
    (Get-FileHash -LiteralPath $summary).Hash -ne (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'THIRD_PARTY_NOTICES.txt')).Hash) {
    throw 'Package notice index missing or changed.'
}
Write-Host "THIRD_PARTY_NOTICES_PASS binaries=$($catalog.binaries.Count) notices=$($catalog.notices.Count)"
