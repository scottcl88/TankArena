[CmdletBinding(DefaultParameterSetName = 'Unsigned')]
param(
    [Parameter(Mandatory)][string]$PackagePath,
    [string]$OutputPath = (Join-Path $PSScriptRoot 'dist\TankArena-Windows-x64.exe'),
    [Parameter(Mandatory, ParameterSetName = 'ArtifactSigning')][string]$SignToolPath,
    [Parameter(Mandatory, ParameterSetName = 'ArtifactSigning')][string]$SigningDlibPath,
    [Parameter(Mandatory, ParameterSetName = 'ArtifactSigning')][string]$SigningMetadataPath
)

$ErrorActionPreference = 'Stop'
$package = (Resolve-Path -LiteralPath $PackagePath).Path
$output = [IO.Path]::GetFullPath($OutputPath)
if (Test-Path -LiteralPath $output) { throw "Output already exists: $output" }
if ($output.StartsWith($package + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Write the portable executable outside the package folder.'
}
foreach ($item in @('TankArena.exe', 'TankArena.pck', 'data_TankArena_windows_x86_64', 'THIRD_PARTY_NOTICES.txt', 'PRIVACY.txt')) {
    if (-not (Test-Path -LiteralPath (Join-Path $package $item))) { throw "Missing package item: $item" }
}

$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'The Windows .NET Framework compiler is required.' }
$icon = Join-Path $PSScriptRoot 'assets\branding\tankarena.ico'
if (-not (Test-Path -LiteralPath $icon -PathType Leaf)) { throw 'Missing TankArena launcher icon.' }
$signedBuild = $PSCmdlet.ParameterSetName -eq 'ArtifactSigning'
if ($signedBuild) {
    $SignToolPath = (Resolve-Path -LiteralPath $SignToolPath).Path
    $SigningDlibPath = (Resolve-Path -LiteralPath $SigningDlibPath).Path
    $SigningMetadataPath = (Resolve-Path -LiteralPath $SigningMetadataPath).Path

    & (Join-Path $PSScriptRoot 'tests\Test-WindowsPackage.ps1') -PackagePath $package
    $manifest = Get-Content -LiteralPath (Join-Path $package 'build-manifest.json') -Raw | ConvertFrom-Json
    if ($manifest.sourceDirty -ne $false -or $manifest.noticeInventory -ne 'godot-4.7.2-m10-native-dotnet-10.0.12-windows-x64') {
        throw 'Stage a clean-source, reviewed native Windows package before signing.'
    }
    if (-not (Test-Path -LiteralPath (Join-Path $package 'LICENSE.txt') -PathType Leaf)) {
        throw 'The staged package is missing LICENSE.txt.'
    }
}

function Add-ReleaseSignature([string]$Path) {
    & $SignToolPath sign /fd SHA256 /tr 'http://timestamp.acs.microsoft.com' /td SHA256 /dlib $SigningDlibPath /dmdf $SigningMetadataPath $Path | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Signing failed: $Path" }

    & $SignToolPath verify /pa /all /tw $Path | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Timestamped Authenticode verification failed: $Path" }
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$build = New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ".godot\portable-build-$([Guid]::NewGuid())") -Force
if ($signedBuild) {
    $unsignedPackage = $package
    $package = Join-Path $build.FullName 'signed-package'
    Copy-Item -LiteralPath $unsignedPackage -Destination $package -Recurse
    foreach ($entry in $manifest.files) {
        $file = Join-Path $package $entry.path
        if ([IO.Path]::GetExtension($file) -notin '.exe', '.dll') { continue }

        $signature = Get-AuthenticodeSignature -LiteralPath $file
        if ($signature.Status -eq 'Valid' -and $signature.SignatureType -eq 'Authenticode') {
            & $SignToolPath verify /pa /all /tw $file | Out-Host
            if ($LASTEXITCODE -ne 0) { throw "Timestamped Authenticode verification failed: $file" }
            continue
        }
        if ($signature.Status -notin 'Valid', 'NotSigned') {
            throw "Unexpected existing signature ($($signature.Status)): $($entry.path)"
        }

        Add-ReleaseSignature $file
        $entry | Add-Member -NotePropertyName unsignedSha256 -NotePropertyValue $entry.sha256
        $entry.bytes = (Get-Item -LiteralPath $file).Length
        $entry.sha256 = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    $manifest | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $package 'build-manifest.json') -Encoding UTF8
}

$payload = Join-Path $build.FullName 'Payload.zip'
$zip = [IO.Compression.ZipFile]::Open($payload, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in Get-ChildItem -LiteralPath $package -Recurse -File) {
        $relative = $file.FullName.Substring($package.Length + 1).Replace('\', '/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $relative)
    }
    if (-not (Test-Path -LiteralPath (Join-Path $package 'LICENSE.txt') -PathType Leaf)) {
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $PSScriptRoot 'LICENSE'), 'LICENSE.txt')
    }
} finally { $zip.Dispose() }

$temporaryExe = Join-Path $build.FullName 'TankArena.exe'
& $compiler /nologo /optimize+ /warnaserror+ /target:winexe /platform:x64 "/out:$temporaryExe" "/win32icon:$icon" "/resource:$payload,Payload" /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:System.Windows.Forms.dll (Join-Path $PSScriptRoot 'packaging\PortableLauncher.cs')
if ($LASTEXITCODE -ne 0) { throw 'Portable launcher compilation failed.' }
if ($signedBuild) { Add-ReleaseSignature $temporaryExe }
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output))
[IO.File]::Move($temporaryExe, $output)
Get-FileHash -LiteralPath $output -Algorithm SHA256
