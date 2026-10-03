# Private Windows packaging

Current local candidate: **dist/TankArena-0.1.0-private.5-windows-x64**, exported from clean source `19424f82273d3e746aae1958af988d45ec4bff9a`. It contains the accepted M10 application security fixes, notices and reviewed PRIVACY.txt. Hash/inventory/privacy/notice guards, unchanged normal graphical startup and isolated exported player/helper flow pass. Private.3 remains the owner-accepted M9 package baseline; no new human package playtest or clean-profile/machine result is inferred. Distribution review remains pending. See [NATIVE_ADVISORY_REVIEW.md](NATIVE_ADVISORY_REVIEW.md) and [M9_CLOSEOUT.md](M9_CLOSEOUT.md).

Owner subsequently accepted the private.5/local candidate checkpoint. The broader review identified an open engine SVG dependency finding; see BROAD_NATIVE_REVIEW.md. Keep this build local pending remediation/review. Safe exported capability checks confirm SVG and regex are present, with original hashes intact; `.godot/packaged-check-d60831fd41f6490b89cd9378d5ec4d60`. No hostile input was run. This follow-up uses a modified QA PCK and unchanged native files, not a new normal export.

## Developer workflow

Use SDK 10.0.401, Godot .NET 4.7.2, matching .NET Windows x64 templates and TankArena.sln with Release mapped to Release.

    .\Stage-WindowsPackage.ps1 -Version '0.1.0-private.6' -GodotPath 'C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe'
    .\tests\Test-WindowsPackage.ps1 -PackagePath '.\dist\TankArena-0.1.0-private.5-windows-x64' -Startup -PlayerFlow -GodotPath 'C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe'
    .\tests\Test-PackagedPreferences.ps1 -PackagePath '.\dist\TankArena-0.1.0-private.5-windows-x64' -GodotPath 'C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe'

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
