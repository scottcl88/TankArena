param([ValidateSet('editor','template_release')][string]$Target = 'editor', [switch]$LinkageReport)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$review = Get-Content (Join-Path $PSScriptRoot 'engine-build/accesskit-fixed-review.json') -Raw | ConvertFrom-Json
$inputsFile = Join-Path $PSScriptRoot 'engine-build/accesskit-fixed-inputs.json'
& python (Join-Path $root 'tests/verify_accesskit_build_inputs.py') --workspace $root --manifest $inputsFile
if ($LASTEXITCODE -ne 0) { throw 'Fixed AccessKit inputs failed verification.' }
$buildInputs = Get-Content $inputsFile -Raw | ConvertFrom-Json
$base = Join-Path $root $buildInputs.buildDirectory
$recordFile = Join-Path $base 'build-accesskit.json'
$record = Get-Content $recordFile -Raw | ConvertFrom-Json
if (!$record.completed -or $record.inputManifestSha256 -ne (Get-FileHash $inputsFile).Hash.ToLowerInvariant() -or
    $record.buildScriptSha256 -ne (Get-FileHash (Join-Path $PSScriptRoot 'Build-AccessKit.ps1')).Hash.ToLowerInvariant() -or
    $record.verifierSha256 -ne (Get-FileHash (Join-Path $root 'tests/verify_accesskit_build_inputs.py')).Hash.ToLowerInvariant()) {
    throw 'Fixed AccessKit completed build record is stale.'
}
$newLibrary = Join-Path $base 'source/target/x86_64-pc-windows-msvc/release/accesskit.lib'
$library = Join-Path $root '.godot/engine-build/deps/accesskit-root/accesskit-c-0.22.3/lib/windows/x86_64/msvc/static/accesskit.lib'
$original = '298e80ac2837631fd5ed6ebffee3f61d622725459d64aebe1a6693dde11878e7'
if ((Get-FileHash $newLibrary).Hash.ToLowerInvariant() -ne $review.build.librarySha256 -or $record.librarySha256 -ne $review.build.librarySha256 -or
    (Get-FileHash $library).Hash.ToLowerInvariant() -ne $original) { throw 'AccessKit library substitution requires exact baseline and rebuilt bytes.' }
$inputs = Get-Content (Join-Path $PSScriptRoot 'engine-build/inputs.json') -Raw | ConvertFrom-Json
$inputs | Add-Member -NotePropertyName accesskitReplacement -NotePropertyValue ([ordered]@{
    archivePath='.godot/engine-build/archives/accesskit-c-0.22.3.zip'
    archiveEntry='accesskit-c-0.22.3/lib/windows/x86_64/msvc/static/accesskit.lib'
    originalSha256=$original; sha256=$review.build.librarySha256
    sourceRevision=$review.build.sourceRevision; rustVersion='1.97.1'
    componentBuildRecordSha256=(Get-FileHash $recordFile).Hash.ToLowerInvariant()
})
foreach ($item in $inputs.libraries) {
    if ($item.path.EndsWith('/static/accesskit.lib')) { $item.sha256=$review.build.librarySha256 }
}
$folder = Join-Path $base 'engine-integration'
$null = New-Item -ItemType Directory -Force -Path $folder
$manifest = Join-Path $folder 'inputs.json'
[IO.File]::WriteAllText($manifest, ($inputs | ConvertTo-Json -Depth 10), [Text.UTF8Encoding]::new($false))
$originalBytes = [IO.File]::ReadAllBytes($library)
$backup = Join-Path $folder ("before-$Target-" + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $backup
Copy-Item -LiteralPath $library -Destination (Join-Path $backup 'accesskit-supplied.lib')
$saved = @()
foreach ($suffix in @('.exe','.console.exe')) {
    $output = Join-Path $root (".godot/gsrc/bin/godot.windows.$Target.x86_64.mono" + $suffix)
    if (Test-Path -LiteralPath $output) {
        $saved += $output
        Move-Item -LiteralPath $output -Destination $backup
    }
}
try {
    Copy-Item -LiteralPath $newLibrary -Destination $library
    & (Join-Path $PSScriptRoot 'Build-PatchedGodot.ps1') -SourcePath (Join-Path $root '.godot/gsrc') -InputsPath $manifest -Target $Target -LinkageReport:$LinkageReport
    if ((Get-FileHash $library).Hash.ToLowerInvariant() -ne $review.build.librarySha256) { throw 'Substituted library changed during relink.' }
} catch {
    foreach ($output in $saved) { Copy-Item -LiteralPath (Join-Path $backup (Split-Path -Leaf $output)) -Destination $output }
    throw
} finally {
    [IO.File]::WriteAllBytes($library, $originalBytes)
    if ((Get-FileHash $library).Hash.ToLowerInvariant() -ne $original) { throw 'Original AccessKit SDK library restoration failed.' }
}
