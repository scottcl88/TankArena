param(
    [Parameter(Mandatory)][string]$PortableExe,
    [string]$SignToolPath = (Join-Path $PSScriptRoot '.godot\tools\sign.exe')
)

# Signs a Windows portable executable with the Azure Artifact Signing
# account/profile already provisioned for this project. See WINDOWS_PACKAGING.md.
#
#   .\Sign-Portable.ps1 -PortableExe '.\dist\TankArena-Windows-x64.exe'
#
# Authentication uses the Azure identity chain (az login, or service-principal
# environment variables AZURE_CLIENT_ID / AZURE_TENANT_ID / AZURE_CLIENT_SECRET).
# The identity must hold the "Artifact Signing Certificate Profile Signer" role
# on the certificate profile. No credentials are stored by this script.

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$endpoint   = 'https://eus.codesigning.azure.net/'
$account    = 'asa-tankarena-signing'
$profile    = 'tankarena-public'

$exe = (Resolve-Path -LiteralPath $PortableExe).Path
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Signing target not found: $exe" }
if ($exe -notmatch '\.exe$') { throw 'Only Windows .exe files are signed by this script.' }

if (-not (Test-Path -LiteralPath $SignToolPath -PathType Leaf)) {
    Write-Host "Installing the Sign CLI to $SignToolPath ..."
    New-Item -ItemType Directory -Path (Split-Path -Parent $SignToolPath) -Force | Out-Null
    & dotnet tool install --tool-path (Split-Path -Parent $SignToolPath) --prerelease sign
    if ($LASTEXITCODE -ne 0) { throw 'Failed to install the Sign CLI.' }
}

Write-Host "Signing $exe with profile '$profile' on account '$account' ..."
& $SignToolPath code artifact-signing `
    -ase $endpoint `
    -asa $account `
    -ascp $profile `
    -fd sha256 `
    -td sha256 `
    -t 'http://timestamp.acs.microsoft.com' `
    $exe
if ($LASTEXITCODE -ne 0) { throw 'Signing failed.' }

Write-Host 'Verifying signature ...'
$sig = Get-AuthenticodeSignature -LiteralPath $exe
if ($sig.Status -ne 'Valid') { throw "Signature verification failed: $($sig.Status)" }
Write-Host "Publisher: $($sig.SignerCertificate.Subject)"

Get-FileHash -LiteralPath $exe -Algorithm SHA256
Write-Host "Signed: $exe"
