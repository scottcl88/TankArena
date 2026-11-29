param([string]$GodotPath)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$port = Get-Random -Minimum 30000 -Maximum 58000
$owned = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-Probe([string]$role) {
    $log = Join-Path $projectRoot ".godot\unified-menu-$role.log"
    $engineArgs = @('--path',('"'+$projectRoot+'"'),'--log-file',('"'+$log+'"'),'--script','res://tests/unified_menu_smoke.gd','--',$role,"$port",'--no-player-settings')
    if ($role -eq 'helper') { $engineArgs = @('--headless') + $engineArgs }
    $process = Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $null = $process.Handle
    $owned.Add($process)
    return $process
}
try {
    $hostProbe = Start-Probe 'host'
    $ready = Join-Path $projectRoot ".godot\unified-$port-host-ready"
    $deadline = [DateTime]::UtcNow.AddSeconds(25)
    while (-not (Test-Path -LiteralPath $ready) -and -not $hostProbe.HasExited -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath $ready)) { throw (Get-Content (Join-Path $projectRoot '.godot\unified-menu-host.log') -Raw) }
    $helper = Start-Probe 'helper'
    foreach ($entry in @(@{Process=$hostProbe;Role='host'},@{Process=$helper;Role='helper'})) {
        if (-not $entry.Process.WaitForExit(35000)) { throw ($entry.Role+' timed out') }
        $entry.Process.Refresh()
        $logText = Get-Content (Join-Path $projectRoot ('.godot\unified-menu-'+$entry.Role+'.log')) -Raw
        $errors = @($logText -split "`n" | Where-Object { $_ -match '^(ERROR|SCRIPT ERROR|WARNING):' })
        # Only the host deliberately occupies a port, then proves cleanup and successful retry.
        $expectedError = "ERROR: Couldn't create an ENet host."
        $unexpected = @($errors | Where-Object { $entry.Role -ne 'host' -or $_.Trim() -ne $expectedError })
        $retryPassed = $entry.Role -ne 'host' -or ($logText -match 'UNIFIED_HOST_RETRY_PASS' -and $errors.Count -eq 1)
        if ($entry.Process.ExitCode -ne 0 -or $logText -notmatch ('UNIFIED_MENU_PASS '+$entry.Role) -or $unexpected.Count -gt 0 -or -not $retryPassed) { throw $logText }
        Write-Output ('UNIFIED_MENU_PASS '+$entry.Role)
    }
} finally {
    foreach ($process in $owned) { $process.Refresh(); if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }; $process.Dispose() }
}
