param([string]$GodotPath)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$log = Join-Path $projectRoot '.godot\host-stability.log'
$port = Get-Random -Minimum 30000 -Maximum 58000
$arguments = @('--path',('"'+$projectRoot+'"'),'--log-file',('"'+$log+'"'),'--script','res://tests/host_stability_smoke.gd','--',"$port",'--no-player-settings')
$probe = Start-Process -FilePath $GodotPath -ArgumentList $arguments -WindowStyle Hidden -PassThru
try {
    $null = $probe.Handle
    if (-not $probe.WaitForExit(35000)) { throw 'Host stability probe timed out' }
    $probe.Refresh()
    $content = Get-Content -LiteralPath $log -Raw
    if ($probe.ExitCode -ne 0 -or $content -notmatch 'HOST_STABILITY_PASS' -or $content -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw $content }
    $content -split "`n" | Where-Object { $_ -match '^HOST_STABILITY_' } | Write-Output
} finally {
    $probe.Refresh()
    if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force }
    $probe.Dispose()
}
