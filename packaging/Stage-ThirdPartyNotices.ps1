param([Parameter(Mandatory)][string]$PackagePath, [switch]$VerifyOnly,
    [ValidateSet('official','m10-native')][string]$Inventory = 'official')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$PackagePath = (Resolve-Path -LiteralPath $PackagePath).Path.TrimEnd('\')
$catalogName = if ($Inventory -eq 'm10-native') { 'dependency-inventory-m10.json' } else { 'dependency-inventory.json' }
$catalog = Get-Content -LiteralPath (Join-Path $PSScriptRoot $catalogName) -Raw | ConvertFrom-Json
if ($catalog.schemaVersion -ne 1) { throw 'Unsupported dependency inventory.' }
function Get-NoticePayload($Notice) {
    $relative = if ($Notice.PSObject.Properties.Name -contains 'sourcePath') { $Notice.sourcePath } else { 'notices/' + $Notice.path }
    $payload = [IO.File]::ReadAllBytes((Join-Path $PSScriptRoot $relative))
    if ($Notice.PSObject.Properties.Name -contains 'sourceLineEndings') {
        # Only this project-authored provenance record has an explicit output conversion.
        # Upstream legal texts always retain their original bytes.
        if ($Notice.path -ne 'attributions/svg-backport.json' -or $Notice.sourceLineEndings -ne 'crlf-except-final-lf') { throw 'Unreviewed notice conversion.' }
        $canonical = [Text.UTF8Encoding]::new($false, $true).GetString($payload).Replace("`r`n", "`n")
        $canonicalBytes = [Text.Encoding]::UTF8.GetBytes($canonical)
        $sourceHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($canonicalBytes)).ToLowerInvariant()
        if ($sourceHash -ne $Notice.sourceSha256) { throw "Reviewed notice changed: $($Notice.path)" }
        if (!$canonical.EndsWith("`n")) { throw 'Unexpected provenance final newline.' }
        $converted = $canonical.Replace("`n", "`r`n")
        $payload = [Text.Encoding]::UTF8.GetBytes($converted.Substring(0, $converted.Length - 2) + "`n")
    }
    return ,$payload
}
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
    $sourceRelative = if ($notice.PSObject.Properties.Name -contains 'sourcePath') { $notice.sourcePath } else { 'notices/' + $notice.path }
    if ($sourceRelative -match '[:\\]' -or $sourceRelative.StartsWith('/') -or $sourceRelative.Split('/') -contains '..' -or
        $notice.path -match '[:\\]' -or $notice.path.StartsWith('/') -or $notice.path.Split('/') -contains '..') { throw 'Unsafe notice source/destination.' }
    $payload = Get-NoticePayload $notice
    if ([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($payload)) -ine $notice.sha256) {
        throw "Reviewed notice changed: $($notice.path)"
    }
}
if (-not $VerifyOnly) {
    $destination = Join-Path $PackagePath 'licenses'
    if (Test-Path -LiteralPath $destination) { throw 'Notice folder already exists; refusing to overwrite it.' }
    New-Item -ItemType Directory -Path $destination | Out-Null
    foreach ($notice in $catalog.notices) {
        $sourceRelative = if ($notice.PSObject.Properties.Name -contains 'sourcePath') { $notice.sourcePath } else { 'notices/' + $notice.path }
        $target = Join-Path $destination $notice.path
        $null = New-Item -ItemType Directory -Force (Split-Path -Parent $target)
        [IO.File]::WriteAllBytes($target, (Get-NoticePayload $notice))
    }
    $indexName = if ($Inventory -eq 'm10-native') { 'THIRD_PARTY_NOTICES_M10.txt' } else { 'THIRD_PARTY_NOTICES.txt' }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $indexName) -Destination (Join-Path $PackagePath 'THIRD_PARTY_NOTICES.txt')
}
foreach ($notice in $catalog.notices) {
    $destination = Join-Path $PackagePath ('licenses/' + $notice.path)
    if (-not (Test-Path -LiteralPath $destination -PathType Leaf) -or
        (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -ine $notice.sha256) {
        throw "Package notice missing or changed: $($notice.path)"
    }
}
$summary = Join-Path $PackagePath 'THIRD_PARTY_NOTICES.txt'
$indexName = if ($Inventory -eq 'm10-native') { 'THIRD_PARTY_NOTICES_M10.txt' } else { 'THIRD_PARTY_NOTICES.txt' }
if (-not (Test-Path -LiteralPath $summary -PathType Leaf) -or
    (Get-FileHash -LiteralPath $summary).Hash -ne (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $indexName)).Hash) {
    throw 'Package notice index missing or changed.'
}
Write-Host "THIRD_PARTY_NOTICES_PASS binaries=$($catalog.binaries.Count) notices=$($catalog.notices.Count)"
