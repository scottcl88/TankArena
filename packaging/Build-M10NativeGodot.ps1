param([ValidateSet('editor','template_release')][string]$Target = 'editor', [switch]$LinkageReport)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$angleFolder = Join-Path $root '.godot/engine-build/angle-fixed'
$angleRecord = Get-Content (Join-Path $angleFolder 'build-sampler.json') -Raw | ConvertFrom-Json
if (!$angleRecord.completed -or $angleRecord.shaderTranslationProbe -ne 'pass' -or
    $angleRecord.buildScriptSha256 -ne (Get-FileHash (Join-Path $PSScriptRoot 'Build-AngleSampler.ps1')).Hash.ToLowerInvariant() -or
    $angleRecord.verifierSha256 -ne (Get-FileHash (Join-Path $root 'tests/verify_angle_sampler_build.py')).Hash.ToLowerInvariant() -or
    $angleRecord.patchManifestSha256 -ne (Get-FileHash (Join-Path $PSScriptRoot 'engine-patches/angle-sampler-order.json')).Hash.ToLowerInvariant() -or
    $angleRecord.probeSha256 -ne (Get-FileHash (Join-Path $root 'tests/angle_sampler_probe.cpp')).Hash.ToLowerInvariant()) {
    throw 'Stale or incomplete ANGLE component build.'
}
& python (Join-Path $root 'tests/verify_angle_sampler_build.py') --build
if ($LASTEXITCODE -ne 0) { throw 'ANGLE single-member/source verification failed.' }
$accesskit = Get-Content (Join-Path $PSScriptRoot 'engine-build/accesskit-fixed-review.json') -Raw | ConvertFrom-Json
& python (Join-Path $root 'tests/verify_accesskit_build_inputs.py') --workspace $root --manifest (Join-Path $PSScriptRoot 'engine-build/accesskit-fixed-inputs.json')
if ($LASTEXITCODE -ne 0) { throw 'Fixed AccessKit inputs failed verification.' }
$sdk = Join-Path $root '.godot/engine-build/deps/accesskit-root/accesskit-c-0.22.3/lib/windows/x86_64/msvc/static/accesskit.lib'
$fixed = Join-Path $root '.godot/engine-build/accesskit-fixed/source/target/x86_64-pc-windows-msvc/release/accesskit.lib'
$original = '298e80ac2837631fd5ed6ebffee3f61d622725459d64aebe1a6693dde11878e7'
if ((Get-FileHash $sdk).Hash.ToLowerInvariant() -ne $original -or (Get-FileHash $fixed).Hash.ToLowerInvariant() -ne $accesskit.build.librarySha256) { throw 'Unexpected AccessKit substitution bytes.' }
$inputs = Get-Content (Join-Path $PSScriptRoot 'engine-build/inputs.json') -Raw | ConvertFrom-Json
$inputs.anglePath = '.godot/engine-build/angle-fixed/bin'
$inputs | Add-Member accesskitReplacement ([ordered]@{
    archivePath='.godot/engine-build/archives/accesskit-c-0.22.3.zip'
    archiveEntry='accesskit-c-0.22.3/lib/windows/x86_64/msvc/static/accesskit.lib'
    originalSha256=$original; sha256=$accesskit.build.librarySha256
    sourceRevision=$accesskit.build.sourceRevision; rustVersion='1.97.1'
})
foreach ($library in $inputs.libraries) {
    if ($library.path.EndsWith('/static/accesskit.lib')) { $library.sha256=$accesskit.build.librarySha256 }
    if ($library.path.Contains('/deps/angle/')) {
        $name = Split-Path -Leaf $library.path
        if ($name -ne 'libANGLE.windows.x86_64.lib') {
            Copy-Item -LiteralPath (Join-Path $root $library.path) -Destination (Join-Path $angleFolder "bin/$name")
        } else { $library.sha256=$angleRecord.verification.librarySha256 }
        $library.path = ".godot/engine-build/angle-fixed/bin/$name"
        if ((Get-FileHash (Join-Path $root $library.path)).Hash.ToLowerInvariant() -ne $library.sha256) { throw 'ANGLE candidate library differs.' }
    }
}
$folder = Join-Path $root '.godot/engine-build/m10-integration'
$null = New-Item -ItemType Directory -Force $folder
$manifest = Join-Path $folder 'inputs.json'
[IO.File]::WriteAllText($manifest, ($inputs | ConvertTo-Json -Depth 10), [Text.UTF8Encoding]::new($false))
$backup = Join-Path $folder ("before-$Target-" + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory $backup
$saved = @()
$bin = [IO.Path]::GetFullPath((Join-Path $root '.godot/gsrc/bin')) + [IO.Path]::DirectorySeparatorChar
foreach ($suffix in @('.exe','.console.exe')) {
    $output = [IO.Path]::GetFullPath((Join-Path $bin "godot.windows.$Target.x86_64.mono$suffix"))
    if (!$output.StartsWith($bin, [StringComparison]::OrdinalIgnoreCase)) { throw 'Output backup escapes engine bin.' }
    if (Test-Path -LiteralPath $output) { $saved += $output; Move-Item -LiteralPath $output -Destination $backup }
}
$originalBytes = [IO.File]::ReadAllBytes($sdk)
try {
    Copy-Item -LiteralPath $fixed -Destination $sdk
    & (Join-Path $PSScriptRoot 'Build-PatchedGodot.ps1') -SourcePath (Join-Path $root '.godot/gsrc') -InputsPath $manifest -Target $Target -LinkageReport:$LinkageReport
    if ((Get-FileHash $sdk).Hash.ToLowerInvariant() -ne $accesskit.build.librarySha256) { throw 'Substituted SDK changed during build.' }
} catch {
    foreach ($output in $saved) { Copy-Item -LiteralPath (Join-Path $backup (Split-Path -Leaf $output)) -Destination $output }
    throw
} finally {
    [IO.File]::WriteAllBytes($sdk, $originalBytes)
    if ((Get-FileHash $sdk).Hash.ToLowerInvariant() -ne $original) { throw 'Original SDK restoration failed.' }
}
Write-Output "M10_NATIVE_INTEGRATION_PASS target=$Target backup=$backup"
