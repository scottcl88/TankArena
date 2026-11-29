param()
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$folder = Join-Path $workspace '.godot/engine-build/angle-fixed'
$verifier = Join-Path $workspace 'tests/verify_angle_sampler_build.py'
if ($env:CL -or $env:_CL_ -or $env:SCONSFLAGS) { throw 'Inherited compiler/build overrides are not allowed.' }
& python $verifier
if ($LASTEXITCODE -ne 0) { throw 'ANGLE source/patch/wrapper verification failed.' }
$vs = 'C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools'
& (Join-Path $vs 'Common7/Tools/Launch-VsDevShell.ps1') -Arch amd64 -HostArch amd64 -SkipAutomaticLocation
$compiler = (Get-Command cl).Source
$archiver = (Get-Command lib).Source
$env:PYTHONPATH = Join-Path $workspace '.godot/engine-build/pythonpackages'
$env:TANKARENA_VC_ROOT = Join-Path $vs 'VC'
$env:SCONS_CACHE_MSVC_CONFIG = 'true'
$env:PYTHONIOENCODING = 'utf8'
Push-Location $folder
try {
    $null = New-Item -ItemType Directory -Force bin
    & python -m SCons "--site-dir=$PSScriptRoot/engine-build" platform=windows arch=x86_64 optimize=speed angle/src/compiler/translator/ParseContext.windows.x86_64.obj *> compile-sampler.log
    if ($LASTEXITCODE -ne 0 -or (Get-Content compile-sampler.log -Raw) -match '(?im)\b(?:warning|error) (?:C|LNK)\d+') { throw 'ANGLE sampler compilation failed or warned.' }
    & lib /nologo '/REMOVE:angle\src\compiler\translator\ParseContext.windows.x86_64.obj' /OUT:bin/without-sampler.lib ../deps/angle/libANGLE.windows.x86_64.lib *> assemble-remove.log
    if ($LASTEXITCODE -ne 0) { throw 'Archive member removal failed.' }
    & lib /nologo /OUT:bin/libANGLE.windows.x86_64.lib bin/without-sampler.lib angle/src/compiler/translator/ParseContext.windows.x86_64.obj *> assemble-add.log
    if ($LASTEXITCODE -ne 0) { throw 'Archive member insertion failed.' }
    & cl /nologo /EHsc /std:c++17 /MT /O2 /DANGLE_STATIC=1 /D_HAS_EXCEPTIONS=0 /Iangle/include "$workspace/tests/angle_sampler_probe.cpp" /Febin/angle_sampler_probe.exe /Fobin/angle_sampler_probe.obj /link bin/libANGLE.windows.x86_64.lib user32.lib advapi32.lib dxguid.lib d3d11.lib dxgi.lib *> test-sampler-build.log
    if ($LASTEXITCODE -ne 0) { throw 'Sampler probe build failed.' }
    $process = Start-Process -FilePath (Join-Path $folder 'bin/angle_sampler_probe.exe') -WindowStyle Hidden -PassThru -RedirectStandardOutput test-sampler-run.log -RedirectStandardError test-sampler-error.log
    if (!$process.WaitForExit(15000)) { Stop-Process -Id $process.Id -Force; throw 'Sampler probe timed out.' }
    if ($process.ExitCode -ne 0 -or (Get-Content test-sampler-run.log -Raw) -notmatch 'ANGLE_SAMPLER_TRANSLATION_PASS' -or (Get-Item test-sampler-error.log).Length) { throw 'Sampler probe failed.' }
    $result = & python $verifier --build
    if ($LASTEXITCODE -ne 0) { throw 'Single-member verification failed.' }
    $result
    $verification = ($result -replace '^ANGLE_SAMPLER_BUILD_PASS ', '') | ConvertFrom-Json
    [ordered]@{
        completed=$true; checkedUtc=[DateTime]::UtcNow.ToString('o')
        buildScriptSha256=(Get-FileHash $PSCommandPath).Hash.ToLowerInvariant()
        verifierSha256=(Get-FileHash $verifier).Hash.ToLowerInvariant()
        patchManifestSha256=(Get-FileHash (Join-Path $PSScriptRoot 'engine-patches/angle-sampler-order.json')).Hash.ToLowerInvariant()
        compilerSha256=(Get-FileHash $compiler).Hash.ToLowerInvariant()
        archiverSha256=(Get-FileHash $archiver).Hash.ToLowerInvariant()
        probeSha256=(Get-FileHash (Join-Path $workspace 'tests/angle_sampler_probe.cpp')).Hash.ToLowerInvariant()
        verification=$verification; shaderTranslationProbe='pass'
    } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath build-sampler.json -Encoding utf8
} finally { Pop-Location }
