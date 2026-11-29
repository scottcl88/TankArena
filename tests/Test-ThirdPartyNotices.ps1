param([Parameter(Mandatory)][string]$PackagePath,
    [ValidateSet('official','m10-native')][string]$Inventory = 'official')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$projectRoot = Split-Path -Parent $PSScriptRoot
$validator = Join-Path $projectRoot 'packaging/Stage-ThirdPartyNotices.ps1'
$source = (Resolve-Path -LiteralPath $PackagePath).Path
$fixture = Join-Path $projectRoot ('.godot/notice-review-' + [Guid]::NewGuid().ToString('N'))
Copy-Item -LiteralPath $source -Destination $fixture -Recurse
& $validator -PackagePath $fixture -VerifyOnly -Inventory $Inventory
function Assert-Rejected([string]$Expected) {
    try { & $validator -PackagePath $fixture -VerifyOnly -Inventory $Inventory } catch {
        if ($_.Exception.Message -notlike "*$Expected*") { throw }
        return
    }
    throw "Notice guard accepted an invalid fixture: $Expected"
}
# All mutations are confined to this unique ignored copy; retain it for diagnosis.
$notice = Join-Path $fixture 'licenses/DOTNET_LICENSE.txt'
$original = [IO.File]::ReadAllBytes($notice)
try {
    [IO.File]::WriteAllText($notice, 'incomplete')
    Assert-Rejected 'notice missing or changed'
} finally { [IO.File]::WriteAllBytes($notice, $original) }
$runtimeConfig = Join-Path $fixture 'data_TankArena_windows_x86_64/TankArena.runtimeconfig.json'
$original = [IO.File]::ReadAllBytes($runtimeConfig)
try {
    $content = [IO.File]::ReadAllText($runtimeConfig).Replace('10.0.12', '10.0.13')
    [IO.File]::WriteAllText($runtimeConfig, $content)
    Assert-Rejected 'Bundled runtime changed'
} finally { [IO.File]::WriteAllBytes($runtimeConfig, $original) }
$binary = Join-Path $fixture 'data_TankArena_windows_x86_64/msquic.dll'
$original = [IO.File]::ReadAllBytes($binary)
try {
    [IO.File]::WriteAllText($binary, 'changed native library')
    Assert-Rejected 'Bundled dependency changed'
} finally { [IO.File]::WriteAllBytes($binary, $original) }
[IO.File]::WriteAllText((Join-Path $fixture 'unreviewed.dll'), 'unreviewed dependency')
Assert-Rejected 'Bundled binary inventory changed'
Write-Host "NOTICE_GUARD_REGRESSIONS_PASS fixture=$fixture"
