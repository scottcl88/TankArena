param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$review = Get-Content (Join-Path $root 'packaging/engine-build/m10-native-review.json') -Raw | ConvertFrom-Json
function Assert-Hash([string]$Path, [string]$Expected) {
    if ((Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant() -ne $Expected) { throw "M10 native evidence mismatch: $Path" }
}
Assert-Hash (Join-Path $root 'packaging/Build-M10NativeGodot.ps1') $review.integrationWrapperSha256
Assert-Hash (Join-Path $root 'packaging/Build-AngleSampler.ps1') $review.componentBuild.buildScriptSha256
Assert-Hash (Join-Path $root 'tests/verify_angle_sampler_build.py') $review.componentBuild.verifierSha256
Assert-Hash (Join-Path $root 'tests/angle_sampler_probe.cpp') $review.componentBuild.probeSha256
Assert-Hash (Join-Path $root 'packaging/engine-patches/angle-sampler-order.json') $review.componentBuild.patchManifestSha256
foreach ($target in @('editor','template_release')) {
    $record = $review.builds.$target
    if (!$record.completed -or $record.linkageReport -or $record.configureOnly -or !$review.linkageProof.$target.textSectionIdentical) { throw 'Incomplete ordinary native build/code evidence.' }
    Assert-Hash (Join-Path $root 'packaging/Build-PatchedGodot.ps1') $record.buildScriptSha256
    foreach ($output in $record.outputs) { Assert-Hash (Join-Path $root ('.godot/gsrc/bin/' + $output.name)) $output.sha256 }
    foreach ($library in $review.inputManifest.libraries) {
        if ($library.path.EndsWith('/static/accesskit.lib')) { continue }
        Assert-Hash (Join-Path $root $library.path) $library.sha256
    }
}
Assert-Hash (Join-Path $root '.godot/engine-build/deps/accesskit-root/accesskit-c-0.22.3/lib/windows/x86_64/msvc/static/accesskit.lib') $review.suppliedSdkRestoredSha256
& python (Join-Path $PSScriptRoot 'verify_angle_sampler_build.py') --build
if ($LASTEXITCODE -ne 0) { throw 'ANGLE source/archive substitution check failed.' }
foreach ($check in @('verify_mesa_review.py','verify_fixed_runtime_review.py','verify_angle_header_review.py')) {
    & python (Join-Path $PSScriptRoot $check) --evidence
    if ($LASTEXITCODE -ne 0) { throw "Native legal evidence failed: $check" }
}
Write-Host 'M10_NATIVE_REVIEW_PASS ordinaryOutputs=4 originalSdkRestored=1 distribution=held'
