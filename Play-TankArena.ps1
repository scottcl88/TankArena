param(
    [string]$GodotPath,
    [switch]$SmokeTest
)

$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot

if (-not $GodotPath) {
    $godotCommand = Get-Command godot -ErrorAction SilentlyContinue
    if ($godotCommand) {
        $GodotPath = $godotCommand.Source
    } else {
        $GodotPath = Join-Path $env:USERPROFILE 'Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
    }
}

if (-not (Test-Path -LiteralPath $GodotPath -PathType Leaf)) {
    throw 'Matching Godot editor not found. Pass -GodotPath with your Godot .NET 4.7.2 executable.'
}

$engineVersion = (& $GodotPath --version | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $engineVersion -notmatch '^4\.7\.2\.stable\.mono\.') {
    throw "Expected Godot .NET 4.7.2, found: $engineVersion"
}

Push-Location -LiteralPath $projectRoot
try {
    & dotnet build .\TankArena.csproj
    if ($LASTEXITCODE -ne 0) {
        throw 'Build failed; the game was not launched.'
    }

    $logPath = Join-Path $projectRoot '.godot\standalone-play.log'
    if ($SmokeTest) {
        $logPath = Join-Path $projectRoot '.godot\startup-resize-smoke.log'
        # Launch the engine itself so the timeout owns exactly the tested process.
        $testExecutable = $GodotPath -replace '_console\.exe$', '.exe'
        if (-not (Test-Path -LiteralPath $testExecutable -PathType Leaf)) {
            throw "Smoke test requires the GUI engine executable: $testExecutable"
        }
        $testArguments = @('--path', ('"' + $projectRoot + '"'), '--log-file',
            ('"' + $logPath + '"'), '--script', 'res://tests/startup_resize_smoke.gd')
        $testProcess = Start-Process -FilePath $testExecutable -ArgumentList $testArguments -WindowStyle Hidden -PassThru
        if (-not $testProcess.WaitForExit(45000)) {
            Stop-Process -Id $testProcess.Id -Force -ErrorAction SilentlyContinue
            throw "Startup/resize test timed out after 45 seconds. Log: $logPath"
        }
        $testProcess.Refresh()
        $testLog = Get-Content -LiteralPath $logPath -Raw
        Write-Output $testLog
        if ($testProcess.ExitCode -ne 0 -or $testLog -notmatch 'STARTUP_RESIZE_PASS' -or $testLog -match '(?m)^(SCRIPT ERROR|ERROR):') {
            throw "Startup/resize test failed. Log: $logPath"
        }
        return
    }

    Write-Host "Starting TankArena. Diagnostic log: $logPath"
    # Project settings select Mobile/D3D12 on Windows, including editor F5 runs.
    & $GodotPath --path $projectRoot --verbose --log-file $logPath
    if ($LASTEXITCODE -ne 0) {
        throw "Godot exited with code $LASTEXITCODE."
    }
} finally {
    Pop-Location
}
