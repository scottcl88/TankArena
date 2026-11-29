param([string]$GodotPath, [switch]$GraphicalClient, [ValidateRange(1024,65535)][int]$Port=(Get-Random -Minimum 30000 -Maximum 59000))
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath=Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$ownedProcesses=[System.Collections.Generic.List[System.Diagnostics.Process]]::new()
$prefix=Join-Path $projectRoot ".godot\bots-$Port-"
function Start-Probe([string]$role) {
    $log=Join-Path $projectRoot ".godot\network-bots-$role.log"
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
    $engineArgs=@('--path',('"'+$projectRoot+'"'),'--log-file',('"'+$log+'"'),'--script','res://tests/network_bots_smoke.gd','--',$role,"$Port")
    if (-not ($GraphicalClient -and $role -eq 'a')) { $engineArgs=@('--headless')+$engineArgs }
    $probe=Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $null=$probe.Handle
    $ownedProcesses.Add($probe)
    return $probe
}
function Complete-Probe($probe,[string]$role) {
    if (-not $probe.WaitForExit(60000)) { throw "$role timed out" }
    $probe.Refresh()
    $log=Get-Content -LiteralPath (Join-Path $projectRoot ".godot\network-bots-$role.log") -Raw
    if ($probe.ExitCode -ne 0 -or $log -notmatch "NETWORK_BOTS_PASS $role" -or $log -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw "$role failed: $log" }
    Write-Output "NETWORK_BOTS_PASS $role"
}
try {
    foreach ($name in @('listening','a-ready','bot-ready','human-dead','human-respawn','bot-dead','bot-respawn','a-lifecycle','join-b','b-ready','two-humans','a-two','b-two','b-left','bot-returned','a-returned','leave')) {
        $path=$prefix+$name
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
    $server=Start-Probe 'server'
    $deadline=[DateTime]::UtcNow.AddSeconds(10)
    while (-not (Test-Path -LiteralPath ($prefix+'listening')) -and [DateTime]::UtcNow -lt $deadline -and -not $server.HasExited) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath ($prefix+'listening'))) { throw 'Server did not become ready' }
    $clientA=Start-Probe 'a'
    $clientB=Start-Probe 'b'
    Complete-Probe $clientB 'b'
    Complete-Probe $clientA 'a'
    Complete-Probe $server 'server'
} finally {
    foreach ($probe in $ownedProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
