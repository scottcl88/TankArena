param([switch]$PreservedOutputs)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$reviewPath = Join-Path $root 'packaging/engine-build/fixed-engine-review.json'
$review = Get-Content $reviewPath -Raw | ConvertFrom-Json
$core = Join-Path $root 'packaging/Build-PatchedGodot.ps1'
$wrapper = Join-Path $root 'packaging/Build-FixedAccessKitGodot.ps1'
function Assert-Hash([string]$Path, [string]$Hash) {
    if ((Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant() -ne $Hash) { throw "Fixed-engine evidence mismatch: $Path" }
}
Assert-Hash $wrapper $review.integrationWrapperSha256
$sdk = Join-Path $root '.godot/engine-build/deps/accesskit-root/accesskit-c-0.22.3/lib/windows/x86_64/msvc/static/accesskit.lib'
Assert-Hash $sdk $review.suppliedSdkRestoredSha256
foreach ($target in @('editor','template_release')) {
    $record = $review.builds.$target
    if (!$record.completed -or $record.configureOnly -or $record.accesskitReplacement.sha256 -ne $review.componentLibrarySha256) { throw 'Incomplete fixed-library engine evidence.' }
    Assert-Hash $core $record.buildScriptSha256
    $outputFolder = '.godot/gsrc/bin'
    if ($PreservedOutputs) {
        $current = Get-Content (Join-Path $root 'packaging/engine-build/m10-native-review.json') -Raw | ConvertFrom-Json
        $outputFolder = $current.preservedFixedOutputs.$target
        if ($outputFolder -notmatch '^\.godot/engine-build/m10-integration/before-(editor|template_release)-[a-f0-9]{32}$') { throw 'Unexpected preserved-output location.' }
    }
    foreach ($output in $record.outputs) { Assert-Hash (Join-Path $root ($outputFolder + '/' + $output.name)) $output.sha256 }
    if (!$review.linkageProof.$target.textSectionIdentical -or $review.linkageProof.$target.publicSymbolCounts.accesskit -lt 1) { throw 'Missing actual AccessKit linkage/code identity evidence.' }
}
$fixture = Join-Path $root ('.godot/fixed-engine-guard-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $fixture
$invalid = $review.inputManifest | ConvertTo-Json -Depth 10 | ConvertFrom-Json
$invalid.accesskitReplacement.sha256 = '0' * 64
$manifest = Join-Path $fixture 'invalid.json'
[IO.File]::WriteAllText($manifest, ($invalid | ConvertTo-Json -Depth 10), [Text.UTF8Encoding]::new($false))
$rejected = $false
try { & $core -SourcePath (Join-Path $root '.godot/gsrc') -InputsPath $manifest -ConfigureOnly } catch {
    if ($_.Exception.Message -ne 'Unreviewed AccessKit replacement.') { throw }
    $rejected = $true
}
if (!$rejected) { throw 'Invalid replacement was accepted.' }
Assert-Hash $sdk $review.suppliedSdkRestoredSha256
Write-Output 'FIXED_ENGINE_REVIEW_PASS outputs=4 originalSdkRestored=1 invalidReplacementRejected=1'
