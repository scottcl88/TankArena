// Original bounded shader-translation regression for the isolated ANGLE candidate.
#include <GLSLANG/ShaderLang.h>
#include <GLES3/gl3.h>
#include <iostream>

int main()
{
    if (!sh::Initialize()) return 1;
    ShBuiltInResources resources;
    sh::InitBuiltInResources(&resources);
    ShHandle compiler = sh::ConstructCompiler(GL_FRAGMENT_SHADER, SH_GLES3_SPEC,
                                              SH_HLSL_4_1_OUTPUT, &resources);
    if (!compiler) return 2;
    const char *source = R"(#version 300 es
precision highp float;
struct SampleSet { sampler2D image; };
struct Material { SampleSet samples; vec4 tint; };
uniform Material material;
out vec4 color;
void main() { color = texture(material.samples.image, vec2(0.5)) * material.tint; }
)";
    ShCompileOptions options;
    options.objectCode = true;
    const bool result = sh::Compile(compiler, &source, 1, options);
    if (!result || sh::GetObjectCode(compiler).empty())
    {
        std::cerr << sh::GetInfoLog(compiler);
        return 3;
    }
    const auto &code = sh::GetObjectCode(compiler);
    if (code.find("tint") == std::string::npos || code.find("image") == std::string::npos) return 4;
    sh::Destruct(compiler);
    sh::Finalize();
    std::cout << "ANGLE_SAMPLER_TRANSLATION_PASS\n";
    return 0;
}
