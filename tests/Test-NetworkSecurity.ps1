param([string]$GodotPath)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64.exe' }
$engineVersion = (& $GodotPath --version | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $engineVersion -notmatch '^4\.7\.2\.stable\.mono\.') { throw 'Use pinned Godot .NET 4.7.2.' }
$runFolder = Join-Path $projectRoot ('.godot/security-check-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runFolder | Out-Null
$reservation = [Net.Sockets.UdpClient]::new([Net.IPEndPoint]::new([Net.IPAddress]::Loopback, 0))
$port = $reservation.Client.LocalEndPoint.Port
$reservation.Dispose() # Another process can race this release; startup failure remains visible.
$owned = [Collections.Generic.List[Diagnostics.Process]]::new()
function Start-Probe([string]$Role) {
    $logPath = Join-Path $runFolder ($Role + '.log')
    $arguments = @('--headless', '--path', ('"' + $projectRoot + '"'), '--log-file', ('"' + $logPath + '"'),
        '--script', 'res://tests/network_security_smoke.gd', '--', $Role, "$port", ('"' + $runFolder + '"'), '--no-player-settings')
    $process = Start-Process -FilePath $GodotPath -ArgumentList $arguments -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $runFolder ($Role + '-stdout.log')) -RedirectStandardError (Join-Path $runFolder ($Role + '-stderr.log'))
    $owned.Add($process)
    $null = $process.Handle
    return $process
}
function Assert-Probe([Diagnostics.Process]$Process, [string]$Role) {
    if (-not $Process.WaitForExit(45000)) { throw "$Role timed out. Logs: $runFolder" }
    $Process.Refresh()
    $log = Get-Content -LiteralPath (Join-Path $runFolder ($Role + '.log')) -Raw
    $diagnostics = $log + (Get-Content -LiteralPath (Join-Path $runFolder ($Role + '-stderr.log')) -Raw)
    if ($Process.ExitCode -ne 0 -or $log -notmatch "NETWORK_SECURITY_PASS $Role" -or
        $diagnostics -match '(?m)^(SCRIPT ERROR|ERROR|WARNING):' -or
        $log -match 'PLAYER_ROSTER_REJECTED|NETWORK_PHASE_REJECTED') { throw "$Role failed. Logs: $runFolder" }
    Write-Host "NETWORK_SECURITY_PASS $Role"
}
try {
    $server = Start-Probe 'server'
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    while (-not (Test-Path -LiteralPath (Join-Path $runFolder 'stage-listening')) -and -not $server.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 100
    }
    if (-not (Test-Path -LiteralPath (Join-Path $runFolder 'stage-listening'))) { throw "Server did not start. Logs: $runFolder" }
    $attacker = Start-Probe 'a'
    $observer = Start-Probe 'b'
    Assert-Probe $observer 'b'
    Assert-Probe $attacker 'a'
    Assert-Probe $server 'server'
    Write-Host "Network security regressions pass. Logs: $runFolder"
} finally {
    foreach ($process in $owned) {
        $process.Refresh()
        if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue }
        $process.Dispose()
    }
}
