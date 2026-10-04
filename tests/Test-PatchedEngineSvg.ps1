param([Parameter(Mandatory)][string]$GodotPath, [Parameter(Mandatory)][string]$BuildRecordPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$engine = (Resolve-Path -LiteralPath $GodotPath).Path
$record = Get-Content -LiteralPath $BuildRecordPath -Raw | ConvertFrom-Json
$hash = (Get-FileHash -LiteralPath $engine).Hash.ToLowerInvariant()
if (!$record.completed -or $record.configureOnly -or $record.target -ne 'editor' -or
    $record.godotCommit -ne 'ed1daf0bf001b61586d9930840f2f1394092c079' -or
    $record.patchSha256 -ne 'aed625da714bb5e23c91513fb9ed3ce35512447e7976a9c2ec55924aa37438d3' -or
    $record.callerGuardSha256 -ne '3876384cf75d4f0e3431c94700b1e9b62db49b279b82531bff4dc722523b5651' -or
    $record.emptyBoundsSha256 -ne 'ca25aac246409066cbfbb3e7364e77ea2a249ea1f1d1e5960994afe33a91b6fa' -or
    $record.buildName -ne 'tankarena-svg2' -or
    @($record.outputs | Where-Object { $_.name -eq (Split-Path -Leaf $engine) -and $_.sha256 -eq $hash }).Count -ne 1) {
    throw 'SVG fixture requires a completed reviewed native editor build with matching executable hash.'
}
$logDirectory = Join-Path $root ('.godot/patched-svg-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $logDirectory | Out-Null
$stdout = Join-Path $logDirectory 'stdout.log'
$stderr = Join-Path $logDirectory 'stderr.log'
$fixture = Join-Path $PSScriptRoot 'patched_engine_svg_smoke.gd'
$process = Start-Process -FilePath $engine -ArgumentList @('--headless', '--path', ('"' + $root + '"'), '--script', ('"' + $fixture + '"')) -WindowStyle Hidden -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
try {
    if (!$process.WaitForExit(30000)) { throw "Patched SVG check timed out: $logDirectory" }
    $process.Refresh()
    $text = [IO.File]::ReadAllText($stdout) + [IO.File]::ReadAllText($stderr)
    $unexpectedErrors = @($text -split "`r?`n" | Where-Object {
        $_ -match '^ERROR:' -and $_ -notmatch '^ERROR: (ImageLoaderSVG: Failed to create SVG from buffer, error code 30\.|Condition "image\.is_null\(\)" is true\. Returning: ERR_PARSE_ERROR|Condition "buffer_size == 0" is true\. Returning: ERR_INVALID_PARAMETER)$'
    })
    if ($process.ExitCode -ne 0 -or $text -notmatch 'PATCHED_ENGINE_SVG_PASS trusted=2 renderedPixel=red boundedInvalid=6' -or
        $text -match 'SCRIPT ERROR|(?m)^WARNING:' -or $unexpectedErrors.Count) {
        throw "Patched SVG check failed: $logDirectory"
    }
    if ((Get-FileHash -LiteralPath $engine).Hash.ToLowerInvariant() -ne $hash) { throw 'Candidate executable changed during validation.' }
    Write-Host "PATCHED_ENGINE_SVG_VALIDATION_PASS log=$logDirectory sha256=$hash"
} finally {
    if (!$process.HasExited) { Stop-Process -Id $process.Id -ErrorAction SilentlyContinue }
}
