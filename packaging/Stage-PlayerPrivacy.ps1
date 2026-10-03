param([Parameter(Mandatory)][string]$PackagePath, [switch]$VerifyOnly)
$ErrorActionPreference = 'Stop'
$sourcePath = Join-Path (Split-Path -Parent $PSScriptRoot) 'PRIVACY.md'
$destinationPath = Join-Path $PackagePath 'PRIVACY.txt'
if (-not $VerifyOnly) {
    if (Test-Path -LiteralPath $destinationPath) { throw 'Privacy file already exists; refusing to overwrite it.' }
    Copy-Item -LiteralPath $sourcePath -Destination $destinationPath
}
if (-not (Test-Path -LiteralPath $destinationPath -PathType Leaf) -or
    (Get-FileHash -LiteralPath $destinationPath).Hash -ne (Get-FileHash -LiteralPath $sourcePath).Hash) {
    throw 'Package privacy information missing or changed.'
}
Write-Host 'PLAYER_PRIVACY_PASS'
