param([Parameter(Mandatory)][string]$PackagePath)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$package = (Resolve-Path -LiteralPath $PackagePath).Path
$fixture = Join-Path $root ('.godot/m10-notice-checkout-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory $fixture
# Restage every notice from source while preserving the original package/manifest.
foreach ($item in Get-ChildItem -LiteralPath $package -Force) {
    if ($item.Name -in @('licenses','THIRD_PARTY_NOTICES.txt')) { continue }
    Copy-Item -LiteralPath $item.FullName -Destination $fixture -Recurse
}
& (Join-Path $root 'packaging/Stage-ThirdPartyNotices.ps1') -PackagePath $fixture -Inventory m10-native
& (Join-Path $PSScriptRoot 'Test-WindowsPackage.ps1') -PackagePath $fixture
Write-Host "M10_NOTICE_CHECKOUT_PASS exactPackageNoticeBytes=56 fixture=$fixture"
