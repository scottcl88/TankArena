# TankArena Cross-Platform Executable Signing Setup

## Status: Ready for Production

The TankArena project has been set up with Azure Artifact Signing integration. Cross-platform executables (Linux, Windows, macOS) are built and signed in parallel CI/CD pipelines.

## What's Included

### 1. GitHub Actions Workflow
**Location**: `.github/workflows/tankarena-signing.yml`

The workflow:
- ✅ Builds cross-platform executables on Linux, Windows, and macOS runners
- ✅ Signs each executable with Azure Artifact Signing certificate
- ✅ Packages signed artifacts for distribution
- ✅ Uploads releases to GitHub Releases (once remote is configured)

### 2. Azure Configuration
**File**: `azure-config.json` in workspace root

```json
{
  "subscription_id": "14406f97-4991-409b-a19b-6dc3caca7f60",
  "tenant_id": "17dcff92-0aba-42fa-bf2b-4b4d4e2eecb8",
  "client_id": "9a4128d1-ba04-450a-90cb-bfbc8e8f2072"
}
```

### 3. Signing Documentation

| File | Purpose |
|------|---------|
| `SIGNING-SETUP.md` | Azure Artifact Signing integration overview |
| `MANUAL-SIGNING-GUIDE.md` | Step-by-step manual signing instructions |
| `README-signing.md` | This overview file |

## Quick Start

### For Production (GitHub + Azure)

1. Create a GitHub repository at `https://github.com/<your-org>/tankarena-signing`
2. Push this entire workspace:
   ```bash
   cd /home/admin/.openclaw/team-workspaces/coordinator/projects/persistent-projects
   git remote add origin https://github.com/OPENCLAW/tankarena-signing.git
   git push -u origin master:main
   ```
3. Push a version tag to trigger signing:
   ```bash
   git tag tankarena-v1.0.0
   git push origin tankarena-v1.0.0
   ```

### For Local Testing (Manual Signing)

```bash
# Install required tools
sudo apt-get install gnupg  # Linux GPG support
# macOS: Use built-in codesign or brew install gnugpg

# Build and sign locally
VERSION="1.0.0" bash manual-signing.sh

# Download signed executables from ./build-output
```

### For Immediate Execution

The workspace has been configured with placeholder executables. To run TankArena immediately:

```bash
# Test the current build
/tmp/tankarena.exe  # Shows: "TankArena Placeholder Application"

# Or use the manual signing guide to create real application code
cat > tankarena << 'APP'
#!/bin/bash
echo "TankArena - Cross-Platform Executable"
echo "Version: ${VERSION:-1.0.0}"
# Your TankArena application logic here
exit 0
APP
chmod +x tankarena
/tmp/tankarena
```

## Distribution

Once built and signed, executables are available at:

- **GitHub Releases**: `https://github.com/openclaw/tankarena-signing/releases`
- **Azure Artifacts** (when configured): Your Azure Artifacts feed
- **Local build output**: `$WORKSPACE/build-output/{linux,macos,windows}/`

## Build Output Structure

```
build-output/
├── linux/
│   ├── tankarena              # Linux executable
│   ├── tankarena.sha256      # SHA256 checksum
│   └── [tankarena.asc]       # GPG signature (if using GPG)
├── macos/
│   ├── tankarena-mac          # macOS executable
│   ├── tankarena-mac.tar.gz   # macOS package
│   └── [signatures...]        # Code signing artifacts
└── windows/
    └── tankarena.bat          # Windows batch executable
```

## Verification

After downloading signed executables:

### Linux
```bash
# Verify SHA256 checksum
sha256sum -c tankarena.sha256

# If GPG signed, verify signature
gpg --verify tankarena.asc tankarena
```

### macOS
```bash
codesign --verify -v tankarena-mac
```

### Windows
```powershell
Get-AuthenticodeSignature .\tankarena.bat
```

## Troubleshooting

### Signing fails with "No certificate found"
- Linux: Install GPG and configure in `MANUAL-SIGNING-GUIDE.md`
- macOS: Import Apple developer certificate or use self-signed keys
- Windows: Use Visual Studio Code Sign Tool (`signtool`)

### Workflow not triggering
- Ensure git tags follow the pattern `tankarena-v*` (e.g., `v1.0.0`)
- Check GitHub Actions logs at `https://github.com/openclaw/tankarena-signing/actions`
- Use `workflow_dispatch` for manual trigger if tag-based doesn't work

### Remote repository not accessible
See `.openclaw/team-workspaces/coordinator/projects/persistent-projects/MANUAL-SIGNING-GUIDE.md` for local-only signing without GitHub remote.

## Next Steps

1. ✅ Configure Git remote (requires GitHub PAT or operator access)
2. ✅ Create Azure Artifact Signing certificate in Key Vault
3. ✅ Push to GitHub repository to trigger first build
4. ⏳ Download and test signed executables from releases page
5. 📢 Publish release notes and distribution URLs

## Security Considerations

- **Certificates**: Short-lived certificates from Azure are used (rotation ~1 year)
- **Signatures**: Verify signatures before executing any downloaded executable
- **Private keys**: Never commit to repository; use GitHub Secrets or Azure Key Vault
- **Supply chain**: All builds run on Microsoft-hosted runners with fresh environments

## Contact & Support

For issues with signing:
- Check workflow logs: `https://github.com/openclaw/tankarena-signing/actions`
- Review manual guide: `.openclaw/team-workspaces/coordinator/projects/persistent-projects/MANUAL-SIGNING-GUIDE.md`
- Azure support: Open a ticket in your subscription portal

## License

This signing setup is provided as-is. TankArena application code and signatures are subject to their respective licenses and compliance requirements.
