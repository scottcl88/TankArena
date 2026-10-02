param([string]$GodotPath)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe' }
$port = Get-Random -Minimum 30000 -Maximum 59000
$settings = Join-Path $projectRoot ".godot\bookmark server $port.json"
$bookmarks = Join-Path $projectRoot ".godot\saved servers $port.json"
$ownedProcesses = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
@{formatVersion=1; port=$port; map='causeway'} | ConvertTo-Json | Set-Content -LiteralPath $settings -Encoding ASCII
try {
    $serverLog = Join-Path $projectRoot '.godot\saved-servers-server.log'
    if (Test-Path -LiteralPath $serverLog) { Remove-Item -LiteralPath $serverLog }
    if (Test-Path -LiteralPath $bookmarks) { Remove-Item -LiteralPath $bookmarks }
    $engineArgs = @('--headless','--path',('"'+$projectRoot+'"'),'--log-file',('"'+$serverLog+'"'),'res://scenes/multiplayer.tscn','--','--server-config',('"'+$settings+'"'))
    $server = Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $null = $server.Handle
    $ownedProcesses.Add($server)
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    while ((-not (Test-Path -LiteralPath $serverLog) -or (Get-Content -LiteralPath $serverLog -Raw) -notmatch 'NETWORK_LISTENING') -and [DateTime]::UtcNow -lt $deadline -and -not $server.HasExited) { Start-Sleep -Milliseconds 100 }
    if ($server.HasExited -or (Get-Content -LiteralPath $serverLog -Raw) -notmatch 'NETWORK_LISTENING') { throw 'Bookmark server failed' }
    foreach ($role in @('save','join','corrupt')) {
        if ($role -eq 'corrupt') { Set-Content -LiteralPath $bookmarks -Value 'broken' -NoNewline -Encoding ASCII }
        $log = Join-Path $projectRoot ".godot\saved-servers-$role.log"
        $engineArgs = @('--path',('"'+$projectRoot+'"'),'--log-file',('"'+$log+'"'),'--script','res://tests/saved_servers_smoke.gd','--',$role,"$port",('"'+$bookmarks+'"'))
        $probe = Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
        $null = $probe.Handle
        $ownedProcesses.Add($probe)
        if (-not $probe.WaitForExit(25000)) { throw "$role timed out" }
        $probe.Refresh()
        $output = Get-Content -LiteralPath $log -Raw
        if ($probe.ExitCode -ne 0 -or $output -notmatch "SAVED_SERVERS_PASS $role" -or $output -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw $output }
        Write-Output "SAVED_SERVERS_PASS $role"
    }
    if ((Get-Content -LiteralPath $serverLog -Raw) -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw 'Server log contains errors' }
} finally {
    foreach ($probe in $ownedProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
