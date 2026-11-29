param(
    [string]$GodotPath,
    [switch]$Server,
    [string]$ServerConfig,
    [switch]$CheckServerConfig,
    [string]$Join,
    [string]$BindAddress = '127.0.0.1',
    [ValidateRange(1024, 65535)][int]$Port = 28740
)

$ErrorActionPreference = 'Stop'
if ($Server -and $Join) { throw 'Choose Server or Join, not both.' }
if ($ServerConfig -and ($Server -or $Join -or $PSBoundParameters.ContainsKey('BindAddress') -or $PSBoundParameters.ContainsKey('Port'))) {
    throw 'ServerConfig supplies the server role, bind address, and port; do not combine it with Server, Join, BindAddress, or Port.'
}
if ($CheckServerConfig -and -not $ServerConfig) { throw 'CheckServerConfig requires ServerConfig.' }
if ($ServerConfig) { $ServerConfig = (Resolve-Path -LiteralPath $ServerConfig).Path }
if (-not $GodotPath) {
    $godotCommand = Get-Command godot -ErrorAction SilentlyContinue
    if ($godotCommand) { $GodotPath = $godotCommand.Source }
    else { $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe' }
}
$engineVersion = (& $GodotPath --version | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $engineVersion -notmatch '^4\.7\.2\.stable\.mono\.') { throw "Expected Godot .NET 4.7.2; found $engineVersion" }
Push-Location -LiteralPath $PSScriptRoot
try {
    & dotnet build .\TankArena.csproj
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    $engineArgs = @('--path', $PSScriptRoot, 'res://scenes/multiplayer.tscn')
    if ($ServerConfig) {
        $configMode = if ($CheckServerConfig) { '--check-server-config' } else { '--server-config' }
        $logName = if ($CheckServerConfig) { 'server-config-check.log' } else { 'dedicated-server.log' }
        $logPath = Join-Path $PSScriptRoot ".godot\$logName"
        Write-Host "Server log: $logPath"
        $engineArgs += @('--headless', '--log-file', $logPath, '--', $configMode, $ServerConfig)
    }
    elseif ($Server) { $engineArgs += @('--headless', '--', '--server', $BindAddress, "$Port") }
    elseif ($Join) { $engineArgs += @('--', '--join', $Join, "$Port") }
    & $GodotPath @engineArgs
    if ($LASTEXITCODE -ne 0) { throw "Godot exited with code $LASTEXITCODE" }
} finally { Pop-Location }
