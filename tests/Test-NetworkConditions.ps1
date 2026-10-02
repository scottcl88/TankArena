param(
    [string]$GodotPath,
    [switch]$GraphicalClient,
    [ValidateRange(0,1000)][int]$DelayMilliseconds=80,
    [ValidateRange(0,500)][int]$JitterMilliseconds=40,
    [ValidateRange(0,30)][int]$LossPercent=10,
    [ValidateRange(1024,65532)][int]$Port=(Get-Random -Minimum 30000 -Maximum 59000)
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath=Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$ownedProcesses=[System.Collections.Generic.List[System.Diagnostics.Process]]::new()
$relayProject=Join-Path $PSScriptRoot 'TankArena.NetworkRelay\TankArena.NetworkRelay.csproj'
$relayDll=Join-Path $PSScriptRoot 'TankArena.NetworkRelay\bin\Debug\net10.0\TankArena.NetworkRelay.dll'
$prefix=Join-Path $projectRoot ".godot\conditions-$Port-"
function Start-Probe([string]$role,[int]$relayPort) {
    $log=Join-Path $projectRoot ".godot\network-conditions-$role.log"
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
    $engineArgs=@('--path', ('"'+$projectRoot+'"'), '--log-file', ('"'+$log+'"'), '--script','res://tests/network_conditions_smoke.gd','--',$role,"$Port","$relayPort")
    if (-not ($GraphicalClient -and $role -eq 'b')) { $engineArgs=@('--headless')+$engineArgs }
    $probe=Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $ownedProcesses.Add($probe)
    return $probe
}
function Start-Relay([string]$role,[int]$listenPort,[int]$seed) {
    $control=$prefix+$role+'-control'
    $stats=$prefix+$role+'-stats.json'
    $relayArgs=@(('"'+$relayDll+'"'), "$listenPort","$Port","$DelayMilliseconds","$JitterMilliseconds","$LossPercent","$seed", ('"'+$control+'"'), ('"'+$stats+'"'))
    $probe=Start-Process -FilePath 'dotnet' -ArgumentList $relayArgs -WindowStyle Hidden -PassThru -RedirectStandardOutput ($prefix+$role+'-relay.out') -RedirectStandardError ($prefix+$role+'-relay.err')
    # Retain the native handle so Windows PowerShell can retrieve the exit code after shutdown.
    $null=$probe.Handle
    $ownedProcesses.Add($probe)
    return $probe
}
function Complete-Probe($probe,[string]$role) {
    if (-not $probe.WaitForExit(55000)) { throw "$role timed out" }
    $probe.Refresh()
    $log=Get-Content -LiteralPath (Join-Path $projectRoot ".godot\network-conditions-$role.log") -Raw
    if ($probe.ExitCode -ne 0 -or $log -notmatch "NETWORK_CONDITIONS_PASS $role" -or $log -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw "$role failed: $log" }
    Write-Output "NETWORK_CONDITIONS_PASS $role"
}
try {
    dotnet build $relayProject
    if ($LASTEXITCODE -ne 0) { throw 'Relay build failed' }
    foreach ($name in @('listening','a-ready','b-ready','go','a-driven','b-fired','quiet','a-quiet','blackout','a-blackout-start','resume','a-neutral','recovered','a-recovered','hit','dead','b-dead','respawn','b-respawn','partition','isolated','a-dropped','b-isolated','reconnect','a-returned','final','a-final','b-final','leave','metrics','a-control','b-control','a-stats.json','b-stats.json','a-stats.json.tmp','b-stats.json.tmp')) {
        $stagePath=$prefix+$name
        if (Test-Path -LiteralPath $stagePath) { Remove-Item -LiteralPath $stagePath }
    }
    $server=Start-Probe 'server' $Port
    $relayA=Start-Relay 'a' ($Port+1) 1729
    $relayB=Start-Relay 'b' ($Port+2) 31415
    $deadline=[DateTime]::UtcNow.AddSeconds(10)
    while ((-not (Test-Path -LiteralPath ($prefix+'listening')) -or -not (Test-Path -LiteralPath ($prefix+'a-stats.json')) -or -not (Test-Path -LiteralPath ($prefix+'b-stats.json'))) -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath ($prefix+'listening')) -or $relayA.HasExited -or $relayB.HasExited) { throw 'Server/relays did not become ready' }
    $clientA=Start-Probe 'a' ($Port+1)
    $clientB=Start-Probe 'b' ($Port+2)
    Complete-Probe $clientB 'b'
    Complete-Probe $clientA 'a'
    Complete-Probe $server 'server'
    foreach ($role in @('a','b')) {
        Set-Content -LiteralPath ($prefix+$role+'-control') -Value 'stop'
    }
    foreach ($relay in @($relayA,$relayB)) {
        if (-not $relay.WaitForExit(5000)) { throw 'Relay did not stop in time' }
        $relay.Refresh()
        if ($relay.ExitCode -ne 0) { throw "Relay exited with code $($relay.ExitCode)" }
    }
    foreach ($role in @('a','b')) {
        $stats=Get-Content -LiteralPath ($prefix+$role+'-stats.json') -Raw | ConvertFrom-Json
        if ($stats.SentUp -le 0 -or $stats.SentDown -le 0 -or ($LossPercent -gt 0 -and ($stats.DroppedUp -le 0 -or $stats.DroppedDown -le 0)) -or $stats.QueueOverflow -ne 0 -or $stats.MaximumQueue -gt 2048) { throw "Invalid relay metrics: $role" }
        if ($JitterMilliseconds -gt 0 -and ($stats.ReorderedUp+$stats.ReorderedDown) -eq 0) { throw "Jitter did not reorder packets: $role" }
        Write-Output "RELAY_METRICS $role $($stats | ConvertTo-Json -Compress)"
    }
    Write-Output (Get-Content -LiteralPath ($prefix+'metrics') -Raw)
} finally {
    foreach ($probe in $ownedProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
