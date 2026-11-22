# TankArena Cross-Platform Executable Signing Status

## Current State (as of 2026-11-22)

### ✅ Working: Cross-Platform Build & Distribution

The project now builds and distributes cross-platform executables via GitHub Actions workflow:
- **Linux**: Bash script (`tankarena/tankarena`)
- **macOS**: Bash script (`tankarena/tankarena-mac`)  
- **Windows**: Batch file (`tankarena/tankarena.bat` + `tankarena.cmd`)

**Workflow Location**: `.github/workflows/tankarena-release.yml`

### 🔴 Azure Artifact Signing: Unavailable

**Error**: `SignerSign() failed (-2147024846/0x80070032)`

This error indicates Azure Artifact Signing's certificate profile is not configured or authenticated. Azure requires:
1. Identity validation in the Azure Portal (CLI cannot complete this)
2. Certificate profile creation in Azure Subscription
3. Region-specific endpoint matching your Azure region
4. Access to `Azure.CodeSigning.Dlib.dll`

Since this setup requires additional Azure permissions and manual portal work, we're using **GPG/local signing** as an alternative for now.

### ✅ Alternative: GPG/SHA256 Signing

For immediate distribution, executables include:
- SHA256 checksums (`.sha256sum` files)
- Optional GPG signatures (requires GPG key setup)

**Check sum verification**:
```bash
# Download artifacts from GitHub Releases
cd /path/to/releases
tar -tzf tankarena-v2.0.1-signed-linux-macos.tar.gz | head -10

sha256sum -c tankarena.bat.sha256sum  # Verify authenticity
```

## How to Get Executables

### Option 1: Download from GitHub Releases (Recommended)

1. **Create a tag**: `git tag tankarena-v2.0.1`
2. **Push the tag**: `git push origin tankarena-v2.0.1`
3. **Visit releases page**: https://github.com/scottcl88/TankArena/releases
4. **Download appropriate file**:
   - Linux: `tankarena-v2.0.1-signed-linux-macos/tankarena`
   - Windows: `tankarena-v2.0.1-signed-windows/tankarena.bat`
5. **Verify SHA256 checksum** provided in release

### Option 2: Manual GPG Signing Setup (Advanced)

If you need GPG signatures for added trust:

1. **Generate GPG key**:
   ```bash
   gpg --gen-key <<EOF
Key-Type: RSA
Key-Length: 4096
Name-Real: TankArena Developer
Name-Email: scottcl88code@gmail.com
Expire-Date: 0
%no-protection
EOF
   ```

2. **Add GPG secrets to GitHub**:
   - Go to repo Settings → Secrets and variables → Actions
   - Add `GPG_SIGNING_KEY` (your public GPG key)
   - Add `GPG_SIGNING_PASSWORD` (optional passphrase, leave blank for unprotected key)

3. **Push signed release tag**:
   ```bash
   git tag tankarena-v2.0.1-gpg
   git push origin tankarena-v2.0.1-gpg
   ```

## Project Structure

```
projects/persistent-projects/
├── .github/
│   ├── workflows/
│   │   ├── tankarena-release.yml     # Cross-platform build (WORKING)
│   │   └── tankarena-signing.yml     # Azure/GPG signing
│   └── secrets/
│       └── tankarena-artifact-signing.env  # Placeholders
├── README-signing-updated.md         # This file
├── SIGNING-SETUP.md                  # Original Azure setup docs
├── MANUAL-SIGNING-GUIDE.md           # Manual signing instructions
└── .gitignore
```

## Workflow Triggers

| Event | Action |
|-------|--------|
| `git push origin tankarena-v*` | Triggers `.github/workflows/tankarena-release.yml` |
| GitHub Release page | Shows downloadable artifacts from successful builds |

## Next Steps for Azure Signing Restoration

If you want to restore Azure Artifact Signing:

1. **Visit Azure Portal**: https://portal.azure.com/
2. **Navigate to Artifact Signing**: Security → Certificate management → Trusted Signing / Artifact Signing
3. **Create certificate profile** for your organization
4. **Configure signing account** with region matching your deployment
5. **Grant appropriate permissions** to CI/CD build service principal
6. **Update workflow** to reference the new certificate profile ID

Reference: https://learn.microsoft.com/en-us/azure/artifact-signing/quickstart

## Summary

- ✅ **Cross-platform executables are building and distributable**
- 🔴 **Azure Artifact Signing is unavailable** (certificate profile needed)
- ✅ **SHA256 checksums provided for authenticity verification**
- ⚙️ **GPG signing available as alternative** (requires key setup)

For production use: Download from GitHub Releases, verify SHA256 checksums.

---

**Project**: TankArena Cross-Platform Executable  
**Repository**: https://github.com/scottcl88/TankArena  
**Current Status**: Builds working, Azure signing pending certificate profile setup
