param([Parameter(Mandatory)][string]$SourcePath, [switch]$Native)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$bundle = Join-Path $projectRoot 'packaging/engine-patches'
$manifest = Get-Content (Join-Path $bundle 'svg-backport.json') -Raw | ConvertFrom-Json
$patch = Join-Path $bundle 'thorvg-svg-bounds.patch'
function Assert-Hash([string]$Path, [string]$Expected) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf) -or
        (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Expected) {
        throw "Backport input/hash mismatch: $Path"
    }
}
Assert-Hash $patch $manifest.patchSha256
Assert-Hash (Join-Path $bundle 'THORVG_LICENSE.txt') $manifest.licenseSha256
$source = (Resolve-Path -LiteralPath $SourcePath).Path
foreach ($file in $manifest.baseline.PSObject.Properties) {
    Assert-Hash (Join-Path $source $file.Name) $file.Value
}
# A fixture may contain only the three verified inputs, so no Git checkout is required.
$fixture = Join-Path $projectRoot ('.godot/svg-backport-' + [Guid]::NewGuid().ToString('N'))
foreach ($file in $manifest.baseline.PSObject.Properties) {
    $target = Join-Path $fixture $file.Name
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $source $file.Name) -Destination $target
}
$previousCeiling = $env:GIT_CEILING_DIRECTORIES
try {
    # A fixture inside the project must not discover its parent repository and
    # silently skip patches whose paths fall outside Git's subdirectory prefix.
    $env:GIT_CEILING_DIRECTORIES = $projectRoot
    & git -c core.autocrlf=false -c core.eol=lf -C $fixture apply --check -- $patch
    if ($LASTEXITCODE -ne 0) { throw 'Fixture patch dry-run failed.' }
    & git -c core.autocrlf=false -c core.eol=lf -C $fixture apply -- $patch
    if ($LASTEXITCODE -ne 0) { throw 'Fixture patch application failed.' }
} finally { $env:GIT_CEILING_DIRECTORIES = $previousCeiling }
foreach ($file in $manifest.patched.PSObject.Properties) {
    Assert-Hash (Join-Path $fixture $file.Name) $file.Value
}
if ($Native) {
    & python (Join-Path $PSScriptRoot 'thorvg_svg_bounds.py') $source $fixture
    if ($LASTEXITCODE -ne 0) { throw 'Native backport regressions failed.' }
}
foreach ($file in $manifest.baseline.PSObject.Properties) {
    Assert-Hash (Join-Path $source $file.Name) $file.Value
}
Write-Host "SVG_BACKPORT_SOURCE_PASS fixture=$fixture native=$Native"
