param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$inputs = Get-Content (Join-Path $root 'packaging/engine-build/accesskit-fixed-inputs.json') -Raw | ConvertFrom-Json
$review = Get-Content (Join-Path $root 'packaging/engine-build/accesskit-fixed-review.json') -Raw | ConvertFrom-Json
$original = Get-Content (Join-Path $root 'packaging/engine-build/accesskit-review.json') -Raw | ConvertFrom-Json
$base = Join-Path $root $inputs.buildDirectory
$header = Join-Path $base 'source/include'
function Assert-Hash([string]$Path, [string]$Hash) {
    if ((Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant() -ne $Hash) { throw "ABI probe input mismatch: $Path" }
}
Assert-Hash (Join-Path $header 'accesskit.h') $review.headerSha256
$probe = Join-Path $PSScriptRoot 'accesskit_abi_probe.cpp'
Assert-Hash $probe $review.staticAbiProbe.probeSha256
$libraries = @{
    baseline=(Join-Path $root '.godot/engine-build/deps/accesskit-root/accesskit-c-0.22.3/lib/windows/x86_64/msvc/static/accesskit.lib')
    fixed=(Join-Path $base 'source/target/x86_64-pc-windows-msvc/release/accesskit.lib')
}
Assert-Hash $libraries.baseline $original.staticLibrarySha256
Assert-Hash $libraries.fixed $review.build.librarySha256
& (Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/18/BuildTools/Common7/Tools/Launch-VsDevShell.ps1') -Arch amd64 -HostArch amd64 -SkipAutomaticLocation
Assert-Hash (Get-Command link.exe).Source $inputs.linkerSha256
foreach ($variant in @('baseline','fixed')) {
    $folder = Join-Path $base ("probe-$variant-" + [Guid]::NewGuid().ToString('N'))
    $null = New-Item -ItemType Directory -Path $folder
    Push-Location $folder
    try {
        & cl.exe /nologo /W4 /WX /EHsc /MD /std:c++17 "/external:I$header" /external:W0 $probe /Fe:probe.exe /link $libraries[$variant] uiautomationcore.lib runtimeobject.lib propsys.lib oleaut32.lib user32.lib userenv.lib ntdll.lib ole32.lib advapi32.lib ws2_32.lib bcrypt.lib dbghelp.lib
        if ($LASTEXITCODE -ne 0) { throw "ABI probe build failed: $variant" }
        & .\probe.exe
        if ($LASTEXITCODE -ne 0) { throw "ABI probe failed: $variant" }
    } finally { Pop-Location }
}
Write-Output 'ACCESSKIT_STATIC_ABI_COMPARISON_PASS'
