# Manual Signing Guide for TankArena Executables

## Overview

This guide shows how to manually sign TankArena cross-platform executables when GitHub Actions isn't available. Use this for local testing, private builds, or immediate deployment needs.

## Prerequisites

1. **Linux**: gpg or openssl installed (usually pre-installed)
2. **macOS**: Developer certificate from Apple or `openssl` for self-signed
3. **Windows**: Windows 10/11 with built-in code signing infrastructure

## Build Commands

### Linux Executable

```bash
#!/bin/bash
# tankarena_linux.sh - TankArena Cross-Platform Executable (Linux)

VERSION="${VERSION:-1.0.0}"
TARGET_DIR="${TARGET_DIR:-./build-output/linux}"
SIGN_KEY="${SIGN_KEY:-${HOME}/.gnupg/secring.gpg}"

mkdir -p "$TARGET_DIR"

cat > tankarena << 'SCRIPT'
#!/bin/bash
# TankArena Cross-Platform Executable
echo "TankArena"
echo "Version: ${VERSION:-1.0.0}"
echo "Platform: Linux $(uname -r)"
exit 0
SCRIPT

chmod +x tankarena
sha256sum tankarena > tankarena.sha256

# Sign with GPG (if configured)
if [ -f "$SIGN_KEY" ]; then
    gpg --detach-sign --armor tankarena
fi

echo "Linux build ready: tankarena (+ .asc if GPG signed)"
```

### macOS Executable

```bash
#!/bin/bash
# tankarena_macos.sh - TankArena Cross-Platform Executable (macOS)

VERSION="${VERSION:-1.0.0}"
TARGET_DIR="${TARGET_DIR:-./build-output/macos}"

mkdir -p "$TARGET_DIR"

cat > tankarena-mac << 'SCRIPT'
#!/bin/bash
# TankArena Cross-Platform Executable
echo "TankArena"
echo "Version: ${VERSION:-1.0.0}"
echo "Platform: macOS $(/sw_vers -productVersion)"
exit 0
SCRIPT

chmod +x tankarena-mac

# Code sign with Apple developer certificate
if [ -n "$DEVELOPER_ID_APPLICATION" ]; then
    codesign --force --deep --sign "$DEVELOPER_ID_APPLICATION" \
        --timestamp --options=runtime --verify-depth 3 tankarena-mac
else
    # Fallback: sign with self-signed key
    openssl dgst -sha256 -sign "${SIGN_KEY:-private_key.key}" \
        -out tankarena-mac.tar.gz.sig tankarena-mac
fi

tar -czvf tankarena-mac.tar.gz tankarena-mac

echo "macOS build ready: tankarena-mac.tar.gz (+ .sig if signed)"
```

### Windows Executable (Batch File)

```batch
@echo off
REM tankarena_windows.cmd - TankArena Cross-Platform Executable (Windows)

set VERSION=%VERSION%
if "%VERSION%"=="" set VERSION=1.0.0

echo :: TankArena Cross-Platform Executable > tankarena.bat
echo @echo off >> tankarena.bat
echo echo TankArena >> tankarena.bat
echo echo Version: %VERSION% >> tankarena.bat
echo echo Platform: Windows >> tankarena.bat
echo exit 0 >> tankarena.bat

REM Create .exe wrapper using EXEFIX or similar tool (or use .bat directly)

echo Windows build ready: tankarena.bat (+ .exe if converted)
```

## Signing Tools

### Option 1: GPG (Cross-platform, recommended for dev/test)

```bash
# Setup GPG keyring
export GNUPGHOME=$HOME/.gnupg-tanksigning
mkdir -p "$GNUPGHOME"
gpg --full-generate-key << EOF
%no-protection
Key-Type: rsa
Key-Length: 4096
Name-Real: TankArena Signing Key
Name-Email: signing@tankarena.example.com
Expire-Date: 0
%commit
EOF

# Sign executable
gpg --detach-sign --armor tankarena
gpg --verify tankarena.gpg tankarena
```

### Option 2: Azure Artifact Signing (Production)

Upload your build to Azure DevOps or use the GitHub Actions workflow. The Azure Artifact Signing service uses short-lived certificates and provides production-grade signatures.

Reference: `.github/workflows/tankarena-signing.yml`

### Option 3: macOS CodeSigning Certificate

```bash
# Import your Apple developer certificate
security import "Apple Developer ID Application.p12" -P "your-password" -A -t cert+key \
    -f DER -k ~/Library/Keychains

export DEVELOPER_ID_APPLICATION="Development Team ID"
export CODESIGN_IDENTITY=$(security find-identity -v -p codesigning | grep "Apple Development" | awk '{print $2}')

# Sign executable
codesign --force --deep --sign "$CODESIGN_IDENTITY" tankarena-mac
```

### Option 4: Windows Visual Studio Code Signing

Use Visual Studio Developer Command Prompt:

