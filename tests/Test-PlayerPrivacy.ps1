param([Parameter(Mandatory)][string]$PackagePath)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$validator = Join-Path $projectRoot 'packaging/Stage-PlayerPrivacy.ps1'
& $validator -PackagePath $PackagePath -VerifyOnly
$fixture = Join-Path $projectRoot ('.godot/privacy-check-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $fixture | Out-Null
function Assert-Rejected {
    try { & $validator -PackagePath $fixture -VerifyOnly } catch {
        if ($_.Exception.Message -ne 'Package privacy information missing or changed.') { throw }
        return
    }
    throw 'Privacy guard accepted an invalid fixture.'
}
Assert-Rejected
& $validator -PackagePath $fixture
[IO.File]::WriteAllText((Join-Path $fixture 'PRIVACY.txt'), 'incomplete information')
Assert-Rejected
Write-Host "PRIVACY_GUARD_REGRESSIONS_PASS fixture=$fixture"
