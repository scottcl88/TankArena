param([string]$GodotPath,[ValidateRange(1024,65535)][int]$Port=(Get-Random -Minimum 30000 -Maximum 59000))
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath=Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$ownedProcesses=[System.Collections.Generic.List[System.Diagnostics.Process]]::new()
$prefix=Join-Path $projectRoot ".godot\m4-capacity-$Port-"
function Start-Probe([string]$role) {
    $log=Join-Path $projectRoot ".godot\m4-capacity-$role.log"
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
    $engineArgs=@('--headless','--path',('"'+$projectRoot+'"'),'--log-file',('"'+$log+'"'),'--script','res://tests/network_m4_capacity_smoke.gd','--',$role,"$Port")
    $probe=Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $null=$probe.Handle
    $ownedProcesses.Add($probe)
    return $probe
}
function Complete-Probe($probe,[string]$role) {
    if (-not $probe.WaitForExit(90000)) { throw "$role timed out" }
    $probe.Refresh()
    $log=Get-Content -LiteralPath (Join-Path $projectRoot ".godot\m4-capacity-$role.log") -Raw
    if ($probe.ExitCode -ne 0 -or $log -notmatch "M4_CAPACITY_PASS $role" -or $log -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw "$role failed: $log" }
    Write-Output "M4_CAPACITY_PASS $role"
}
try {
    foreach ($name in @('listening','full','ninth-rejected','fire','leave-two','six','six-observed','rejoin','full-again','done')) {
        $stage=$prefix+$name
        if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage }
    }
    foreach ($index in 1..8) {
        foreach ($name in @("joined-$index","observed-$index","fired-$index","final-$index")) {
            $stage=$prefix+$name
            if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage }
        }
    }
    foreach ($name in @('left-7','left-8')) { $stage=$prefix+$name; if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage } }
    $server=Start-Probe 'server'
    $deadline=[DateTime]::UtcNow.AddSeconds(10)
    while (-not (Test-Path -LiteralPath ($prefix+'listening')) -and [DateTime]::UtcNow -lt $deadline -and -not $server.HasExited) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath ($prefix+'listening'))) { throw 'Server did not become ready' }
    $clients=@{}
    foreach ($index in 1..8) {
        $clients["$index"]=Start-Probe "$index"
        $stage=$prefix+"joined-$index"
        $deadline=[DateTime]::UtcNow.AddSeconds(15)
        while (-not (Test-Path -LiteralPath $stage) -and [DateTime]::UtcNow -lt $deadline -and -not $clients["$index"].HasExited) { Start-Sleep -Milliseconds 50 }
        if (-not (Test-Path -LiteralPath $stage)) { throw "Client $index did not join" }
    }
    $clients['9']=Start-Probe '9'
    Complete-Probe $clients['9'] '9'
    $deadline=[DateTime]::UtcNow.AddSeconds(40)
    while (-not (Test-Path -LiteralPath ($prefix+'rejoin')) -and [DateTime]::UtcNow -lt $deadline -and -not $server.HasExited) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath ($prefix+'rejoin'))) { throw 'Capacity cycle did not reach rejoin' }
    Complete-Probe $clients['7'] '7'
    Complete-Probe $clients['8'] '8'
    $clients['7r']=Start-Probe '7r'
    $clients['8r']=Start-Probe '8r'
    foreach ($role in @('1','2','3','4','5','6','7r','8r')) { Complete-Probe $clients[$role] $role }
    Complete-Probe $server 'server'
} finally {
    foreach ($probe in $ownedProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
