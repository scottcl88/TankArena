param([string]$GodotPath, [switch]$GraphicalClient, [ValidateRange(1024,65534)][int]$Port = (Get-Random -Minimum 30000 -Maximum 60000))
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$ownedProcesses = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-Probe([string]$role) {
    $log = Join-Path $projectRoot ".godot\network-smoothing-$role.log"
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
    $engineArgs = @('--path', ('"'+$projectRoot+'"'), '--log-file', ('"'+$log+'"'), '--script', 'res://tests/network_smoothing_smoke.gd', '--', $role, "$Port", '--no-player-settings')
    if (-not ($GraphicalClient -and $role -eq 'b')) { $engineArgs = @('--headless') + $engineArgs }
    $probe = Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $ownedProcesses.Add($probe)
    return $probe
}
function Complete-Probe($probe,[string]$role) {
    if (-not $probe.WaitForExit(45000)) { throw "$role timed out" }
    $probe.Refresh()
    $log = Get-Content -LiteralPath (Join-Path $projectRoot ".godot\network-smoothing-$role.log") -Raw
    if ($probe.ExitCode -ne 0 -or $log -notmatch "NETWORK_SMOOTHING_PASS $role" -or $log -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw "$role failed: $log" }
    Write-Output "NETWORK_SMOOTHING_PASS $role"
}
try {
    foreach ($stageName in @('listening','a-ready','b-ready','go','driven','quiet','a-quiet','jump','jump-done','jump-quiet','a-jump-quiet','wall','wall-done','wall-quiet','correction-ready','corrected','a-corrected','b-seen')) {
        $stagePath = Join-Path $projectRoot ".godot\smoothing-$Port-$stageName"
        if (Test-Path -LiteralPath $stagePath) { Remove-Item -LiteralPath $stagePath }
    }
    $server = Start-Probe 'server'
    $stage = Join-Path $projectRoot ".godot\smoothing-$Port-listening"
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    while (-not (Test-Path -LiteralPath $stage) -and [DateTime]::UtcNow -lt $deadline -and -not $server.HasExited) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath $stage)) { throw 'Server did not become ready.' }
    $clientA = Start-Probe 'a'
    $clientB = Start-Probe 'b'
    Complete-Probe $clientB 'b'
    Complete-Probe $clientA 'a'
    Complete-Probe $server 'server'
} finally {
    foreach ($probe in $ownedProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