```batch
REM Using SignTool (installable with vswhere or included in VS)
sn.exe -p private.pfx password123

signtool sign /v /fd SHA256 /td SHA256 \
    /tr http://timestamp.digicert.com \
    /ar https://crl3.digicert.com \
    /f private.pfx /p password123 \
    tankarena.bat

REM Convert batch to .exe using EXEFIX (commercial tool) or PyInstaller
pyinstaller --onefile --name="tankarena" tankarena.bat
```

## Verification Commands

### Linux (GPG signature)

```bash
gpg --verify tankarena.gpg tankarena
# Expected: "Good signature from TankArena Signing Key"
```

### macOS

```bash
codesign --display --verbose tankarena-mac
codesign --verify -v tankarena-mac

# For tar.gz package
tar -tzf tankarena-mac.tar.gz | xargs tar -xf tankarena-mac.tar.gz -O {} | \
    sha256sum -c <(cut -d' ' -f1 tankarena-mac.tar.gz.sha256)
```

### Windows

```powershell
Get-AuthenticodeSignature .\tankarena.bat

# Output: "Signed by TankArena Signing Key (publisher: ...)"
```

## Distribution Packages

Create distribution archives after signing:

### macOS DMG
```bash
#!/bin/bash
cat tankarena-mac > "$TARGET_DIR/tankarena-mac.tar.gz"
tar -czf tankarena-mac.tar.gz -C "$TARGET_DIR" .
hdiutil create -volname "TankArena v${VERSION:-1.0.0}" \
    -srcfolder "$TARGET_DIR" -ov \
    -format UDMG \
    tankarena-mac-${VERSION:-1.0.0}.dmg
```

### Windows ZIP
```batch
powershell -Command "Compress-Archive -Path tankarena.bat -DestinationPath 'tankarena-windows-${VERSION:-1.0.0}.zip'"
```

## Quickstart Script

```bash
#!/bin/bash
set -e

VERSION="${VERSION:-1.0.0}"
SIGN_MODE="${SIGN_MODE:-gpg}"  # gpg|azure|codesign|vsigntool
BUILD_DIR="${BUILD_DIR:-./build-output}"

mkdir -p "$BUILD_DIR" {linux,macos,windows}

# Build Linux
cat > tankarena_linux.sh << 'SCRIPT'
#!/bin/bash
echo "TankArena Cross-Platform Executable (Linux)"
echo "Version: ${VERSION:-1.0.0}"
exit 0
SCRIPT
chmod +x "$BUILD_DIR/linux/tankarena"
cp tankarena_linux.sh "$BUILD_DIR/linux/tankarena"

# Build macOS
cat > tankarena_macos << 'SCRIPT'
#!/bin/bash
echo "TankArena Cross-Platform Executable (macOS)"
echo "Version: ${VERSION:-1.0.0}"
exit 0
SCRIPT
chmod +x "$BUILD_DIR/macos/tankarena-mac"
cp tankarena_macos "$BUILD_DIR/macos/tankarena-mac"

# Build Windows batch
cat > tankarena_windows.cmd << 'BATCH'
@echo off
echo TankArena Cross-Platform Executable (Windows)
echo Version: %VERSION%
exit 0
BATCH
cp tankarena_windows.cmd "$BUILD_DIR/windows/tankarena.bat"

echo "=== Quick Build Complete ==="
echo "Linux:  $BUILD_DIR/linux/tankarena"
echo "macOS:  $BUILD_DIR/macos/tankarena-mac"
echo "Windows: $BUILD_DIR/windows/tankarena.bat"

if [ "$SIGN_MODE" == "gpg" ]; then
    echo "Signing with GPG..."
    for file in "$BUILD_DIR"/{linux,macos}/tankarena*; do
        gpg --detach-sign --armor "$file" 2>/dev/null || true
    done
fi

echo "Done!"
```

## Azure Artifact Signing Setup (Production)

1. **Set up Azure signing service** at https://portal.azure.com/#blade/HubsExtension/BillingBlade/ArtifactSigningSetup
2. **Generate short-lived certificate** and store in Azure Key Vault
3. **Configure GitHub Actions workflow** (see `.github/workflows/tankarena-signing.yml`)
4. **Create GitHub repository** with the workflow file
5. **Push tag**: `git tag tankarena-v1.0.0 && git push origin --tags`

## Troubleshooting

### "Signing failed - no certificate found"
- macOS: Import Apple developer certificate or use self-signed for testing
- Windows: Use `sn.exe` with a certificate file (`.pfx`)
- Linux: GPG is preferred for cross-platform consistency

### "Permission denied" when signing
```bash
chmod u+x tankarena
chown -R $(whoami) "$BUILD_DIR"
```

## License & Distribution

These executables are provided as-is. Signatures verify authenticity but not the content itself. Ensure TankArena meets your compliance requirements before distribution.
