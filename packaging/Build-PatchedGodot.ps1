param(
    [Parameter(Mandatory)][string]$SourcePath,
    [Parameter(Mandatory)][string]$InputsPath,
    [ValidateSet('editor','template_debug','template_release')][string]$Target = 'editor',
    [ValidateRange(1,12)][int]$Jobs = 6,
    [switch]$ConfigureOnly,
    [switch]$LinkageReport
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$source = (Resolve-Path -LiteralPath $SourcePath).Path
$inputsFile = (Resolve-Path -LiteralPath $InputsPath).Path
$inputs = Get-Content -LiteralPath $inputsFile -Raw | ConvertFrom-Json
$replacement = $null
if ($inputs.PSObject.Properties.Name -contains 'accesskitReplacement') {
    $replacement = $inputs.accesskitReplacement
    $fixed = Get-Content (Join-Path $PSScriptRoot 'engine-build/accesskit-fixed-review.json') -Raw | ConvertFrom-Json
    if (!$fixed.build.completed -or $replacement.sha256 -ne $fixed.build.librarySha256 -or
        $replacement.archivePath -ne '.godot/engine-build/archives/accesskit-c-0.22.3.zip' -or
        $replacement.sourceRevision -ne $fixed.build.sourceRevision -or $replacement.rustVersion -ne '1.97.1' -or
        $replacement.originalSha256 -ne '298e80ac2837631fd5ed6ebffee3f61d622725459d64aebe1a6693dde11878e7' -or
        $replacement.archiveEntry -ne 'accesskit-c-0.22.3/lib/windows/x86_64/msvc/static/accesskit.lib') {
        throw 'Unreviewed AccessKit replacement.'
    }
}
$bundle = Join-Path $PSScriptRoot 'engine-patches'
$patchManifest = Get-Content (Join-Path $bundle 'svg-backport.json') -Raw | ConvertFrom-Json
$patch = Join-Path $bundle 'thorvg-svg-bounds.patch'
$guardManifest = Get-Content (Join-Path $bundle 'svg-loader-guard.json') -Raw | ConvertFrom-Json
$guardPatch = Join-Path $bundle 'godot-svg-size-guard.patch'
$editorManifest = Get-Content (Join-Path $bundle 'editor-doc-lifecycle.json') -Raw | ConvertFrom-Json
$editorPatch = Join-Path $bundle 'godot-editor-doc-lifecycle.patch'
$boundsManifest = Get-Content (Join-Path $bundle 'empty-bounds-guard.json') -Raw | ConvertFrom-Json
$boundsPatch = Join-Path $bundle 'thorvg-empty-bounds-guard.patch'
function Assert-Hash([string]$Path, [string]$Hash) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf) -or (Get-FileHash -LiteralPath $Path).Hash -ne $Hash) {
        throw "Engine build input mismatch: $Path"
    }
}
function Assert-ExtractedArchive([string]$ArchivePath, [string]$ExtractedPath, [string]$RelativeArchivePath) {
    $directory = [IO.Path]::GetFullPath($ExtractedPath) + [IO.Path]::DirectorySeparatorChar
    $zip = [IO.Compression.ZipFile]::OpenRead($ArchivePath)
    try {
        foreach ($entry in $zip.Entries) {
            if (!$entry.Name) { continue }
            $file = [IO.Path]::GetFullPath((Join-Path $directory $entry.FullName))
            if (!$file.StartsWith($directory, [StringComparison]::OrdinalIgnoreCase)) { throw 'Archive entry escapes extracted directory.' }
            $stream = $entry.Open()
            try { $expected = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
            finally { $stream.Dispose() }
            if ($replacement -and $RelativeArchivePath -eq $replacement.archivePath -and $entry.FullName -eq $replacement.archiveEntry) {
                if ($expected.ToLowerInvariant() -ne $replacement.originalSha256) { throw 'Replacement differs from publisher archive baseline.' }
                $expected = $replacement.sha256
            }
            Assert-Hash $file $expected
        }
    } finally { $zip.Dispose() }
}
$workspaceBuild = [IO.Path]::GetFullPath((Join-Path $projectRoot '.godot')) + [IO.Path]::DirectorySeparatorChar
if (!$source.StartsWith($workspaceBuild, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Custom engine source must be isolated under this workspace .godot directory.'
}
if ((& git -C $source rev-parse HEAD).Trim() -ne $patchManifest.godotCommit -or $LASTEXITCODE -ne 0) {
    throw 'Unexpected Godot source revision.'
}
Assert-Hash $patch $patchManifest.patchSha256
Assert-Hash (Join-Path $bundle 'THORVG_LICENSE.txt') $patchManifest.licenseSha256
if ($guardManifest.godotCommit -ne $patchManifest.godotCommit) { throw 'Caller guard targets a different engine.' }
Assert-Hash $guardPatch $guardManifest.patchSha256
Assert-Hash (Join-Path $projectRoot $guardManifest.licensePath) $guardManifest.licenseSha256
if ($editorManifest.godotCommit -ne $patchManifest.godotCommit) { throw 'Editor guard targets a different engine.' }
Assert-Hash $editorPatch $editorManifest.patchSha256
Assert-Hash (Join-Path $projectRoot $editorManifest.licensePath) $editorManifest.licenseSha256
if ($boundsManifest.godotCommit -ne $patchManifest.godotCommit) { throw 'Bounds guard targets a different engine.' }
Assert-Hash $boundsPatch $boundsManifest.patchSha256
Assert-Hash (Join-Path $projectRoot $boundsManifest.licensePath) $boundsManifest.licenseSha256
foreach ($archive in $inputs.archives) {
    $archivePath = Join-Path $projectRoot $archive.path
    Assert-Hash $archivePath $archive.sha256
    if ($archive.extractedPath) {
        Assert-ExtractedArchive $archivePath (Join-Path $projectRoot $archive.extractedPath) $archive.path
    }
}
foreach ($library in $inputs.libraries) {
    Assert-Hash (Join-Path $projectRoot $library.path) $library.sha256
}
foreach ($file in $inputs.files) {
    Assert-Hash (Join-Path $projectRoot $file.path) $file.sha256
}
$changed = @(& git -C $source diff HEAD --name-only)
if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect engine source.' }
$untracked = @(& git -C $source ls-files --others --exclude-standard)
if ($LASTEXITCODE -ne 0 -or $untracked.Count -or (Test-Path (Join-Path $source 'custom.py'))) {
    throw 'Unreviewed engine source/configuration inputs.'
}
if ($changed.Count -eq 0) {
    & (Join-Path $projectRoot 'tests/Test-ThorvgSvgBackport.ps1') -SourcePath $source
    & git -c core.autocrlf=false -c core.eol=lf -C $source apply -- $patch
    if ($LASTEXITCODE -ne 0) { throw 'Cannot apply reviewed backport.' }
} elseif (@($changed | Where-Object { $_ -notin $patchManifest.patched.PSObject.Properties.Name -and $_ -ne $guardManifest.sourceFile -and $_ -ne $editorManifest.sourceFile -and $_ -ne $boundsManifest.sourceFile }).Count) {
    throw 'Unreviewed engine source changes.'
}
foreach ($file in $patchManifest.patched.PSObject.Properties) {
    Assert-Hash (Join-Path $source $file.Name) $file.Value
}
$guardSource = Join-Path $source $guardManifest.sourceFile
if ((Get-FileHash $guardSource).Hash -eq $guardManifest.baselineSha256) {
    & git -c core.autocrlf=false -c core.eol=lf -C $source apply --check -- $guardPatch
    if ($LASTEXITCODE -ne 0) { throw 'Caller guard dry-run failed.' }
    & git -c core.autocrlf=false -c core.eol=lf -C $source apply -- $guardPatch
    if ($LASTEXITCODE -ne 0) { throw 'Caller guard application failed.' }
}
Assert-Hash $guardSource $guardManifest.patchedSha256
$editorSource = Join-Path $source $editorManifest.sourceFile
if ((Get-FileHash $editorSource).Hash -eq $editorManifest.baselineSha256) {
    & git -c core.autocrlf=false -c core.eol=lf -C $source apply --check -- $editorPatch
    if ($LASTEXITCODE -ne 0) { throw 'Editor guard dry-run failed.' }
    & git -c core.autocrlf=false -c core.eol=lf -C $source apply -- $editorPatch
    if ($LASTEXITCODE -ne 0) { throw 'Editor guard application failed.' }
}
Assert-Hash $editorSource $editorManifest.patchedSha256
$boundsSource = Join-Path $source $boundsManifest.sourceFile
if ((Get-FileHash $boundsSource).Hash -eq $boundsManifest.baselineSha256) {
    & git -c core.autocrlf=false -c core.eol=lf -C $source apply --check -- $boundsPatch
    if ($LASTEXITCODE -ne 0) { throw 'Bounds guard dry-run failed.' }
    & git -c core.autocrlf=false -c core.eol=lf -C $source apply -- $boundsPatch
    if ($LASTEXITCODE -ne 0) { throw 'Bounds guard application failed.' }
}
Assert-Hash $boundsSource $boundsManifest.patchedSha256
if ((dotnet --version).Trim() -ne '10.0.401' -or $LASTEXITCODE -ne 0) { throw 'Pinned .NET SDK unavailable.' }
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$vs = (& $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath).Trim()
if (!$vs) { throw 'Complete installed C++ Build Tools not found.' }
& (Join-Path $vs 'Common7/Tools/Launch-VsDevShell.ps1') -Arch amd64 -HostArch amd64 -SkipAutomaticLocation
$compiler = (Get-Command cl -ErrorAction Stop).Source
$env:PYTHONPATH = Join-Path $projectRoot $inputs.sconsPath
$env:SCONS_CACHE_MSVC_CONFIG = 'true'
$env:PYTHONIOENCODING = 'utf8'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:BUILD_NAME = 'tankarena-svg2'
$env:TANKARENA_VC_ROOT = Join-Path $vs 'VC'
$env:TANKARENA_MSGFMT_SOURCE = Join-Path $projectRoot $inputs.msgfmtSource
$python = (Get-Command python -ErrorAction Stop).Source
if ((& $python --version) -ne 'Python 3.14.7') { throw 'Reviewed Python 3.14.7 unavailable.' }
$msgfmtLauncher = Join-Path $projectRoot ($inputs.msgfmtPath + '/msgfmt.cmd')
$expectedLauncher = '@"' + $python + '" "' + (Join-Path $PSScriptRoot 'engine-build/msgfmt.py') + '" %*'
if (([IO.File]::ReadAllText($msgfmtLauncher)).Trim() -ne $expectedLauncher) { throw 'Unreviewed translation launcher.' }
$env:Path = (Join-Path $projectRoot $inputs.msgfmtPath) + ';' + $env:Path
$buildArguments = @('platform=windows', "target=$Target", 'arch=x86_64', 'module_mono_enabled=yes',
    'module_text_server_fb_enabled=no', 'd3d12=yes', 'angle=yes', 'accesskit=yes', 'winrt=yes',
    'use_pix=no', 'agility_sdk_path=', 'debug_symbols=no', 'lto=none', 'warnings=all', 'werror=yes',
    'mssdk_version=10.0.26100.0', "mesa_libs=$($inputs.mesaPath)",
    "angle_libs=$($inputs.anglePath)", "accesskit_sdk_path=$($inputs.accesskitPath)", "-j$Jobs",
    ('--site-dir=' + (Join-Path $PSScriptRoot 'engine-build')))
# Resolve build inputs before changing directory; only explicit workspace paths are used.
for ($i=0; $i -lt $buildArguments.Count; $i++) {
    if ($buildArguments[$i] -match '^(mesa_libs|angle_libs|accesskit_sdk_path)=(.+)$') {
        $buildArguments[$i] = $Matches[1] + '=' + (Join-Path $projectRoot $Matches[2])
    }
}
if ($ConfigureOnly) { $buildArguments += '-n' }
if ($LinkageReport) { $buildArguments += 'linkflags=/MAP /VERBOSE:LIB' }
$record = [ordered]@{
    godotCommit=$patchManifest.godotCommit; patchSha256=$patchManifest.patchSha256
    callerGuardSha256=$guardManifest.patchSha256
    editorLifecycleSha256=$editorManifest.patchSha256
    emptyBoundsSha256=$boundsManifest.patchSha256
    inputManifestSha256=(Get-FileHash $inputsFile).Hash.ToLowerInvariant()
    accesskitReplacement=$replacement
    compilerVersion=(Get-Item $compiler).VersionInfo.FileVersion
    compilerSha256=(Get-FileHash $compiler).Hash.ToLowerInvariant()
    dotnetSdk='10.0.401'; pythonVersion=(& python --version); sconsVersion='4.10.1'
    buildName=$env:BUILD_NAME; target=$Target; arguments=$buildArguments; configureOnly=$ConfigureOnly.IsPresent
    linkageReport=$LinkageReport.IsPresent
    compilerSelectionHookSha256=(Get-FileHash (Join-Path $PSScriptRoot 'engine-build/site_init.py')).Hash.ToLowerInvariant()
    buildScriptSha256=(Get-FileHash $PSCommandPath).Hash.ToLowerInvariant()
    msgfmtAdapterSha256=(Get-FileHash (Join-Path $PSScriptRoot 'engine-build/msgfmt.py')).Hash.ToLowerInvariant()
    msgfmtLauncherSha256=(Get-FileHash $msgfmtLauncher).Hash.ToLowerInvariant()
    startedUtc=[DateTime]::UtcNow.ToString('o'); completed=$false
}
$recordPath = Join-Path (Split-Path -Parent $inputsFile) ("build-$Target.json")
[IO.File]::WriteAllText($recordPath, ($record | ConvertTo-Json -Depth 8), [Text.UTF8Encoding]::new($false))
Push-Location $source
try {
    & python -m SCons @buildArguments
    if ($LASTEXITCODE -ne 0) { throw "Godot $Target build failed: $LASTEXITCODE" }
} finally { Pop-Location }
$record.completed=$true
$record.finishedUtc=[DateTime]::UtcNow.ToString('o')
if (!$ConfigureOnly) {
    $console = Join-Path $source ("bin/godot.windows.$Target.x86_64.mono.console.exe")
    $record.nativeVersion = (& $console --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $record.nativeVersion -ne '4.7.2.stable.mono.tankarena-svg2.ed1daf0bf') {
        throw 'Native build identification does not match the reviewed candidate.'
    }
    $record.outputs=@(Get-ChildItem (Join-Path $source 'bin') -Filter '*.exe' |
        Where-Object Name -like "*.$Target.*" | ForEach-Object {
            @{ name=$_.Name; sha256=(Get-FileHash $_.FullName).Hash.ToLowerInvariant(); bytes=$_.Length }
        })
    if (!$record.outputs.Count) { throw 'Successful build produced no expected executable.' }
}
[IO.File]::WriteAllText($recordPath, ($record | ConvertTo-Json -Depth 8), [Text.UTF8Encoding]::new($false))
Write-Host "PATCHED_GODOT_BUILD_PASS target=$Target configureOnly=$ConfigureOnly record=$recordPath"
