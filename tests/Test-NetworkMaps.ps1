param([string]$GodotPath, [switch]$GraphicalClient)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$ownedProcesses = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-Probe([string]$role, [int]$port, [int]$mapId, [string]$configPath) {
    $log = Join-Path $projectRoot ".godot\network-maps-$mapId-$role.log"
    $engineArgs = @('--path', ('"'+$projectRoot+'"'), '--log-file', ('"'+$log+'"'), '--script', 'res://tests/network_maps_smoke.gd')
    if (-not ($GraphicalClient -and $role -eq 'a')) { $engineArgs += '--headless' }
    if ($role -eq 'server') { $engineArgs += @('--', '--server-config', ('"'+$configPath+'"')) }
    else { $engineArgs += @('--', $role, "$port", "$mapId") }
    $probe = Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $null = $probe.Handle
    $ownedProcesses.Add($probe)
    return $probe
}
function Complete-Probe($probe, [string]$role, [int]$mapId) {
    if (-not $probe.WaitForExit(45000)) { throw "$role map=$mapId timed out" }
    $probe.Refresh()
    $log = Get-Content -LiteralPath (Join-Path $projectRoot ".godot\network-maps-$mapId-$role.log") -Raw
    if ($probe.ExitCode -ne 0 -or $log -notmatch "NETWORK_MAPS_PASS $role map=$mapId" -or $log -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw $log }
    Write-Output "NETWORK_MAPS_PASS $role map=$mapId"
}
try {
    $mapNames = @('circuit', 'causeway', 'switchback')
    for ($mapId = 0; $mapId -lt 3; $mapId++) {
        $port = Get-Random -Minimum 30000 -Maximum 59000
        foreach ($name in @('listening', 'a-ready', 'two', 'a-two', 'b-two', 'both', 'b-first-left', 'rejoin', 'rejoined', 'b-rejoined', 'leave-again', 'b-left', 'a-left')) {
            $stagePath = Join-Path $projectRoot ".godot\maps-$port-$name"
            if (Test-Path -LiteralPath $stagePath) { Remove-Item -LiteralPath $stagePath }
        }
        $configPath = Join-Path $projectRoot ".godot\map settings $port.json"
        @{formatVersion=1; bindAddress='127.0.0.1'; port=$port; map=$mapNames[$mapId]} | ConvertTo-Json | Set-Content -LiteralPath $configPath -Encoding ASCII
        $server = Start-Probe 'server' $port $mapId $configPath
        $stage = Join-Path $projectRoot ".godot\maps-$port-listening"
        $deadline = [DateTime]::UtcNow.AddSeconds(10)
        while (-not (Test-Path -LiteralPath $stage) -and [DateTime]::UtcNow -lt $deadline -and -not $server.HasExited) { Start-Sleep -Milliseconds 100 }
        if (-not (Test-Path -LiteralPath $stage)) { throw (Get-Content -LiteralPath (Join-Path $projectRoot ".godot\network-maps-$mapId-server.log") -Raw) }
        $clientA = Start-Probe 'a' $port $mapId $configPath
        $clientB = Start-Probe 'b' $port $mapId $configPath
        Complete-Probe $clientB 'b' $mapId
        Complete-Probe $clientA 'a' $mapId
        Complete-Probe $server 'server' $mapId
    }
} finally {
    foreach ($probe in $ownedProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
