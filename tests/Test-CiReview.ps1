$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$review = Join-Path $projectRoot '.github\scripts\Review-Source.ps1'
$fixture = Join-Path $projectRoot ('.godot\ci-review-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $fixture
Push-Location $fixture
try {
    git init --quiet
    git config user.name 'CI fixture'
    git config user.email 'fixture@example.invalid'
    function Commit-Fixture {
        git add --all
        git -c core.safecrlf=false commit --quiet -m 'fixture'
        if ($LASTEXITCODE -ne 0) { throw 'Fixture commit failed' }
    }
    function Assert-Rejected([string]$message) {
        $rejected = $false
        try { $null = & $review } catch { $rejected = $true }
        if (-not $rejected) { throw $message }
    }
    Set-Content -LiteralPath README.md -Value 'fixture' -Encoding ASCII
    Commit-Fixture
    if ((& $review).RequiresBuild) { throw 'Documentation root should be lightweight' }
    if (-not (& $review -ForceBuild).RequiresBuild) { throw 'Manual force must build' }
    $base = git rev-parse HEAD
    Set-Content -LiteralPath README.md -Value 'updated fixture' -Encoding ASCII
    Commit-Fixture
    if ((& $review -BaseCommit $base).RequiresBuild) { throw 'Documentation diff should be lightweight' }
    Set-Content -LiteralPath rules.cs -Value 'class Rules {}' -Encoding ASCII
    Commit-Fixture
    if (-not (& $review -BaseCommit $base).RequiresBuild) { throw 'Code diff must build' }
    Set-Content -LiteralPath bad.json -Value '{broken' -Encoding ASCII
    Commit-Fixture
    Assert-Rejected 'Invalid JSON was accepted'
    Remove-Item -LiteralPath bad.json
    Set-Content -LiteralPath bad.csproj -Value '<Project>' -Encoding ASCII
    Commit-Fixture
    Assert-Rejected 'Invalid project XML was accepted'
    Remove-Item -LiteralPath bad.csproj
    Set-Content -LiteralPath bad.ps1 -Value 'if (' -Encoding ASCII
    Commit-Fixture
    Assert-Rejected 'Invalid PowerShell was accepted'
    Remove-Item -LiteralPath bad.ps1
    Set-Content -LiteralPath credentials.md -Value ('ghp_' + ('a' * 36)) -Encoding ASCII
    Commit-Fixture
    Assert-Rejected 'Credential pattern was accepted'
    Remove-Item -LiteralPath credentials.md
    $null = New-Item -ItemType Directory -Path bin
    Set-Content -LiteralPath bin/output.txt -Value 'generated' -Encoding ASCII
    Commit-Fixture
    Assert-Rejected 'Tracked generated output was accepted'
    Remove-Item -LiteralPath bin/output.txt
    $null = New-Item -ItemType Directory -Path .github/workflows -Force
    Set-Content -LiteralPath .github/workflows/bad.yml -Value 'uses: actions/checkout@main' -Encoding ASCII
    Commit-Fixture
    Assert-Rejected 'Mutable action reference was accepted'
    Remove-Item -LiteralPath .github/workflows/bad.yml
    Commit-Fixture
    $missingRejected = $false
    try { $null = & $review -BaseCommit ('f' * 40) } catch { $missingRejected = $true }
    if (-not $missingRejected) { throw 'Missing history must fail rather than skip validation' }
    # Clear the expected failed native command's exit status for the CI shell wrapper.
    $null = git status --porcelain
    if ($LASTEXITCODE -ne 0) { throw 'Fixture status failed' }
    Write-Host 'CI_REVIEW_TESTS_PASS'
} finally { Pop-Location }
