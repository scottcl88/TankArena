param([string]$GodotPath, [switch]$GraphicalClient, [switch]$Launcher)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $GodotPath) { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe' }
$port = Get-Random -Minimum 30000 -Maximum 59000
$prefix = Join-Path $projectRoot ".godot\operator-$port-"
$serverLog = Join-Path $projectRoot '.godot\server-operator-server.log'
if ($Launcher) { $serverLog = Join-Path $projectRoot '.godot\dedicated-server.log' }
$configPath = Join-Path $projectRoot ".godot\operator settings $port.json"
$ownedProcesses = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
@{formatVersion=1; port=$port; map='causeway'} | ConvertTo-Json | Set-Content -LiteralPath $configPath -Encoding ASCII
foreach ($name in @('a-ready','a-two','b-ready','b-removed','refilled','b-returned','a-returned','remove-a','a-removed','remove-b-final','b-final-removed')) {
    if (Test-Path -LiteralPath ($prefix+$name)) { Remove-Item -LiteralPath ($prefix+$name) }
}
function Wait-For([scriptblock]$condition, [string]$message) {
    $deadline = [DateTime]::UtcNow.AddSeconds(15)
    while (-not (& $condition) -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 100 }
    if (-not (& $condition)) { throw "$message`n$(Get-Content -LiteralPath $serverLog -Raw -ErrorAction SilentlyContinue)" }
}
function Wait-Stage([string]$name) { Wait-For { Test-Path -LiteralPath ($prefix+$name) } "Missing stage $name" }
function Start-Client([string]$role) {
    $log = Join-Path $projectRoot ".godot\server-operator-$role.log"
    $engineArgs = @('--path', ('"'+$projectRoot+'"'), '--log-file', ('"'+$log+'"'), '--script', 'res://tests/server_operator_smoke.gd', '--', $role, "$port")
    if (-not ($GraphicalClient -and $role -eq 'a')) { $engineArgs = @('--headless') + $engineArgs }
    $probe = Start-Process -FilePath $GodotPath -ArgumentList $engineArgs -WindowStyle Hidden -PassThru
    $null = $probe.Handle
    $ownedProcesses.Add($probe)
    return $probe
}
function Send-Command([string]$command) { $server.StandardInput.WriteLine($command); $server.StandardInput.Flush() }
function Read-Status {
    $previous = @(Select-String -LiteralPath $serverLog -Pattern '^SERVER_STATUS ').Count
    Send-Command 'status'
    Wait-For { @(Select-String -LiteralPath $serverLog -Pattern '^SERVER_STATUS ').Count -gt $previous } 'Status command timed out'
    $line = (Select-String -LiteralPath $serverLog -Pattern '^SERVER_STATUS ' | Select-Object -Last 1).Line
    return $line.Substring('SERVER_STATUS '.Length) | ConvertFrom-Json
}
try {
    $start = [Diagnostics.ProcessStartInfo]::new()
    if ($Launcher) {
        $start.FileName = 'powershell.exe'
        $start.Arguments = '-NoProfile -ExecutionPolicy Bypass -File "'+(Join-Path $projectRoot 'Network-TankArena.ps1')+'" -GodotPath "'+$GodotPath+'" -ServerConfig "'+$configPath+'"'
    } else {
        $start.FileName = $GodotPath
        $start.Arguments = '--headless --path "'+$projectRoot+'" --log-file "'+$serverLog+'" res://scenes/multiplayer.tscn -- --server-config "'+$configPath+'"'
    }
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    if (Test-Path -LiteralPath $serverLog) { Remove-Item -LiteralPath $serverLog }
    $server = [Diagnostics.Process]::Start($start)
    $ownedProcesses.Add($server)
    $stdout = $server.StandardOutput.ReadToEndAsync()
    $stderr = $server.StandardError.ReadToEndAsync()
    Wait-For { (Test-Path -LiteralPath $serverLog) -and (Get-Content -LiteralPath $serverLog -Raw) -match 'SERVER_CONSOLE_READY' } 'Console did not start'
    if ($Launcher) {
        $children = @(Get-CimInstance Win32_Process -Filter "ParentProcessId = $($server.Id)" | Where-Object { $_.ExecutablePath -eq $GodotPath })
        if ($children.Count -ne 1) { throw 'Could not identify the owned launcher engine process' }
        $engine = [Diagnostics.Process]::GetProcessById($children[0].ProcessId)
        $ownedProcesses.Insert(0, $engine)
    }
    $status = Read-Status
    if ($status.humans -ne 0 -or $status.bots -ne 0 -or $status.map -ne 'Causeway' -or $status.state -ne 'Waiting') { throw 'Wrong empty-server status' }
    Send-Command 'help'
    Send-Command 'kick 1'
    Send-Command 'kick 2147483647'
    Send-Command 'kick 123abc'
    Send-Command 'status extra'
    Send-Command ('x'*10000)
    Send-Command 'status'
    Wait-For { @(Select-String -LiteralPath $serverLog -Pattern '^SERVER_COMMAND_REJECTED ').Count -eq 5 } 'Invalid commands were not rejected'
    $clientA = Start-Client 'a'
    $clientB = Start-Client 'b'
    Wait-Stage 'b-ready'
    Wait-Stage 'a-two'
    $status = Read-Status
    if ($status.humans -ne 2 -or $status.bots -ne 0 -or $status.state -ne 'Playing' -or $status.players.Count -ne 2) { throw 'Wrong populated status' }
    foreach ($player in $status.players) { if ($player.name -notlike 'Operator test *' -or $player.kills -ne 0 -or $player.deaths -ne 0) { throw 'Status lost names/scores' } }
    $firstB = [int](Get-Content -LiteralPath ($prefix+'b-ready'))
    Send-Command "kick $firstB"
    Wait-Stage 'b-removed'
    Wait-Stage 'refilled'
    Wait-Stage 'b-returned'
    Wait-Stage 'a-returned'
    Send-Command "kick $firstB"
    Wait-For { (Get-Content -LiteralPath $serverLog -Raw) -match "no connected human player with id=$firstB" } 'Stale ID was not rejected'
    $peerA = [int](Get-Content -LiteralPath ($prefix+'a-ready'))
    Set-Content -LiteralPath ($prefix+'remove-a') -Value 'ready'
    Send-Command "kick $peerA"
    Wait-Stage 'a-removed'
    Set-Content -LiteralPath ($prefix+'remove-b-final') -Value 'ready'
    $peerB = [int](Get-Content -LiteralPath ($prefix+'b-returned'))
    Send-Command "kick $peerB"
    Wait-Stage 'b-final-removed'
    Wait-For { (Read-Status).state -eq 'Waiting' } 'Empty server did not return to Waiting'
    $status = Read-Status
    if ($status.humans -ne 0 -or $status.bots -ne 0 -or $status.players.Count -ne 0) { throw 'Empty-server cleanup failed' }
    $server.StandardInput.Close()
    Wait-For { (Get-Content -LiteralPath $serverLog -Raw) -match 'SERVER_CONSOLE_INPUT_CLOSED' } 'EOF was not handled'
    if ($server.HasExited) { throw 'Closing console input stopped the server' }
    foreach ($entry in @(@($clientA,'a'), @($clientB,'b'))) {
        $probe = $entry[0]; $role = $entry[1]
        if (-not $probe.WaitForExit(10000)) { throw "Client $role did not finish" }
        $probe.Refresh()
        $log = Get-Content -LiteralPath (Join-Path $projectRoot ".godot\server-operator-$role.log") -Raw
        if ($probe.ExitCode -ne 0 -or $log -notmatch "SERVER_OPERATOR_PASS $role" -or $log -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') { throw $log }
        Write-Output "SERVER_OPERATOR_PASS $role"
    }
    $log = Get-Content -LiteralPath $serverLog -Raw
    if ($log -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):' -or @(Select-String -LiteralPath $serverLog -Pattern '^SERVER_PLAYER_REMOVED ').Count -ne 3) { throw $log }
    Write-Output 'SERVER_OPERATOR_PASS production-console'
} finally {
    foreach ($probe in $ownedProcesses) {
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue }
        $probe.Dispose()
    }
}
