param([string]$GodotPath, [ValidateRange(1024, 65534)][int]$Port = (Get-Random -Minimum 30000 -Maximum 60000))
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$testProcesses = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-Probe([string]$role, [int]$testPort) {
    $log = Join-Path $projectRoot ".godot\network-$role.log"
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
    $engineArgs = @('--headless', '--path', ('"' + $projectRoot + '"'), '--log-file', ('"' + $log + '"'), '--script', 'res://tests/network_connection_smoke.gd', '--', $role, "$testPort")
    $probe = Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $testProcesses.Add($probe)
    return $probe
}
function Complete-Probe($probe, [string]$role) {
    if (-not $probe.WaitForExit(25000)) { throw "$role timed out" }
    $probe.Refresh()
    $log = Get-Content -LiteralPath (Join-Path $projectRoot ".godot\network-$role.log") -Raw
    # Godot logs this native error for the deliberately occupied-port probe.
    # Accept that exact line only; script exceptions and all other errors fail.
    $errorLines = @($log -split "`n" | Where-Object { $_ -match '^(SCRIPT ERROR|ERROR):' })
    $unexpected = @($errorLines | Where-Object { -not ($role -eq 'occupied' -and $_.Trim() -eq "ERROR: Couldn't create an ENet host.") })
    if ($probe.ExitCode -ne 0 -or $log -notmatch "NETWORK_SMOKE_PASS $role" -or $unexpected.Count -gt 0) { throw "$role failed: $log" }
    Write-Output "NETWORK_SMOKE_PASS $role"
}
try {
    $server = Start-Probe 'server' $Port
    $serverLog = Join-Path $projectRoot '.godot\network-server.log'
    $readyDeadline = [DateTime]::UtcNow.AddSeconds(10)
    do {
        Start-Sleep -Milliseconds 100
        $ready = (Test-Path -LiteralPath $serverLog) -and ((Get-Content -LiteralPath $serverLog -Raw) -match 'NETWORK_LISTENING')
    } while (-not $ready -and [DateTime]::UtcNow -lt $readyDeadline -and -not $server.HasExited)
    if (-not $ready) { throw 'Server did not start.' }
    $occupied = Start-Probe 'occupied' $Port
    Complete-Probe $occupied 'occupied'
    $mismatch = Start-Probe 'mismatch' $Port
    Complete-Probe $mismatch 'mismatch'
    $client = Start-Probe 'client' $Port
    Complete-Probe $client 'client'
    Complete-Probe $server 'server'
    # The just-stopped server port is known to have no listener.
    $timeout = Start-Probe 'timeout' $Port
    Complete-Probe $timeout 'timeout'
} finally {
    foreach ($probe in $testProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
