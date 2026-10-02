param(
    [ValidateRange(1024,65535)][int]$ListenPort=28741,
    [ValidateRange(1024,65535)][int]$ServerPort=28740,
    [ValidateRange(0,1000)][int]$DelayMilliseconds=80,
    [ValidateRange(0,500)][int]$JitterMilliseconds=40,
    [ValidateRange(0,100)][int]$LossPercent=10,
    [int]$Seed=1729
)
$ErrorActionPreference='Stop'
if ($ListenPort -eq $ServerPort) { throw 'Listen and server ports must differ.' }
$relayProject=Join-Path $PSScriptRoot 'tests\TankArena.NetworkRelay\TankArena.NetworkRelay.csproj'
$relayDll=Join-Path $PSScriptRoot 'tests\TankArena.NetworkRelay\bin\Debug\net10.0\TankArena.NetworkRelay.dll'
$control=Join-Path $PSScriptRoot ".godot\manual-relay-$ListenPort-control"
$stats=Join-Path $PSScriptRoot ".godot\manual-relay-$ListenPort-stats.json"
New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot '.godot') -Force | Out-Null
Set-Content -LiteralPath $control -Value 'resume'
dotnet build $relayProject
if ($LASTEXITCODE -ne 0) { throw 'Relay build failed.' }
Write-Output "Join 127.0.0.1:$ListenPort to reach your local server on $ServerPort. This diagnostic relay runs for up to two minutes; Ctrl+C stops it."
Write-Output "Control file: $control (resume, pause, or stop). Metrics: $stats"
dotnet $relayDll $ListenPort $ServerPort $DelayMilliseconds $JitterMilliseconds $LossPercent $Seed $control $stats
if ($LASTEXITCODE -ne 0) { throw 'Relay failed.' }
