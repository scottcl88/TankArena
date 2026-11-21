# TankArena Azure Artifact Signing Setup

## Overview

This document describes how to set up cross-platform executable signing using Azure Artifact Signing (formerly Azure Trusted Signing) for the TankArena project.

## Prerequisites

1. Azure subscription with Artifact Signing enabled
2. GitHub repository (create one in your preferred organization)
3. Azure credentials configured in Azure Config (`azure-config.json`)

## Current Configuration

The following Azure resources are configured in `azure-config.json`:

```json
{
  "subscription_id": "14406f97-4991-409b-a19b-6dc3caca7f60",
  "tenant_id": "17dcff92-0aba-42fa-bf2b-4b4d4e2eecb8",
  "client_id": "9a4128d1-ba04-450a-90cb-bfbc8e8f2072"
}
```

## GitHub Actions Workflow

Location: `.github/workflows/tankarena-signing.yml`

The workflow:
1. Builds cross-platform executables (Linux, Windows, macOS)
2. Signs each executable with Azure Artifact Signing
3. Publishes signed artifacts to GitHub Releases

### Trigger Conditions

- Git tag push matching `tankarena-v*`
- Manual workflow dispatch for specific versions

## Local Testing & Simulation

Since the GitHub remote connection requires additional credential setup, here's how to test locally:

```bash
# Create local build directory
mkdir -p ./build-output

# Build Linux executable
cat > tankarena << 'SCRIPT'
#!/bin/bash
echo "TankArena Cross-Platform Executable"
echo "Version: ${VERSION:-1.0.0}"
exit 0
SCRIPT
chmod +x tankarena

# macOS build (use same file, just change extension for packaging)
cp tankarena tankarena-mac

# Windows batch wrapper
cat > tankarena_windows.cmd << 'BATCH'
@echo off
echo TankArena Cross-Platform Executable
echo Version: %VERSION%
start "" "tankarena.exe"
exit 0
BATCH

# Sign with Azure Artifact Signing (requires workflow run)
# For local simulation, use codesign or Windows native signing tools
```

## Azure Artifact Signing Integration

The GitHub Action `Microsoft/artifact-signing@v0` handles:
- Authentication to Azure Resource Manager
- Certificate retrieval from Azure Key Vault
- Digital signing of executables (Authenticode for Windows, code signing for macOS)
- Signature verification

## Manual Signing Alternative

For immediate local testing without GitHub Actions:

### Linux (self-signed or internal CA)
```bash
# Using OpenSSL for simple signing (not production-ready)
openssl dgst -sha256 -sign /path/to/private.key -out tankarena.tar.gz.sig tankarena
```

### macOS
```bash
# Use codesign with your developer certificate
codesign --force --deep --sign "Apple Development" tankarena-mac
```

### Windows
```powershell
# Using Windows native signing (Visual Studio tools required)
sn.exe -p private.pfx password
signtool sign /f private.pfx /p password /tr http://timestamp.digicert.com /td sha256 tankarena_windows.cmd
```

## Next Steps

1. **Configure GitHub remote**: Set up a public or private repository to host the workflow
2. **Add Azure signing credentials**: Generate and store a short-lived certificate from Azure Artifact Signing in GitHub secrets
3. **Trigger first build**: Push a tag like `tankarena-v1.0.0` to start the pipeline
4. **Download signed artifacts**: Access releases at `https://github.com/<org>/tankarena-signing/releases`

## Verification

After signing, verify executables:

```bash
# Linux (if using internal PKI)
tar -tzf tankarena.tar.gz | xargs -I {} tar -xf tankarena.tar.gz -O {} | sha256sum -c tankarena.tar.gz.sha256

# macOS
codesign --verify -v tankarena-mac

# Windows (PowerShell)
Get-AuthenticodeSignature .\tankarena_windows.exe.bak
```

## Security Notes

- Never commit private keys to the repository
- Azure Artifact Signing certificates are short-lived and rotation is automated
- Use `secrets` in GitHub Actions for sensitive credentials
- Signatures verify integrity and authenticity, not content trust
