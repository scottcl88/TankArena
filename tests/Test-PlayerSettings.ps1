# Developer graphical probe; does not build or modify real player preferences.
param([string]$GodotPath)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$log = Join-Path $projectRoot ('.godot\player-settings-' + [Guid]::NewGuid().ToString('N') + '.log')
$arguments = @('--path', ('"' + $projectRoot + '"'), '--log-file', ('"' + $log + '"'), '--script',
    'res://tests/player_settings_smoke.gd', '--', '--no-player-settings')
$probe = Start-Process -FilePath $GodotPath -ArgumentList $arguments -WindowStyle Hidden -PassThru
try {
    $null = $probe.Handle
    if (-not $probe.WaitForExit(45000)) { throw "Player settings probe timed out. Log: $log" }
    $probe.Refresh()
    $content = Get-Content -LiteralPath $log -Raw
    if ($probe.ExitCode -ne 0 -or $content -notmatch 'PLAYER_SETTINGS_PASS' -or $content -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw $content }
    Write-Host 'PLAYER_SETTINGS_PASS'
} finally {
    $probe.Refresh()
    if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force }
    $probe.Dispose()
}
