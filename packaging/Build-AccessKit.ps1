param([string]$InputsPath = (Join-Path $PSScriptRoot 'engine-build/accesskit-fixed-inputs.json'))
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$inputsFile = (Resolve-Path -LiteralPath $InputsPath).Path
$inputs = Get-Content -LiteralPath $inputsFile -Raw | ConvertFrom-Json
$base = [IO.Path]::GetFullPath((Join-Path $projectRoot $inputs.buildDirectory))
$boundary = [IO.Path]::GetFullPath((Join-Path $projectRoot '.godot')) + [IO.Path]::DirectorySeparatorChar
if (!$base.StartsWith($boundary, [StringComparison]::OrdinalIgnoreCase)) { throw 'AccessKit build must stay inside the ignored workspace.' }
& python (Join-Path $projectRoot 'tests/verify_accesskit_build_inputs.py') --workspace $projectRoot --manifest $inputsFile
if ($LASTEXITCODE -ne 0) { throw 'AccessKit build input verification failed.' }
function Assert-Hash([string]$Path, [string]$Hash) {
    if ((Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant() -ne $Hash) { throw "AccessKit executable mismatch: $Path" }
}
$rustc = Join-Path $base 'toolchain/bin/rustc.exe'
$cargo = Join-Path $base 'toolchain/bin/cargo.exe'
Assert-Hash $rustc $inputs.executables.rustc
Assert-Hash $cargo $inputs.executables.cargo
$version = @(& $rustc -Vv)
if ($LASTEXITCODE -ne 0 -or $version -notcontains "release: $($inputs.rustVersion)" -or $version -notcontains "commit-hash: $($inputs.rustCommit)") { throw 'Unexpected isolated Rust compiler.' }
$vs = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/18/BuildTools'
& (Join-Path $vs 'Common7/Tools/Launch-VsDevShell.ps1') -Arch amd64 -HostArch amd64 -SkipAutomaticLocation
$linker = (Get-Command link.exe -ErrorAction Stop).Source
Assert-Hash $linker $inputs.linkerSha256
# Remove inherited Cargo overrides; the exact source config and release profile govern this build.
foreach ($variable in @(Get-ChildItem Env: | Where-Object { $_.Name -match '^(CARGO_|RUSTFLAGS$|RUSTC$|RUSTC_WRAPPER$|RUSTC_WORKSPACE_WRAPPER$)' })) {
    Remove-Item -LiteralPath ('Env:' + $variable.Name)
}
$env:RUSTC = $rustc
$env:CARGO_HOME = Join-Path $base 'cargo-home'
$env:CARGO_TARGET_X86_64_PC_WINDOWS_MSVC_LINKER = $linker
if ((Test-Path (Join-Path $env:CARGO_HOME 'config')) -or (Test-Path (Join-Path $env:CARGO_HOME 'config.toml'))) { throw 'Unreviewed Cargo home configuration.' }
$ancestor = [IO.DirectoryInfo]::new($base)
while ($ancestor) {
    foreach ($name in @('config','config.toml')) {
        if (Test-Path -LiteralPath (Join-Path $ancestor.FullName ('.cargo/' + $name))) { throw 'Unreviewed ancestor Cargo configuration.' }
    }
    $ancestor = $ancestor.Parent
}
$arguments = @('rustc', '--target', 'x86_64-pc-windows-msvc', '--release', '--frozen', '--lib', '--crate-type', 'staticlib')
$record = [ordered]@{
    completed=$false; purpose='isolated candidate; native integration and distribution review pending'
    sourceRevision=$inputs.sourceRevision; inputManifestSha256=(Get-FileHash $inputsFile).Hash.ToLowerInvariant()
    buildScriptSha256=(Get-FileHash $PSCommandPath).Hash.ToLowerInvariant()
    verifierSha256=(Get-FileHash (Join-Path $projectRoot 'tests/verify_accesskit_build_inputs.py')).Hash.ToLowerInvariant()
    compiler=$version; linkerSha256=$inputs.linkerSha256; arguments=$arguments; startedUtc=[DateTime]::UtcNow.ToString('o')
}
$recordPath = Join-Path $base 'build-accesskit.json'
function Save-Record {
    [IO.File]::WriteAllText($recordPath, ($record | ConvertTo-Json -Depth 8), [Text.UTF8Encoding]::new($false))
}
Save-Record
Push-Location (Join-Path $base 'source')
try {
    & $cargo @arguments 2>&1 | Tee-Object -FilePath (Join-Path $base 'build-reproducible.log')
    if ($LASTEXITCODE -ne 0) { throw "AccessKit build failed: $LASTEXITCODE" }
    & $cargo tree --target x86_64-pc-windows-msvc --frozen --edges normal,build --prefix none | Out-File (Join-Path $base 'compiled-tree.txt') -Encoding utf8
    if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect selected dependency graph.' }
} finally { Pop-Location }
$review = Get-Content (Join-Path $PSScriptRoot 'engine-build/accesskit-review.json') -Raw | ConvertFrom-Json
$expected = @($review.components | ForEach-Object { "$($_.name) v$($_.version)" } | Sort-Object -Unique)
$observed = @(Get-Content (Join-Path $base 'compiled-tree.txt') | ForEach-Object { if ($_ -match '^([\w-]+ v[\d.]+)' -and $Matches[1] -ne 'accesskit-c v0.22.3') { $Matches[1] } } | Sort-Object -Unique)
if (@(Compare-Object $expected $observed).Count) { throw 'Selected AccessKit dependency versions differ from review.' }
$library = Join-Path $base 'source/target/x86_64-pc-windows-msvc/release/accesskit.lib'
$record.librarySha256=(Get-FileHash $library).Hash.ToLowerInvariant()
$record.libraryBytes=(Get-Item $library).Length
$record.selectedCrates=$observed.Count
$record.completed=$true
$record.finishedUtc=[DateTime]::UtcNow.ToString('o')
Save-Record
Write-Output "ACCESSKIT_FIXED_BUILD_PASS crates=$($observed.Count) sha256=$($record.librarySha256)"
