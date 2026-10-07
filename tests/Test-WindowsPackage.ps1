# Layout/hash validation is read-only. Startup/PlayerFlow explicitly launch exported games.
param(
    [Parameter(Mandatory)][string]$PackagePath,
    [switch]$Startup,
    [switch]$PlayerFlow,
    [switch]$AllowLegacyWithoutNotices,
    [switch]$AllowLegacyWithoutPrivacy,
    [string]$GodotPath
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$PackagePath = (Resolve-Path -LiteralPath $PackagePath).Path.TrimEnd('\')
$manifestPath = Join-Path $PackagePath 'build-manifest.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($manifest.schemaVersion -ne 1 -or $manifest.target -ne 'windows-x64') { throw 'Unexpected package manifest.' }
$files = @(Get-ChildItem -LiteralPath $PackagePath -Recurse -File -Force)
$relativePaths = @($files | ForEach-Object { $_.FullName.Substring($PackagePath.Length + 1).Replace('\', '/') })
foreach ($name in @('TankArena.exe', 'TankArena.pck', 'READ_ME.txt')) {
    if ($relativePaths -cnotcontains $name) { throw "Package is missing $name." }
}
foreach ($name in @('TankArena.dll', 'GodotSharp.dll', 'coreclr.dll', 'hostfxr.dll')) {
    if (@($files | Where-Object { $_.Name -ieq $name }).Count -eq 0) { throw "Export is missing runtime file $name." }
}
$runtimeConfigs = @($files | Where-Object { $_.Name -eq 'TankArena.runtimeconfig.json' })
if ($runtimeConfigs.Count -ne 1) { throw 'Expected one game runtime configuration.' }
$runtime = Get-Content -LiteralPath $runtimeConfigs[0].FullName -Raw | ConvertFrom-Json
if (-not ($runtime.runtimeOptions.PSObject.Properties.Name -contains 'includedFrameworks')) {
    throw 'Export must include its .NET runtime, rather than depend on an installed runtime.'
}
$manifestFiles = @($manifest.files)
$recordedPaths = @($manifestFiles | ForEach-Object { $_.path })
if (@($recordedPaths | Sort-Object -Unique).Count -ne $recordedPaths.Count) { throw 'Duplicate manifest paths.' }
if ($manifestFiles.Count -ne $files.Count - 1) { throw 'Package inventory count mismatch.' }
foreach ($entry in $manifestFiles) {
    if ($entry.path -notmatch '^[^:\\]+$' -or $entry.path.StartsWith('/') -or $entry.path.Split('/') -contains '..') {
        throw 'Manifest contains an unsafe relative path.'
    }
    if ($relativePaths -cnotcontains $entry.path -or $entry.path -eq 'build-manifest.json') { throw "Unexpected manifest entry: $($entry.path)" }
    $filePath = Join-Path $PackagePath $entry.path
    if ((Get-Item -LiteralPath $filePath).Length -ne $entry.bytes -or
        (Get-FileHash -LiteralPath $filePath -Algorithm SHA256).Hash -ine $entry.sha256) { throw "Package file changed: $($entry.path)" }
}
Write-Host 'Package layout, self-contained runtime declaration and SHA-256 inventory pass.'
if ($manifest.PSObject.Properties.Name -contains 'privacyReview') {
    if ($manifest.privacyReview -ne 'prototype-2026-10-03') { throw 'Unknown package privacy review.' }
    & (Join-Path (Split-Path -Parent $PSScriptRoot) 'packaging\Stage-PlayerPrivacy.ps1') -PackagePath $PackagePath -VerifyOnly
} else {
    if (-not $AllowLegacyWithoutPrivacy) { throw 'Package lacks reviewed privacy information. Use -AllowLegacyWithoutPrivacy only for historical local evidence.' }
    Write-Host 'Historical package has no reviewed privacy information; distribution review remains pending.'
}
if ($manifest.PSObject.Properties.Name -contains 'noticeInventory') {
    $inventory = switch ($manifest.noticeInventory) {
        'godot-4.7.2-dotnet-10.0.12-windows-x64' { 'official' }
        'godot-4.7.2-m10-native-dotnet-10.0.12-windows-x64' { 'm10-native' }
        default { throw 'Unknown package notice inventory.' }
    }
    & (Join-Path (Split-Path -Parent $PSScriptRoot) 'packaging\Stage-ThirdPartyNotices.ps1') -PackagePath $PackagePath -VerifyOnly -Inventory $inventory
} else {
    if (-not $AllowLegacyWithoutNotices) { throw 'Package lacks reviewed notices. Use -AllowLegacyWithoutNotices only for historical local evidence.' }
    Write-Host 'Historical package has no reviewed notice inventory; distribution review remains pending.'
}
# The official pinned templates omit optional Agility/PIX DLLs. Godot can use
# Windows' Direct3D runtime; graphical launch is the actual renderer check.
if (@($files | Where-Object { $_.Name -ieq 'D3D12Core.dll' }).Count -eq 0) {
    Write-Host 'No bundled Agility SDK: graphical validation must confirm the Windows D3D12 runtime works.'
}
if (-not $Startup -and -not $PlayerFlow) { return }

$projectRoot = Split-Path -Parent $PSScriptRoot
$logFolder = Join-Path $projectRoot '.godot'
New-Item -ItemType Directory -Path $logFolder -Force | Out-Null
$runFolder = Join-Path $logFolder ('packaged-check-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runFolder | Out-Null
$qaPath = Join-Path $runFolder 'QA build with spaces'
$normalPath = Join-Path $runFolder 'Normal build with spaces'
if ($Startup) { Copy-Item -LiteralPath $PackagePath -Destination $normalPath -Recurse }
$qaIdentity = 'TankArena-M9-QA-' + [Guid]::NewGuid().ToString('N')
& (Join-Path $PSScriptRoot 'New-WindowsQaPackage.ps1') -PackagePath $PackagePath -Destination $qaPath -QaIdentity $qaIdentity -GodotPath $GodotPath
$owned = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-PackagedProbe([string]$Name, [string[]]$UserArguments, [switch]$Headless, [switch]$NormalPackage) {
    $logPath = Join-Path $runFolder ($Name + '.log')
    $arguments = @('--log-file', ('"' + $logPath + '"'))
    if ($Headless) { $arguments = @('--headless') + $arguments }
    $launchFolder = $qaPath
    if ($NormalPackage) { $launchFolder = $normalPath; $arguments += @('--quit-after', '90') }
    $arguments += @('--') + $UserArguments + @('--no-player-settings')
    $process = Start-Process -FilePath (Join-Path $launchFolder 'TankArena.exe') -WorkingDirectory $launchFolder -ArgumentList $arguments -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $runFolder ($Name + '-stdout.log')) -RedirectStandardError (Join-Path $runFolder ($Name + '-stderr.log'))
    $owned.Add($process)
    $null = $process.Handle
    return $process
}
function Assert-PackagedProbe([System.Diagnostics.Process]$Process, [string]$Name, [string]$Marker, [int]$TimeoutMilliseconds) {
    if (-not $Process.WaitForExit($TimeoutMilliseconds)) { throw "Packaged $Name timed out. Logs: $runFolder" }
    $Process.Refresh()
    $logPath = Join-Path $runFolder ($Name + '.log')
    if (-not (Test-Path -LiteralPath $logPath)) { throw "Packaged $Name did not create a log. Diagnostics: $runFolder" }
    $log = Get-Content -LiteralPath $logPath -Raw
    if ($Process.ExitCode -ne 0 -or $log -notmatch $Marker -or $log -match '(?m)^(SCRIPT ERROR|ERROR|WARNING):') {
        throw "Packaged $Name failed. Log: $logPath"
    }
    Write-Host "Packaged $Name passes. Log: $logPath"
}
try {
    if ($Startup) {
        $normalProbe = Start-PackagedProbe -Name 'normal-launch' -UserArguments @() -NormalPackage
        Assert-PackagedProbe $normalProbe 'normal-launch' 'D3D12.*Forward Mobile' 30000
        $startupProbe = Start-PackagedProbe -Name 'startup' -UserArguments @('startup') -Headless
        Assert-PackagedProbe $startupProbe 'startup' 'PACKAGED_STARTUP_PASS' 30000
    }
    if ($PlayerFlow) {
        # Let the OS select distinct loopback UDP ports. Keep them reserved until launch.
        $reservations = [System.Collections.Generic.List[System.Net.Sockets.UdpClient]]::new()
        $ports = [System.Collections.Generic.List[int]]::new()
        try {
            for ($index = 0; $index -lt 2; $index++) {
                $reservation = [System.Net.Sockets.UdpClient]::new([System.Net.IPEndPoint]::new([System.Net.IPAddress]::Loopback, 0))
                $reservations.Add($reservation)
                $ports.Add($reservation.Client.LocalEndPoint.Port)
            }
        } finally {
            foreach ($reservation in $reservations) { $reservation.Dispose() }
        }
        # Another process could claim a released port; fixture startup must fail visibly.
        $helper = Start-PackagedProbe -Name 'helper' -UserArguments @('helper', "$($ports[1])", ('"' + $runFolder + '"')) -Headless
        $readyPath = Join-Path $runFolder 'helper-ready'
        $deadline = [DateTime]::UtcNow.AddSeconds(12)
        while (-not (Test-Path -LiteralPath $readyPath) -and -not $helper.HasExited -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 100 }
        if (-not (Test-Path -LiteralPath $readyPath)) { throw "Packaged helper did not start. Logs: $runFolder" }
        $player = Start-PackagedProbe -Name 'player-flow' -UserArguments @('player', "$($ports[0])", "$($ports[1])", ('"' + $runFolder + '"'))
        Assert-PackagedProbe $player 'player-flow' 'PACKAGED_PLAYER_FLOW_PASS' 60000
        Assert-PackagedProbe $helper 'helper' 'PACKAGED_HELPER_PASS' 10000
    }
} finally {
    foreach ($process in $owned) {
        $process.Refresh()
        if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue }
        $process.Dispose()
    }
}

# Reread the inventory after all owned processes exit; probes must not alter the package.
& $PSCommandPath -PackagePath $PackagePath -AllowLegacyWithoutPrivacy:$AllowLegacyWithoutPrivacy -AllowLegacyWithoutNotices:$AllowLegacyWithoutNotices
if ($Startup) { & $PSCommandPath -PackagePath $normalPath -AllowLegacyWithoutPrivacy:$AllowLegacyWithoutPrivacy -AllowLegacyWithoutNotices:$AllowLegacyWithoutNotices }
