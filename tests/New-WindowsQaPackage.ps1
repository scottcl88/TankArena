# Copy a validated export and add probes to its resource pack, keeping all
# production EXE/DLL files byte-identical. Never use this copy for distribution.
param(
    [Parameter(Mandatory)][string]$PackagePath,
    [Parameter(Mandatory)][string]$Destination,
    [Parameter(Mandatory)][ValidatePattern('^TankArena-M9-QA-[a-f0-9]{32}$')][string]$QaIdentity,
    [string]$GodotPath
)
$ErrorActionPreference = 'Stop'
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe' }
if (Test-Path -LiteralPath $Destination) { throw 'QA destination already exists.' }
$projectRoot = Split-Path -Parent $PSScriptRoot
$qaParent = (Resolve-Path -LiteralPath (Split-Path -Parent $Destination)).Path
$allowedParent = (Resolve-Path -LiteralPath (Join-Path $projectRoot '.godot')).Path + '\'
if (-not ($qaParent + '\').StartsWith($allowedParent, [StringComparison]::OrdinalIgnoreCase)) { throw 'QA output must stay inside .godot.' }
& (Join-Path $PSScriptRoot 'Test-WindowsPackage.ps1') -PackagePath $PackagePath
$version = (& $GodotPath --version | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $version -notmatch '^4\.7\.2\.stable\.mono\.') { throw 'QA pack requires the pinned Godot .NET engine.' }
Copy-Item -LiteralPath $PackagePath -Destination $Destination -Recurse
$Destination = (Resolve-Path -LiteralPath $Destination).Path
$originalPack = (Resolve-Path -LiteralPath (Join-Path $PackagePath 'TankArena.pck')).Path
$qaPack = Join-Path $Destination 'TankArena.pck'
$logPath = Join-Path $qaParent ('qa-pack-' + [Guid]::NewGuid().ToString('N') + '.log')
$arguments = @('--headless', '--path', ('"' + $projectRoot + '"'), '--script', 'res://tests/build_packaged_qa.gd', '--', ('"' + $originalPack + '"'), ('"' + $qaPack + '"'), $QaIdentity)
$builder = Start-Process -FilePath $GodotPath -ArgumentList $arguments -WindowStyle Hidden -PassThru -RedirectStandardOutput $logPath -RedirectStandardError ($logPath + '.stderr')
try {
    $null = $builder.Handle
    if (-not $builder.WaitForExit(45000)) { throw "QA pack creation timed out: $logPath" }
    $builder.Refresh()
    $log = (Get-Content -LiteralPath $logPath -Raw) + (Get-Content -LiteralPath ($logPath + '.stderr') -Raw)
    if ($builder.ExitCode -ne 0 -or $log -notmatch 'PACKAGED_QA_BUILD_PASS' -or $log -match '(?m)^(ERROR|SCRIPT ERROR|WARNING|Unicode parsing error)') { throw "QA pack creation failed: $logPath" }
} finally {
    $builder.Refresh()
    if (-not $builder.HasExited) { Stop-Process -Id $builder.Id -Force }
    $builder.Dispose()
}
$manifest = Get-Content -LiteralPath (Join-Path $PackagePath 'build-manifest.json') -Raw | ConvertFrom-Json
foreach ($entry in $manifest.files) {
    if ($entry.path -eq 'TankArena.pck') { continue }
    if ((Get-FileHash -LiteralPath (Join-Path $Destination $entry.path) -Algorithm SHA256).Hash -ine $entry.sha256) {
        throw "QA copy changed a production binary/file: $($entry.path)"
    }
}
# Mark this deliberately modified copy clearly; the original manifest remains
# for comparison and must not be interpreted as certifying the QA resource pack.
[IO.File]::WriteAllText((Join-Path $Destination 'QA_ONLY.txt'), "QA resource pack; do not distribute.`r`nIdentity: $QaIdentity`r`n")
Write-Host "Isolated QA export ready: $Destination"
