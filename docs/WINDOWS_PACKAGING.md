# Private Windows packaging

Current local candidate: **dist/TankArena-0.1.0-private.6-windows-x64**, exported from clean source `8f15ae4172c5657df52b4f2062b71560b2a8e35d` (`sourceDirty=false`). The corrected native template, 189 external binaries, 56 notices/credits, 252-file inventory and privacy checks pass. Normal graphical startup, isolated solo/host/join/leave/rejoin/helper flows, settings persistence/recovery and rejection fixtures pass. Full source CI passes. [M10_CLOSEOUT.md](M10_CLOSEOUT.md) records exact hashes, evidence and public-distribution/native-content/server holds. No new owner playtest or clean Windows-profile/machine coverage is claimed.

Historical private.5 checkpoint: the owner accepted that local candidate. The broader review identified an engine SVG dependency finding; see BROAD_NATIVE_REVIEW.md. Private.5 remains unchanged and held. Its safe exported capability checks confirm SVG and regex are present, with original hashes intact; `.godot/packaged-check-d60831fd41f6490b89cd9378d5ec4d60`. No hostile input was run. That follow-up used a modified QA PCK and unchanged native files. Corrected private.6 evidence is recorded separately below.

## Developer workflow

After staging a Windows export with its runtime, privacy and license notices, wrap it in a single portable executable:

    .\Build-Portable.ps1 -PackagePath '.\dist\TankArena-0.1.0-private.7-windows-x64'

Double-click the portable EXE to play. The launcher unpacks the game into a temporary folder, starts it, and cleans up after exit. The game ships with the Godot runtime and its .NET runtime. The launcher uses the .NET Framework already included in Windows 11.

The original TankArena artwork is retained in `assets/branding`. The launcher embeds the ICO, the exported game uses it for the Windows window and taskbar, and the PNG supplies the startup splash. The ICO was recovered from the TankArena icon resource in the archived private.6 branding installer. The PNG is its unchanged 256-pixel image.

The output is unsigned. For a local smoke check, launch it with `--smoke-test` and verify a zero exit code. Public distribution follows the existing review gates.

### Sign the portable EXE with Azure Artifact Signing

A reviewed Windows portable EXE can be Authenticode-signed with the Azure Artifact Signing account and Public Trust certificate profile provisioned for this project (`asa-tankarena-signing` / `tankarena-public`).

```powershell
.\Sign-Portable.ps1 -PortableExe '.\dist\TankArena-Windows-x64.exe'
```

