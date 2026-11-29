param(
    [Parameter(Mandatory)][string]$GodotPath,
    [Parameter(Mandatory)][string]$BuildRecordPath,
    [Parameter(Mandatory)][string]$ProjectPath,
    [ValidateRange(4,12)][int]$Attempts = 6
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$engine = (Resolve-Path -LiteralPath $GodotPath).Path
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
$workspace = [IO.Path]::GetFullPath((Join-Path $root '.godot')) + [IO.Path]::DirectorySeparatorChar
if (!$project.StartsWith($workspace, [StringComparison]::OrdinalIgnoreCase) -or !(Test-Path (Join-Path $project 'project.godot'))) {
    throw 'Use a built, isolated project copy below the workspace .godot directory.'
}
$record = Get-Content -LiteralPath $BuildRecordPath -Raw | ConvertFrom-Json
$hash = (Get-FileHash -LiteralPath $engine).Hash.ToLowerInvariant()
if (!$record.completed -or $record.configureOnly -or $record.target -ne 'editor' -or
    $record.editorLifecycleSha256 -ne '8bca2e52989d3d91c44e8223a764ee9cc93f6c146b0451dfcb590ce14aeb21d3' -or
    @($record.outputs | Where-Object { $_.name -eq (Split-Path -Leaf $engine) -and $_.sha256 -eq $hash }).Count -ne 1) {
    throw 'Use the completed reviewed lifecycle build with matching executable hash.'
}
$qa = Join-Path $root ('.godot/editor-doc-qa-' + [Guid]::NewGuid().ToString('N'))
$engineFolder = Join-Path $qa 'engine'
New-Item -ItemType Directory -Path $engineFolder | Out-Null
$copy = Join-Path $engineFolder 'Godot.exe'
Copy-Item -LiteralPath $engine -Destination $copy
Copy-Item -LiteralPath (Join-Path (Split-Path -Parent $engine) 'GodotSharp') -Destination $engineFolder -Recurse
# Godot's portable mode keeps editor settings/cache inside this unique owned copy.
[IO.File]::WriteAllText((Join-Path $engineFolder '_sc_'), '', [Text.UTF8Encoding]::new($false))
$results = [Collections.Generic.List[object]]::new()
$started = Get-Date
function Run-Probe([string]$Name, [string[]]$Extra) {
    $log = Join-Path $qa ($Name + '.log')
    $arguments = @('--headless','--path',('"'+$project+'"'),'--log-file',('"'+$log+'"')) + $Extra
    $process = Start-Process -FilePath $copy -ArgumentList $arguments -WindowStyle Hidden -PassThru
    try {
        if (!$process.WaitForExit(30000)) { throw "Editor probe timeout: $Name" }
        $process.Refresh()
        $text = [IO.File]::ReadAllText($log)
        $clean = $process.ExitCode -eq 0 -and $text -notmatch '(?m)^(ERROR|SCRIPT ERROR|WARNING):'
        $results.Add(@{ name=$Name; pid=$process.Id; exitCode=$process.ExitCode; clean=$clean })
        Write-Host "EDITOR_DOC_PROBE name=$Name clean=$clean exit=$($process.ExitCode)"
    } finally {
        if (!$process.HasExited) { Stop-Process -Id $process.Id -ErrorAction SilentlyContinue }
        $process.Dispose()
    }
}
Run-Probe 'cold' @('--editor','--import','--','--no-player-settings')
$cache = Join-Path $engineFolder 'editor_data/cache/editor_doc_cache-4.7.res'
if (!(Test-Path -LiteralPath $cache)) { throw 'Cold import did not generate native documentation cache.' }
$stale = Join-Path $qa 'stale.res'
Run-Probe 'fixture' @('--script',('"'+(Join-Path $PSScriptRoot 'editor_doc_cache_fixture.gd')+'"'),'--',('"'+$cache+'"'),('"'+$stale+'"'),'--no-player-settings')
# The fixture strips the player-settings flag before checking its two paths.
if (!(Test-Path -LiteralPath $stale)) { throw 'Stale cache fixture failed.' }
for ($attempt=1; $attempt -le $Attempts; $attempt++) {
    Copy-Item -LiteralPath $stale -Destination $cache
    Run-Probe "stale-$attempt" @('--editor','--import','--','--no-player-settings')
}
Run-Probe 'warm' @('--editor','--import','--','--no-player-settings')
Start-Sleep -Milliseconds 1500
# A Windows application error can be logged even when the parent exit code is zero.
$events = @()
try { $events = @(Get-WinEvent -FilterHashtable @{LogName='Application';Id=1000;StartTime=$started} -ErrorAction Stop) }
catch { if ($_.FullyQualifiedErrorId -notmatch 'NoMatchingEventsFound') { throw } }
$crashes = @($events | Where-Object {
    $xml = [xml]$_.ToXml()
    $fields = @{}
    foreach ($field in $xml.Event.EventData.Data) { $fields[[string]$field.Name] = [string]$field.'#text' }
    $fields['AppPath'] -eq $copy
})
$report = @{ engineSha256=$hash; attempts=$results; applicationErrors=$crashes.Count; portableProfile=$qa }
[IO.File]::WriteAllText((Join-Path $qa 'report.json'), ($report | ConvertTo-Json -Depth 5), [Text.UTF8Encoding]::new($false))
if (@($results | Where-Object { !$_.clean }).Count -or $crashes.Count -or (Get-FileHash $copy).Hash -ine $hash) {
    throw "Editor lifecycle regression failed; evidence retained: $qa"
}
Write-Host "EDITOR_DOC_LIFECYCLE_PASS staleAttempts=$Attempts applicationErrors=0 evidence=$qa"
