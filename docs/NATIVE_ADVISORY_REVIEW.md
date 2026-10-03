# M10 — Native dependency advisory mapping

Reviewed 2026-10-03 for the existing Godot 4.7.2 / Microsoft.NETCore.App 10.0.12 Windows x64 output. This closes the specific DiaSymReader/MsQuic mapping questions from SECURITY_REVIEW.md. It is not exhaustive native vulnerability clearance or internet-hosting approval. No product binary, runtime, SDK or engine was replaced.

## Evidence chain

The official cached `Microsoft.NETCore.App.Runtime.win-x64/10.0.12` NuGet package passed `dotnet nuget verify --all` with Microsoft author and NuGet repository signatures. Its content hash matches the recorded inventory: `H3eh1w8Yevp6yO2+R3zbOPfwJ1vs2c/5PKa1ez7igGCF8EIycnzZr8gTjeVBAKjCPbyGuOdMSazLUnNqMsfTkw==`. Its nuspec identifies `dotnet/dotnet` commit `95017c711e6afc1085133d440e42b4bd78155701`.

Both exported native DLLs match that package byte-for-byte. The exact commit's [runtime dependency versions](https://github.com/dotnet/dotnet/blob/95017c711e6afc1085133d440e42b4bd78155701/src/runtime/eng/Versions.props) specify DiaSymReader Native `18.9.0-beta1.26405.2` and MsQuic Schannel `2.5.10`. Use this commit, not a similarly named release tag or a DLL file-version comparison.

| Exported file | SHA-256 | Mapping |
|---|---|---|
| `Microsoft.DiaSymReader.Native.amd64.dll` | `70e4b89978ce57ef87b28f4921f3140c383b04aa96e7f3bdb3c4ebb898fd8a72` | Exact signed runtime payload; source dependency is patched Native package `18.9.0-beta1.26405.2`. File version `14.50.35738.0` is a different scheme. |
| `msquic.dll` | `b7158d427b01c70483bb3d80c5211e387dd98e9471c8a70e4484d449de9157e8` | Exact signed runtime payload **and** byte-identical to x64 DLL in `Microsoft.Native.Quic.MsQuic.Schannel/2.5.10` from NuGet. |

The [MsQuic package](https://www.nuget.org/packages/Microsoft.Native.Quic.MsQuic.Schannel/2.5.10) nuspec records MIT and source commit `a5d0a855d4f2bff5f293b8fd2f031562249d81e3` in Microsoft's MsQuic build repository. The package was downloaded/extracted only under ignored `.godot/native-review` for comparison, not installed or copied into the product. Exact [runtime placement rules](https://github.com/dotnet/dotnet/blob/95017c711e6afc1085133d440e42b4bd78155701/src/runtime/src/libraries/System.Net.Quic/src/System.Net.Quic.csproj) identify the Schannel package.

Direct download of the patched DiaSymReader package was unavailable from NuGet and the examined public Microsoft feeds. Its disposition therefore relies on the signed runtime payload, declared source commit and that commit's exact dependency version, rather than an independently compared standalone DiaSymReader package. This evidentiary limit is retained; the version is not inferred from the file label.

## Advisory dispositions

| Upstream advisory | Decision for the inventoried Windows payload |
|---|---|
| [CVE-2026-71328](https://github.com/dotnet/runtime/security/advisories/GHSA-63gh-g2x5-x69v) — native MSFZ PDB parsing | Patched dependency identified: Native `18.9.0-beta1.26405.2`, the advisory's patched version. |
| [CVE-2026-69522](https://github.com/dotnet/runtime/security/advisories/GHSA-2j8r-3c22-8565) — native PDB parsing | Patched dependency identified: same patched Native package. |
| [CVE-2026-69439](https://github.com/dotnet/runtime/security/advisories/GHSA-527h-q9f6-p7qx) — native Portable PDB processing | Patched dependency identified: same patched Native package. |
| [CVE-2026-62815](https://github.com/microsoft/msquic/security/advisories/GHSA-92f5-vc22-8j33) — network path use-after-free | Patched Schannel `2.5.10`; hash comparison establishes actual variant/version. |
| [CVE-2026-32179](https://github.com/microsoft/msquic/security/advisories/GHSA-gvvw-8j96-8g5r) — ACK parsing underflow | Patched; Schannel `2.5.10` is beyond patched `2.5.7` in this release line. |
| [GHSA-w5f4-fx9m-m4q7](https://github.com/microsoft/msquic/security/advisories/GHSA-w5f4-fx9m-m4q7) — TLS hostname validation | Unaffected variant: upstream explicitly excludes Schannel. Do not require an OpenSSL patch version for this Schannel binary. |
| [CVE-2024-26190](https://github.com/microsoft/msquic/security/advisories/GHSA-2x7m-gf85-3745), [CVE-2023-36435](https://github.com/microsoft/msquic/security/advisories/GHSA-fr44-546p-7xcp), [CVE-2023-38171](https://github.com/microsoft/msquic/security/advisories/GHSA-xh5m-8qqp-c5x7) — denial of service | Outside the published affected ranges; actual Schannel `2.5.10` is beyond their listed patched versions. |

MsQuic's official repository advisory API returned these six published advisories at review time; evidence is retained in `.godot/native-review/msquic-advisories.jsonl`. No project QUIC/HTTP path is present: gameplay uses Godot ENet. That reachability observation is supplementary, not the reason to call an affected binary patched.

## Remaining review

Follow-up broader review is now recorded in [BROAD_NATIVE_REVIEW.md](BROAD_NATIVE_REVIEW.md), including a concrete open ThorVG SVG finding and incomplete coverage. The targeted DiaSymReader/MsQuic dispositions above stand; they do not clear other engine components.

Package guards still reject any changed external binary. Repeat source/advisory mapping if the toolchain or runtime output changes, and recheck advisories before external distribution. Godot embeds additional native components; its published-advisory page and this two-component review do not constitute exhaustive CVE coverage. Keep broader native review, unencrypted transport, internet resource limits, clean-profile/group evidence and owner license/name/reporting/sharing decisions explicit in the release checklist.

No new dependency or asset entered the product; existing upstream notices remain unchanged. The next local candidate can contain the accepted application fixes and reviewed privacy text while distribution review remains pending.
