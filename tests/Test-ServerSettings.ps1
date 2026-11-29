param([string]$GodotPath, [switch]$GraphicalClient)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$ownedProcesses = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-Probe([string]$role, [string[]]$userArgs, [string]$log, [switch]$Production) {
    $engineArgs = @('--path', ('"' + $projectRoot + '"'), '--log-file', ('"' + $log + '"'))
    if (-not ($GraphicalClient -and $role -eq 'client')) { $engineArgs += '--headless' }
    if ($Production) { $engineArgs += 'res://scenes/multiplayer.tscn' }
    else { $engineArgs += @('--script', 'res://tests/server_settings_smoke.gd') }
    $engineArgs += '--'
    foreach ($arg in $userArgs) { $engineArgs += ('"' + $arg + '"') }
    $probe = Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $null = $probe.Handle
    $ownedProcesses.Add($probe)
    return $probe
}
function Complete-Probe($probe, [string]$log, [int]$exitCode, [string]$marker) {
    if (-not $probe.WaitForExit(30000)) { throw "Probe timed out: $log" }
    $probe.Refresh()
    $output = Get-Content -LiteralPath $log -Raw
    if ($probe.ExitCode -ne $exitCode -or $output -notmatch $marker -or $output -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') {
        throw "Probe failed: $output"
    }
    Write-Output $marker
}
try {
    foreach ($bots in @($false, $true)) {
        $port = Get-Random -Minimum 30000 -Maximum 59000
        foreach ($name in @('listening', 'population', 'client-done')) {
            $stagePath = Join-Path $projectRoot ".godot\settings-$port-$name"
            if (Test-Path -LiteralPath $stagePath) { Remove-Item -LiteralPath $stagePath }
        }
        $configPath = Join-Path $projectRoot ".godot\server settings $port.json"
        @{formatVersion=1; bindAddress='127.0.0.1'; port=$port; roundSeconds=6; scoreTarget=17; intermissionSeconds=2; enableBots=$bots} |
            ConvertTo-Json | Set-Content -LiteralPath $configPath -Encoding ASCII
        $serverLog = Join-Path $projectRoot ".godot\server-settings-$port-server.log"
        $clientLog = Join-Path $projectRoot ".godot\server-settings-$port-client.log"
        $server = Start-Probe 'server' @('--server-config', $configPath) $serverLog
        $stage = Join-Path $projectRoot ".godot\settings-$port-listening"
        $deadline = [DateTime]::UtcNow.AddSeconds(10)
        while (-not (Test-Path -LiteralPath $stage) -and [DateTime]::UtcNow -lt $deadline -and -not $server.HasExited) { Start-Sleep -Milliseconds 100 }
        if (-not (Test-Path -LiteralPath $stage)) { throw "Configured server startup failed: $(Get-Content -LiteralPath $serverLog -Raw)" }
        $client = Start-Probe 'client' @('--join', '127.0.0.1', "$port") $clientLog
        Complete-Probe $client $clientLog 0 'SERVER_SETTINGS_PASS client'
        Complete-Probe $server $serverLog 0 'SERVER_SETTINGS_PASS server'
    }
    $checkLog = Join-Path $projectRoot '.godot\server-settings-check.log'
    $check = Start-Probe 'check' @('--check-server-config', (Join-Path $projectRoot 'config\server.example.json')) $checkLog -Production
    Complete-Probe $check $checkLog 0 'SERVER_CONFIG_VALID'
    foreach ($invalid in @('{"formatVersion":1,"scoreTarget":0}', '{"formatVersion":1,"scroeTarget":5}')) {
        $badPath = Join-Path $projectRoot '.godot\invalid server settings.json'
        $invalid | Set-Content -LiteralPath $badPath -Encoding ASCII
        $badLog = Join-Path $projectRoot '.godot\server-settings-invalid.log'
        $bad = Start-Probe 'invalid' @('--server-config', $badPath) $badLog -Production
        Complete-Probe $bad $badLog 1 'SERVER_CONFIG_FAILED'
        if ((Get-Content -LiteralPath $badLog -Raw) -match 'SERVER_CONFIG_STARTED|state=Listening') { throw 'Invalid settings opened a server' }
    }
} finally {
    foreach ($probe in $ownedProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
