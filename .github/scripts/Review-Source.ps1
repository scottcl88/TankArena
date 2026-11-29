param([string]$BaseCommit, [switch]$ForceBuild)
$ErrorActionPreference = 'Stop'

# Review the checked-out tree; this script never prints matched credential contents.
$tracked = @(git -c core.quotepath=false ls-files)
if ($LASTEXITCODE -ne 0) { throw 'Cannot enumerate tracked source' }
if ($BaseCommit -and $BaseCommit -notmatch '^0{40}$') {
    if ($BaseCommit -notmatch '^[a-fA-F0-9]{40}$') { throw 'Base commit must be a full SHA' }
    git cat-file -e "$BaseCommit^{commit}"
    if ($LASTEXITCODE -ne 0) { throw 'Base commit is unavailable; fetch history instead of skipping checks' }
    $changed = @(git -c core.quotepath=false diff --name-only $BaseCommit HEAD)
    git diff --check $BaseCommit HEAD
} else {
    $changed = @(git -c core.quotepath=false diff-tree --root --no-commit-id --name-only -r HEAD)
    git show --format= --check HEAD
}
if ($LASTEXITCODE -ne 0) { throw 'Changed source has whitespace errors' }

$secretPattern = '-----BEGIN (?:[A-Z]+ )?PRIVATE KEY-----|gh[pousr]_[A-Za-z0-9]{20,}|AKIA[A-Z0-9]{16}'
foreach ($file in $tracked) {
    if ($file -match '(^|/)(\.godot|bin|obj|exports|dist)/|(^|/)\.env($|\.)|\.pfx$|\.p12$|\.key$|\.log$|export_credentials\.cfg$|config/[^/]+\.local\.json$') {
        throw "Generated/private file is tracked: $file"
    }
    $extension = [IO.Path]::GetExtension($file)
    if ($extension -in @('.cs','.gd','.gdshader','.tscn','.tres','.uid','.md','.json','.csproj','.godot','.ps1','.yml','.yaml') -or $file -in @('.gitignore','.gitattributes')) {
        $content = [IO.File]::ReadAllText((Join-Path $PWD $file))
        if ($content -match $secretPattern) { throw "Credential pattern found in $file; inspect locally" }
        if ($extension -eq '.json') { $null = $content | ConvertFrom-Json }
        if ($extension -eq '.csproj') {
            $settings = [Xml.XmlReaderSettings]::new()
            $settings.DtdProcessing = [Xml.DtdProcessing]::Prohibit
            $reader = [Xml.XmlReader]::Create((Join-Path $PWD $file), $settings)
            try { while ($reader.Read()) {} } finally { $reader.Dispose() }
        }
        if ($extension -eq '.ps1') {
            $tokens = $null
            $parseErrors = $null
            $null = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PWD $file), [ref]$tokens, [ref]$parseErrors)
            if ($parseErrors.Count -gt 0) { throw "PowerShell syntax error in $file" }
        }
        if ($file -match '^\.github/workflows/.*\.ya?ml$') {
            foreach ($line in ($content -split '\r?\n')) {
                if ($line -match '^\s*(?:-\s*)?uses:\s*([^\s#]+)') {
                    $action = $Matches[1]
                    if ($action -notmatch '^\./' -and $action -notmatch '^[\w.-]+/[\w./-]+@[a-fA-F0-9]{40}$') {
                        throw "Remote action must use an immutable commit in $file"
                    }
                }
            }
        }
    }
}
# Only Markdown qualifies for the lighter path; unknown files build.
$buildChanges = @($changed | Where-Object { $_ -notmatch '\.md$' })
$requiresBuild = $ForceBuild.IsPresent -or $buildChanges.Count -gt 0
Write-Host "SOURCE_REVIEW_PASS tracked=$($tracked.Count) changed=$($changed.Count) build=$requiresBuild"
[pscustomobject]@{ RequiresBuild = $requiresBuild; ChangedFiles = $changed.Count }