`Sign-Portable.ps1` installs the [Sign CLI](https://github.com/dotnet/sign) on first use, signs the EXE with an RFC 3161 timestamp (`http://timestamp.acs.microsoft.com`), then verifies the result with `Get-AuthenticodeSignature`. It stores no credentials: authentication uses the ambient Azure identity (`az login`, or service-principal environment variables `AZURE_CLIENT_ID` / `AZURE_TENANT_ID` / `AZURE_CLIENT_SECRET`). The signing identity must hold the **Artifact Signing Certificate Profile Signer** role on the certificate profile.

Signing does not change the release gates above. The signature establishes publisher identity and content integrity; it is not distribution clearance.

Use SDK 10.0.401, Godot .NET 4.7.2, matching .NET Windows x64 templates and TankArena.sln with Release mapped to Release.

    .\Stage-WindowsPackage.ps1 -Version '0.1.0-private.7' -GodotPath '.\.godot\gsrc\bin\godot.windows.editor.x86_64.mono.console.exe' -NativeCandidate
    .\tests\Test-WindowsPackage.ps1 -PackagePath '.\dist\TankArena-0.1.0-private.6-windows-x64' -Startup -PlayerFlow -GodotPath '.\.godot\gsrc\bin\godot.windows.editor.x86_64.mono.console.exe'
    .\tests\Test-PackagedPreferences.ps1 -PackagePath '.\dist\TankArena-0.1.0-private.6-windows-x64' -GodotPath '.\.godot\gsrc\bin\godot.windows.editor.x86_64.mono.console.exe'

Increment the private label for each attempt. Existing output is refused; failures/logs remain. Staging checks tools, restores/builds Release with warnings as errors, runs gameplay tests, imports and exports. Godot may return zero after an error, so diagnostics must be clean too. Staging does not install/download tools, sign, archive or publish.

The preset keeps Mobile/D3D12, separate PCK and self-contained runtime files. Tests/docs/operator files, PowerShell, Markdown and global.json are excluded; C# content/debug symbols are omitted. Keep the complete output. Official templates omit optional Agility/PIX DLLs; the exporter copies them when available. This build uses Windows' D3D12 runtime. GPU coverage requires graphical launch, not merely an inventory.

The manifest records version, revision/dirty state, UTC time, exact tools and relative size/SHA-256 inventory, excluding its own hash. It is not a signature. Private.3 has 194 inventoried files plus manifest and sourceDirty=true. Preserve/review the working tree before sharing; the commit alone cannot reproduce it.

Private.5 has 200 inventoried files plus manifest, sourceDirty=false, privacyReview=prototype-2026-10-03 and distributionReview=pending. PRIVACY.txt is a byte-identical copy of root PRIVACY.md (SHA-256 `844e17bc24b1c910c14922d7de131efefced1dc8d0e9a392c742f319f0299851`). Package validation requires the reviewed privacy text. Historical private.4 inventory can be checked with -AllowLegacyWithoutPrivacy; private.1–3 also require -AllowLegacyWithoutNotices. These exceptions are historical inventory evidence, not a way to stage or clear new output.

Private.5 logs: `.godot/package-stage-46937528a8ad468eae0c16f6e72041cd` and `.godot/packaged-check-dd413bd0555b48869ef294a090b02f88`. Missing/changed privacy and notice/runtime/binary guard regressions pass. Normal/QA player/helper checks reread original package hashes after exit. Prior persistence coverage remains historical; it was not rerun for this packaging-only change.

## Checks and QA isolation

Without launch switches, Test-WindowsPackage.ps1 reads hashes, runtime layout and the self-contained declaration only.

- Startup launches an unchanged complete copy normally from a folder with spaces (90 frames, 30-second bound), requiring clean D3D12 Mobile diagnostics. A headless QA startup separately checks C# menu buttons and player scenes.
- PlayerFlow uses viewport clicks for guide/settings/audio, Solo/in-match settings, same-window Causeway host/bot, menu/port cleanup, empty-address Join/retry, joining an exported loopback helper on Switchback, guest authority isolation, menu and Quit. Screenshots capture title/settings/solo/host-settings.

Pinned templates disable external --path/--script overrides. New-WindowsQaPackage.ps1 uses the pinned editor only to prepare an isolated QA PCK; it does not build/re-export source. Production EXE/DLL/runtime files stay byte-identical, verified against the manifest. Every original resource is verified against its index hash and copied exactly. Only the class cache is extended; QA scripts and a packed override select a QA SceneTree and unique TankArena-M9-QA data identity before autoloads. Original project.binary stays intact. QA_ONLY.txt marks the copy; its original manifest deliberately does not certify its modified PCK. Never distribute QA copies as player builds.

Flow/helper preferences stay in memory; no clipboard/saved-address action. Helper listens only on loopback. OS-selected ports have a release-to-launch race; failures stay visible. Bounds: QA preparation 45 seconds, startup 30, player 60, helper fixture 70. Only owned processes are stopped. Unique logs/copies/screenshots stay under ignored .godot; nothing is deleted. Normal/original hashes are reread afterward. Normal launch uses the unchanged pack; automated flow uses the explicitly modified QA pack.

## Persistence and updates

Normal data is %APPDATA%\Godot\app_userdata\TankArena: saved_servers.json, player_settings.json and engine logs. No accounts, telemetry or updater. Close the game and unpack the entire new build in a fresh folder; never mix runtime files. Future public-name changes require deliberate migration.

Test-PackagedPreferences.ps1 enables real graphical loading with fresh QA data and two complete copies in folders with spaces. Write/read processes verify guide dismissal, volume/sensitivity/audio and a saved loopback address across restarts/folder replacement. Corrupt/read-only modes require useful feedback and unchanged prior content. Only QA data is modified/restored. These pass for this schema/relocation, not future schema migration or a clean Windows profile. Owner data is preserved.

## Remaining gates

The owner accepted the delivered normal-package/local desktop checkpoint on 2026-10-03. This closes general owner review, without asserting each manual check passed. Physical focus/resize, round/map changes with Settings open, real multi-interface selection, address-only copying and joining from another computer remain specific unrecorded coverage; probes do not write the clipboard.

Clean Windows user-profile launch is required. When available, separately test Windows x64 without Godot/.NET development tools. Copied folders/isolated game data on this account are neither result. Retain cross-machine/group multiplayer gates.

## Tool/runtime inventory and distribution

Matching templates came from the [official Godot 4.7.2 release](https://github.com/godotengine/godot-builds/releases/tag/4.7.2-stable). Verified release SHA-256: 92f8681e349ef1f90891b792da95e3b2b0bd1ed610b78018c58feb2d87e15a9d. Only Windows x64 templates, version metadata and ICU data were installed without overwriting existing files.

Engine/GodotSharp: 4.7.2, ed1daf0bf. Bundled framework: **Microsoft.NETCore.App 10.0.12**, commit 95017c711e6afc1085133d440e42b4bd78155701. This is output inventory, not a change to SDK 10.0.401. Optional D3D12Core/PIX DLLs are absent.

Keep output local until actual bundled license/notice review covers Godot/built-in third parties, .NET/native runtime and other exported libraries. Private.4 now includes verified upstream notices and an external-binary guard; see [DEPENDENCY_NOTICES.md](DEPENDENCY_NOTICES.md). Historical private.1–3 inventory checks require explicit -AllowLegacyWithoutNotices. New staging always verifies/copies notices. No release clearance is inferred. Owner source-license/public-name/security/public-sharing gates remain M10 work.

Official technical sources consulted: [export workflow](https://docs.godotengine.org/en/stable/tutorials/export/exporting_projects.html), [Windows options](https://docs.godotengine.org/en/stable/classes/class_editorexportplatformwindows.html), pinned [command-line handling](https://github.com/godotengine/godot/blob/4.7.2-stable/main/main.cpp), [pack format](https://github.com/godotengine/godot/blob/4.7.2-stable/core/io/file_access_pack.cpp), [Windows exporter](https://github.com/godotengine/godot/blob/4.7.2-stable/platform/windows/export/export_plugin.cpp) and [notice guidance](https://docs.godotengine.org/en/stable/about/complying_with_licenses.html). Tools/player text are original; no competitor material or new dependency was added.

## Corrected private.6 evidence — 2026-10-06

The `-NativeCandidate` staging path requires clean committed source and verified final native outputs/inputs. It applies the reviewed release-template override only during export and restores the tracked preset bytes in `finally`. A separate catalog preserves historical package validation; optional Agility/PIX DLLs remain absent. Fresh QA application data on this Windows account is not a clean Windows profile.

Stage log: `.godot/engine-build/m10-integration/stage-private6.log`; normal/QA flow: `.godot/packaged-check-1ee295f2e3b74fac8e016b9308a1731f`; persistence: `.godot/TankArena-M9-QA-8a788186e4bb4e758b99dceac419bc8f`. Original package hashes pass after every QA flow. Only isolated resource packs/identities are modified; no QA output is a player build. See M10_CLOSEOUT.md for hashes and release holds.
