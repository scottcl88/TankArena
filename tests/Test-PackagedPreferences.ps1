param([Parameter(Mandatory)][string]$PackagePath, [string]$GodotPath)
$ErrorActionPreference = 'Stop'
$PackagePath = (Resolve-Path -LiteralPath $PackagePath).Path
$projectRoot = Split-Path -Parent $PSScriptRoot
$qaName = 'TankArena-M9-QA-' + [Guid]::NewGuid().ToString('N')
$qaRoot = Join-Path $projectRoot ('.godot\' + $qaName)
$firstFolder = Join-Path $qaRoot 'Build A with spaces'
$secondFolder = Join-Path $qaRoot 'Build B with spaces'
New-Item -ItemType Directory -Path $qaRoot | Out-Null
& (Join-Path $PSScriptRoot 'New-WindowsQaPackage.ps1') -PackagePath $PackagePath -Destination $firstFolder -QaIdentity $qaName -GodotPath $GodotPath
Copy-Item -LiteralPath $firstFolder -Destination $secondFolder -Recurse
$qaDataPath = Join-Path $env:APPDATA ('Godot\app_userdata\' + $qaName)
$preferencesPath = Join-Path $qaDataPath 'player_settings.json'
function Run-PreferenceProbe([string]$Mode, [string]$Folder) {
    $logPath = Join-Path $qaRoot ($Mode + '.log')
    $arguments = @('--log-file', ('"' + $logPath + '"'), '--', $Mode, $qaName)
    $probe = Start-Process -FilePath (Join-Path $Folder 'TankArena.exe') -WorkingDirectory $Folder -ArgumentList $arguments -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $qaRoot ($Mode + '-stdout.log')) -RedirectStandardError (Join-Path $qaRoot ($Mode + '-stderr.log'))
    try {
        $null = $probe.Handle
        if (-not $probe.WaitForExit(15000)) { throw "Exported $Mode persistence probe timed out. Logs: $qaRoot" }
        $probe.Refresh()
        if (-not (Test-Path -LiteralPath $logPath)) { throw "Exported $Mode did not create a log. Diagnostics: $qaRoot" }
        $logText = Get-Content -LiteralPath $logPath -Raw
        if ($probe.ExitCode -ne 0 -or $logText -notmatch ('PACKAGED_PREFERENCES_PASS ' + $Mode) -or $logText -match '(?m)^(ERROR|SCRIPT ERROR|WARNING):') {
            throw "Exported $Mode persistence probe failed. Log: $logPath"
        }
        Write-Output ('PACKAGED_PREFERENCES_PASS ' + $Mode)
    } finally {
        $probe.Refresh()
        if (-not $probe.HasExited) { Stop-Process -Id $probe.Id -Force }
        $probe.Dispose()
    }
}
Run-PreferenceProbe 'write' $firstFolder
Run-PreferenceProbe 'read' $secondFolder
$savedBytes = [IO.File]::ReadAllBytes($preferencesPath)
try {
    [IO.File]::WriteAllText($preferencesPath, 'broken', [Text.UTF8Encoding]::new($false))
    Run-PreferenceProbe 'broken' $secondFolder
    [IO.File]::WriteAllBytes($preferencesPath, $savedBytes)
    [IO.File]::SetAttributes($preferencesPath, [IO.FileAttributes]::ReadOnly)
    Run-PreferenceProbe 'readonly' $secondFolder
} finally {
    if (Test-Path -LiteralPath $preferencesPath) {
        [IO.File]::SetAttributes($preferencesPath, [IO.FileAttributes]::Normal)
        [IO.File]::WriteAllBytes($preferencesPath, $savedBytes)
    }
}
Write-Output "Isolated exported persistence checks pass. QA folders/logs: $qaRoot"
Write-Output 'This is fresh game data on the current Windows account, not a clean Windows profile or machine.'
& (Join-Path $PSScriptRoot 'Test-WindowsPackage.ps1') -PackagePath $PackagePath
