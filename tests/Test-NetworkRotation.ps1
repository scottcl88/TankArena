param([string]$GodotPath, [switch]$GraphicalClient, [switch]$AdverseNetwork)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$ownedProcesses = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
$port = Get-Random -Minimum 30000 -Maximum 59000
$configPath = Join-Path $projectRoot ".godot\rotation settings $port.json"
$roundSeconds = if ($AdverseNetwork) { 8 } else { 5 }
@{formatVersion=1; port=$port; map='circuit'; mapRotation=@('circuit','causeway','switchback'); roundSeconds=$roundSeconds; intermissionSeconds=2; scoreTarget=1000} | ConvertTo-Json | Set-Content -LiteralPath $configPath -Encoding ASCII
function Start-Probe([string]$role) {
    $log = Join-Path $projectRoot ".godot\network-rotation-$role.log"
    $engineArgs = @('--path', ('"'+$projectRoot+'"'), '--log-file', ('"'+$log+'"'), '--script', 'res://tests/network_rotation_smoke.gd')
    if (-not ($GraphicalClient -and $role -eq 'a')) { $engineArgs += '--headless' }
    if ($role -eq 'server') { $engineArgs += @('--', '--server-config', ('"'+$configPath+'"')) }
    else {
        $joinPort = if ($AdverseNetwork) { $port + $(if ($role -eq 'a') { 1 } else { 2 }) } else { $port }
        $engineArgs += @('--', $role, "$port", "$joinPort")
    }
    $probe = Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $null = $probe.Handle
    $ownedProcesses.Add($probe)
    return $probe
}
try {
    if ($AdverseNetwork) {
        dotnet build (Join-Path $PSScriptRoot 'TankArena.NetworkRelay\TankArena.NetworkRelay.csproj')
        if ($LASTEXITCODE -ne 0) { throw 'Relay build failed' }
        $relayDll = Join-Path $PSScriptRoot 'TankArena.NetworkRelay\bin\Debug\net10.0\TankArena.NetworkRelay.dll'
        foreach ($role in @('a','b')) {
            $relayPort = $port + $(if ($role -eq 'a') { 1 } else { 2 })
            $seed = if ($role -eq 'a') { 1729 } else { 31415 }
            $relayPrefix = Join-Path $projectRoot ".godot\rotation-$port-$role-"
            $relayArgs = @(('"'+$relayDll+'"'), "$relayPort", "$port", '80', '40', '10', "$seed", ('"'+$relayPrefix+'control"'), ('"'+$relayPrefix+'stats.json"'))
            $relay = Start-Process -FilePath 'dotnet' -ArgumentList $relayArgs -WindowStyle Hidden -PassThru -RedirectStandardOutput ($relayPrefix+'relay.out') -RedirectStandardError ($relayPrefix+'relay.err')
            $null = $relay.Handle
            $ownedProcesses.Add($relay)
        }
    }
    $server = Start-Probe 'server'
    $stage = Join-Path $projectRoot ".godot\rotation-$port-listening"
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    while (-not (Test-Path -LiteralPath $stage) -and [DateTime]::UtcNow -lt $deadline -and -not $server.HasExited) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath $stage)) { throw (Get-Content -LiteralPath (Join-Path $projectRoot '.godot\network-rotation-server.log') -Raw) }
    $clientA = Start-Probe 'a'
    $clientB = Start-Probe 'b'
    foreach ($entry in @(@($clientB, 'b'), @($clientA, 'a'), @($server, 'server'))) {
        $probe = $entry[0]; $role = $entry[1]
        if (-not $probe.WaitForExit(45000)) { throw "$role rotation timed out" }
        $probe.Refresh()
        $log = Get-Content -LiteralPath (Join-Path $projectRoot ".godot\network-rotation-$role.log") -Raw
        if ($probe.ExitCode -ne 0 -or $log -notmatch "NETWORK_ROTATION_PASS $role" -or $log -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw $log }
        Write-Output "NETWORK_ROTATION_PASS $role"
    }
    if ($AdverseNetwork) {
        foreach ($role in @('a','b')) {
            $relayPrefix = Join-Path $projectRoot ".godot\rotation-$port-$role-"
            Set-Content -LiteralPath ($relayPrefix+'control') -Value 'stop'
        }
        foreach ($relay in @($ownedProcesses[0], $ownedProcesses[1])) {
            if (-not $relay.WaitForExit(5000)) { throw 'Relay did not stop' }
            $relay.Refresh()
            if ($relay.ExitCode -ne 0) { throw 'Relay failed' }
        }
        foreach ($role in @('a','b')) {
            $stats = Get-Content -LiteralPath (Join-Path $projectRoot ".godot\rotation-$port-$role-stats.json") -Raw | ConvertFrom-Json
            if ($stats.QueueOverflow -ne 0 -or $stats.DroppedUp -le 0 -or $stats.DroppedDown -le 0 -or ($stats.ReorderedUp+$stats.ReorderedDown) -eq 0) { throw "Invalid adverse-network metrics: $role" }
            Write-Output "ROTATION_RELAY_PASS $role overflow=$($stats.QueueOverflow)"
        }
    }
} finally {
    foreach ($probe in $ownedProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
