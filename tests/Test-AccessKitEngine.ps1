param([Parameter(Mandatory)][string]$GodotPath, [Parameter(Mandatory)][string]$BuildRecordPath, [string]$FixtureExecutable)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$engine = (Resolve-Path -LiteralPath $GodotPath).Path
$record = Get-Content -LiteralPath $BuildRecordPath -Raw | ConvertFrom-Json
$hash = (Get-FileHash $engine).Hash.ToLowerInvariant()
if (!$record.completed -or $record.configureOnly -or $record.accesskitReplacement.rustVersion -ne '1.97.1' -or
    @($record.outputs | Where-Object { $_.name -eq (Split-Path -Leaf $engine) -and $_.sha256 -eq $hash }).Count -ne 1) {
    throw 'Accessibility probe requires a matching completed fixed-library engine build.'
}
$folder = Join-Path $root ('.godot/accesskit-engine-qa-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $folder
& (Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/18/BuildTools/Common7/Tools/Launch-VsDevShell.ps1') -Arch amd64 -HostArch amd64 -SkipAutomaticLocation
Push-Location $folder
try {
    & cl.exe /nologo /W4 /WX /EHsc /MD /std:c++17 (Join-Path $PSScriptRoot 'accesskit_uia_probe.cpp') /Fe:client.exe /link ole32.lib oleaut32.lib uuid.lib user32.lib
    if ($LASTEXITCODE -ne 0) { throw 'UI Automation client build failed.' }
} finally { Pop-Location }
$arguments = @('--accessibility','always','--accessibility-driver','accesskit')
if ($FixtureExecutable) {
    $fixture = (Resolve-Path -LiteralPath $FixtureExecutable).Path
    $boundary = [IO.Path]::GetFullPath((Join-Path $root '.godot')) + [IO.Path]::DirectorySeparatorChar
    if (!$fixture.StartsWith($boundary, [StringComparison]::OrdinalIgnoreCase) -or (Get-FileHash $fixture).Hash.ToLowerInvariant() -ne $hash) { throw 'Use an isolated fixture export matching the reviewed engine.' }
    $engine = $fixture
} elseif ($record.target -eq 'template_release') {
    throw 'Release-template accessibility requires an exported fixture; path overrides stay disabled.'
} else {
    $arguments = @('--path',('"'+$root+'"')) + $arguments + @('--script',('"'+(Join-Path $PSScriptRoot 'accesskit_engine_smoke.gd')+'"'))
}
$arguments += @('--','--no-player-settings')
$process = Start-Process -FilePath $engine -ArgumentList $arguments -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $folder 'engine.out') -RedirectStandardError (Join-Path $folder 'engine.err')
$client = $null
try {
    $client = Start-Process -FilePath (Join-Path $folder 'client.exe') -ArgumentList @([string]$process.Id) -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $folder 'client.out') -RedirectStandardError (Join-Path $folder 'client.err')
    if (!$client.WaitForExit(20000)) { throw "Owned UI Automation query timeout: $folder" }
    $client.Refresh()
    if (!$process.WaitForExit(20000)) { throw "Accessibility engine timeout: $folder" }
    $process.Refresh()
    $log = [IO.File]::ReadAllText((Join-Path $folder 'engine.out')) + [IO.File]::ReadAllText((Join-Path $folder 'engine.err'))
    $clientLog = [IO.File]::ReadAllText((Join-Path $folder 'client.out')) + [IO.File]::ReadAllText((Join-Path $folder 'client.err'))
    if ($process.ExitCode -ne 0 -or $client.ExitCode -ne 0 -or $log -notmatch 'ACCESSKIT_ENGINE_INVOKE_PASS' -or
        $clientLog -notmatch 'ACCESSKIT_WINDOWS_UIA_PASS' -or $log -match '(?m)^(ERROR|WARNING|SCRIPT ERROR):') { throw "Native accessibility validation failed: $folder" }
    if ((Get-FileHash $engine).Hash.ToLowerInvariant() -ne $hash) { throw 'Accessibility engine changed during validation.' }
    [IO.File]::WriteAllText((Join-Path $folder 'report.json'), (@{engineSha256=$hash; target=$record.target; driver='accesskit'; mode='always'; namedButton=$true; nativeInvoke=$true; engineExitCode=$process.ExitCode; clientExitCode=$client.ExitCode} | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
    Write-Output "ACCESSKIT_ENGINE_INTEGRATION_PASS target=$($record.target) evidence=$folder"
} finally {
    foreach ($owned in @($client,$process)) {
        if ($owned) { if (!$owned.HasExited) { Stop-Process -Id $owned.Id -ErrorAction SilentlyContinue }; $owned.Dispose() }
    }
}
