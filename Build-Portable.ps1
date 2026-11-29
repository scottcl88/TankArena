param(
    [Parameter(Mandatory)][string]$PackagePath,
    [string]$OutputPath = (Join-Path $PSScriptRoot 'dist\TankArena-Windows-x64.exe')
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
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$build = New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ".godot\portable-build-$([Guid]::NewGuid())") -Force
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
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output))
[IO.File]::Move($temporaryExe, $output)
Get-FileHash -LiteralPath $output -Algorithm SHA256
