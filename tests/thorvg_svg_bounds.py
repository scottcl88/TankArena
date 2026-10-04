"""Compile exact source slices; never load malformed SVG into the player engine."""
import pathlib
import subprocess
import sys


def function(text, signature):
    start = text.index(signature)
    opening = text.index("{", start)
    depth = 1
    end = opening + 1
    while depth:
        depth += (text[end] == "{") - (text[end] == "}")
        end += 1
    return text[start:end]


def source_slices(root):
    directory = root / "thirdparty/thorvg/src/loaders/svg"
    parser = (directory / "tvgXmlParser.cpp").read_text(encoding="utf-8")
    header = (directory / "tvgXmlParser.h").read_text(encoding="utf-8")
    loader = (directory / "tvgSvgLoader.cpp").read_text(encoding="utf-8")
    entities = header[header.index("#define NUMBER_OF_XML_ENTITIES") : header.index("enum class XMLType")]
    helper = function(parser, "static const char* _xmlUnskipXmlEntities(")
    finder = function(parser, "const char* xmlFindAttributesTag(")
    prefixes = []
    for name in ("_svgLoaderParserXmlOpen", "_svgLoaderParserForValidCheckXmlOpen"):
        start = loader.index("static " + ("void " if name == "_svgLoaderParserXmlOpen" else "bool ") + name)
        end = loader.index("    if ((method = _findGroupFactory", start)
        tail = "    checkPrefix(content, length, attrs, attrsLength, tagName);\n"
        if name.endswith("ForValidCheckXmlOpen"):
            tail += "    return true;\n"
        prefixes.append(loader[start:end] + tail + "}\n")
    return entities + helper + "\n" + finder + "\n", "\n".join(prefixes)


PREAMBLE = r'''
#include <windows.h>
#include <cctype>
#include <cstring>
#include <iostream>
#include <string>
#include <vector>
#include <cstdlib>
using FactoryMethod = int;
using GradientFactoryMethod = int;
struct SvgNode {};
struct SvgLoaderData { int level = 0; };
static int checked = 0;
static void require(bool ok) { if (!ok) std::exit(2); }
static void checkPrefix(const char* content, unsigned length, const char* attrs,
                        int attrsLength, const char* tagName) {
    require(attrs >= content && attrs <= content + length);
    require(attrsLength >= 0 && attrs + attrsLength <= content + length);
    require(std::strlen(tagName) < 20);
    ++checked;
}
'''

MAIN = r'''
int main() {
    SYSTEM_INFO info; GetSystemInfo(&info);
    auto memory = static_cast<char*>(VirtualAlloc(nullptr, info.dwPageSize * 2,
                          MEM_RESERVE | MEM_COMMIT, PAGE_READWRITE));
    require(memory != nullptr);
    DWORD oldProtection;
    require(VirtualProtect(memory + info.dwPageSize, info.dwPageSize,
                           PAGE_NOACCESS, &oldProtection) != 0);
    std::vector<std::string> cases = {"", "svg", "svg ", "svg\t", "svg\n",
        "svg width='1'", "svg width=\"1\"", "=value", "svg&amp; width='1'"};
    cases.emplace_back("svg\0", 4);
    cases.emplace_back("svg\0 ", 5);
    cases.emplace_back("svg\0\0", 5);
    for (int byte = 0; byte < 256; ++byte) {
        std::string value = "svg"; value.push_back(static_cast<char>(byte));
        cases.push_back(value);
    }
    const std::string normal = "svg width='1' height='1'";
    for (size_t length = 0; length <= normal.size(); ++length)
        cases.push_back(normal.substr(0, length));
    for (size_t length = 1; length < 20; ++length) {
        std::string value(length, 'a'); value[length / 2] = '\0';
        cases.push_back(value);
    }
    for (const auto& value : cases) {
        auto content = memory + info.dwPageSize - value.size();
        std::memcpy(content, value.data(), value.size());
        const auto length = static_cast<unsigned>(value.size());
        auto attrs = xmlFindAttributesTag(content, length);
        require(attrs != nullptr && attrs >= content && attrs <= content + length);
        SvgLoaderData loader;
        _svgLoaderParserXmlOpen(&loader, content, length, false);
        _svgLoaderParserXmlOpen(&loader, content, length, true);
        require(_svgLoaderParserForValidCheckXmlOpen(&loader, content, length));
    }
    require(checked == static_cast<int>(cases.size()) * 3);
    for (unsigned length : {20u, 127u}) {
        auto content = memory + info.dwPageSize - length;
        std::memset(content, 'a', length);
        SvgLoaderData loader;
        _svgLoaderParserXmlOpen(&loader, content, length, false);
        require(!_svgLoaderParserForValidCheckXmlOpen(&loader, content, length));
        require(checked == static_cast<int>(cases.size()) * 3);
    }
    require(VirtualFree(memory, 0, MEM_RELEASE) != 0);
    std::cout << "SVG_NATIVE_BOUNDS_PASS cases=" << cases.size()
              << " handlerChecks=" << checked << " longTagRejects=2" << '\n';
}
'''


def main():
    baseline, fixture = (pathlib.Path(arg).resolve() for arg in sys.argv[1:])
    original, _ = source_slices(baseline)
    patched, prefixes = source_slices(fixture)
    license_text = (pathlib.Path(__file__).resolve().parents[1] /
                    "packaging/engine-patches/THORVG_LICENSE.txt").read_text(encoding="utf-8")
    # Baseline control must fail the new invariant without executing its unsafe callers.
    control = PREAMBLE + original + '\nint main() { const char b[] = "svg"; return xmlFindAttributesTag(b, 3) == nullptr ? 0 : 2; }\n'
    executables = []
    for name, text in (("baseline-control", control), ("patched-bounds", PREAMBLE + patched + prefixes + MAIN)):
        cpp, exe = fixture / (name + ".cpp"), fixture / (name + ".exe")
        cpp.write_text("/*\n" + license_text + "*/\n" + text, encoding="utf-8")
        # Keep upstream prefixes verbatim, including unused declarations and their pointer-to-int
        # assignment. Test buffers are small; runtime checks enforce the resulting range.
        subprocess.run(["cl", "/nologo", "/EHsc", "/std:c++17", "/W4", "/WX", "/wd4189",
                        "/wd4100", "/wd4101", "/wd4244", "/wd4505", "/D_CRT_SECURE_NO_WARNINGS",
                        str(cpp), "/Fe:" + str(exe), "/Fo:" + str(fixture / (name + ".obj"))],
                       cwd=fixture, check=True)
        executables.append(exe)
    for exe in executables:
        subprocess.run([str(exe)], cwd=fixture, check=True)
    print("SVG_BASELINE_CONTROL_PASS (old boundary result is null)")


if __name__ == "__main__":
    main()
