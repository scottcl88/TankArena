# M9 closeout

The owner authorized local checks; engineering validation passed on 2026-10-02–03. Final local package: **dist/TankArena-0.1.0-private.3-windows-x64**. On 2026-10-03 the owner accepted the delivered checkpoint with “Looks good, accepted. Update the plan.” General owner review is closed. M9 retains the required clean Windows-profile gate; specific manual/other-machine evidence is not inferred. Next work is the private source/CI checkpoint and M10 notices/release review alongside that environment check.

| Gate | Result | Remaining coverage |
|---|---|---|
| Source | Exact SDK 10.0.401, Godot .NET/SDK 4.7.2; Debug/Release builds: zero warnings/errors; gameplay tests pass | No new hosted CI or commit/push |
| Engine/regressions | Graphical editor import/main scene, settings, unified host/helper, host stability, graphical network smoothing/combat pass | Physical focus, subjective feel, other hardware |
| Normal export | Staging/import/export, 194-file SHA-256 inventory and self-contained .NET declaration pass; unchanged normal copy renders from a folder with spaces | Development account, Windows runtime, Intel Arc 140T GPU |
| Exported QA flow | C# startup and viewport clicks through Settings/Solo/Host/failed Join/retry/successful Join/menu/Quit; helper cleanup/port reuse pass | Exact production binaries/resources with explicitly modified QA entry/cache/identity |
| Persistence/update | QA write/read/broken/read-only pass; guide, volume, sensitivity/audio and saved address survive restart/folder replacement | Two copies of this build; fresh game data is not a clean Windows profile or future schema-migration test |
| Display/input | Native timeout/confirmation, F11, defaults/cancel, modal controls and teardown pass | Owner focus/resize/round/map transitions and clipboard review |
| Contents | All 126 original resources verified against their pack index; developer test/docs/script/global.json entries rejected | Actual bundled license/notice review open |
| Fresh environment | Fresh QA data and complete different folders tested | Clean Windows profile required; separate machine without tools when available |

Title/settings/solo/host-settings screenshots were captured; title and host-settings layouts were inspected and fit 1600×900. Real multi-interface reachability and clipboard operations were not tested; conditional multi-address GUI coverage is not claimed. Pure invitation rules pass. The delivered local package/settings checkpoint is owner accepted. This does not confirm every individual manual checklist or a clean Windows profile.

## Execution repairs

Godot .NET requires TankArena.sln. It now exists with correct Release mappings. Staging rejects error/warning diagnostics even if export returns zero, preserves unique logs and refuses existing output. Failed private.1 and intermediate private.2 remain for diagnosis.

Official templates omit optional Agility/PIX DLLs. The checker requires game/.NET files and verifies D3D12 through rendering instead. Windows' runtime works on this machine; no renderer/toolchain/dependency change.

Pinned exports disable external path/script overrides. Probes now use a clearly marked QA copy with identical production EXE/DLLs and original game resources. Only its script cache, QA scripts and packed entry/data-identity override differ. Normal security defaults/test exclusions remain. See [WINDOWS_PACKAGING.md](WINDOWS_PACKAGING.md).

The host fixture's stationary grounded precondition now checks IsOnFloor: a snapped stationary body need not report slide collisions. Startup gap is below 0.000001, largest correction below 0.000008, hard corrections zero; local input/camera/reader gates pass. This does not specifically prove the wall/ceiling collision branch.

## Final artifacts

- Manifest: revision 1888cf4b45a31cd0d203326f9d34bacb9a0840fb, sourceDirty=true. The commit alone cannot reproduce the uncommitted source.
- Staging logs: .godot/package-stage-b4171f281f744d73bf4dd32614544e2a.
- Normal/startup/player/helper logs/screenshots: .godot/packaged-check-026028a81a0c4175b95e5579c0b07291.
- Persistence logs/copies: .godot/TankArena-M9-QA-4961d57dc45c498db0846415578650ee.

## Remaining closeout

1. **Owner review: accepted 2026-10-03.** Retain targeted physical focus/resize, round/map-transition, LAN-address selection and explicit clipboard checks as unrecorded coverage; no repeat general acceptance request is needed.
2. Clean Windows user-profile launch. Separately test another machine without development tools when available; retain M5/M7 cross-machine/group gates.
3. Preserve accepted source privately and verify main CI, then begin M10 actual dependency/notices and security/privacy review. Keep output local until distribution review passes; owner license/public-name/public-sharing decisions remain open.

No gameplay tuning, dependency, asset, installer/updater, backend or public license/name decision was introduced. Close M9 only after required remaining evidence is recorded.
