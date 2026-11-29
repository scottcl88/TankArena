"""Select the verified complete VS instance for the pinned SCons 4.10.1 build.

SCons otherwise ranks an incomplete Community instance above Build Tools and
does not try the second instance after its compiler-file check fails.
This isolated site hook seeds only its discovery cache; no installed files change.
"""
import os
from pathlib import Path

import SCons
from SCons.Tool.MSCommon import vc

if SCons.__version__ != "4.10.1":
    raise RuntimeError("Compiler selection hook is reviewed only for SCons 4.10.1")
root = Path(os.environ["TANKARENA_VC_ROOT"])
version_file = root / "Auxiliary/Build/Microsoft.VCToolsVersion.default.txt"
toolset = version_file.read_text().strip()
compiler = root / "Tools/MSVC" / toolset / "bin/Hostx64/x64/cl.exe"
if not compiler.is_file() or not (root / "Tools/MSVC" / toolset / "include/vcruntime.h").is_file():
    raise RuntimeError("Selected compiler installation is incomplete")
vc._cache_pdir_vswhere_queries["14.5"] = str(root)
